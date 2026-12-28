namespace WPF_Premium.Themes;

/// <summary>
/// Centralized resource keys for customizing brushes, typography, and layout tokens in WPF_Premium.
/// </summary>
public static class WpfPremiumResourceKeys
{
    // Layered Surface Tokens
    public const string BackgroundBrush = "BgCanvas";
    public const string MenuBarBrush = "BgSurface";
    public const string ToolbarBrush = "BgSurface";
    public const string SidebarBrush = "BgPanel";
    public const string CardBrush = "BgPanel";
    public const string PreviewSurfaceBrush = "BgPreview";
    public const string PopoverBrush = "BgElevated";
    public const string MutedBrush = "BgDisabled";
    public const string MutedForegroundBrush = "TextMuted";
    public const string ForegroundBrush = "TextPrimary";
    public const string BorderBrush = "BorderSubtle";
    public const string InputBrush = "BgPanel";
    public const string InputBorderBrush = "BorderSubtle";
    public const string SegmentedTrackBrush = "BgDisabled";

    // Primary & Action Tokens
    public const string PrimaryBrush = "AccentOrange";
    public const string PrimaryForegroundBrush = "TextOnAccent";
    public const string SecondaryBrush = "SecondaryBrush";
    public const string SecondaryForegroundBrush = "SecondaryForegroundBrush";
    public const string DestructiveBrush = "AccentRose";
    public const string DestructiveForegroundBrush = "TextOnAccent";
    public const string SuccessBrush = "AccentEmerald";
    public const string SuccessForegroundBrush = "TextOnAccent";
    public const string InfoBrush = "AccentTeal";
    public const string InfoForegroundBrush = "TextOnAccent";
    public const string WarningBrush = "AccentAmber";
    public const string WarningForegroundBrush = "TextOnAccent";
    public const string FocusBrush = "BorderFocus";
    public const string TraceActiveBrush = "AccentOrange";
    public const string SelectedTabBrush = "BgSelected";

    // Table Header Tokens
    public const string TableHeaderBrush = "TableHeaderBrush";
    public const string TableHeaderForegroundBrush = "TableHeaderForegroundBrush";
    public const string TableHeaderBorderBrush = "TableHeaderBorderBrush";

    // Semantic Soft-Tinted Surface Tokens
    public const string InfoSoftBrush = "InfoSoftBrush";
    public const string InfoBorderBrush = "InfoBorderBrush";
    public const string InfoForegroundSoftBrush = "InfoForegroundSoftBrush";
    public const string SuccessSoftBrush = "SuccessSoftBrush";
    public const string SuccessBorderBrush = "SuccessBorderBrush";
    public const string SuccessForegroundSoftBrush = "SuccessForegroundSoftBrush";
    public const string WarningSoftBrush = "WarningSoftBrush";
    public const string WarningBorderBrush = "WarningBorderBrush";
    public const string WarningForegroundSoftBrush = "WarningForegroundSoftBrush";
    public const string DestructiveSoftBrush = "DestructiveSoftBrush";
    public const string DestructiveBorderBrush = "DestructiveBorderBrush";
    public const string DestructiveForegroundSoftBrush = "DestructiveForegroundSoftBrush";

    // 6 Functional Group Color Tokens
    public const string GroupCyanBrush = "GroupCyanBrush";
    public const string GroupCyanSoftBrush = "GroupCyanSoftBrush";
    public const string GroupCyanBorderBrush = "GroupCyanBorderBrush";
    public const string GroupVioletBrush = "GroupVioletBrush";
    public const string GroupVioletSoftBrush = "GroupVioletSoftBrush";
    public const string GroupVioletBorderBrush = "GroupVioletBorderBrush";
    public const string GroupEmeraldBrush = "GroupEmeraldBrush";
    public const string GroupEmeraldSoftBrush = "GroupEmeraldSoftBrush";
    public const string GroupEmeraldBorderBrush = "GroupEmeraldBorderBrush";
    public const string GroupAmberBrush = "GroupAmberBrush";
    public const string GroupAmberSoftBrush = "GroupAmberSoftBrush";
    public const string GroupAmberBorderBrush = "GroupAmberBorderBrush";
    public const string GroupSkyBrush = "GroupSkyBrush";
    public const string GroupSkySoftBrush = "GroupSkySoftBrush";
    public const string GroupSkyBorderBrush = "GroupSkyBorderBrush";
    public const string GroupRoseBrush = "GroupRoseBrush";
    public const string GroupRoseSoftBrush = "GroupRoseSoftBrush";
    public const string GroupRoseBorderBrush = "GroupRoseBorderBrush";

    public const string ScrollBarThumbBrush = "ScrollBarThumbBrush";
    public const string ScrollBarThumbHoverBrush = "ScrollBarThumbHoverBrush";

    // Typography & Layout Tokens
    public const string FontFamily = AppearanceSettingsManager.FontFamilyResourceKey;
    public const string MonoFontFamily = AppearanceSettingsManager.MonoFontFamilyResourceKey;
    public const string FontSize = AppearanceSettingsManager.FontSizeResourceKey;
    public const string SmallFontSize = AppearanceSettingsManager.SmallFontSizeResourceKey;
    public const string ControlMinHeight = AppearanceSettingsManager.ControlMinHeightResourceKey;
    public const string ControlPadding = AppearanceSettingsManager.ControlPaddingResourceKey;
    public const string ControlCornerRadius = AppearanceSettingsManager.ControlCornerRadiusResourceKey;
    public const string ControlBorderThickness = "WpfPremium.ControlBorderThickness";
    public const string SurfaceCornerRadius = "WpfPremium.SurfaceCornerRadius";
    public const string SurfaceBorderThickness = "WpfPremium.SurfaceBorderThickness";
    public const string IconSize = AppearanceSettingsManager.IconSizeResourceKey;
}
