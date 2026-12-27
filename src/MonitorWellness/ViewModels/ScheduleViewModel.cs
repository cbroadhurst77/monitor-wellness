using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>When the screens change and how they look: the Schedule page's view of the shared draft.</summary>
internal sealed class ScheduleViewModel : ObservableObject
{
    private const string DefaultBedtime = "22:30";
    private const string KelvinAdvice =
        " a little too warm for this screen to show smoothly. Try a slightly cooler setting — most screens are comfortable from about 3,300K up.";

    private readonly SettingsSession _session;
    private readonly Func<string, Task<GeocodingResult?>> _search;
    private string _latitude = "";
    private string _longitude = "";
    private string _locationQuery = "";
    private string _locationMessage = "";
    private bool _isSearching;

    public ScheduleViewModel(SettingsSession session, Func<string, Task<GeocodingResult?>>? search = null)
    {
        _session = session;
        _search = search ?? (query => GeocodingService.SearchAsync(query, CancellationToken.None));
        FindCommand = new AsyncRelayCommand(FindAsync);
        ConfirmLondonCommand = new RelayCommand(ConfirmLondon);
        TryCoolerCommand = new RelayCommand(() => Try(6500, 1.0, 4200, 0.9));
        TryWarmerCommand = new RelayCommand(() => Try(4500, 0.7, 3400, 0.7));
        ReadCoordinates();
    }

    /// <summary>A value of the draft changed here.</summary>
    public event Action? Edited;

    public AsyncRelayCommand FindCommand { get; }
    public RelayCommand ConfirmLondonCommand { get; }
    public RelayCommand TryCoolerCommand { get; }
    public RelayCommand TryWarmerCommand { get; }

    // Revert replaces the draft, so it is read afresh each time.
    private AppSettings Draft => _session.Draft;

    public bool UseFixedTimes
    {
        get => Draft.ScheduleMode == ScheduleModes.FixedTimes;
        set
        {
            if (value)
                Edit(() => Draft.ScheduleMode = ScheduleModes.FixedTimes);
        }
    }

    public bool UseSunTimes
    {
        get => !UseFixedTimes;
        set
        {
            if (value)
                Edit(() => Draft.ScheduleMode = ScheduleModes.Sun);
        }
    }

    public string FixedSunrise
    {
        get => Draft.FixedSunriseLocal;
        set => Edit(() => Draft.FixedSunriseLocal = value);
    }

    public string FixedSunset
    {
        get => Draft.FixedSunsetLocal;
        set => Edit(() => Draft.FixedSunsetLocal = value);
    }

    public string FixedTimesWarning
        => UseFixedTimes ? FixedTimeSchedule.Validate(FixedSunrise, FixedSunset) ?? "" : "";

    public int DayKelvin
    {
        get => Draft.DayKelvin;
        set => Edit(() => Draft.DayKelvin = Kelvin(value), Previewing.Day);
    }

    public int NightKelvin
    {
        get => Draft.NightKelvin;
        set => Edit(() => Draft.NightKelvin = Kelvin(value), Previewing.Night);
    }

    public double DayBrightness
    {
        get => Draft.DayBrightness;
        set => Edit(() => Draft.DayBrightness = Visible(value), Previewing.Day);
    }

    public double NightBrightness
    {
        get => Draft.NightBrightness;
        set => Edit(() => Draft.NightBrightness = Visible(value), Previewing.Night);
    }

    public double DeepNightBrightness
    {
        get => Draft.DeepNightBrightness;
        set => Edit(() => Draft.DeepNightBrightness = Visible(value));
    }

    public string DeepNightColor
    {
        get => Draft.DeepNightOverlayColorHex;
        set => Edit(() => Draft.DeepNightOverlayColorHex = value);
    }

    public string DeepNightColorWarning
        => IsColor(DeepNightColor) ? "" : Strings.DeepNightColorInvalid;

