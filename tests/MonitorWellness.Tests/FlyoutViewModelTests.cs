using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Xunit;

namespace MonitorWellness.Tests;

public class FlyoutViewModelTests
{
    private readonly FakeAppControl _control = new();
    private int _opened;
    private int _exited;

    private FlyoutViewModel Create() => new(_control, null, () => _opened++, () => _exited++, () => { });

    private void SetState(bool migraine = false, bool breakNear = false) =>
        _control.State = _control.State with { MigraineActive = migraine, BreakNearOrDue = breakNear };

    [Fact]
    public void MigraineButtonUsesSavedLevel()
    {
        using FlyoutViewModel model = Create();

        Assert.Equal(Strings.FlyoutMigraineOn, model.MigraineLabel);
        model.MigraineCommand.Execute(null);

        // Toggle is the action that reads the saved level; the full/mild calls would override it.
        Assert.Equal(["ToggleMigraine"], _control.Calls);
    }

    [Fact]
    public void MigraineButtonReadsTurnOffWhenActive()
    {
        using FlyoutViewModel model = Create();

        SetState(migraine: true);
        _control.RaiseChanged();

        Assert.Equal(Strings.MigraineTurnOff, model.MigraineLabel);
    }

    [Fact]
    public void SnoozeShownOnlyWhenBreakNearOrDue()
    {
        using FlyoutViewModel model = Create();
        Assert.False(model.ShowBreak);

        SetState(breakNear: true);
        _control.RaiseChanged();

        Assert.True(model.ShowBreak);
        model.SnoozeOptions[0].Command.Execute(null);
        Assert.Equal(["Snooze:30"], _control.Calls);
    }

    [Fact]
    public void PauseOffersSameFourDurations()
    {
        using FlyoutViewModel model = Create();

        foreach (PauseOption option in model.Today.PauseOptions)
            option.Command.Execute(null);

        Assert.Equal(["Pause:30", "Pause:60", "Pause:120", "PauseUntilTomorrow"], _control.Calls);
    }

    [Fact]
    public void RestoreOpenAndExitReachTheirActions()
    {
        using FlyoutViewModel model = Create();

        model.RestoreCommand.Execute(null);
        model.OpenCommand.Execute(null);
        model.ExitCommand.Execute(null);

        Assert.Equal(["EmergencyRestore"], _control.Calls);
        Assert.Equal((1, 1), (_opened, _exited));
    }
}
