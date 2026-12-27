using System.IO;
using System.Text.Json;
using MonitorWellness.Core;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;

namespace MonitorWellness.Services;

/// <summary>
/// One editing session over the settings: an isolated draft, the checks it must pass, the save,
/// and the on-screen preview. Editors put values in <see cref="Draft"/>; nothing reaches the live
/// settings until <see cref="TrySave"/> succeeds.
/// </summary>
internal sealed class SettingsSession : IDisposable
{
    private readonly AppSettings _target;
    private readonly IGammaSource _gamma;
    private readonly IPreviewOverlay _overlay;
    private readonly Action _onSaved;
    private bool _previewing;
    private string _baseline = "";

    public SettingsSession(AppSettings target, IGammaSource gamma, IPreviewOverlay overlay, Action onSaved)
    {
        _target = target;
        _gamma = gamma;
        _overlay = overlay;
        _onSaved = onSaved;
        Revert();
    }

    public AppSettings Draft { get; private set; } = null!;

    /// <summary>The settings the screens are following now.</summary>
    public AppSettings Saved => _target;

    /// <summary>Told when a preview goes on screen and comes off, so the schedule can stand aside and return.</summary>
    public Action<bool>? PreviewActiveChanged { get; set; }

    public bool IsDirty
    {
        get
        {
            // What the app changed by itself since opening is not an edit.
            AppSettings draft = Draft.Clone();
            draft.AdoptAppOwnedState(_target);
            return Serialize(draft) != Serialize(_target);
        }
    }

    public bool TrySave(out string error)
    {
        TidyHiddenFields(Draft);
        if (!TryValidate(Draft, out error))
            return false;

        try
        {
            Draft.AdoptAppOwnedState(_target);
            Draft.LocationConfirmed = LocationStatus.ConfirmedAfterSave(
                _target.LocationConfirmed, Draft.LocationConfirmed, Draft.Latitude, Draft.Longitude);
            EndPreview();
            SettingsStore.Save(Draft);
            _target.CopyFrom(Draft);
            _onSaved();
            _baseline = Serialize(Draft);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            error = $"Couldn't save settings: {ex.Message}";
            return false;
        }
    }

    public void Revert()
    {
        Draft = _target.Clone();
        _baseline = Serialize(Draft);
    }

    /// <summary>Picks up settings changed elsewhere, unless the draft has edits of its own to keep.</summary>
    public void SyncWithLive()
    {
        if (Serialize(Draft) == _baseline)
            Revert();
    }