    public string KelvinWarning
    {
        get
        {
            bool day = !ColorTemperature.IsSafeForGammaRamp(DayKelvin);
            bool night = !ColorTemperature.IsSafeForGammaRamp(NightKelvin);
            string which = day && night ? "Day and Night color temps are" : day ? "Day color temp is" : "Night color temp is";
            return day || night ? $"That {which}{KelvinAdvice}" : "";
        }
    }

    public bool MatchAmbientLight
    {
        get => Draft.MatchAmbientLight;
        set => Edit(() => Draft.MatchAmbientLight = value);
    }

    public bool SyncWindowsTheme
    {
        get => Draft.FollowScheduleTheme;
        set => Edit(() => Draft.FollowScheduleTheme = value);
    }

    public bool BedtimeEnabled
    {
        get => Draft.BedtimeLocal is not null;
        set
        {
            if (value != BedtimeEnabled)
                Edit(() => Draft.BedtimeLocal = value ? DefaultBedtime : null);
        }
    }

    public string Bedtime
    {
        get => Draft.BedtimeLocal ?? "";
        set
        {
            // The box is disabled while bedtime is off; it must not switch it back on.
            if (BedtimeEnabled)
                Edit(() => Draft.BedtimeLocal = value);
        }
    }

    public string WakeTime
    {
        get => Draft.WakeTimeLocal ?? "";
        set => Edit(() => Draft.WakeTimeLocal = string.IsNullOrWhiteSpace(value) ? null : value);
    }

    public string BedtimeWarning
    {
        get
        {
            if (!BedtimeEnabled)
                return "";
            if (!FixedTimeSchedule.TryParseTimeOfDay(Draft.BedtimeLocal, out TimeSpan bed))
                return SettingsSession.BedtimeFormatError;
            if (string.IsNullOrWhiteSpace(Draft.WakeTimeLocal))
                return "";
            if (!FixedTimeSchedule.TryParseTimeOfDay(Draft.WakeTimeLocal, out TimeSpan wake))
                return Strings.WakeTimeInvalid;
            return wake == bed ? Strings.WakeTimeSameAsBedtime : "";
        }
    }

    public string Latitude
    {
        get => _latitude;
        set
        {
            _latitude = value;
            Edit(() => Draft.Latitude = Coordinate(value));
        }
    }

    public string Longitude
    {
        get => _longitude;
        set
        {
            _longitude = value;
            Edit(() => Draft.Longitude = Coordinate(value));
        }
    }

    public string LocationQuery
    {
        get => _locationQuery;
        set => SetProperty(ref _locationQuery, value);
    }

    public string LocationMessage
    {
        get => _locationMessage;
        private set => SetProperty(ref _locationMessage, value);
    }

    public bool ShowLocationBanner
        => UseSunTimes && LocationStatus.IsUsingUnconfirmedDefault(Draft.Latitude, Draft.Longitude, Draft.LocationConfirmed);

    public string SunTimesText
    {
        get
        {
            var sun = DayPlan.Handles(Draft, DateTime.Today)
                .Where(handle => !handle.Draggable)
                .ToDictionary(handle => handle.Setting, handle => DayPlan.Format(handle.Time));
            sun.TryGetValue(nameof(AppSettings.FixedSunriseLocal), out string? rise);
            sun.TryGetValue(nameof(AppSettings.FixedSunsetLocal), out string? set);
            if (UseFixedTimes)
                return "";
            return (rise, set) switch
            {
                (null, null) => "No sunrise or sunset today at this location (polar day or night).",
                (null, _) => $"Today: no sunrise (polar day), sunset {set}",
                (_, null) => $"Today: sunrise {rise}, no sunset (polar day)",
                _ => $"Today: sunrise {rise}, sunset {set} (local time). The day and night schedule follows these.",
            };
        }
    }

    public IReadOnlyList<DaySample> Samples => DayPlan.Sample(Draft, DateTime.Today);

    public IReadOnlyList<DayHandle> Handles => DayPlan.Handles(Draft, DateTime.Today);

