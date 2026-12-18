using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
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

internal static class PreviewTranslationMenu
{
    private static readonly OfflineTranslationService TranslationService = new();

    public static void Attach(FrameworkElement target, Func<string?> getSelectedText)
    {
        var translate = new MenuItem { Header = "Dịch sang tiếng Việt" };
        var menu = new ContextMenu();
        menu.Items.Add(translate);
        menu.Opened += (_, _) => translate.IsEnabled = !string.IsNullOrWhiteSpace(getSelectedText());
        translate.Click += async (_, _) =>
        {
            var text = getSelectedText();
            if (!string.IsNullOrWhiteSpace(text))
            {
                await ShowTranslationAsync(target, text);
            }
        };
        target.ContextMenu = menu;
    }

    private static async Task ShowTranslationAsync(FrameworkElement target, string source)
    {
        var result = new TextBlock
        {
            Text = "Đang dịch…",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15
        };
        var popup = new Popup
        {
            PlacementTarget = target,
            Placement = PlacementMode.MousePoint,
            StaysOpen = true,
            AllowsTransparency = true
        };
        popup.Child = CreatePopupContent(source, result, () => popup.IsOpen = false);
        popup.IsOpen = true;

        try
        {
            result.Text = await TranslationService.TranslateAsync(source);
        }
        catch (Exception exception)
        {
            result.Text = "Không thể dịch: " + exception.Message;
        }
    }

    private static UIElement CreatePopupContent(string source, TextBlock result, Action close)
    {
        var sourceText = new TextBlock
        {
            Text = source,
            MaxHeight = 72,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = Application.Current?.TryFindResource("MutedForegroundBrush") as Brush ?? Brushes.Gray,
            Margin = new Thickness(0, 0, 0, 8)
        };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var closeButton = new Button { Content = "Đóng", Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 6, 0) };
        closeButton.Click += (_, _) => close();
        var copy = new Button { Content = "Sao chép bản dịch", Padding = new Thickness(10, 5, 10, 5) };
        copy.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(result.Text) && result.Text != "Đang dịch…" && !result.Text.StartsWith("Không thể dịch:", StringComparison.Ordinal))
            {
                Clipboard.SetText(result.Text);
            }
        };

        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = "Dịch sang tiếng Việt", FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        content.Children.Add(sourceText);
        var resultScroll = new ScrollViewer { Content = result, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        content.Children.Add(resultScroll);
        actions.Children.Add(closeButton);
        actions.Children.Add(copy);
        content.Children.Add(actions);

        var border = new Border
        {
            Width = 360,
            MaxHeight = 300,
            Padding = new Thickness(14),
            Background = Application.Current?.TryFindResource("PopoverBrush") as Brush ?? Brushes.White,
            BorderBrush = Application.Current?.TryFindResource("BorderBrush") as Brush ?? Brushes.LightGray,
            BorderThickness = new Thickness(1),
            Child = content
        };
        return border;
    }
}
