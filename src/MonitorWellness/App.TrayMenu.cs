using System.IO;
using System.Windows.Forms;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using MonitorWellness.Views;

namespace MonitorWellness;

/// <summary>What a right-click on the tray icon opens, and the auto-start check that runs beside it.</summary>
public partial class App
{
    private FlyoutWindow? _flyout;
    private ContextMenuStrip? _fallbackMenu;

    private void ShowFlyout()
    {
        AppControl control = _appControl ?? throw new InvalidOperationException("The flyout needs the app actions.");
        System.Drawing.Point click = System.Windows.Forms.Cursor.Position;
        try
        {
            _flyout?.Close();
            var model = new FlyoutViewModel(control, () => _settings, () => OpenMainWindow(), ExitApplication, CaptureForegroundApplicationRule);
            var window = new FlyoutWindow(model, click);
            window.Closed += (_, _) =>
            {
                model.Dispose();
                if (ReferenceEquals(_flyout, window))
                    _flyout = null;
            };
            _flyout = window;
            window.Show();
            window.Activate();
        }
        catch (Exception ex)
        {
            // Restore and Exit have to stay reachable even if the flyout cannot be built.
            DebugLog.Write($"Couldn't show the tray flyout: {ex}");
            _fallbackMenu ??= BuildFallbackMenu(control);
            _fallbackMenu.Show(click);
        }
    }

    private ContextMenuStrip BuildFallbackMenu(AppControl control)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("&Open Monitor Wellness", null, (_, _) => OpenMainWindow());
        menu.Items.Add("&Migraine Mode", null, (_, _) => control.ToggleMigraine());
        var pause = new ToolStripMenuItem("&Pause Schedule");
        pause.DropDownItems.Add(Strings.Pause30Minutes, null, (_, _) => control.Pause(TimeSpan.FromMinutes(30)));
        pause.DropDownItems.Add(Strings.Pause1Hour, null, (_, _) => control.Pause(TimeSpan.FromHours(1)));
        pause.DropDownItems.Add(Strings.Pause2Hours, null, (_, _) => control.Pause(TimeSpan.FromHours(2)));
        pause.DropDownItems.Add(Strings.PauseUntilTomorrow, null, (_, _) => control.PauseUntilTomorrow());
        menu.Items.Add(pause);
        menu.Items.Add("&Restore Screen (Ctrl+Alt+Shift+R)", null, (_, _) => control.EmergencyRestore());
        menu.Items.Add("Add &Foreground App Rule...", null, (_, _) => CaptureForegroundApplicationRule());
        menu.Items.Add("E&xit", null, (_, _) => ExitApplication());
        return menu;
    }

    /// <summary>
    /// Finds out in the background whether auto-start is registered and records it (and, if
    /// it was turned on but has gone missing, tells the person). "Unknown" is never read as "no".
    /// </summary>
    private async Task ResolveAutoStartStateAsync()
    {
        try
        {
            AutoStartCheck check = await Task.Run(AutoStartManager.CheckRegistration);
            bool registered = check == AutoStartCheck.Registered
                || (check == AutoStartCheck.Unknown && _settings.AutoStartEnabled);
            if (check == AutoStartCheck.Unknown)
                DebugLog.Write("Auto-start check could not be completed at startup; leaving the saved preference as it is.");

            _autoStartRegistered = registered;
            if (_settings.AutoStartEnabled && check is AutoStartCheck.NotRegistered or AutoStartCheck.Disabled)
            {
                // The user turned this on at some point and it's since disappeared or been disabled —
                // e.g. a Windows update or IT policy silently removed the Task Scheduler entry. Worth
                // saying so explicitly rather than letting auto-start just quietly stop working.
                DebugLog.Write($"Auto-start drift detected: AppSettings.AutoStartEnabled is true but the Task Scheduler entry is {(check == AutoStartCheck.Disabled ? "disabled" : "missing")}");
                QueueLateStartupBalloon(
                    "Monitor Wellness",
                    "Auto-start seems to have been turned off (possibly by a Windows update or IT policy) — re-enable it on the General page if you still want it.",
                    ToolTipIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            DebugLog.Write($"Auto-start check failed: {ex.Message}");
        }
    }

    // Null until Windows has answered; the saved preference is shown meanwhile.
    private bool? _autoStartRegistered;

    private StartupService CreateStartupService() => new(
        _settings,
        AutoStartManager.Register,
        AutoStartManager.Unregister,
        () => AutoStartManager.LastRegistrationNote,
        () => SettingsStore.Save(_settings));
}
