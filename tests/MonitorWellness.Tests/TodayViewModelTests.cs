using MonitorWellness.Core;
using MonitorWellness.ViewModels;

namespace MonitorWellness.Tests;

public class TodayViewModelTests
{
    private readonly FakeAppControl _control = new();

    [Fact]
    public void TodayShowsTheSavedDay()
    {
        var settings = new AppSettings { DayKelvin = 6500 };
        using var today = new TodayViewModel(_control, () => settings);
        Assert.NotEmpty(today.DayHandles);
        Assert.Contains(today.DaySamples, s => s.Kelvin == 6500);

        settings.DayKelvin = 5000;
        _control.RaiseChanged();

        Assert.DoesNotContain(today.DaySamples, s => s.Kelvin == 6500);
    }

    [Fact]
    public void TodayShowsStatusAndUpdatesOnChanged()
    {
        using var today = new TodayViewModel(_control);
        Assert.Equal("Normal schedule", today.StatusText);
        var changed = new List<string?>();
        today.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _control.State = _control.State with { StatusText = "Paused" };
        _control.RaiseChanged();

        Assert.Equal("Paused", today.StatusText);
        Assert.Contains(nameof(TodayViewModel.StatusText), changed);
    }

    [Fact]
    public void DisposedTodayStopsFollowingTheApp()
    {
        var today = new TodayViewModel(_control);
        today.Dispose();

        _control.State = _control.State with { StatusText = "Paused" };
        _control.RaiseChanged();

        Assert.Equal("Normal schedule", today.StatusText);
    }

    [Fact]
    public void PauseCommandsAre30Min1h2hUntilTomorrow()
    {
        using var today = new TodayViewModel(_control);

        Assert.Equal(["30 minutes", "1 hour", "2 hours", "Until tomorrow"], today.PauseOptions.Select(o => o.Label));
        foreach (var option in today.PauseOptions)
            option.Command.Execute(null);

        Assert.Equal(["Pause:30", "Pause:60", "Pause:120", "PauseUntilTomorrow"], _control.Calls);
    }

    [Fact]
    public void ResumeIsEnabledOnlyWhenPaused()
    {
        using var today = new TodayViewModel(_control);
        Assert.False(today.ResumeCommand.CanExecute(null));

        _control.State = _control.State with { Paused = true };
        _control.RaiseChanged();

        Assert.True(today.ResumeCommand.CanExecute(null));
        today.ResumeCommand.Execute(null);
        Assert.Equal(["Resume"], _control.Calls);
    }

    [Fact]
    public void ComfortPlansAreNamedInPlainWords()
    {
        using var today = new TodayViewModel(_control);

        Assert.Equal(["Balanced", "Reading", "Colour-critical", "Early sensitivity", "Recovery"], today.ComfortPlans.Select(p => p.Label));
        Assert.All(today.ComfortPlans, p => Assert.NotEmpty(p.Detail));
    }

    [Fact]
    public void ComfortPlansAreFivePlusReturnToSaved()
    {
        using var today = new TodayViewModel(_control);

        Assert.Equal(
            [SensoryComfortPlans.Balanced, SensoryComfortPlans.Reading, SensoryComfortPlans.ColourCritical,
                SensoryComfortPlans.EarlySensitivity, SensoryComfortPlans.Recovery],
            today.ComfortPlans.Select(p => p.Name));
        Assert.False(today.ReturnToSavedCommand.CanExecute(null));

        today.ComfortPlans[1].Command.Execute(null);
        _control.State = _control.State with { ComfortPlan = SensoryComfortPlans.Reading };
        _control.RaiseChanged();

        Assert.Equal(SensoryComfortPlans.Reading, Assert.Single(today.ComfortPlans, p => p.IsCurrent).Name);
        Assert.True(today.ReturnToSavedCommand.CanExecute(null));
        today.ReturnToSavedCommand.Execute(null);
        Assert.Equal([$"SelectComfortPlan:{SensoryComfortPlans.Reading}", "ReturnToSavedSchedule"], _control.Calls);
    }
}
