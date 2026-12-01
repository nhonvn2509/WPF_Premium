using System.Collections.Concurrent;
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Whisper.net;

namespace WPF_Premium.Subtitles;

/// <summary>
/// Dịch vụ nhận diện giọng nói hoàn toàn offline (Whisper.net) hỗ trợ tiếng Anh, tiếng Trung và tự động nhận diện.
/// </summary>
public static class OfflineAudioSubtitleService
{
    private const int TargetSampleRate = 16000;
    private static readonly ConcurrentDictionary<string, Lazy<WhisperFactory>> FactoryCache = new(StringComparer.OrdinalIgnoreCase);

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
    /// Nhận diện giọng nói từ file âm thanh hoàn toàn offline và phát từng đoạn phụ đề theo tiến độ.
    /// </summary>
    public static async Task<IReadOnlyList<SubtitleSegment>> TranscribeAsync(
        string audioPath,
        string languageCode = "auto",
        string? modelPath = null,
        IProgress<SubtitleSegment>? segmentProgress = null,
        IProgress<int>? percentProgress = null,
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
        var samples = await Task.Run(() => DecodeTo16kMonoFloat(audioPath, cancellationToken), cancellationToken)
            .ConfigureAwait(false);

        if (samples.Length == 0)
        {
            return [];
        }

        var factory = FactoryCache.GetOrAdd(
            resolvedModel,
            p => new Lazy<WhisperFactory>(() => WhisperFactory.FromPath(p), LazyThreadSafetyMode.ExecutionAndPublication)).Value;

        var builder = factory.CreateBuilder()
            .WithLanguage(normalizedLang)
            .WithThreads(Math.Clamp(Environment.ProcessorCount - 1, 1, 8));

        if (normalizedLang == "zh")
        {
            builder.WithPrompt("以下是普通话的句子。");
        }

        if (percentProgress is not null)
        {
            builder.WithProgressHandler(p => percentProgress.Report(Math.Clamp(p, 0, 100)));
        }

        using var processor = builder.Build();
        var results = new List<SubtitleSegment>();
        var index = 1;

        await foreach (var raw in processor.ProcessAsync(samples, cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = raw.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text) || IsNoisePlaceholder(text))
            {
                continue;
            }

            var segment = new SubtitleSegment(
                index++,
                raw.Start,
                raw.End > raw.Start ? raw.End : raw.Start + TimeSpan.FromMilliseconds(300),
                text,
                raw.Language);

            results.Add(segment);
            segmentProgress?.Report(segment);
        }

        return results;
    }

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

    private static float[] DecodeTo16kMonoFloat(string audioPath, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            using var reader = OpenWaveStream(audioPath);
            return ResampleTo16kMono(reader, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Fallback sang LibVLC transcode nếu MediaFoundation không hỗ trợ định dạng (VD: một số file OGG/Opus)
            var tempWav = Path.Combine(Path.GetTempPath(), $"wpf_premium_sub_{Guid.NewGuid():N}.wav");
            try
            {
                TranscodeWithLibVlc(audioPath, tempWav, ct);
                using var wavReader = new WaveFileReader(tempWav);
                return ResampleTo16kMono(wavReader, ct);
            }
            finally
            {
                try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
            }
        }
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

    private static float[] ResampleTo16kMono(WaveStream source, CancellationToken ct)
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

        var estimatedSamples = source.TotalTime > TimeSpan.Zero
            ? (int)(source.TotalTime.TotalSeconds * TargetSampleRate) + TargetSampleRate
            : TargetSampleRate * 30;

        var output = new List<float>(Math.Max(TargetSampleRate, estimatedSamples));
        var buffer = new float[TargetSampleRate * 2];

        int read;
        while ((read = provider.Read(buffer.AsSpan())) > 0)
        {
            ct.ThrowIfCancellationRequested();
            for (var i = 0; i < read; i++)
            {
                output.Add(buffer[i]);
            }
        }

        return output.ToArray();
    }

    private static void TranscodeWithLibVlc(string inputPath, string outputWavPath, CancellationToken ct)
    {
        LibVLCSharp.Shared.Core.Initialize();
        using var libVlc = new LibVLCSharp.Shared.LibVLC("--no-video", "--quiet");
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
