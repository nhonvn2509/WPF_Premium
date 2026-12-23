using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace WPF_Premium.Subtitles;

/// <summary>
/// Tiến độ chi tiết của quá trình nhận diện phụ đề offline.
/// </summary>
public sealed record SubtitleTranscriptionProgress(
    int Percent,
    TimeSpan ProcessedDuration,
    TimeSpan TotalDuration,
    int SegmentCount,
    string StageMessage);

/// <summary>
/// Dịch vụ nhận diện giọng nói hoàn toàn offline (Whisper.net) hỗ trợ tiếng Anh, tiếng Trung và tự động nhận diện.
/// </summary>
public static class OfflineAudioSubtitleService
{
    private const int TargetSampleRate = 16000;
    private const int FirstChunkSeconds = 3;
    private const int ChunkSeconds = 20;
    private const int MaxCachedTranscripts = 64;
    private static readonly ConcurrentDictionary<string, Lazy<WhisperFactory>> FactoryCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, CachedTranscript> TranscriptCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim TranscriptionGate = new(1, 1);
    private static readonly object NativeLibraryLock = new();
    private static readonly List<IntPtr> LoadedNativeLibraries = [];
    private static IntPtr _nativeDirectoryCookie;
    private static string? _configuredNativeLibraryPath;
    private static readonly Lazy<LibVLCSharp.Shared.LibVLC> SharedTranscodeVlc = new(() =>
    {
        LibVLCSharp.Shared.Core.Initialize();
        return new LibVLCSharp.Shared.LibVLC("--no-video", "--quiet");
    }, LazyThreadSafetyMode.ExecutionAndPublication);
    private static int _warmUpStarted;

    private sealed record CachedTranscript(long LastWriteUtcTicks, IReadOnlyList<SubtitleSegment> Segments);

    private static readonly string[] PreferredModelTokens =
    [
        "large-v3-turbo",
        "large",
        "medium",
        "small",
        "base",
        "tiny"
    ];

    /// <summary>
    /// Tìm đường dẫn model GGML có sẵn trong thư mục Models của ứng dụng (hoặc thư mục cha khi debug).
    /// </summary>
    public static string? ResolveDefaultModelPath()
    {
        var candidates = new List<string>();
        var baseDir = AppContext.BaseDirectory;

        TryCollectModels(Path.Combine(baseDir, "Models"), candidates);

        var dir = new DirectoryInfo(baseDir);
        for (var i = 0; i < 5 && dir is not null; i++, dir = dir.Parent)
        {
            TryCollectModels(Path.Combine(dir.FullName, "Models"), candidates);
            TryCollectModels(Path.Combine(dir.FullName, "WPF_Premium.Media", "Models"), candidates);
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(GetModelPriority)
            .ThenByDescending(p => new FileInfo(p).Length)
            .FirstOrDefault();
    }

    private static void TryCollectModels(string folder, List<string> target)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.bin", SearchOption.TopDirectoryOnly))
        {
            if (new FileInfo(file).Length > 1_000_000)
            {
                target.Add(file);
            }
        }
    }

    private static int GetModelPriority(string path)
    {
        var name = Path.GetFileName(path).ToLowerInvariant();
        for (var i = 0; i < PreferredModelTokens.Length; i++)
        {
            if (name.Contains(PreferredModelTokens[i], StringComparison.Ordinal))
            {
                return i;
            }
        }

        return PreferredModelTokens.Length;
    }

    /// <summary>
    /// Trả về đường dẫn file .srt cache nằm cạnh file âm thanh nếu tồn tại.
    /// </summary>
    public static string GetSidecarSrtPath(string audioPath) =>
        Path.ChangeExtension(audioPath, ".srt");