    public async Task FindAsync()
    {
        string query = LocationQuery.Trim();
        if (query.Length == 0 || _isSearching)
            return;

        _isSearching = true;
        LocationMessage = "Searching...";
        try
        {
            GeocodingResult? result = await _search(query);
            if (result is null)
            {
                LocationMessage = $"Couldn't find \"{query}\" — try a different spelling, or a nearby larger town.";
                return;
            }
            SetLocation(result.Latitude, result.Longitude);
            LocationMessage = $"Found: {result.DisplayName}";
        }
        catch (Exception ex)
        {
            DebugLog.Write($"Location search failed: {ex.Message}");
            LocationMessage = "Location search failed. Try again or enter coordinates manually.";
        }
        finally
        {
            _isSearching = false;
        }
    }

    public void SetLocation(double latitude, double longitude)
    {
        Edit(() =>
        {
            Draft.Latitude = Math.Clamp(latitude, -90, 90);
            Draft.Longitude = Math.Clamp(longitude, -180, 180);
            ReadCoordinates();
        });
    }

    /// <summary>A time moved on the day strip, to the nearest five minutes.</summary>
    public void SetHandle(string setting, TimeSpan time)
    {
        int minutes = (int)Math.Round(time.TotalMinutes / 5) * 5;
        string text = DayPlan.Format(TimeSpan.FromMinutes(((minutes % 1440) + 1440) % 1440));
        switch (setting)
        {
            case nameof(AppSettings.FixedSunriseLocal):
                FixedSunrise = text;
                break;
            case nameof(AppSettings.FixedSunsetLocal):
                FixedSunset = text;
                break;
            case nameof(AppSettings.BedtimeLocal):
                Bedtime = text;
                break;
        }
    }

    /// <summary>Re-reads the draft after something other than this page changed it.</summary>
    public void Refresh()
    {
        // A box that no longer matches the draft was overtaken by a change made elsewhere.
        if (Math.Abs(Coordinate(_latitude) - Draft.Latitude) > 0.0001
            || Math.Abs(Coordinate(_longitude) - Draft.Longitude) > 0.0001)
            ReadCoordinates();
        OnPropertyChanged(string.Empty);
    }

    /// <summary>As <see cref="Refresh"/>, also dropping half-typed coordinates.</summary>
    public void Reload()
    {
        ReadCoordinates();
        LocationMessage = "";
        Refresh();
    }

    private enum Previewing { Nothing, Day, Night }

    private void Edit(Action change, Previewing preview = Previewing.Nothing, [CallerMemberName] string property = "")
    {
        change();
        if (preview == Previewing.Day)
            _session.Preview(Draft.DayKelvin, Draft.DayBrightness);
        else if (preview == Previewing.Night)
            _session.Preview(Draft.NightKelvin, Draft.NightBrightness);
        DebugLog.Write($"Schedule draft changed: {property}");
        Refresh();
        Edited?.Invoke();
    }

    private void Try(int dayKelvin, double dayBrightness, int nightKelvin, double nightBrightness)
    {
        Edit(() =>
        {
            Draft.DayKelvin = dayKelvin;
            Draft.DayBrightness = dayBrightness;
            Draft.NightKelvin = nightKelvin;
            Draft.NightBrightness = nightBrightness;
        }, Previewing.Day);
    }

    private void ConfirmLondon()
    {
        Edit(() => Draft.LocationConfirmed = true);
        LocationMessage = "Keeping London as your location. Save to remember this.";
    }

    private void ReadCoordinates()
    {
        _latitude = Draft.Latitude.ToString("F4", CultureInfo.InvariantCulture);
        _longitude = Draft.Longitude.ToString("F4", CultureInfo.InvariantCulture);
    }

    // Out of every range, so the save refuses it; NaN could not be written to the settings at all.
    private static double Coordinate(string text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value)
            ? value
            : 999;

    private static int Kelvin(int kelvin) => Math.Clamp(kelvin, 2000, 10000);

    private static double Visible(double brightness)
        => Math.Clamp(brightness, BrightnessSafety.MinimumVisibleBrightness, 1.0);

    private static bool IsColor(string text)
    {
        try
        {
            return System.Windows.Media.ColorConverter.ConvertFromString(text) is not null;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
