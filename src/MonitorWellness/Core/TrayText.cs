namespace MonitorWellness.Core;

/// <summary>The tray icon tooltip for each state the app can be in.</summary>
internal static class TrayText
{
    /// <summary>NotifyIcon.Text throws above this many characters.</summary>
    private const int MaxLength = 127;

    public static string Migraine(bool active, bool mild, DateTime? autoOffLocal, bool fadingOut)
    {
        if (active)
        {
            string intensitySuffix = mild ? " (Mild)" : "";
            return autoOffLocal is DateTime autoOff
                ? $"Monitor Wellness — Migraine Mode ON{intensitySuffix} (auto-off {autoOff:HH:mm})"
                : $"Monitor Wellness — Migraine Mode ON{intensitySuffix}";
        }

        return fadingOut ? "Monitor Wellness — fading back to normal" : "Monitor Wellness";
    }

    public static string Paused(DateTime untilLocal) => $"Monitor Wellness — paused until {untilLocal:HH:mm}";

    public static string Schedule(int kelvin, bool fixedTimes, double sunElevationDegrees, bool locationUnconfirmed)
    {
        string source = fixedTimes ? "fixed times" : $"sun {sunElevationDegrees:F1}°";
        string locationHint = locationUnconfirmed ? " · set location" : "";
        return $"Monitor Wellness — {kelvin}K, {source}{locationHint}";
    }

    public static string NativeDisplayFullscreen() => "Monitor Wellness — native display for fullscreen app";

    public static string NativeDisplayRule(string processName) =>
        Limit($"Monitor Wellness — native display for {processName}");

    public static string Limit(string text) => text.Length <= MaxLength ? text : text[..MaxLength];
}
