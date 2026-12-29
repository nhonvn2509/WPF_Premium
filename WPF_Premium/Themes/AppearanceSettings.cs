using System.Windows;
using System.Windows.Media;

namespace WPF_Premium.Themes;

public enum ComponentSize
{
    Small,
    Medium,
    Large
}

public sealed record AppearanceSettings(
    string FontFamily,
    double FontSize,
    ComponentSize ComponentSize,
    WpfPremiumStyle Style)
{
    public AppearanceSettings(string FontFamily, double FontSize, ComponentSize ComponentSize)
        : this(FontFamily, FontSize, ComponentSize, WpfPremiumStyle.Default)
    {
    }

    public static AppearanceSettings Default { get; } = new("Segoe UI Variable, Segoe UI", 14, ComponentSize.Medium, WpfPremiumStyle.Default);
}

public static class AppearanceSettingsManager
{
    public const string FontFamilyResourceKey = "WpfPremium.FontFamily";
    public const string MonoFontFamilyResourceKey = "WpfPremium.MonoFontFamily";
    public const string FontSizeResourceKey = "WpfPremium.FontSize";
    public const string SmallFontSizeResourceKey = "WpfPremium.SmallFontSize";
    public const string Heading1FontSizeResourceKey = "WpfPremium.Heading1FontSize";
    public const string Heading2FontSizeResourceKey = "WpfPremium.Heading2FontSize";
    public const string Heading3FontSizeResourceKey = "WpfPremium.Heading3FontSize";
    public const string ControlMinHeightResourceKey = "WpfPremium.ControlMinHeight";
    public const string ControlPaddingResourceKey = "WpfPremium.ControlPadding";
    public const string ControlCornerRadiusResourceKey = "WpfPremium.ControlCornerRadius";
    public const string SplitButtonMainCornerRadiusResourceKey = "WpfPremium.SplitButtonMainCornerRadius";
    public const string SplitButtonArrowCornerRadiusResourceKey = "WpfPremium.SplitButtonArrowCornerRadius";
    public const string IconSizeResourceKey = "WpfPremium.IconSize";
    public const string CheckBoxSizeResourceKey = "WpfPremium.CheckBoxSize";
    public const string SwitchWidthResourceKey = "WpfPremium.SwitchWidth";
    public const string SwitchHeightResourceKey = "WpfPremium.SwitchHeight";
    public const string SwitchCornerRadiusResourceKey = "WpfPremium.SwitchCornerRadius";
    public const string SwitchThumbSizeResourceKey = "WpfPremium.SwitchThumbSize";
    public const string TableRowHeightResourceKey = "WpfPremium.TableRowHeight";

    public static event EventHandler? SettingsChanged;

    public static AppearanceSettings GetCurrent(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.Dispatcher.VerifyAccess();

        var resources = application.Resources;
        var fontFamily = resources.Contains(FontFamilyResourceKey)
            ? resources[FontFamilyResourceKey] as FontFamily
            : null;
        var fontSize = resources.Contains(FontSizeResourceKey) &&
                       resources[FontSizeResourceKey] is double configuredFontSize
            ? configuredFontSize
            : AppearanceSettings.Default.FontSize;
        var componentSize = resources.Contains("WpfPremium.ComponentSize") &&
                            resources["WpfPremium.ComponentSize"] is ComponentSize configuredComponentSize
            ? configuredComponentSize
            : AppearanceSettings.Default.ComponentSize;
        var style = resources.Contains(ThemeStyleManager.StyleResourceKey) &&
                    resources[ThemeStyleManager.StyleResourceKey] is WpfPremiumStyle configuredStyle
            ? configuredStyle
            : WpfPremiumStyle.Default;
        return new AppearanceSettings(
            fontFamily?.Source ?? AppearanceSettings.Default.FontFamily,
            fontSize,
            componentSize,
            style);
    }

