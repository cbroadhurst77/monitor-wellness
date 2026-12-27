using System.IO;
using System.Windows;
using Microsoft.Win32;
using MonitorWellness.Theme;

namespace MonitorWellness.Core;

/// <summary>
/// Reads Windows' own light/dark app theme preference so the settings/onboarding windows can
/// follow it, rather than always rendering with WPF's default light chrome regardless of what
/// the rest of the desktop looks like. Read once at window construction time -- there's no
/// live re-theming if the user flips the Windows setting while a window is already open.
/// </summary>
public static class ThemeDetector
{
    public static bool IsSystemDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int lightThemeFlag)
                return lightThemeFlag == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            DebugLog.Write($"ThemeDetector: failed to read system theme, defaulting to light: {ex.Message}");
        }
        return false;
    }

    /// <summary>
    /// Points the app's resources at the palette matching Windows (light, dark or High
    /// Contrast). Windows bind their colours with DynamicResource, so open ones follow.
    /// </summary>
    public static void ApplyDarkThemeIfNeeded(Window window) => ThemeService.Apply(ThemeService.Current());

    /// <summary>
    /// Re-applies the dark/light theme live if Windows' theme setting changes while
    /// <paramref name="window"/> is still open — previously this was only ever read once, at
    /// construction (ApplyDarkThemeIfNeeded above), so a Settings/Onboarding window left open
    /// across a system theme change would silently keep showing the theme it opened with.
    /// Unsubscribes automatically when the window closes, since SystemEvents is a static,
    /// process-wide event that would otherwise keep this window's closure alive indefinitely.
    /// </summary>
    public static void EnableLiveThemeUpdates(Window window)
    {
        void Handler(object? sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General)
                return; // AppsUseLightTheme/HighContrast changes are reported under General

            if (!window.Dispatcher.CheckAccess())
            {
                window.Dispatcher.Invoke(() => ApplyDarkThemeIfNeeded(window));
                return;
            }
            ApplyDarkThemeIfNeeded(window);
        }

        SystemEvents.UserPreferenceChanged += Handler;
        window.Closed += (_, _) => SystemEvents.UserPreferenceChanged -= Handler;
    }
}
