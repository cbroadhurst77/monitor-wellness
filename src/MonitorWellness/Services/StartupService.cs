using System.IO;
using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>Turns "Start with Windows" on or off, and records the choice only when Windows accepted it.</summary>
internal sealed class StartupService(
    AppSettings settings,
    Func<bool> register,
    Func<bool> unregister,
    Func<string?> registrationNote,
    Action save)
{
    public StartupChangeResult SetEnabled(bool enabled)
    {
        bool success;
        try
        {
            success = enabled ? register() : unregister();
        }
        catch (Exception ex)
        {
            // A cancelled UAC prompt comes back as false, so a throw is something else: don't blame UAC for it.
            DebugLog.Write($"Couldn't change the auto-start entry: {ex}");
            return new StartupChangeResult(!enabled, null, "Couldn't change the auto-start entry — see the debug log.");
        }

        if (!success)
        {
            return new StartupChangeResult(!enabled, null, enabled
                ? "Couldn't set up auto-start — this needs administrator approval (UAC prompt), which may have been cancelled or blocked by IT policy."
                : "Couldn't remove the auto-start entry — the UAC prompt may have been cancelled.");
        }

        settings.AutoStartEnabled = enabled;
        string? note = enabled ? registrationNote() : null;
        try
        {
            save();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            DebugLog.Write($"Couldn't persist AutoStartEnabled after toggling: {ex.Message}");
        }

        return new StartupChangeResult(enabled, note, null);
    }
}

/// <param name="EnabledNow">What the menu tick should show.</param>
/// <param name="Note">Something worth telling the user about a successful change.</param>
/// <param name="Warning">Why the change didn't happen.</param>
internal sealed record StartupChangeResult(bool EnabledNow, string? Note, string? Warning);
