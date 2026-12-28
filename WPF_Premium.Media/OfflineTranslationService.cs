using System.IO;
using BergamotTranslatorSharp;

namespace WPF_Premium.Controls;

/// <summary>Shared local-only Bergamot translation service provided by WPF_Premium.</summary>
public sealed class OfflineTranslationService : IDisposable
{
    private static readonly string TranslationModelRoot = Path.Combine(AppContext.BaseDirectory, TranslationConstants.TranslationModelRootRelative);
    private static readonly string EnglishToVietnameseConfig = Path.Combine(TranslationModelRoot, TranslationConstants.EnglishToVietnameseDirectory, TranslationConstants.ConfigFileName);
    private static readonly string ChineseToEnglishConfig = Path.Combine(TranslationModelRoot, TranslationConstants.ChineseToEnglishDirectory, TranslationConstants.ConfigFileName);
    private static readonly Lazy<BlockingService> EnglishToVietnameseRuntime = new(
        () => new BlockingService(EnglishToVietnameseConfig), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<BlockingService> ChineseToEnglishRuntime = new(
        () => new BlockingService(ChineseToEnglishConfig), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly SemaphoreSlim RuntimeGate = new(1, 1);
    private bool _disposed;

    public bool IsPairSupported(TranslationSourceLanguage source, TranslationTargetLanguage target)
    {
        if ((source == TranslationSourceLanguage.English && target == TranslationTargetLanguage.English) ||
            (source == TranslationSourceLanguage.Vietnamese && target == TranslationTargetLanguage.Vietnamese))
        {
            return true;
        }

        if (source == TranslationSourceLanguage.Auto)
        {
            return IsPairSupported(TranslationSourceLanguage.English, target) ||
                   IsPairSupported(TranslationSourceLanguage.Chinese, target);
        }

        return (source, target) switch
        {
            (TranslationSourceLanguage.English, TranslationTargetLanguage.Vietnamese) => File.Exists(EnglishToVietnameseConfig),
            (TranslationSourceLanguage.Chinese, TranslationTargetLanguage.English) => File.Exists(ChineseToEnglishConfig),
            (TranslationSourceLanguage.Chinese, TranslationTargetLanguage.Vietnamese) => File.Exists(ChineseToEnglishConfig) && File.Exists(EnglishToVietnameseConfig),
            _ => false
        };
    }

    public async Task<string> TranslateAsync(string text, TranslationSourceLanguage sourceLanguage = TranslationSourceLanguage.Auto, TranslationTargetLanguage targetLanguage = TranslationTargetLanguage.Vietnamese)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException(TranslationConstants.EmptyTextMessage, nameof(text));
        if (text.Length > TranslationConstants.MaximumInputLength)
            throw new ArgumentOutOfRangeException(nameof(text), $"Text cannot exceed {TranslationConstants.MaximumInputLength:N0} characters.");

        var resolvedSource = sourceLanguage == TranslationSourceLanguage.Auto
            ? (TranslationTextHelper.ContainsChinese(text) ? TranslationSourceLanguage.Chinese : TranslationSourceLanguage.English)
            : sourceLanguage;

        if ((resolvedSource == TranslationSourceLanguage.English && targetLanguage == TranslationTargetLanguage.English) ||
            (resolvedSource == TranslationSourceLanguage.Vietnamese && targetLanguage == TranslationTargetLanguage.Vietnamese))
        {
            return text;
        }

        string[] modelConfigs;
        Lazy<BlockingService> runtime;
        Lazy<BlockingService>? secondRuntime = null;
        int maxChunkLength;

        switch ((resolvedSource, targetLanguage))
        {
            case (TranslationSourceLanguage.English, TranslationTargetLanguage.Vietnamese):
                modelConfigs = [EnglishToVietnameseConfig];
                runtime = EnglishToVietnameseRuntime;
                maxChunkLength = TranslationConstants.EnglishChunkLength;
                break;
            case (TranslationSourceLanguage.Chinese, TranslationTargetLanguage.English):
                modelConfigs = [ChineseToEnglishConfig];
                runtime = ChineseToEnglishRuntime;
                maxChunkLength = TranslationConstants.ChineseChunkLength;
                break;
            case (TranslationSourceLanguage.Chinese, TranslationTargetLanguage.Vietnamese):
                modelConfigs = [ChineseToEnglishConfig, EnglishToVietnameseConfig];
                runtime = ChineseToEnglishRuntime;
                secondRuntime = EnglishToVietnameseRuntime;
                maxChunkLength = TranslationConstants.ChineseChunkLength;
                break;
            default:
                throw new NotSupportedException($"Hướng dịch ngoại tuyến từ {resolvedSource} sang {targetLanguage} chưa được cài đặt mô hình trên máy.");
        }

        foreach (var configPath in modelConfigs)
        {
            if (!File.Exists(configPath))
                throw new FileNotFoundException($"Offline translation configuration was not found: {configPath}", configPath);
        }

        var chunks = TranslationTextHelper.SplitIntoChunks(text, maxChunkLength);
        var translated = new List<string>(chunks.Count);

        await RuntimeGate.WaitAsync().ConfigureAwait(false);
        try
        {
            var firstRuntime = await Task.Run(() => runtime.Value).ConfigureAwait(false);
            BlockingService? selectedSecond = null;
            if (secondRuntime is not null)
            {
                selectedSecond = await Task.Run(() => secondRuntime.Value).ConfigureAwait(false);
            }

            foreach (var chunk in chunks)
            {
                var firstResult = await Task.Run(() => firstRuntime.Translate(chunk)).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(firstResult))
                    throw new InvalidOperationException(TranslationConstants.EmptyTranslationMessage);

                string finalResult = firstResult.Trim();
                if (selectedSecond is not null)
                {
                    var secondResult = await Task.Run(() => selectedSecond.Translate(finalResult)).ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(secondResult))
                        throw new InvalidOperationException(TranslationConstants.EmptyTranslationMessage);
                    finalResult = secondResult.Trim();
                }

                translated.Add(finalResult);
            }

            return string.Join(Environment.NewLine, translated).Trim();
        }
        finally
        {
            RuntimeGate.Release();
        }
    }

    public void Dispose() => _disposed = true;
}