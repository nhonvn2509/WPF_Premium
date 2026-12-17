using System.IO;
using BergamotTranslatorSharp;

namespace WPF_Premium.Controls;

public enum TranslationSourceLanguage
{
    Auto,
    English,
    Chinese
}

/// <summary>Shared local-only Bergamot translation service provided by WPF_Premium.</summary>
public sealed class OfflineTranslationService : IDisposable
{
    private const int MaximumInputLength = 20000;
    private const int EnglishChunkLength = 1500;
    private const int ChineseChunkLength = 600;
    private static readonly string TranslationModelRoot = Path.Combine(AppContext.BaseDirectory, "TranslationModels");
    private static readonly string EnglishToVietnameseConfig = Path.Combine(TranslationModelRoot, "en-vi", "config.txt");
    private static readonly string ChineseToEnglishConfig = Path.Combine(TranslationModelRoot, "zh-en", "config.txt");
    private static readonly Lazy<BlockingService> EnglishRuntime = new(
        () => new BlockingService(EnglishToVietnameseConfig), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<BlockingService> ChineseRuntime = new(
        () => new BlockingService(ChineseToEnglishConfig, EnglishToVietnameseConfig), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly SemaphoreSlim RuntimeGate = new(1, 1);
    private bool _disposed;

    public async Task<string> TranslateAsync(string text, TranslationSourceLanguage sourceLanguage = TranslationSourceLanguage.Auto)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text to translate cannot be empty.", nameof(text));
        if (text.Length > MaximumInputLength)
            throw new ArgumentOutOfRangeException(nameof(text), $"Text cannot exceed {MaximumInputLength:N0} characters.");

        var isChinese = sourceLanguage == TranslationSourceLanguage.Chinese
            || sourceLanguage == TranslationSourceLanguage.Auto && ContainsChinese(text);
        var modelConfigs = isChinese
            ? new[] { ChineseToEnglishConfig, EnglishToVietnameseConfig }
            : new[] { EnglishToVietnameseConfig };
        foreach (var configPath in modelConfigs)
        {
            if (!File.Exists(configPath))
                throw new FileNotFoundException($"Offline translation configuration was not found: {configPath}", configPath);
        }

        var maxChunkLength = isChinese ? ChineseChunkLength : EnglishChunkLength;
        var chunks = SplitIntoChunks(text, maxChunkLength);
        var translated = new List<string>(chunks.Count);

        await RuntimeGate.WaitAsync().ConfigureAwait(false);
        try
        {
            var runtime = await Task.Run(() => isChinese ? ChineseRuntime.Value : EnglishRuntime.Value).ConfigureAwait(false);
            foreach (var chunk in chunks)
            {
                var result = await Task.Run(() => runtime.Translate(chunk)).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(result))
                    throw new InvalidOperationException("Bergamot returned an empty translation.");
                translated.Add(result.Trim());
            }

            return string.Join(Environment.NewLine, translated).Trim();
        }
        finally
        {
            RuntimeGate.Release();
        }
    }

    public void Dispose() => _disposed = true;

    private static List<string> SplitIntoChunks(string text, int maxLength)
    {
        var chunks = new List<string>();
        var offset = 0;
        while (offset < text.Length)
        {
            var length = Math.Min(maxLength, text.Length - offset);
            if (offset + length < text.Length)
            {
                var breakAt = text.LastIndexOfAny(['\n', '.', '!', '?', '。', '！', '？', ' ', '，', ','], offset + length - 1, length);
                if (breakAt > offset + maxLength / 2)
                    length = breakAt - offset + 1;
            }

            var chunk = text.Substring(offset, length).Trim();
            if (chunk.Length > 0)
                chunks.Add(chunk);
            offset += length;
        }

        return chunks;
    }

    private static bool ContainsChinese(string text) => text.EnumerateRunes().Any(rune =>
        rune.Value is >= 0x3400 and <= 0x4DBF
            or >= 0x4E00 and <= 0x9FFF
            or >= 0xF900 and <= 0xFAFF
            or >= 0x20000 and <= 0x2FA1F);
}