    public static void Apply(Application application, AppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(settings);
        application.Dispatcher.VerifyAccess();

        if (string.IsNullOrWhiteSpace(settings.FontFamily))
        {
            throw new ArgumentException("Font family cannot be empty.", nameof(settings));
        }

        if (!double.IsFinite(settings.FontSize) || settings.FontSize is < 9 or > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Font size must be between 9 and 32 points.");
        }

        if (!Enum.IsDefined(settings.ComponentSize))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Unsupported component size.");
        }
        if (!Enum.IsDefined(settings.Style))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Unsupported WPF Premium style.");
        }

        var resources = application.Resources;
        resources[FontFamilyResourceKey] = new FontFamily(settings.FontFamily);
        if (!resources.Contains(MonoFontFamilyResourceKey))
        {
            resources[MonoFontFamilyResourceKey] = new FontFamily("Cascadia Mono, Consolas, Courier New");
        }

        resources[FontSizeResourceKey] = settings.FontSize;
        resources[SmallFontSizeResourceKey] = Math.Max(8, Math.Round(settings.FontSize - 1.5, 1));
        resources[Heading1FontSizeResourceKey] = Math.Round(settings.FontSize * 1.63, 1);
        resources[Heading2FontSizeResourceKey] = Math.Round(settings.FontSize * 1.333, 1);
        resources[Heading3FontSizeResourceKey] = Math.Round(settings.FontSize * 1.148, 1);
        resources["WpfPremium.ComponentSize"] = settings.ComponentSize;

        var dimensions = settings.ComponentSize switch
        {
            ComponentSize.Small => new ComponentDimensions(30, new Thickness(10, 5, 10, 5), new CornerRadius(6), 12, 14, 36, 20, new CornerRadius(10), 14, 34),
            ComponentSize.Medium => new ComponentDimensions(36, new Thickness(14, 8, 14, 8), new CornerRadius(8), 14, 16, 42, 22, new CornerRadius(11), 16, 40),
            ComponentSize.Large => new ComponentDimensions(40, new Thickness(16, 9, 16, 9), new CornerRadius(10), 16, 18, 48, 26, new CornerRadius(13), 20, 44),
            _ => throw new ArgumentOutOfRangeException(nameof(settings), "Unsupported component size.")
        };

        resources[ControlMinHeightResourceKey] = dimensions.ControlMinHeight;
        resources[ControlPaddingResourceKey] = dimensions.ControlPadding;
        resources[ControlCornerRadiusResourceKey] = dimensions.ControlCornerRadius;
        resources[SplitButtonMainCornerRadiusResourceKey] = new CornerRadius(dimensions.ControlCornerRadius.TopLeft, 0, 0, dimensions.ControlCornerRadius.TopLeft);
        resources[SplitButtonArrowCornerRadiusResourceKey] = new CornerRadius(0, dimensions.ControlCornerRadius.TopLeft, dimensions.ControlCornerRadius.TopLeft, 0);
        resources[IconSizeResourceKey] = dimensions.IconSize;
        resources[CheckBoxSizeResourceKey] = dimensions.CheckBoxSize;
        resources[SwitchWidthResourceKey] = dimensions.SwitchWidth;
        resources[SwitchHeightResourceKey] = dimensions.SwitchHeight;
        resources[SwitchCornerRadiusResourceKey] = dimensions.SwitchCornerRadius;
        resources[SwitchThumbSizeResourceKey] = dimensions.SwitchThumbSize;
        resources[TableRowHeightResourceKey] = dimensions.TableRowHeight;
        ThemeStyleManager.ApplyResources(application, settings.Style, settings.ComponentSize);
        SettingsChanged?.Invoke(application, EventArgs.Empty);
    }

    private sealed record ComponentDimensions(
        double ControlMinHeight,
        Thickness ControlPadding,
        CornerRadius ControlCornerRadius,
        double IconSize,
        double CheckBoxSize,
        double SwitchWidth,
        double SwitchHeight,
        CornerRadius SwitchCornerRadius,
        double SwitchThumbSize,
        double TableRowHeight);
}
