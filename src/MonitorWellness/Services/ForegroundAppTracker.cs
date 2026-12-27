namespace MonitorWellness.Services;

/// <summary>
/// Remembers the last app in the foreground that was not Monitor Wellness, so a rule added from our
/// own windows names the app the person came from.
/// </summary>
internal sealed class ForegroundAppTracker(Func<string?> readForeground, string ownProcessName)
{
    public string? LastOtherApp { get; private set; }

    public void Capture()
    {
        string? name = readForeground();
        if (!string.IsNullOrWhiteSpace(name) && !string.Equals(name, ownProcessName, StringComparison.OrdinalIgnoreCase))
            LastOtherApp = name;
    }
}
