using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace WPF_Premium.Controls;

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
                await ShowTranslationAsync(target, text);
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
                Clipboard.SetText(result.Text);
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