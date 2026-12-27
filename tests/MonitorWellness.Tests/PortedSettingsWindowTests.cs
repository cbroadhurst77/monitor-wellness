using System.IO;
using System.Xml.Linq;
using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

/// <summary>
/// What the old Settings window's tests guarded, re-checked on the main window's pages and view models.
/// </summary>
[Collection("AppDataStores")]
public sealed class PortedSettingsWindowTests
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers => [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public int Calls { get; private set; }
        public IReadOnlyCollection<string> DeviceNames => [@"\\.\DISPLAY1"];
        public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> targets) => Calls++;
        public void ApplyDim(IReadOnlyDictionary<string, double> brightness, Color color) => Calls++;
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private static SettingsSession Session(AppSettings live, Overlay? overlay = null) =>
        new(live, new Gamma(), overlay ?? new Overlay(), () => { });

    private static BreaksViewModel Breaks(SettingsSession session) => new(session, new FakeAppControl(), () => null);

    private static AppSettings FullySetUp() => new()
    {
        BreakReminderEnabled = true, BreakReminderIntervalMinutes = 25,
        BreakReminderHoldDuringCalls = false, BreakReminderLimitToHours = true,
        BreakReminderFromLocal = "09:30", BreakReminderToLocal = "17:45",
        BreakReminderStyle = BreakReminderStyles.Notification, BreakReminderSound = true, BreakFocusSeconds = 45,
        StandUpReminderEnabled = true, StandUpIntervalMinutes = 90,
        BreakHistoryEnabled = true, FollowScheduleTheme = true,
    };

    [Fact]
    public void Opening_the_pages_does_not_tint_or_dim_the_screens()
    {
        var overlay = new Overlay();
        using SettingsSession session = Session(new AppSettings(), overlay);
        using var main = new MainViewModel(session, new TodayViewModel(new FakeAppControl()));

        Assert.Equal(0, overlay.Calls);
    }

    [Fact]
    public void Every_saved_reminder_option_is_shown_on_its_page()
    {
        using SettingsSession session = Session(FullySetUp());
        using BreaksViewModel breaks = Breaks(session);

        Assert.True(breaks.RemindersOn);
        Assert.Equal(25, breaks.IntervalMinutes);
        Assert.False(breaks.HoldDuringCalls);
        Assert.True(breaks.LimitToHours);
        Assert.Equal("09:30", breaks.From);
        Assert.Equal("17:45", breaks.To);
        Assert.Equal(BreakReminderStyles.Notification, breaks.Style);
        Assert.True(breaks.Sound);
        Assert.Equal(45, breaks.FocusSeconds);
        Assert.Equal("45 seconds", breaks.FocusLabel);
        Assert.True(breaks.StandUpEnabled);
        Assert.Equal(90, breaks.StandUpMinutes);
        Assert.Contains("90", breaks.StandUpLabel, StringComparison.Ordinal);
        Assert.True(breaks.HistoryEnabled);
        Assert.True(new ScheduleViewModel(session).SyncWindowsTheme);
    }

    [Fact]
    public void Saving_keeps_every_option_unchanged_and_the_result_is_valid()
    {
        AppSettings live = FullySetUp();
        using SettingsSession session = Session(live);

        Assert.True(session.TrySave(out string error), error);

        Assert.False(live.BreakReminderHoldDuringCalls);
        Assert.True(live.BreakReminderLimitToHours);
        Assert.Equal("09:30", live.BreakReminderFromLocal);
        Assert.Equal("17:45", live.BreakReminderToLocal);
        Assert.Equal(BreakReminderStyles.Notification, live.BreakReminderStyle);
        Assert.True(live.BreakReminderSound);
        Assert.Equal(45, live.BreakFocusSeconds);
        Assert.True(live.StandUpReminderEnabled);
        Assert.Equal(90, live.StandUpIntervalMinutes);
        Assert.True(live.BreakHistoryEnabled);
        Assert.True(live.FollowScheduleTheme);
        Assert.True(AppSettingsValidator.TryValidate(live, out string why), why);
    }

    [Fact]
    public void A_bad_reminder_time_is_refused_only_while_the_hours_option_is_on()
    {
        AppSettings live = FullySetUp();
        using SettingsSession session = Session(live);
        using BreaksViewModel breaks = Breaks(session);
        breaks.From = "soon";

        Assert.False(session.TrySave(out string error));
        Assert.Contains("HH:mm", error, StringComparison.Ordinal);

        breaks.LimitToHours = false;
        Assert.True(session.TrySave(out error), error);
        Assert.Equal("09:30", live.BreakReminderFromLocal);
    }

    [Fact]
    public void The_comfort_plan_to_start_each_day_with_is_shown_saved_and_can_be_none()
    {
        var live = new AppSettings { DefaultComfortPlan = "Reading" };
        using SettingsSession session = Session(live);
        var general = new GeneralViewModel(session, GeneralSources.None);

        Assert.Equal("Reading", general.DefaultComfortPlan);
        Assert.Contains(general.DefaultPlanOptions, option => option.Value.Length == 0);

        general.DefaultComfortPlan = "";
        Assert.True(session.TrySave(out string error), error);
        Assert.Equal("", live.DefaultComfortPlan);
    }

    [Theory]
    [InlineData("BreaksPage", "RemindersOn")]
    [InlineData("BreaksPage", "HoldDuringCalls")]
    [InlineData("BreaksPage", "FocusSeconds")]
    [InlineData("BreaksPage", "StandUpEnabled")]
    [InlineData("BreaksPage", "HistoryEnabled")]
    [InlineData("BreaksPage", "ExportCommand")]
    [InlineData("ScreensPage", "RestoreInFullscreen")]
    [InlineData("ScreensPage", "OverlayOnlyOnCompatibility")]
    [InlineData("ScreensPage", "HideFromCapture")]
    [InlineData("SchedulePage", "UseSunTimes")]
    [InlineData("SchedulePage", "UseFixedTimes")]
    [InlineData("SchedulePage", "FixedSunrise")]
    [InlineData("SchedulePage", "FixedSunset")]
    [InlineData("SchedulePage", "FixedTimesWarning")]
    [InlineData("SchedulePage", "Bedtime")]
    [InlineData("SchedulePage", "WakeTime")]
    [InlineData("SchedulePage", "BedtimeWarning")]
    [InlineData("LocationPicker", "ShowLocationBanner")]
    [InlineData("LocationPicker", "ConfirmLondonCommand")]
    [InlineData("SchedulePage", "SyncWindowsTheme")]
    [InlineData("HistoryPage", "HistoryEnabled")]
    [InlineData("HistoryPage", "PromptForRating")]
    [InlineData("HistoryPage", "ClearCommand")]
    [InlineData("HistoryPage", "ExportCommand")]
    [InlineData("GeneralPage", "DefaultComfortPlan")]
    [InlineData("GeneralPage", "CheckForUpdates")]
    [InlineData("GeneralPage", "IncludePreReleases")]
    [InlineData("GeneralPage", "ImportCommand")]
    [InlineData("GeneralPage", "StartWithWindows")]
    public void Each_control_lives_on_the_page_where_it_belongs(string page, string binding)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
            directory = directory.Parent;
        XDocument markup = XDocument.Load(Path.Combine(directory!.FullName, "src", "MonitorWellness", "Views", page == "LocationPicker" ? "Controls" : "Pages", page + ".xaml"));

        Assert.Contains(markup.Descendants().Attributes(), attribute =>
            System.Text.RegularExpressions.Regex.IsMatch(attribute.Value, @"^\{Binding (Path=)?" + binding + @"\b"));
    }
}
