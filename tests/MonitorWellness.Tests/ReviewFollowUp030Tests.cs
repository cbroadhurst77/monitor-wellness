using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

/// <summary>Regressions found in review of the 0.3.0 main window.</summary>
[Collection("AppDataStores")] // saves write the (redirected) settings file
public class ReviewFollowUp030Tests
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames { get; } = ["D1"];
        public void Apply(IReadOnlyDictionary<string, (Color, double)> opacityByDevice) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, Color dimColor) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private sealed class BrokenWindow : IMainWindow
    {
        public bool Broken;
        public bool HasUnsavedChanges => false;
        public bool AllowClose = true;
        public bool ConfirmClose() => AllowClose;
#pragma warning disable CS0067
        public event EventHandler? Closed;
#pragma warning restore CS0067
        public void Show() { if (Broken) throw new InvalidOperationException("no window"); }
        public void Activate() { }
        public void ShowPage(AppPage page) { }
        public void AddRule(string processName) { }
    }

    private readonly AppSettings _live = new();

    private SettingsSession Open() => new(_live, new Gamma(), new Overlay(), () => { });

    [Fact]
    public void EndingAPreviewPutsMigraineModeBackOnScreen()
    {
        var overrides = new ScheduleOverrideState();
        var screen = new FakeOverlayTarget();
        var migraine = new MigraineModeController(
            new FakeColorTemperatureTarget(), screen, _live,
            () => (6500, new Dictionary<string, double>(), Color.FromArgb(0, 0, 0, 0)));
        int ticks = 0;
        using var session = new SettingsSession(_live, new Gamma(), new Overlay(), () => { })
        {
            PreviewActiveChanged = active => PreviewHandover.Changed(active, overrides, migraine, () => ticks++),
        };
        migraine.Activate();
        session.Preview(5000, 0.8);
        int applied = screen.Calls.Count;

        session.EndPreview();

        Assert.True(screen.Calls.Count > applied);
        Assert.False(overrides.SettingsPreviewActive);
        Assert.Equal(0, ticks);
    }

    [Theory]
    [InlineData("Save", true, 5000)]
    [InlineData("Discard", true, 6500)]
    [InlineData("Cancel", false, 6500)]
    public void ClosingWithUnsavedEditsAsksFirst(string answer, bool closes, int savedKelvin)
    {
        _live.DayKelvin = 6500;
        var session = Open();
        using var model = new MainViewModel(session, new TodayViewModel(new FakeAppControl()));
        session.Draft.DayKelvin = 5000;
        int asked = 0;

        bool result = model.ConfirmClose(() => { asked++; return Enum.Parse<UnsavedChoice>(answer); });

        Assert.Equal(1, asked);
        Assert.Equal(closes, result);
        Assert.Equal(savedKelvin, _live.DayKelvin);
    }

    [Fact]
    public void ClosingStaysOpenWhenTheSaveFails()
    {
        var session = Open();
        using var model = new MainViewModel(session, new TodayViewModel(new FakeAppControl()));
        session.Draft.Latitude = 999;

        Assert.False(model.ConfirmClose(() => UnsavedChoice.Save));
    }

    [Fact]
    public void ExitingAsksTheOpenWindow()
    {
        var window = new BrokenWindow { AllowClose = false };
        var windows = new WindowCoordinator(() => window, () => { });
        Assert.True(windows.ConfirmExit());

        windows.OpenMain();

        Assert.False(windows.ConfirmExit());
    }

    [Fact]
    public void ASnoozeCanBeCancelledFromTheFlyoutAndTheBreaksPage()
    {
        var control = new FakeAppControl();
        control.State = control.State with { BreakSnoozed = true };
        using var flyout = new FlyoutViewModel(control, null, () => { }, () => { }, () => { });
        using var breaks = new BreaksViewModel(Open(), control, () => null);

        Assert.True(flyout.BreakSnoozed);
        Assert.True(flyout.ShowBreak);
        Assert.True(breaks.IsSnoozed);
        flyout.ResumeBreaksCommand.Execute(null);
        breaks.ResumeCommand.Execute(null);
        Assert.Equal(2, control.Calls.Count(call => call == "ResumeBreakReminders"));
    }

    [Fact]
    public void TheFlyoutAddsARuleForTheForegroundApp()
    {
        int added = 0;
        using var flyout = new FlyoutViewModel(new FakeAppControl(), null, () => { }, () => { }, () => added++);

        flyout.AddRuleCommand.Execute(null);

        Assert.Equal(1, added);
    }

    [Fact]
    public void ATidyUpDoesNotCountAsAnEdit()
    {
        using var session = Open();
        session.Normalize(settings => settings.NightKelvin = 3000);
        _live.DayKelvin = 5100;

        session.SyncWithLive();

        Assert.Equal(5100, session.Draft.DayKelvin);
    }

    [Fact]
    public void SaveKeepsSettingsChangedElsewhereThatTheDraftDidNotEdit()
    {
        using var session = Open();
        session.Draft.DayKelvin = 5000;
        _live.PromptForMigraineRating = false;
        _live.BreakReminderEnabled = true;

        Assert.True(session.TrySave(out string error), error);

        Assert.Equal(5000, _live.DayKelvin);
        Assert.False(_live.PromptForMigraineRating);
        Assert.True(_live.BreakReminderEnabled);
    }

    [Fact]
    public void ScheduleBoxesFollowALocationChangedElsewhere()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session);
        _live.Latitude = 12.5;
        _live.Longitude = 45.25;

        session.SyncWithLive();
        model.Refresh();

        Assert.Contains("12.5", model.Latitude);
        Assert.Contains("45.25", model.Longitude);
    }

    [Fact]
    public void AWindowThatFailsToShowDoesNotBlockLaterOpens()
    {
        var made = new List<BrokenWindow>();
        var windows = new WindowCoordinator(
            () => { var w = new BrokenWindow { Broken = made.Count == 0 }; made.Add(w); return w; },
            () => { });
        Assert.Throws<InvalidOperationException>(() => windows.OpenMain());

        windows.OpenMain();

        Assert.Equal(2, made.Count);
    }
}
