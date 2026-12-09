using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Windows;
using System.Windows.Controls;
using AvalonDock;

namespace WPF_Premium.Controls;

public class PremiumDockingManager : DockingManager
{
    private static int _localizationInstalled;

    static PremiumDockingManager()
    {
        EnsureLocalizationInstalled();
        EventManager.RegisterClassHandler(
            typeof(FrameworkElement),
            ToolTipService.ToolTipOpeningEvent,
            new ToolTipEventHandler(OnAnyElementToolTipOpening),
            handledEventsToo: true);
    }

    public PremiumDockingManager()
    {
        EnsureLocalizationInstalled();
        Loaded += OnLoaded;
    }

    /// <summary>
    /// Cài đặt bộ dịch tiếng Việt cho toàn bộ chuỗi nội bộ của AvalonDock (tooltip nút Ẩn, Tự động ẩn, Vị trí cửa sổ, menu ngữ cảnh...).
    /// Gọi sớm trước khi nạp App.xaml để mọi binding {x:Static AvalonDock.Properties.Resources.*} nhận bản dịch tiếng Việt ngay từ đầu.
    /// </summary>
    public static void EnsureLocalizationInstalled()
    {
        if (Interlocked.Exchange(ref _localizationInstalled, 1) == 1)
        {
            return;
        }

        try
        {
            var resourcesType = typeof(DockingManager).Assembly.GetType("AvalonDock.Properties.Resources");
            if (resourcesType is null)
            {
                return;
            }

            var managerProperty = resourcesType.GetProperty(
                "ResourceManager",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            var managerField = resourcesType.GetField(
                "resourceMan",
                BindingFlags.NonPublic | BindingFlags.Static);

            if (managerField is null)
            {
                return;
            }

            var fallbackManager = managerProperty?.GetValue(null) as ResourceManager
                ?? new ResourceManager("AvalonDock.Properties.Resources", typeof(DockingManager).Assembly);

            if (fallbackManager is not LocalizedAvalonDockResourceManager)
            {
                managerField.SetValue(null, new LocalizedAvalonDockResourceManager(fallbackManager));
            }
        }
        catch
        {
            // Bỏ qua nếu cấu trúc nội bộ AvalonDock thay đổi; cơ chế dịch khi mở ToolTip bên dưới vẫn đảm bảo hiển thị tiếng Việt.
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsVietnameseUi())
        {
            TranslateVisualTreeTooltips(this);
        }
    }

    private static void OnAnyElementToolTipOpening(object sender, ToolTipEventArgs e)
    {
        if (!IsVietnameseUi() || sender is not FrameworkElement element)
        {
            return;
        }

        if (element.ToolTip is string text && TryTranslateEnglishTooltip(text, out var translated))
        {
            element.ToolTip = translated;
        }
        else if (element.ToolTip is ToolTip { Content: string tipContent } toolTip &&
                 TryTranslateEnglishTooltip(tipContent, out var translatedContent))
        {
            toolTip.Content = translatedContent;
        }
    }

    private static void TranslateVisualTreeTooltips(DependencyObject root)
    {
        var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < childCount; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element)
            {
                if (element.ToolTip is string text && TryTranslateEnglishTooltip(text, out var translated))
                {
                    element.ToolTip = translated;
                }
                else if (element.ToolTip is ToolTip { Content: string tipContent } toolTip &&
                         TryTranslateEnglishTooltip(tipContent, out var translatedContent))
                {
                    toolTip.Content = translatedContent;
                }
            }

            TranslateVisualTreeTooltips(child);
        }
    }

    private static bool IsVietnameseUi() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("vi", StringComparison.OrdinalIgnoreCase);

    private static bool TryTranslateEnglishTooltip(string value, out string translated)
    {
        translated = value.Trim() switch
        {
            "Hide" => "Ẩn",
            "Auto Hide" => "Tự động ẩn",
            "Window Position" => "Vị trí cửa sổ",
            "Close" => "Đóng",
            "Close All" => "Đóng tất cả",
            "Close All But This" => "Đóng các thẻ khác",
            "Float" => "Tách thành cửa sổ",
            "Dock" => "Gắn vào vùng",
            "Dock as Tabbed Document" => "Gắn thành tài liệu dạng thẻ",
            "Maximize" => "Phóng to",
            "Restore" => "Khôi phục",
            "Pin" => "Ghim",
            _ => string.Empty
        };

        return translated.Length > 0;
    }

    private sealed class LocalizedAvalonDockResourceManager(ResourceManager fallback)
        : ResourceManager("AvalonDock.Properties.Resources", typeof(DockingManager).Assembly)
    {
        private static readonly Dictionary<string, string> VietnameseStrings = new(StringComparer.Ordinal)
        {
            ["Anchorable_AutoHide"] = "Tự động ẩn",
            ["Anchorable_BtnAutoHide_Hint"] = "Tự động ẩn",
            ["Anchorable_BtnClose_Hint"] = "Ẩn",
            ["Anchorable_CxMenu_Hint"] = "Vị trí cửa sổ",
            ["Anchorable_DetachToWindow"] = "Tách thành cửa sổ",
            ["Anchorable_Dock"] = "Gắn vào vùng",
            ["Anchorable_DockAsDocument"] = "Gắn thành tài liệu dạng thẻ",
            ["Anchorable_Float"] = "Tách thành cửa sổ",
            ["Anchorable_Hide"] = "Ẩn",
            ["Document_BtnPinned_Hint"] = "Ghim",
            ["Document_Close"] = "Đóng",
            ["Document_CloseAll"] = "Đóng tất cả",
            ["Document_CloseAllButThis"] = "Đóng các thẻ khác",
            ["Document_CxMenu_Hint"] = "Vị trí cửa sổ",
            ["Document_DockAsDocument"] = "Gắn thành tài liệu dạng thẻ",
            ["Document_Float"] = "Tách thành cửa sổ",
            ["Document_MoveToNextTabGroup"] = "Chuyển sang nhóm thẻ tiếp theo",
            ["Document_MoveToPreviousTabGroup"] = "Chuyển về nhóm thẻ trước",
            ["Document_NewHorizontalTabGroup"] = "Nhóm thẻ ngang mới",
            ["Document_NewVerticalTabGroup"] = "Nhóm thẻ dọc mới",
            ["Window_Maximize"] = "Phóng to",
            ["Window_Restore"] = "Khôi phục"
        };

        public override string? GetString(string name) => GetString(name, null);

        public override string? GetString(string name, CultureInfo? culture)
        {
            var effectiveCulture = culture ?? CultureInfo.CurrentUICulture;
            if (effectiveCulture.TwoLetterISOLanguageName.Equals("vi", StringComparison.OrdinalIgnoreCase) &&
                VietnameseStrings.TryGetValue(name, out var vietnamese))
            {
                return vietnamese;
            }

            return fallback.GetString(name, culture);
        }
    }
}
