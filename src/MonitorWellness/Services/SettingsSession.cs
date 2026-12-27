using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    private int _holds;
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

    /// <summary>True while Migraine Mode holds the screens; other settings are not previewed over it.</summary>
    public Func<bool>? MigraineActive { get; set; }

    /// <summary>
    /// Keeps the schedule off the screens until disposed, for work that drives a monitor itself.
    /// </summary>
    public IDisposable HoldSchedule()
    {
        if (_holds++ == 0 && !_previewing)
            PreviewActiveChanged?.Invoke(true);
        return new Hold(this);
    }

    private sealed class Hold(SettingsSession session) : IDisposable
    {
        private bool _released;

        public void Dispose()
        {
            if (_released)
                return;
            _released = true;
            if (--session._holds == 0 && !session._previewing)
                session.PreviewActiveChanged?.Invoke(false);
        }
    }

    private void BeginPreview()
    {
        if (_previewing)
            return;
        _previewing = true;
        if (_holds == 0)
            PreviewActiveChanged?.Invoke(true);
    }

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
        Rebase();
        TidyHiddenFields(Draft, _target);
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

    /// <summary>A tidy-up of stored settings that is not an edit, such as renaming a monitor's key.</summary>
    public void Normalize(Action<AppSettings> change)
    {
        change(Saved);
        change(Draft);

        // The draft's starting point takes it too, so it still reads as untouched.
        AppSettings baseline = Deserialize(_baseline);
        change(baseline);
        _baseline = Serialize(baseline);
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

    // Settings changed elsewhere since the draft was taken stay as they are now; only the draft's own edits go over them.
    private void Rebase()
    {
        string live = Serialize(_target);
        if (live == _baseline)
            return;

        JsonObject before = JsonNode.Parse(_baseline)!.AsObject();
        JsonObject merged = JsonNode.Parse(live)!.AsObject();
        foreach ((string name, JsonNode? value) in JsonNode.Parse(Serialize(Draft))!.AsObject())
        {
            if (!JsonNode.DeepEquals(value, before[name]))
                merged[name] = value?.DeepClone();
        }

        Draft = Deserialize(merged.ToJsonString());
        _baseline = live;
    }

    private static AppSettings Deserialize(string json) => JsonSerializer.Deserialize<AppSettings>(json)!.Clone();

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

    /// <summary>Takes colour, brightness and Migraine Mode from a profile; location and monitor setup stay.</summary>
    public void LoadPreferences(AppSettings source)
    {
        Draft.DayKelvin = source.DayKelvin;
        Draft.NightKelvin = source.NightKelvin;
        Draft.DayBrightness = source.DayBrightness;
        Draft.NightBrightness = source.NightBrightness;
        Draft.MigraineOverlayColorHex = source.MigraineOverlayColorHex;
        Draft.MigraineOverlayOpacity = source.MigraineOverlayOpacity;
        Draft.MigraineContrastReduction = source.MigraineContrastReduction;
        Draft.DefaultMigraineResponsePlan = source.DefaultMigraineResponsePlan;
        Draft.MigraineAutoRevertMinutes = source.MigraineAutoRevertMinutes;
        Draft.PlaySoundOnMigraineToggle = source.PlaySoundOnMigraineToggle;
        Draft.BedtimeLocal = source.BedtimeLocal;
        Draft.WakeTimeLocal = source.WakeTimeLocal;
        Draft.MigraineHotkeyModifiers = source.MigraineHotkeyModifiers;
        Draft.MigraineHotkeyKey = source.MigraineHotkeyKey;
        Draft.DeepNightBrightness = source.DeepNightBrightness;
        Draft.DeepNightOverlayColorHex = source.DeepNightOverlayColorHex;
    }

    /// <summary>Takes everything from an imported file into the draft, for the user to review and save.</summary>
    public void LoadImported(AppSettings source)
    {
        LoadPreferences(source);
        Draft.Latitude = source.Latitude;
        Draft.Longitude = source.Longitude;
        Draft.LocationConfirmed = source.LocationConfirmed;
        Draft.ScheduleMode = source.ScheduleMode;
        Draft.FixedSunriseLocal = source.FixedSunriseLocal;
        Draft.FixedSunsetLocal = source.FixedSunsetLocal;
        Draft.ExcludedMonitors = source.ExcludedMonitors;
        Draft.ColorExcludedMonitors = source.ColorExcludedMonitors;
        Draft.MonitorDimMultiplier = source.MonitorDimMultiplier;
        Draft.MonitorKelvinOffset = source.MonitorKelvinOffset;
        Draft.HistoryTrackingEnabled = source.HistoryTrackingEnabled;
        Draft.BreakHistoryEnabled = source.BreakHistoryEnabled;
        Draft.FollowScheduleTheme = source.FollowScheduleTheme;
        Draft.DefaultComfortPlan = source.DefaultComfortPlan;
        Draft.PromptForMigraineRating = source.PromptForMigraineRating;
        Draft.MatchAmbientLight = source.MatchAmbientLight;
        Draft.BreakReminderEnabled = source.BreakReminderEnabled;
        Draft.BreakReminderIntervalMinutes = source.BreakReminderIntervalMinutes;
        Draft.BreakReminderHoldDuringCalls = source.BreakReminderHoldDuringCalls;
        Draft.BreakReminderLimitToHours = source.BreakReminderLimitToHours;
        Draft.BreakReminderFromLocal = source.BreakReminderFromLocal;
        Draft.BreakReminderToLocal = source.BreakReminderToLocal;
        Draft.BreakReminderStyle = source.BreakReminderStyle;
        Draft.BreakReminderSound = source.BreakReminderSound;
        Draft.BreakFocusSeconds = source.BreakFocusSeconds;
        Draft.StandUpReminderEnabled = source.StandUpReminderEnabled;
        Draft.StandUpIntervalMinutes = source.StandUpIntervalMinutes;
        Draft.RestoreNativeDisplayInFullscreen = source.RestoreNativeDisplayInFullscreen;
        Draft.CheckForUpdatesEnabled = source.CheckForUpdatesEnabled;
        Draft.ExcludeOverlayFromCapture = source.ExcludeOverlayFromCapture;
        Draft.UpdateNotifyPreReleases = source.UpdateNotifyPreReleases;
        Draft.PreferOverlayOnlyOnCompatibilityDisplays = source.PreferOverlayOnlyOnCompatibilityDisplays;
        Draft.ApplicationComfortRules = source.ApplicationComfortRules.Select(rule => rule.Clone()).ToList();
    }

    /// <summary>Shows a colour temperature and brightness on the real screens, using the draft's monitor setup.</summary>
    public void Preview(int kelvin, double brightness)
    {
        // A day or night look is brighter than the migraine one, so it must not replace it.
        if (MigraineActive?.Invoke() == true)
        {
            EndPreview();
            return;
        }
        BeginPreview();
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
        BeginPreview();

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
        if (_holds == 0)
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
    private static void TidyHiddenFields(AppSettings draft, AppSettings saved)
    {
        if (!draft.BreakReminderLimitToHours)
        {
            if (!FixedTimeSchedule.TryParseTimeOfDay(draft.BreakReminderFromLocal, out _))
                draft.BreakReminderFromLocal = saved.BreakReminderFromLocal;
            if (!FixedTimeSchedule.TryParseTimeOfDay(draft.BreakReminderToLocal, out _))
                draft.BreakReminderToLocal = saved.BreakReminderToLocal;
        }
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
