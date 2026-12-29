using System.Windows;
using System.Windows.Media;

namespace WPF_Premium.Themes;

public enum WpfPremiumStyle
{
    Default,
    Modern,
    Simple,
    Classic
}

public static class ThemeStyleManager
{
    public const string StyleResourceKey = "WpfPremium.Style";
    private const string PaletteMarkerKey = "WpfPremium.StylePalette";

    public static event EventHandler? StyleChanged;

    public static WpfPremiumStyle GetCurrent(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.Dispatcher.VerifyAccess();

        return application.Resources[StyleResourceKey] is WpfPremiumStyle style
            ? style
            : WpfPremiumStyle.Default;
    }

    public static void SetStyle(Application application, WpfPremiumStyle style)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.Dispatcher.VerifyAccess();
        if (!Enum.IsDefined(style))
        {
            throw new ArgumentOutOfRangeException(nameof(style), style, "Unsupported WPF Premium style.");
        }

        AppearanceSettingsManager.Apply(
            application,
            AppearanceSettingsManager.GetCurrent(application) with { Style = style });
    }

    internal static void ApplyResources(Application application, WpfPremiumStyle style, ComponentSize size)
    {
        var resources = application.Resources;
        var previousStyle = GetCurrent(application);
        var styled = GetDimensions(style, size);

        resources[StyleResourceKey] = style;
        resources[AppearanceSettingsManager.ControlMinHeightResourceKey] = styled.ControlMinHeight;
        resources[AppearanceSettingsManager.ControlPaddingResourceKey] = styled.ControlPadding;
        resources[AppearanceSettingsManager.ControlCornerRadiusResourceKey] = new CornerRadius(styled.CornerRadius);
        resources[AppearanceSettingsManager.SplitButtonMainCornerRadiusResourceKey] = new CornerRadius(styled.CornerRadius, 0, 0, styled.CornerRadius);
        resources[AppearanceSettingsManager.SplitButtonArrowCornerRadiusResourceKey] = new CornerRadius(0, styled.CornerRadius, styled.CornerRadius, 0);
        resources[AppearanceSettingsManager.TableRowHeightResourceKey] = styled.TableRowHeight;
        resources["WpfPremium.SurfaceCornerRadius"] = new CornerRadius(styled.SurfaceCornerRadius);
        resources["WpfPremium.ControlBorderThickness"] = new Thickness(styled.BorderThickness);
        resources["WpfPremium.SurfaceBorderThickness"] = new Thickness(styled.BorderThickness);

        ApplyThemePalette(application, ThemeManager.GetCurrentTheme(application));

        if (previousStyle != style)
        {
            StyleChanged?.Invoke(application, EventArgs.Empty);
        }
    }

    internal static ControlStyleMetrics GetControlMetrics(WpfPremiumStyle style, ComponentSize size)
    {
        var dimensions = GetDimensions(style, size);
        return new ControlStyleMetrics(
            dimensions.ControlMinHeight,
            dimensions.ControlPadding,
            new CornerRadius(dimensions.CornerRadius));
    }

    private static StyleDimensions GetDimensions(WpfPremiumStyle style, ComponentSize size)
    {
        var dimensions = size switch
        {
            ComponentSize.Small => new StyleDimensions(30, new Thickness(10, 5, 10, 5), 6, 10, 34, 1),
            ComponentSize.Medium => new StyleDimensions(36, new Thickness(14, 8, 14, 8), 8, 12, 40, 1),
            ComponentSize.Large => new StyleDimensions(40, new Thickness(16, 9, 16, 9), 10, 14, 44, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Unsupported component size.")
        };
        var styled = style switch
        {
            WpfPremiumStyle.Default => dimensions,
            WpfPremiumStyle.Modern => size switch
            {
                ComponentSize.Small => new StyleDimensions(dimensions.ControlMinHeight, dimensions.ControlPadding, 10, 14, dimensions.TableRowHeight, 1),
                ComponentSize.Medium => new StyleDimensions(dimensions.ControlMinHeight, dimensions.ControlPadding, 12, 16, dimensions.TableRowHeight, 1),
                ComponentSize.Large => new StyleDimensions(dimensions.ControlMinHeight, dimensions.ControlPadding, 16, 20, dimensions.TableRowHeight, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Unsupported component size.")
            },
            WpfPremiumStyle.Simple => new StyleDimensions(
                dimensions.ControlMinHeight,
                dimensions.ControlPadding,
                0,
                2,
                dimensions.TableRowHeight,
                1),
            WpfPremiumStyle.Classic => new StyleDimensions(
                dimensions.ControlMinHeight,
                dimensions.ControlPadding,
                2,
                4,
                dimensions.TableRowHeight,
                1),
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "Unsupported WPF Premium style.")
        };

        return styled;
    }

    internal static void ApplyThemePalette(Application application, WpfPremiumTheme theme)
    {
        var mergedDictionaries = application.Resources.MergedDictionaries;
        for (var index = mergedDictionaries.Count - 1; index >= 0; index--)
        {
            if (mergedDictionaries[index].Contains(PaletteMarkerKey))
            {
                mergedDictionaries.RemoveAt(index);
            }
        }

        var style = GetCurrent(application);
        if (style == WpfPremiumStyle.Default)
        {
            return;
        }

        var palette = CreatePalette(style, theme);
        palette[PaletteMarkerKey] = style;
        mergedDictionaries.Add(palette);
    }

    internal static Brush? GetPreviewBrush(Application application, WpfPremiumStyle style, string resourceKey)
    {
        if (style == WpfPremiumStyle.Default)
        {
            return application.TryFindResource(resourceKey) as Brush;
        }

        return CreatePalette(style, ThemeManager.GetCurrentTheme(application))[resourceKey] as Brush;
    }

    private static ResourceDictionary CreatePalette(WpfPremiumStyle style, WpfPremiumTheme theme)
    {
        var colors = (style, theme) switch
        {
            (WpfPremiumStyle.Modern, WpfPremiumTheme.Light) => new[]
            {
                ("BgCanvas", "#FFF4F7FF"), ("BgSurface", "#FFE8EEFC"), ("BgSurface", "#FFF8FAFF"), ("BgPanel", "#FFEDF2FE"), ("BgPreview", "#FFF7F9FF"), ("BgDisabled", "#FFE4EBF9"),
                ("TextPrimary", "#FF172554"),
                ("BgPanel", "#FFFFFFFF"), ("BgElevated", "#FFFFFFFF"),
                ("BgDisabled", "#FFE7ECFA"), ("TextMuted", "#FF53658C"),
                ("BorderSubtle", "#FFD2DCF3"), ("BgPanel", "#FFFFFFFF"), ("BorderSubtle", "#FFB8C7EC"),
                ("AccentOrange", "#FF4F46E5"), ("TextOnAccent", "#FFFFFFFF"),
                ("SecondaryBrush", "#FFE0E7FF"), ("SecondaryForegroundBrush", "#FF3730A3"),
                ("AccentRose", "#FFDC2626"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentEmerald", "#FF15803D"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentTeal", "#FF0284C7"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentAmber", "#FFB45309"), ("TextOnAccent", "#FFFFFFFF"),
                ("TableHeaderBrush", "#FFEEF2FF"), ("TableHeaderForegroundBrush", "#FF312E81"), ("TableHeaderBorderBrush", "#FF6366F1"),
                ("InfoSoftBrush", "#FFF0F9FF"), ("InfoBorderBrush", "#FFBAE6FD"), ("InfoForegroundSoftBrush", "#FF075985"),
                ("SuccessSoftBrush", "#FFF0FDF4"), ("SuccessBorderBrush", "#FFBBF7D0"), ("SuccessForegroundSoftBrush", "#FF166534"),
                ("WarningSoftBrush", "#FFFFFBEB"), ("WarningBorderBrush", "#FFFDE68A"), ("WarningForegroundSoftBrush", "#FF92400E"),
                ("DestructiveSoftBrush", "#FFFEF2F2"), ("DestructiveBorderBrush", "#FFFECACA"), ("DestructiveForegroundSoftBrush", "#FF991B1B"),
                ("BorderFocus", "#FF4F46E5"), ("AccentOrange", "#FF4F46E5"),
                ("BgSelected", "#FFE0E7FF"),
                ("ChartColor1Brush", "#FF4F46E5"), ("ChartColor2Brush", "#FF06B6D4"),
                ("ChartColor3Brush", "#FF10B981"), ("ChartColor4Brush", "#FFF59E0B"),
                ("ChartColor5Brush", "#FFEF4444"), ("ChartColor6Brush", "#FFEC4899"),
                ("ChartColor7Brush", "#FF8B5CF6"), ("ChartColor8Brush", "#FF14B8A6"),
                ("ChartColor9Brush", "#FFF97316"), ("ChartColor10Brush", "#FF84CC16"),
                ("ScrollBarThumbBrush", "#FFB6C2DE"), ("ScrollBarThumbHoverBrush", "#FF7B8CB3")
            },
            (WpfPremiumStyle.Modern, WpfPremiumTheme.Dark) => new[]
            {
                ("BgCanvas", "#FF0A1022"), ("BgSurface", "#FF0E162E"), ("BgSurface", "#FF131D3A"), ("BgPanel", "#FF0F1830"), ("BgPreview", "#FF0C1326"), ("BgDisabled", "#FF1B2747"),
                ("TextPrimary", "#FFF1F5FF"),
                ("BgPanel", "#FF101A32"), ("BgElevated", "#FF172341"),
                ("BgDisabled", "#FF1D2A49"), ("TextMuted", "#FFA8B7D6"),
                ("BorderSubtle", "#FF29395D"), ("BgPanel", "#FF121E39"), ("BorderSubtle", "#FF364A75"),
                ("AccentOrange", "#FF818CF8"), ("TextOnAccent", "#FFFFFFFF"),
                ("SecondaryBrush", "#FF26375F"), ("SecondaryForegroundBrush", "#FFDBEAFE"),
                ("AccentRose", "#FFEF4444"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentEmerald", "#FF22C55E"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentTeal", "#FF38BDF8"), ("TextOnAccent", "#FF082F49"),
                ("AccentAmber", "#FFFBBF24"), ("TextOnAccent", "#FF1C1917"),
                ("TableHeaderBrush", "#FF1A274A"), ("TableHeaderForegroundBrush", "#FFC7D2FE"), ("TableHeaderBorderBrush", "#FF818CF8"),
                ("InfoSoftBrush", "#FF122536"), ("InfoBorderBrush", "#FF1E4663"), ("InfoForegroundSoftBrush", "#FF7DD3FC"),
                ("SuccessSoftBrush", "#FF12291E"), ("SuccessBorderBrush", "#FF1F4D36"), ("SuccessForegroundSoftBrush", "#FF86EFAC"),
                ("WarningSoftBrush", "#FF2B2112"), ("WarningBorderBrush", "#FF59411A"), ("WarningForegroundSoftBrush", "#FFFCD34D"),
                ("DestructiveSoftBrush", "#FF2B161B"), ("DestructiveBorderBrush", "#FF5C242C"), ("DestructiveForegroundSoftBrush", "#FFFCA5A5"),
                ("BorderFocus", "#FF818CF8"), ("AccentOrange", "#FF818CF8"),
                ("BgSelected", "#FF1E2B52"),
                ("ChartColor1Brush", "#FFA5B4FC"), ("ChartColor2Brush", "#FF22D3EE"),
                ("ChartColor3Brush", "#FF4ADE80"), ("ChartColor4Brush", "#FFFACC15"),
                ("ChartColor5Brush", "#FFFB7185"), ("ChartColor6Brush", "#FFF472B6"),
                ("ChartColor7Brush", "#FFC4B5FD"), ("ChartColor8Brush", "#FF2DD4BF"),
                ("ChartColor9Brush", "#FFFB923C"), ("ChartColor10Brush", "#FFA3E635"),
                ("ScrollBarThumbBrush", "#FF3B4D71"), ("ScrollBarThumbHoverBrush", "#FF637AA8")
            },
            (WpfPremiumStyle.Simple, WpfPremiumTheme.Light) => new[]
            {
                ("BgCanvas", "#FFF7F9FA"), ("BgSurface", "#FFECF1F4"), ("BgSurface", "#FFFAFCFD"), ("BgPanel", "#FFF0F4F6"), ("BgPreview", "#FFF8FAFB"), ("BgDisabled", "#FFE6ECEF"),
                ("TextPrimary", "#FF202B32"),
                ("BgPanel", "#FFFFFFFF"), ("BgElevated", "#FFFFFFFF"),
                ("BgDisabled", "#FFEEF2F4"), ("TextMuted", "#FF5C6B73"),
                ("BorderSubtle", "#FFD5DEE2"), ("BgPanel", "#FFFFFFFF"), ("BorderSubtle", "#FFB8C7CE"),
                ("AccentOrange", "#FF0F766E"), ("TextOnAccent", "#FFFFFFFF"),
                ("SecondaryBrush", "#FFCCFBF1"), ("SecondaryForegroundBrush", "#FF115E59"),
                ("AccentRose", "#FFB42318"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentEmerald", "#FF15803D"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentTeal", "#FF0284C7"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentAmber", "#FFB45309"), ("TextOnAccent", "#FFFFFFFF"),
                ("TableHeaderBrush", "#FFEAF4F3"), ("TableHeaderForegroundBrush", "#FF115E59"), ("TableHeaderBorderBrush", "#FF0F766E"),
                ("InfoSoftBrush", "#FFF0F9FF"), ("InfoBorderBrush", "#FFBAE6FD"), ("InfoForegroundSoftBrush", "#FF075985"),
                ("SuccessSoftBrush", "#FFF0FDF4"), ("SuccessBorderBrush", "#FFBBF7D0"), ("SuccessForegroundSoftBrush", "#FF166534"),
                ("WarningSoftBrush", "#FFFFFBEB"), ("WarningBorderBrush", "#FFFDE68A"), ("WarningForegroundSoftBrush", "#FF92400E"),
                ("DestructiveSoftBrush", "#FFFEF2F2"), ("DestructiveBorderBrush", "#FFFECACA"), ("DestructiveForegroundSoftBrush", "#FF991B1B"),
                ("BorderFocus", "#FF0F766E"), ("AccentOrange", "#FF0F766E"),
                ("BgSelected", "#FFCCFBF1"),
                ("ChartColor1Brush", "#FF0F766E"), ("ChartColor2Brush", "#FF64748B"),
                ("ChartColor3Brush", "#FF15803D"), ("ChartColor4Brush", "#FFD97706"),
                ("ChartColor5Brush", "#FFB42318"), ("ChartColor6Brush", "#FF2563EB"),
                ("ChartColor7Brush", "#FF7C3AED"), ("ChartColor8Brush", "#FFDB2777"),
                ("ChartColor9Brush", "#FF0891B2"), ("ChartColor10Brush", "#FF65A30D"),
                ("ScrollBarThumbBrush", "#FFC3CDD1"), ("ScrollBarThumbHoverBrush", "#FF87969C")
            },
            (WpfPremiumStyle.Simple, WpfPremiumTheme.Dark) => new[]
            {
                ("BgCanvas", "#FF121A1C"), ("BgSurface", "#FF162022"), ("BgSurface", "#FF1A2628"), ("BgPanel", "#FF151F21"), ("BgPreview", "#FF0F1618"), ("BgDisabled", "#FF202E30"),
                ("TextPrimary", "#FFE7F0F0"),
                ("BgPanel", "#FF182224"), ("BgElevated", "#FF202B2D"),
                ("BgDisabled", "#FF263235"), ("TextMuted", "#FFA8B8B8"),
                ("BorderSubtle", "#FF344244"), ("BgPanel", "#FF1C282A"), ("BorderSubtle", "#FF46585B"),
                ("AccentOrange", "#FF2DD4BF"), ("TextOnAccent", "#FF042F2E"),
                ("SecondaryBrush", "#FF213B3D"), ("SecondaryForegroundBrush", "#FFD1FAE5"),
                ("AccentRose", "#FFEF4444"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentEmerald", "#FF22C55E"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentTeal", "#FF38BDF8"), ("TextOnAccent", "#FF082F49"),
                ("AccentAmber", "#FFFBBF24"), ("TextOnAccent", "#FF1C1917"),
                ("TableHeaderBrush", "#FF1B2D30"), ("TableHeaderForegroundBrush", "#FF99F6E4"), ("TableHeaderBorderBrush", "#FF2DD4BF"),
                ("InfoSoftBrush", "#FF122536"), ("InfoBorderBrush", "#FF1E4663"), ("InfoForegroundSoftBrush", "#FF7DD3FC"),
                ("SuccessSoftBrush", "#FF12291E"), ("SuccessBorderBrush", "#FF1F4D36"), ("SuccessForegroundSoftBrush", "#FF86EFAC"),
                ("WarningSoftBrush", "#FF2B2112"), ("WarningBorderBrush", "#FF59411A"), ("WarningForegroundSoftBrush", "#FFFCD34D"),
                ("DestructiveSoftBrush", "#FF2B161B"), ("DestructiveBorderBrush", "#FF5C242C"), ("DestructiveForegroundSoftBrush", "#FFFCA5A5"),
                ("BorderFocus", "#FF5EEAD4"), ("AccentOrange", "#FF2DD4BF"),
                ("BgSelected", "#FF164E4A"),
                ("ChartColor1Brush", "#FF5EEAD4"), ("ChartColor2Brush", "#FF94A3B8"),
                ("ChartColor3Brush", "#FF4ADE80"), ("ChartColor4Brush", "#FFFBBF24"),
                ("ChartColor5Brush", "#FFFB7185"), ("ChartColor6Brush", "#FF60A5FA"),
                ("ChartColor7Brush", "#FFC4B5FD"), ("ChartColor8Brush", "#FFF472B6"),
                ("ChartColor9Brush", "#FF22D3EE"), ("ChartColor10Brush", "#FFA3E635"),
                ("ScrollBarThumbBrush", "#FF3B4A4D"), ("ScrollBarThumbHoverBrush", "#FF64777A")
            },
            (WpfPremiumStyle.Classic, WpfPremiumTheme.Light) => new[]
            {
                ("BgCanvas", "#FFF3EFE5"), ("BgSurface", "#FFE8E1D3"), ("BgSurface", "#FFFAF7F0"), ("BgPanel", "#FFEDE7DA"), ("BgPreview", "#FFFAF8F2"), ("BgDisabled", "#FFE4DCCB"),
                ("TextPrimary", "#FF242B39"),
                ("BgPanel", "#FFFFFCF4"), ("BgElevated", "#FFFFFDF7"),
                ("BgDisabled", "#FFE8E1D2"), ("TextMuted", "#FF5F6570"),
                ("BorderSubtle", "#FFC5B9A5"), ("BgPanel", "#FFFFFCF4"), ("BorderSubtle", "#FFB5A78E"),
                ("AccentOrange", "#FF243B64"), ("TextOnAccent", "#FFFFFFFF"),
                ("SecondaryBrush", "#FFE9E0D0"), ("SecondaryForegroundBrush", "#FF3A2D1F"),
                ("AccentRose", "#FF9B2C2C"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentEmerald", "#FF3C6B4F"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentTeal", "#FF294D7A"), ("TextOnAccent", "#FFFFFFFF"),
                ("AccentAmber", "#FF9A6700"), ("TextOnAccent", "#FFFFFFFF"),
                ("TableHeaderBrush", "#FFEAE3D5"), ("TableHeaderForegroundBrush", "#FF243B64"), ("TableHeaderBorderBrush", "#FF243B64"),
                ("InfoSoftBrush", "#FFEBF2FA"), ("InfoBorderBrush", "#FFBDD0E8"), ("InfoForegroundSoftBrush", "#FF243B64"),
                ("SuccessSoftBrush", "#FFEEF5F0"), ("SuccessBorderBrush", "#FFBCD6C5"), ("SuccessForegroundSoftBrush", "#FF2E543D"),
                ("WarningSoftBrush", "#FFFCF6E6"), ("WarningBorderBrush", "#FFE8D4A2"), ("WarningForegroundSoftBrush", "#FF7A5200"),
                ("DestructiveSoftBrush", "#FFFAF0F0"), ("DestructiveBorderBrush", "#FFE5BFBF"), ("DestructiveForegroundSoftBrush", "#FF7F2323"),
                ("BorderFocus", "#FFB78932"), ("AccentOrange", "#FF294D7A"),
                ("BgSelected", "#FFD7DFEC"),
                ("ChartColor1Brush", "#FF274C77"), ("ChartColor2Brush", "#FFC18F3C"),
                ("ChartColor3Brush", "#FF557A46"), ("ChartColor4Brush", "#FFCB6D35"),
                ("ChartColor5Brush", "#FFB94747"), ("ChartColor6Brush", "#FF7C3AED"),
                ("ChartColor7Brush", "#FF0F766E"), ("ChartColor8Brush", "#FF6D597A"),
                ("ChartColor9Brush", "#FF7F1D1D"), ("ChartColor10Brush", "#FF2563EB"),
                ("ScrollBarThumbBrush", "#FFC4BBAA"), ("ScrollBarThumbHoverBrush", "#FF8D826E")
            },
            (WpfPremiumStyle.Classic, WpfPremiumTheme.Dark) => new[]
            {
                ("BgCanvas", "#FF1F2024"), ("BgSurface", "#FF24262B"), ("BgSurface", "#FF282A30"), ("BgPanel", "#FF23252A"), ("BgPreview", "#FF1B1C20"), ("BgDisabled", "#FF2E3037"),
                ("TextPrimary", "#FFEAE3D6"),
                ("BgPanel", "#FF292B31"), ("BgElevated", "#FF303239"),
                ("BgDisabled", "#FF34363D"), ("TextMuted", "#FFB6B2A8"),
                ("BorderSubtle", "#FF4A4B50"), ("BgPanel", "#FF303238"), ("BorderSubtle", "#FF5C5E66"),
                ("AccentOrange", "#FFD8B16A"), ("TextOnAccent", "#FF252525"),
                ("SecondaryBrush", "#FF403A32"), ("SecondaryForegroundBrush", "#FFF3E7CE"),
                ("AccentRose", "#FFB94747"), ("TextOnAccent", "#FFFFF7F0"),
                ("AccentEmerald", "#FF6FA17A"), ("TextOnAccent", "#FF132217"),
                ("AccentTeal", "#FF8EACD0"), ("TextOnAccent", "#FF142130"),
                ("AccentAmber", "#FFE0B45C"), ("TextOnAccent", "#FF302100"),
                ("TableHeaderBrush", "#FF30333B"), ("TableHeaderForegroundBrush", "#FFE8D4A2"), ("TableHeaderBorderBrush", "#FFD8B16A"),
                ("InfoSoftBrush", "#FF1F2A38"), ("InfoBorderBrush", "#FF374C66"), ("InfoForegroundSoftBrush", "#FFA7C1E0"),
                ("SuccessSoftBrush", "#FF1D2B21"), ("SuccessBorderBrush", "#FF334F3B"), ("SuccessForegroundSoftBrush", "#FF8EC29A"),
                ("WarningSoftBrush", "#FF2E2618"), ("WarningBorderBrush", "#FF574729"), ("WarningForegroundSoftBrush", "#FFE8C47B"),
                ("DestructiveSoftBrush", "#FF2E1E1E"), ("DestructiveBorderBrush", "#FF593434"), ("DestructiveForegroundSoftBrush", "#FFE59595"),
                ("BorderFocus", "#FFE0B45C"), ("AccentOrange", "#FF8EACD0"),
                ("BgSelected", "#FF3D4656"),
                ("ChartColor1Brush", "#FF8EACD0"), ("ChartColor2Brush", "#FFE0B45C"),
                ("ChartColor3Brush", "#FF8CBF8C"), ("ChartColor4Brush", "#FFE28B52"),
                ("ChartColor5Brush", "#FFE07474"), ("ChartColor6Brush", "#FFC4B5FD"),
                ("ChartColor7Brush", "#FF2DD4BF"), ("ChartColor8Brush", "#FFD8B4FE"),
                ("ChartColor9Brush", "#FFFCA5A5"), ("ChartColor10Brush", "#FF93C5FD"),
                ("ScrollBarThumbBrush", "#FF5A5B60"), ("ScrollBarThumbHoverBrush", "#FF858177")
            },
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "Unsupported WPF Premium style.")
        };

        var dictionary = new ResourceDictionary();
        foreach (var (key, hexColor) in colors)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor)!);
            brush.Freeze();
            dictionary[key] = brush;
        }

        return dictionary;
    }

    private sealed record StyleDimensions(
        double ControlMinHeight,
        Thickness ControlPadding,
        double CornerRadius,
        double SurfaceCornerRadius,
        double TableRowHeight,
        double BorderThickness);

    internal readonly record struct ControlStyleMetrics(
        double ControlMinHeight,
        Thickness ControlPadding,
        CornerRadius ControlCornerRadius);
}
