using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>What the tray should show after a migraine state change. <see cref="Balloon"/> is null
/// when there is nothing new to announce.</summary>
internal sealed record MigraineAnnouncement(string? Balloon, bool ShowActiveIcon, string TrayText);

internal sealed class MigraineAnnouncer
{
    private bool _wasActive;

    /// <summary>The tray text for a pause starting, or null to leave it as it is.</summary>
    public static string? TrayTextForPause(bool migraineActive, DateTime pausedUntilLocal)
        => migraineActive ? null : TrayText.Paused(pausedUntilLocal);

    public MigraineAnnouncement OnStateChanged(
        bool active, bool mild, DateTime? autoOffLocal, bool fadingOut, DateTime? pausedUntilLocal = null)
    {
        // The tray-icon swap is easy to miss — especially for an activation nobody intended (e.g.
        // the hotkey colliding with another app's shortcut), which otherwise silently suspends the
        // whole day/night schedule. Announced once per off->on transition, not on every state
        // change (which also fires on deactivate and fade-complete).
        string? balloon = null;
        if (active && !_wasActive)
        {
            balloon = mild
                ? "Migraine relief turned ON (mild) — the normal day/night schedule is paused until you turn it off."
                : "Migraine relief turned ON — the normal day/night schedule is paused until you turn it off.";
        }
        _wasActive = active;

        // A pause outlasts migraine mode, so it keeps the tray text once the mode is off.
        var trayText = !active && pausedUntilLocal is { } until
            ? TrayText.Paused(until)
            : TrayText.Migraine(active, mild, autoOffLocal, fadingOut);

        return new MigraineAnnouncement(balloon, active, trayText);
    }
}
