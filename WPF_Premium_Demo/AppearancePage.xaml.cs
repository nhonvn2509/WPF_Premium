using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WPF_Premium.Themes;

namespace WPF_Premium_Demo;

public partial class AppearancePage : UserControl
{
    private const string PersonalizeRegistryPath =
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public AppearancePage()
    {
        InitializeComponent();
    }

    private void SetTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string themeName }) return;

        var theme = themeName switch
        {
            "Light" => WpfPremiumTheme.Light,
            "Dark" => WpfPremiumTheme.Dark,
            "System" => DetectWindowsTheme(),
            _ => throw new InvalidOperationException($"Unknown theme '{themeName}'.")
        };
        var application = Application.Current
            ?? throw new InvalidOperationException("The WPF application is not available.");
        ThemeManager.SetTheme(application, theme);
    }

    private static WpfPremiumTheme DetectWindowsTheme()
    {
        try
        {
            var value = Registry.GetValue(PersonalizeRegistryPath, "AppsUseLightTheme", 1);
            if (value is int intValue && intValue == 0)
            {
                return WpfPremiumTheme.Dark;
            }
        }
        catch
        {
            // Fall back to Light if registry access is unavailable.
        }

        return WpfPremiumTheme.Light;
    }
}
