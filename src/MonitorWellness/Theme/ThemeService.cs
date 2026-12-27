using System.Windows;
using System.Windows.Media;
using MonitorWellness.Core;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Theme;

public enum AppThemeKind
{
    Light,
    Dark,
    HighContrast
}

/// <summary>Chooses and applies the app-wide theme: WPF UI's controls plus this app's palette.</summary>
public static class ThemeService
{
    private const string PalettePath = "Theme/Palette.";

    public static AppThemeKind Resolve(bool systemDark, bool highContrast)
        => highContrast ? AppThemeKind.HighContrast
            : systemDark ? AppThemeKind.Dark
            : AppThemeKind.Light;

    /// <summary>What Windows currently asks for.</summary>
    public static AppThemeKind Current()
        => Resolve(ThemeDetector.IsSystemDarkTheme(), SystemParameters.HighContrast);

    /// <summary>No-op without a running <see cref="Application"/> (tests construct windows that way).</summary>
    public static void Apply(AppThemeKind kind)
    {
        Application? app = Application.Current;
        if (app is null)
            return;

        ApplicationTheme theme = kind switch
        {
            AppThemeKind.Dark => ApplicationTheme.Dark,
            AppThemeKind.HighContrast => ApplicationTheme.HighContrast,
            _ => ApplicationTheme.Light
        };
        // No translucent backdrop behind text, and the accent is ours rather than the system's.
        ApplicationThemeManager.Apply(theme, WindowBackdropType.None, updateAccent: false);
        SwapPalette(app.Resources.MergedDictionaries, kind);

        // High Contrast keeps the user's own system colours, accent included.
        if (kind != AppThemeKind.HighContrast && app.TryFindResource("MW.Action") is SolidColorBrush action)
        {
            var shades = AccentShades(action.Color);
            ApplicationAccentColorManager.Apply(shades.System, shades.Primary, shades.Secondary, shades.Tertiary);
        }
    }

    /// <summary>One colour for every accent shade, because WPF UI's derived shades wash out a light accent.</summary>
    internal static (Color System, Color Primary, Color Secondary, Color Tertiary) AccentShades(Color action)
        => (action, action, action, action);

    internal static void SwapPalette(IList<ResourceDictionary> merged, AppThemeKind kind)
    {
        var palette = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/MonitorWellness;component/{PalettePath}{kind}.xaml")
        };
        for (int i = 0; i < merged.Count; i++)
        {
            if (merged[i].Source?.OriginalString.Contains(PalettePath, StringComparison.Ordinal) == true)
            {
                merged[i] = palette;
                return;
            }
        }
        merged.Add(palette);
    }
}
