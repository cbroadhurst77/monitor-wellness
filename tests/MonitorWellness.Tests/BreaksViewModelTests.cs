using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")]
public sealed class BreaksViewModelTests : IDisposable
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers => [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames => [];
        public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> targets) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightness, Color color) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly FakeAppControl _control = new();
    private readonly SettingsSession _session;
    private readonly BreaksViewModel _model;

    public BreaksViewModelTests()
    {
        _session = new SettingsSession(new AppSettings(), new Gamma(), new Overlay(), () => { });
        _model = new BreaksViewModel(_session, _control, () => null);
    }

    public void Dispose()
    {
        _model.Dispose();
        _session.Dispose();
    }

    [Fact]
    public void BreakDependentsDisabledWhenRemindersOff()
    {
        _model.LimitToHours = true;
        _model.StandUpEnabled = true;

        Assert.False(_model.CanEditDetails);
        Assert.False(_model.CanEditHours);
        Assert.False(_model.CanEditStandUpInterval);

        _model.RemindersOn = true;

        Assert.True(_model.CanEditDetails);
        Assert.True(_model.CanEditHours);
        Assert.True(_model.CanEditStandUpInterval);
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(99, 60)]
    public void IntervalRange5To60(int typed, int kept)
    {
        _model.IntervalMinutes = typed;

        Assert.Equal(kept, _session.Draft.BreakReminderIntervalMinutes);
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(999, 120)]
    public void FocusRange10To120(int typed, int kept)
    {
        _model.FocusSeconds = typed;

        Assert.Equal(kept, _session.Draft.BreakFocusSeconds);
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(999, 180)]
    public void StandUpRange30To180(int typed, int kept)
    {
        _model.StandUpMinutes = typed;

        Assert.Equal(kept, _session.Draft.StandUpIntervalMinutes);
    }

    [Fact]
    public void SnoozeCommandsMatchControlOptions()
    {
        Assert.Equal(_control.SnoozeOptions.Select(o => o.Label), _model.Snoozes.Select(s => s.Label));

        _model.Snoozes[0].Command.Execute(null);

        Assert.Contains("Snooze:30", _control.Calls);
    }

    [Fact]
    public void BreakActionsFromTheMenuCallControl()
    {
        _model.StartFocusBreakCommand.Execute(null);
        _model.TestReminderCommand.Execute(null);

        Assert.Equal(["StartFocusBreak", "TestBreakReminder"], _control.Calls);
    }
}