    /// <summary>
    /// Nạp trước model Whisper mặc định trên luồng nền để giảm độ trễ lần mở file âm thanh đầu tiên.
    /// </summary>
    public static void WarmUpDefaultModel()
    {
        if (Interlocked.Exchange(ref _warmUpStarted, 1) != 0)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                var modelPath = ResolveDefaultModelPath();
                if (!string.IsNullOrWhiteSpace(modelPath) && File.Exists(modelPath))
                {
                    _ = GetOrCreateFactory(modelPath);
                }
            }
            catch (Exception)
            {
            }
        });
    }

    /// <summary>
    /// Lấy phụ đề đã cache trong bộ nhớ nếu tệp âm thanh chưa thay đổi.
    /// </summary>
    public static bool TryGetCached(string audioPath, string languageCode, out IReadOnlyList<SubtitleSegment> segments)
    {
        segments = [];
        if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
        {
            return false;
        }

        var key = BuildCacheKey(audioPath, NormalizeLanguageCode(languageCode));
        if (!TranscriptCache.TryGetValue(key, out var cached))
        {
            return false;
        }

        var currentTicks = File.GetLastWriteTimeUtc(audioPath).Ticks;
        if (cached.LastWriteUtcTicks != currentTicks)
        {
            TranscriptCache.TryRemove(key, out _);
            return false;
        }

        segments = cached.Segments;
        return true;
    }

    private static WhisperFactory GetOrCreateFactory(string modelPath) =>
        FactoryCache.GetOrAdd(
            modelPath,
            p => new Lazy<WhisperFactory>(() =>
            {
                EnsureNativeLibraryConfigured();
                return WhisperFactory.FromPath(p);
            }, LazyThreadSafetyMode.ExecutionAndPublication)).Value;

    private static string BuildCacheKey(string audioPath, string normalizedLang) =>
        $"{Path.GetFullPath(audioPath)}|{normalizedLang}";

    /// <summary>
    /// Nhận diện giọng nói từ file âm thanh hoàn toàn offline và phát từng đoạn phụ đề theo tiến độ.
    /// </summary>
    public static Task<IReadOnlyList<SubtitleSegment>> TranscribeAsync(
        string audioPath,
        string languageCode = "auto",
        string? modelPath = null,
        IProgress<SubtitleSegment>? segmentProgress = null,
        IProgress<int>? percentProgress = null,
        CancellationToken cancellationToken = default)
    {
        IProgress<SubtitleTranscriptionProgress>? detailed = percentProgress is null
            ? null
            : new Progress<SubtitleTranscriptionProgress>(p => percentProgress.Report(p.Percent));

        return TranscribeAsync(audioPath, languageCode, modelPath, segmentProgress, detailed, cancellationToken);
    }

    /// <summary>
    /// Nhận diện giọng nói theo luồng từng đoạn (streaming) với cấu hình Whisper tối ưu tốc độ và báo cáo tiến độ chi tiết.
    /// </summary>
    public static async Task<IReadOnlyList<SubtitleSegment>> TranscribeAsync(
        string audioPath,
        string languageCode,
        string? modelPath,
        IProgress<SubtitleSegment>? segmentProgress,
        IProgress<SubtitleTranscriptionProgress>? detailedProgress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
        {
            throw new FileNotFoundException("Không tìm thấy tệp âm thanh.", audioPath);
        }

        var resolvedModel = !string.IsNullOrWhiteSpace(modelPath) && File.Exists(modelPath)
            ? modelPath
            : ResolveDefaultModelPath();

        if (string.IsNullOrWhiteSpace(resolvedModel) || !File.Exists(resolvedModel))
        {
            throw new FileNotFoundException(
                "Không tìm thấy tệp model Whisper offline (.bin) trong thư mục Models.");
        }

        var normalizedLang = NormalizeLanguageCode(languageCode);

        if (TryGetCached(audioPath, normalizedLang, out var cachedSegments))
        {
            foreach (var seg in cachedSegments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                segmentProgress?.Report(seg);
            }

            var cachedDuration = cachedSegments.Count > 0 ? cachedSegments[^1].End : TimeSpan.Zero;
            detailedProgress?.Report(new SubtitleTranscriptionProgress(
                100, cachedDuration, cachedDuration, cachedSegments.Count, "Hoàn tất"));
            return cachedSegments;
        }

        return await Task.Run(async () =>
        {
            await TranscriptionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var factoryLoaded = FactoryCache.TryGetValue(resolvedModel, out var lazyFactory) && lazyFactory.IsValueCreated;
                if (!factoryLoaded)
                {
                    detailedProgress?.Report(new SubtitleTranscriptionProgress(
                        0, TimeSpan.Zero, TimeSpan.Zero, 0, "Đang nạp model Whisper…"));
                }

                var factory = GetOrCreateFactory(resolvedModel);

                detailedProgress?.Report(new SubtitleTranscriptionProgress(
                    0, TimeSpan.Zero, TimeSpan.Zero, 0, "Đang mở luồng âm thanh…"));

                var results = new List<SubtitleSegment>();
                var segmentIndex = 1;
                var currentChunkOffset = TimeSpan.Zero;
                var currentChunkDuration = TimeSpan.Zero;
                var currentTotalDuration = TimeSpan.Zero;

                var workerThreads = Math.Clamp(Math.Max(2, Environment.ProcessorCount / 2), 1, 6);
                var builder = factory.CreateBuilder()
                    .WithLanguage(normalizedLang)
                    .WithThreads(workerThreads)
                    .WithGreedySamplingStrategy(_ => { })
                    .WithTemperature(0f)
                    .WithTemperatureInc(0f)
                    .WithNoContext();

            if (normalizedLang == "zh")
            {
                builder.WithPrompt("以下是普通话的句子。");
            }

            if (detailedProgress is not null)
            {
                builder.WithProgressHandler(chunkPct =>
                {
                    var clampedChunkPct = Math.Clamp(chunkPct, 0, 100);
                    var processed = currentChunkOffset + TimeSpan.FromTicks((long)(currentChunkDuration.Ticks * (clampedChunkPct / 100.0)));
                    var overallPct = currentTotalDuration > TimeSpan.Zero
                        ? Math.Clamp((int)Math.Round(processed.TotalSeconds * 100.0 / currentTotalDuration.TotalSeconds), 0, 99)
                        : clampedChunkPct;

                    detailedProgress.Report(new SubtitleTranscriptionProgress(
                        overallPct,
                        processed,
                        currentTotalDuration,
                        results.Count,
                        "Đang giải mã"));
                });
            }

            using var processor = builder.Build();
            var firstChunkBuffer = new float[TargetSampleRate * FirstChunkSeconds];
            var standardChunkBuffer = new float[TargetSampleRate * ChunkSeconds];

            await foreach (var (chunk, offset, totalDuration) in Enumerate16kMonoChunksAsync(
                audioPath, firstChunkBuffer, standardChunkBuffer, cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (chunk.Length == 0)
                {
                    continue;
                }

                currentChunkDuration = TimeSpan.FromSeconds((double)chunk.Length / TargetSampleRate);
                currentChunkOffset = offset;
                currentTotalDuration = totalDuration;

                if (segmentIndex == 1 && detailedProgress is not null)
                {
                    detailedProgress.Report(new SubtitleTranscriptionProgress(
                        0, offset, totalDuration, results.Count, "Đang giải mã đoạn đầu…"));
                }

                await foreach (var raw in processor.ProcessAsync(chunk, cancellationToken).ConfigureAwait(false))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var text = raw.Text?.Trim();
                    if (string.IsNullOrWhiteSpace(text) || IsNoisePlaceholder(text))
                    {
                        continue;
                    }

                    var start = currentChunkOffset + raw.Start;
                    var end = currentChunkOffset + (raw.End > raw.Start ? raw.End : raw.Start + TimeSpan.FromMilliseconds(300));
                    var segment = new SubtitleSegment(
                        segmentIndex++,
                        start,
                        end,
                        text,
                        raw.Language);

                    results.Add(segment);
                    segmentProgress?.Report(segment);

                    if (detailedProgress is not null)
                    {
                        var processed = end > currentChunkOffset ? end : currentChunkOffset;
                        var overallPct = totalDuration > TimeSpan.Zero
                            ? Math.Clamp((int)Math.Round(processed.TotalSeconds * 100.0 / totalDuration.TotalSeconds), 0, 99)
                            : 0;

                        detailedProgress.Report(new SubtitleTranscriptionProgress(
                            overallPct,
                            processed,
                            totalDuration,
                            results.Count,
                            "Đang giải mã"));
                    }
                }
            }

            var finalDuration = results.Count > 0 ? results[^1].End : TimeSpan.Zero;
            detailedProgress?.Report(new SubtitleTranscriptionProgress(
                100,
                finalDuration,
                finalDuration,
                results.Count,
                "Hoàn tất"));

            if (TranscriptCache.Count >= MaxCachedTranscripts)
            {
                TranscriptCache.Clear();
            }

                TranscriptCache[BuildCacheKey(audioPath, normalizedLang)] =
                    new CachedTranscript(File.GetLastWriteTimeUtc(audioPath).Ticks, results);

                return (IReadOnlyList<SubtitleSegment>)results;
            }
            finally
            {
                TranscriptionGate.Release();
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    private static void EnsureNativeLibraryConfigured()
    {
        lock (NativeLibraryLock)
        {
            var baseDir = AppContext.BaseDirectory;
            var currentPath = RuntimeOptions.LibraryPath;
            var candidates = new[]
            {
                currentPath,
                Path.Combine(baseDir, "runtimes", "win-x64", "whisper.dll"),
                Path.Combine(baseDir, "runtimes", "win-x64", "native", "whisper.dll"),
                Path.Combine(baseDir, "whisper.dll")
            };
            var libraryPath = candidates
                .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
                .Select(path => Path.GetFullPath(path!))
                .FirstOrDefault();

            if (libraryPath is null)
            {
                throw new FileNotFoundException(
                    "Không tìm thấy Whisper native library cho win-x64. Cần có runtimes\\win-x64\\whisper.dll cạnh ứng dụng.");
            }

            if (string.Equals(_configuredNativeLibraryPath, libraryPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess)
            {
                throw new PlatformNotSupportedException(
                    "Whisper native runtime được đóng gói cho tiến trình Windows x64.");
            }

            var nativeDir = Path.GetDirectoryName(libraryPath)!;
            if (!SetDefaultDllDirectories(LoadLibrarySearchDefaultDirs))
            {
                throw new System.ComponentModel.Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "Không thể cấu hình thư mục tìm kiếm DLL cho Whisper.");
            }

            if (_nativeDirectoryCookie == IntPtr.Zero)
            {
                _nativeDirectoryCookie = AddDllDirectory(nativeDir);
                if (_nativeDirectoryCookie == IntPtr.Zero)
                {
                    throw new System.ComponentModel.Win32Exception(
                        Marshal.GetLastWin32Error(),
                        $"Không thể thêm thư mục DLL Whisper: {nativeDir}");
                }
            }

            foreach (var dependency in new[]
                     {
                         "ggml-base-whisper.dll",
                         "ggml-cpu-whisper.dll",
                         "ggml-whisper.dll"
                     })
            {
                var dependencyPath = Path.Combine(nativeDir, dependency);
                if (!File.Exists(dependencyPath))
                {
                    throw new FileNotFoundException(
                        $"Thiếu dependency native của Whisper: {dependencyPath}",
                        dependencyPath);
                }

                LoadedNativeLibraries.Add(NativeLibrary.Load(dependencyPath));
            }

            RuntimeOptions.LibraryPath = libraryPath;
            _configuredNativeLibraryPath = libraryPath;
        }
    }

    private const uint LoadLibrarySearchDefaultDirs = 0x00001000;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDefaultDllDirectories(uint directoryFlags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr AddDllDirectory(string newDirectory);

    private static string NormalizeLanguageCode(string? languageCode) =>
        languageCode?.Trim().ToLowerInvariant() switch
        {
            "en" or "english" => "en",
            "zh" or "zh-cn" or "zh-tw" or "chinese" => "zh",
            _ => "auto"
        };

    private static bool IsNoisePlaceholder(string text) =>
        text.Equals("[BLANK_AUDIO]", StringComparison.OrdinalIgnoreCase) ||
        text.Equals("(music)", StringComparison.OrdinalIgnoreCase) ||
        text.Equals("[MUSIC]", StringComparison.OrdinalIgnoreCase);

    private static async IAsyncEnumerable<(float[] Samples, TimeSpan Offset, TimeSpan TotalDuration)> Enumerate16kMonoChunksAsync(
        string audioPath,
        float[] firstBuffer,
        float[] standardBuffer,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        WaveStream? reader = null;
        string? tempWav = null;

        try
        {
            try
            {
                reader = OpenWaveStream(audioPath);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // Fallback sang LibVLC transcode nếu MediaFoundation không hỗ trợ định dạng (VD: một số file OGG/Opus)
                tempWav = Path.Combine(Path.GetTempPath(), $"wpf_premium_sub_{Guid.NewGuid():N}.wav");
                await Task.Run(() => TranscodeWithLibVlc(audioPath, tempWav, ct), ct);
                reader = new WaveFileReader(tempWav);
            }

            var totalDuration = reader.TotalTime > TimeSpan.Zero ? reader.TotalTime : TimeSpan.Zero;
            var provider = Create16kMonoProvider(reader);
            long totalSamplesRead = 0;
            var isFirst = true;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var targetBuffer = isFirst ? firstBuffer : standardBuffer;
                isFirst = false;

                var filled = ReadFullChunk(provider, targetBuffer, ct);
                if (filled <= 0)
                {
                    break;
                }

                var offset = TimeSpan.FromSeconds((double)totalSamplesRead / TargetSampleRate);
                totalSamplesRead += filled;

                var chunk = new float[filled];
                Array.Copy(targetBuffer, chunk, filled);
                yield return (chunk, offset, totalDuration);

                await Task.Yield();
            }
        }
        finally
        {
            reader?.Dispose();
            if (tempWav is not null)
            {
                try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
            }
        }
    }

    private static ISampleProvider Create16kMonoProvider(WaveStream source)
    {
        ISampleProvider provider = source.ToSampleProvider();

        if (provider.WaveFormat.Channels > 1)
        {
            provider = new StereoToMonoSampleProvider(provider);
        }

        if (provider.WaveFormat.SampleRate != TargetSampleRate)
        {
            provider = new WdlResamplingSampleProvider(provider, TargetSampleRate);
        }

        return provider;
    }

    private static int ReadFullChunk(ISampleProvider provider, float[] buffer, CancellationToken ct)
    {
        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            ct.ThrowIfCancellationRequested();
            var read = provider.Read(buffer.AsSpan(totalRead, buffer.Length - totalRead));
            if (read <= 0)
            {
                break;
            }

            totalRead += read;
        }

        return totalRead;
    }

    private static WaveStream OpenWaveStream(string audioPath)
    {
        var ext = Path.GetExtension(audioPath).ToLowerInvariant();
        if (ext is ".wav" or ".a_voc")
        {
            return new WaveFileReader(audioPath);
        }

        return new MediaFoundationReader(audioPath);
    }

    private static void TranscodeWithLibVlc(string inputPath, string outputWavPath, CancellationToken ct)
    {
        var libVlc = SharedTranscodeVlc.Value;
        using var media = new LibVLCSharp.Shared.Media(libVlc, inputPath, LibVLCSharp.Shared.FromType.FromPath);
        media.AddOption($":sout=#transcode{{acodec=s16l,channels=1,samplerate={TargetSampleRate}}}:std{{access=file,mux=wav,dst={outputWavPath}}}");
        media.AddOption(":sout-keep");

        using var player = new LibVLCSharp.Shared.MediaPlayer(media);
        using var done = new ManualResetEventSlim(false);
        Exception? error = null;

        player.EndReached += (_, _) => done.Set();
        player.EncounteredError += (_, _) =>
        {
            error = new InvalidOperationException("LibVLC không thể giải mã tệp âm thanh.");
            done.Set();
        };

        if (!player.Play())
        {
            throw new InvalidOperationException("Không thể khởi chạy bộ giải mã LibVLC.");
        }

        done.Wait(ct);
        player.Stop();

        if (error is not null)
        {
            throw error;
        }
    }
}
