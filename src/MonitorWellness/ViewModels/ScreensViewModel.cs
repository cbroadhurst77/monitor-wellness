using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>Where the Screens page reads the connected monitors from.</summary>
internal sealed record ScreenSources(
    Func<IReadOnlyCollection<string>> DeviceNames,
    Func<IReadOnlyList<MonitorInfo>> Monitors,
    Func<IReadOnlyList<DdcCiBrightnessCapability>> Probe,
    Action Identify)
{
    public Action ShowPassport { get; init; } = () => { };

    public static ScreenSources None { get; } = new(() => [], () => [], () => [], () => { });
}

/// <summary>The Screens page: per-monitor settings, and the options that apply to all displays.</summary>
internal sealed class ScreensViewModel : ObservableObject
{
    private readonly SettingsSession _session;
    private readonly ScreenSources _sources;
    private string _readiness = Strings.HardwareChecking;

    public ScreensViewModel(
        SettingsSession session,
        Func<IReadOnlyCollection<string>> deviceNames,
        Func<IReadOnlyList<MonitorInfo>> monitors,
        Func<IReadOnlyList<DdcCiBrightnessCapability>> probe,
        Action identify)
        : this(session, new ScreenSources(deviceNames, monitors, probe, identify))
    {
    }

    public ScreensViewModel(SettingsSession session, ScreenSources sources)
    {
        _session = session;
        _sources = sources;
        IdentifyCommand = new RelayCommand(sources.Identify);
        PassportCommand = new RelayCommand(sources.ShowPassport);
        Screens = BuildRows();
        ProbeTask = ProbeAsync();
    }

    public event Action? Edited;

    public RelayCommand IdentifyCommand { get; }
    public RelayCommand PassportCommand { get; }
    public IReadOnlyList<ScreenRow> Screens { get; private set; }
    public bool HasNoScreens => Screens.Count == 0;
    public Task ProbeTask { get; }

    public string Readiness
    {
        get => _readiness;
        private set => SetProperty(ref _readiness, value);
    }

    public bool RestoreInFullscreen
    {
        get => Draft.RestoreNativeDisplayInFullscreen;
        set => Edit(() => Draft.RestoreNativeDisplayInFullscreen = value);
    }

    public bool OverlayOnlyOnCompatibility
    {
        get => Draft.PreferOverlayOnlyOnCompatibilityDisplays;
        set
        {
            Edit(() => Draft.PreferOverlayOnlyOnCompatibilityDisplays = value);
            Refresh();
        }
    }

    public bool HideFromCapture
    {
        get => Draft.ExcludeOverlayFromCapture;
        set => Edit(() => Draft.ExcludeOverlayFromCapture = value);
    }

    internal AppSettings Draft => _session.Draft;

    /// <summary>Stops the schedule driving the monitors while a brightness test does.</summary>
    public IDisposable HoldSchedule() => _session.HoldSchedule();

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
        foreach (ScreenRow row in Screens)
            row.Raise();
    }

    /// <summary>Re-reads the monitors and discards anything typed but not accepted.</summary>
    public void Reload()
    {
        Screens = BuildRows();
        OnPropertyChanged(string.Empty);
    }

    internal void Edit(Action change, bool preview = false, [System.Runtime.CompilerServices.CallerMemberName] string property = "")
    {
        change();
        DebugLog.Write($"Screens setting changed: {property}");
        if (preview)
            _session.Preview(Draft.DayKelvin, Draft.DayBrightness);
        Edited?.Invoke();
    }

    /// <summary>Stores one flag for one screen, keeping the entries of disconnected monitors.</summary>
    internal static List<string> WithFlag(IEnumerable<string> existing, MonitorInfo monitor, bool on)
        => MonitorKeys.MergeFlags(existing, [monitor], on ? [monitor] : []);

    private List<ScreenRow> BuildRows()
    {
        IReadOnlyList<MonitorInfo> monitors = _sources.Monitors();
        _session.Normalize(settings => MonitorKeys.MigrateLegacyNames(settings, monitors));
        var byName = monitors.ToDictionary(m => m.DeviceName, StringComparer.OrdinalIgnoreCase);
        return _sources.DeviceNames()
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(name => new ScreenRow(this, byName.GetValueOrDefault(name) ?? MonitorKeys.Unidentified(name)))
            .ToList();
    }

    private async Task ProbeAsync()
    {
        try
        {
            IReadOnlyList<DdcCiBrightnessCapability> capabilities = await Task.Run(_sources.Probe);
            int supported = capabilities.Count(c => c.IsSupported);
            Readiness = supported == 0 ? Strings.HardwareNone : Strings.HardwareSupported(supported, capabilities.Count);
        }
        catch (Exception ex)
        {
            DebugLog.Write($"Hardware brightness check failed: {ex.Message}");
            Readiness = Strings.HardwareCheckFailed;
        }
    }
}

/// <summary>One connected screen on the Screens page.</summary>
internal sealed class ScreenRow : ObservableObject
{
    private const double MaximumMultiplier = 5;
    private const int MaximumKelvinOffset = 2000;

