using MonitorWellness.Core;
using MonitorWellness.Services;

namespace MonitorWellness.Tests;

public class AppControlTests
{
    private sealed class MemoryComfortStore : IComfortPlanStore
    {
        private ComfortPlanState? _state;
        public ComfortPlanState? Load() => _state;
        public void Save(ComfortPlanState state) => _state = state;
    }

    private sealed class Harness
    {
        public int Restores;
        public int PreviewsEnded;
        public readonly AppControl Control;

        public Harness()
        {
            var settings = new AppSettings();
            var overrides = new ScheduleOverrideState();
            var pause = new PauseService(overrides, () => DateTime.UtcNow);
            var migraine = new MigraineModeController(
                new FakeColorTemperatureTarget(), new FakeOverlayTarget(), settings,
                () => (6500, new Dictionary<string, double>(), System.Windows.Media.Colors.Black));
            var comfort = new ComfortPlanCoordinator(
                overrides, new MemoryComfortStore(), () => null, () => DateOnly.FromDateTime(DateTime.Today));
            Control = new AppControl(pause, migraine, comfort, () => null, () => "status",
                new AppControlActions(
                    ToggleMigraine: migraine.Toggle,
                    EmergencyRestore: () => Restores++,
                    Pause: pause.Pause,
                    Resume: pause.Resume,
                    ScheduleTick: () => { },
                    FocusBreak: () => { },
                    EndPreview: () => PreviewsEnded++));
        }
    }

    [Fact]
    public void PausingOrChoosingAPlanEndsAPreviewSoItShows()
    {
        var h = new Harness();

        h.Control.Pause(TimeSpan.FromMinutes(5));
        h.Control.SelectComfortPlan("Missing");
        h.Control.ReturnToSavedSchedule();

        Assert.Equal(3, h.PreviewsEnded);
    }

    [Fact]
    public void PauseRaisesChangedAndSnapshotSaysPaused()
    {
        var h = new Harness();
        int changes = 0;
        h.Control.Changed += () => changes++;

        h.Control.Pause(TimeSpan.FromMinutes(30));

        Assert.True(h.Control.Snapshot().Paused);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void ResumeClearsPause()
    {
        var h = new Harness();
        h.Control.Pause(TimeSpan.FromMinutes(30));

        h.Control.Resume();

        Assert.False(h.Control.Snapshot().Paused);
    }

    [Fact]
    public void ActivateMildIsReportedMild()
    {
        var h = new Harness();
        int changes = 0;
        h.Control.Changed += () => changes++;

        h.Control.ActivateMigraine(mild: true);

        AppSnapshot snapshot = h.Control.Snapshot();
        Assert.True(snapshot.MigraineActive);
        Assert.True(snapshot.MigraineMild);
        Assert.True(changes > 0);
    }

    [Fact]
    public void SelectingAComfortPlanRaisesChanged()
    {
        var h = new Harness();
        int changes = 0;
        h.Control.Changed += () => changes++;

        h.Control.SelectComfortPlan(SensoryComfortPlans.Reading);

        Assert.Equal(SensoryComfortPlans.Reading, h.Control.Snapshot().ComfortPlan);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void SnoozeOptionsAre30MinutesOneHourAndUntilMorning()
    {
        var options = new Harness().Control.SnoozeOptions;

        Assert.Equal(["30 minutes", "1 hour", "Until morning (8:00)"], options.Select(o => o.Label));
        Assert.Equal(TimeSpan.FromMinutes(30), options[0].Duration());
        Assert.Equal(TimeSpan.FromHours(1), options[1].Duration());
        Assert.True(options[2].Duration() > TimeSpan.Zero);
    }

    [Fact]
    public void EmergencyRestoreWorksWithNoWindowOpen()
    {
        var h = new Harness();

        h.Control.EmergencyRestore();

        Assert.Equal(1, h.Restores);
    }

    [Theory]
    [InlineData(-60, true)]
    [InlineData(300, true)]
    [InlineData(360, false)]
    public void BreakNearOrDueIsTrueAtFiveMinutesAndFalseAtSix(int secondsLeft, bool expected) =>
        Assert.Equal(expected, AppControl.IsNearOrDue(TimeSpan.FromSeconds(secondsLeft)));

    [Fact]
    public void NoCountdownMeansNoBreakIsNear() => Assert.False(AppControl.IsNearOrDue(null));
}