    private static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings);

    /// <summary>Colour, brightness and Migraine Mode back to defaults; location and monitor setup stay.</summary>
    public void ResetToDefaults()
    {
        var defaults = new AppSettings();
        Draft.DayKelvin = defaults.DayKelvin;
        Draft.NightKelvin = defaults.NightKelvin;
        Draft.DayBrightness = defaults.DayBrightness;
        Draft.NightBrightness = defaults.NightBrightness;
        Draft.DeepNightBrightness = defaults.DeepNightBrightness;
        Draft.DeepNightOverlayColorHex = defaults.DeepNightOverlayColorHex;
        Draft.MigraineOverlayColorHex = defaults.MigraineOverlayColorHex;
        Draft.MigraineOverlayOpacity = defaults.MigraineOverlayOpacity;
        Draft.MigraineContrastReduction = defaults.MigraineContrastReduction;
        Draft.DefaultMigraineResponsePlan = defaults.DefaultMigraineResponsePlan;
        Draft.MigraineAutoRevertMinutes = defaults.MigraineAutoRevertMinutes;
        Draft.PlaySoundOnMigraineToggle = defaults.PlaySoundOnMigraineToggle;
        Draft.BedtimeLocal = defaults.BedtimeLocal;
        Draft.WakeTimeLocal = defaults.WakeTimeLocal;
        Draft.MigraineHotkeyModifiers = defaults.MigraineHotkeyModifiers;
        Draft.MigraineHotkeyKey = defaults.MigraineHotkeyKey;
    }

    /// <summary>Shows a colour temperature and brightness on the real screens, using the draft's monitor setup.</summary>
    public void Preview(int kelvin, double brightness)
    {
        if (!_previewing)
        {
            _previewing = true;
            PreviewActiveChanged?.Invoke(true);
        }
        var monitors = MonitorEnumerator.GetActiveMonitors();
        MonitorInfo Monitor(string deviceName)
            => monitors.FirstOrDefault(m => string.Equals(m.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                ?? MonitorKeys.Unidentified(deviceName);

        foreach (IGammaController controller in _gamma.Controllers)
        {
            MonitorInfo monitor = Monitor(controller.DeviceName);
            if (MonitorKeys.Contains(Draft.ExcludedMonitors, monitor))
                continue;
            if (MonitorKeys.Contains(Draft.ColorExcludedMonitors, monitor))
            {
                controller.RestoreBaseline();
                continue;
            }
            MonitorKeys.TryGetValue(Draft.MonitorKelvinOffset, monitor, out int offset);
            controller.ApplyColorTemperature(kelvin + offset);
        }

        double level = Math.Clamp(brightness, BrightnessSafety.MinimumVisibleBrightness, 1.0);
        var (excluded, multipliers) = MonitorKeys.ResolveDimSettings(Draft, _overlay.DeviceNames, monitors);
        _overlay.Apply(ScheduleBrightnessTargets.Build(_overlay.DeviceNames, level, excluded, multipliers)
            .ToDictionary(entry => entry.Key, entry => (Colors.Black, 1.0 - Math.Clamp(entry.Value, 0.0, 1.0))));
    }

    /// <summary>Shows the draft's Migraine Mode look on the real screens. An unreadable colour shows nothing.</summary>
    public void PreviewMigraine()
    {
        if (!TryParseColor(Draft.MigraineOverlayColorHex, out Color color))
            return;
        if (!_previewing)
        {
            _previewing = true;
            PreviewActiveChanged?.Invoke(true);
        }

        double opacity = Math.Clamp(Draft.MigraineOverlayOpacity, 0, BrightnessSafety.MaximumOverlayOpacity);
        _overlay.Apply(_overlay.DeviceNames.ToDictionary(device => device, _ => (color, opacity)));
        foreach (IGammaController controller in _gamma.Controllers)
            controller.ApplyColorTemperatureWithContrast(Draft.NightKelvin, Draft.MigraineContrastReduction);
    }

    public static bool TryParseColor(string? text, out Color color)
    {
        color = default;
        try
        {
            if (string.IsNullOrWhiteSpace(text) || System.Windows.Media.ColorConverter.ConvertFromString(text) is not Color parsed)
                return false;
            color = parsed;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Takes a preview off the screens. The schedule is reapplied by the next tick.</summary>
    public void EndPreview()
    {
        if (!_previewing)
            return;
        _previewing = false;
        TryUndo(_overlay.Clear);
        TryUndo(_gamma.RestoreAllToBaseline);
        PreviewActiveChanged?.Invoke(false);
    }

    public void Dispose() => EndPreview();

    private static void TryUndo(Action undo)
    {
        try
        {
            undo();
        }
        catch (Exception ex)
        {
            // Closing or navigating must not fail because one screen could not be restored.
            DebugLog.Write($"Could not end a settings preview: {ex.Message}");
        }
    }

    /// <summary>Values whose controls are not in use are not left to block or surprise a later save.</summary>
    private static void TidyHiddenFields(AppSettings draft)
    {
        if (draft.ScheduleMode == ScheduleModes.Sun
            && FixedTimeSchedule.Validate(draft.FixedSunriseLocal, draft.FixedSunsetLocal) is not null)
        {
            draft.FixedSunriseLocal = FixedTimeSchedule.DefaultSunrise;
            draft.FixedSunsetLocal = FixedTimeSchedule.DefaultSunset;
        }
        if (draft.BedtimeLocal is null || string.IsNullOrWhiteSpace(draft.WakeTimeLocal))
            draft.WakeTimeLocal = null;
    }

    public const string BedtimeFormatError = "Bedtime must be in HH:mm format, e.g. 22:30.";

    private static bool TryValidate(AppSettings draft, out string error)
    {
        if (draft.BedtimeLocal is not null && !FixedTimeSchedule.TryParseTimeOfDay(draft.BedtimeLocal, out _))
        {
            error = BedtimeFormatError;
            return false;
        }

        foreach (int kelvin in new[] { draft.DayKelvin, draft.NightKelvin })
        {
            if (!ColorTemperature.IsSafeForGammaRamp(kelvin))
            {
                error = $"{kelvin}K is a bit too warm for this screen. Please choose 3,400K or higher, then try saving again.";
                return false;
            }
        }

        // The sliders already stop at the visibility floor; this guards the saved values too.
        if (draft.DayBrightness < BrightnessSafety.MinimumVisibleBrightness
            || draft.NightBrightness < BrightnessSafety.MinimumVisibleBrightness
            || draft.DeepNightBrightness < BrightnessSafety.MinimumVisibleBrightness)
        {
            error = $"Brightness settings must be at least {BrightnessSafety.MinimumVisibleBrightness:P0}.";
            return false;
        }

        if (draft.BreakReminderLimitToHours
            && (!FixedTimeSchedule.TryParseTimeOfDay(draft.BreakReminderFromLocal, out _)
                || !FixedTimeSchedule.TryParseTimeOfDay(draft.BreakReminderToLocal, out _)))
        {
            error = "Break reminder hours must be times in HH:mm format, for example 08:00 and 18:00.";
            return false;
        }

        return AppSettingsValidator.TryValidate(draft, out error);
    }
}