    private readonly ScreensViewModel _page;
    private string? _typedDim;
    private string? _typedKelvin;
    private bool _verified;

    public ScreenRow(ScreensViewModel page, MonitorInfo monitor)
    {
        _page = page;
        Monitor = monitor;
        _verified = HardwareBrightnessSafety.IsApproved(page.Draft, monitor);
    }

    public MonitorInfo Monitor { get; }
    public string DeviceName => Monitor.DeviceName;
    public string ShortName => Monitor.DeviceName[(Monitor.DeviceName.LastIndexOf('\\') + 1)..];
    public string Title => Monitor.IsPrimary ? Strings.PrimaryScreen(ShortName) : ShortName;
    public string Detail => Monitor.DeviceString;

    public bool IsExcluded
    {
        get => MonitorKeys.Contains(_page.Draft.ExcludedMonitors, Monitor);
        set => _page.Edit(() => _page.Draft.ExcludedMonitors = ScreensViewModel.WithFlag(_page.Draft.ExcludedMonitors, Monitor, value));
    }

    public bool IsColourAccurate
    {
        get => MonitorKeys.Contains(_page.Draft.ColorExcludedMonitors, Monitor);
        set => _page.Edit(() => _page.Draft.ColorExcludedMonitors = ScreensViewModel.WithFlag(_page.Draft.ColorExcludedMonitors, Monitor, value));
    }

    public string DimText
    {
        get => _typedDim ?? (MonitorKeys.TryGetValue(_page.Draft.MonitorDimMultiplier, Monitor, out double value) ? value : 1.0)
            .ToString("0.0#", CultureInfo.InvariantCulture);
        set
        {
            bool valid = double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && number is >= 0 and <= MaximumMultiplier;
            _typedDim = valid ? null : value;
            if (valid)
            {
                _page.Edit(
                    () => _page.Draft.MonitorDimMultiplier = MonitorKeys.MergeValues(
                        _page.Draft.MonitorDimMultiplier, [Monitor], [(Monitor, number)]),
                    preview: true);
            }
            Raise();
        }
    }

    public string KelvinText
    {
        get => _typedKelvin ?? (MonitorKeys.TryGetValue(_page.Draft.MonitorKelvinOffset, Monitor, out int value) ? value : 0)
            .ToString(CultureInfo.InvariantCulture);
        set
        {
            bool valid = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
                && number is >= -MaximumKelvinOffset and <= MaximumKelvinOffset;
            _typedKelvin = valid ? null : value;
            if (valid)
            {
                _page.Edit(
                    () => _page.Draft.MonitorKelvinOffset = MonitorKeys.MergeValues(
                        _page.Draft.MonitorKelvinOffset, [Monitor], number == 0 ? [] : [(Monitor, number)]),
                    preview: true);
            }
            Raise();
        }
    }

    public string Error => _typedDim is not null ? Strings.DimAmountInvalid
        : _typedKelvin is not null ? Strings.ColourOffsetInvalid
        : "";

    public bool HardwareOn
    {
        get => HardwareBrightnessSafety.IsApproved(_page.Draft, Monitor);
        set
        {
            if (HardwareBrightnessSafety.GetKey(Monitor) is string key
                && _page.Draft.HardwareBrightnessSafetyByMonitor.TryGetValue(key, out HardwareBrightnessSafetyState? state)
                && !state.IsQuarantined)
            {
                _page.Edit(() =>
                {
                    state.IsApproved = value;
                    _page.Draft.HardwareBrightnessEnabledMonitors.RemoveAll(n => string.Equals(n, DeviceName, StringComparison.OrdinalIgnoreCase));
                });
                Raise();
            }
        }
    }

    public bool CanSwitchHardware => _verified && CanTest
        && !HardwareBrightnessSafety.IsQuarantined(_page.Draft, Monitor, out _);

    /// <summary>False while compatibility mode keeps this display on the overlay.</summary>
    public bool CanTest => !_page.Draft.PreferOverlayOnlyOnCompatibilityDisplays
        || !DisplayCompatibilityAdvisor.TryGetOverlayOnlyReason(Monitor, out _);

    public string HardwareHint
    {
        get
        {
            if (!CanTest && DisplayCompatibilityAdvisor.TryGetOverlayOnlyReason(Monitor, out string compatibility))
                return compatibility;
            if (HardwareBrightnessSafety.IsQuarantined(_page.Draft, Monitor, out string quarantine))
                return quarantine;
            return CanSwitchHardware ? "" : Strings.HardwareNeedsTest;
        }
    }

    /// <summary>Records a passed hardware test. False if Windows gave the monitor no stable identity.</summary>
    public bool RecordVerified()
    {
        bool stored = false;
        _page.Edit(() => stored = HardwareBrightnessSafety.MarkVerified(_page.Draft, Monitor));
        _verified |= stored;
        Raise();
        return stored;
    }

    public void Raise() => OnPropertyChanged(string.Empty);
}
