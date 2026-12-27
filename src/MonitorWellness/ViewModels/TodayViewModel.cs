using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

internal sealed record PauseOption(string Label, ICommand Command);

internal sealed class ComfortPlanOption(string name, string label, string detail, ICommand command) : ObservableObject
{
    private bool _isCurrent;

    public string Name { get; } = name;
    public string Label { get; } = label;
    public string Detail { get; } = detail;
    public ICommand Command { get; } = command;

    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }
}

/// <summary>What the screens are doing now, and the things a person changes most: pause and comfort plan.</summary>
internal sealed class TodayViewModel : ObservableObject, IDisposable
{
    private readonly IAppControl _control;
    private readonly Func<AppSettings>? _settings;
    private AppSnapshot _snapshot;

    public TodayViewModel(IAppControl control, Func<AppSettings>? settings = null)
    {
        _control = control;
        _settings = settings;
        _snapshot = control.Snapshot();

        PauseOptions =
        [
            Pause(Strings.Pause30Minutes, TimeSpan.FromMinutes(30)),
            Pause(Strings.Pause1Hour, TimeSpan.FromHours(1)),
            Pause(Strings.Pause2Hours, TimeSpan.FromHours(2)),
            new PauseOption(Strings.PauseUntilTomorrow, new RelayCommand(control.PauseUntilTomorrow)),
        ];
        ResumeCommand = new RelayCommand(control.Resume, () => _snapshot.Paused);
        ReturnToSavedCommand = new RelayCommand(control.ReturnToSavedSchedule, () => _snapshot.ComfortPlan is not null);
        ComfortPlans =
        [
            Plan(SensoryComfortPlans.Balanced, Strings.PlanBalanced, Strings.PlanBalancedDetail),
            Plan(SensoryComfortPlans.Reading, Strings.PlanReading, Strings.PlanReadingDetail),
            Plan(SensoryComfortPlans.ColourCritical, Strings.PlanColourCritical, Strings.PlanColourCriticalDetail),
            Plan(SensoryComfortPlans.EarlySensitivity, Strings.PlanEarlySensitivity, Strings.PlanEarlySensitivityDetail),
            Plan(SensoryComfortPlans.Recovery, Strings.PlanRecovery, Strings.PlanRecoveryDetail),
        ];

        Refresh();
        control.Changed += Refresh;
    }

    public string StatusText => _snapshot.StatusText;
    /// <summary>The app actions, for the other pages of the same window.</summary>
    public IAppControl Control => _control;

    public string BreakStatus => _snapshot.BreakStatus;
    public bool IsPaused => _snapshot.Paused;

    /// <summary>The saved day, not a preview or a comfort plan's override.</summary>
    public IReadOnlyList<DaySample> DaySamples { get; private set; } = [];
    public IReadOnlyList<DayHandle> DayHandles { get; private set; } = [];

    public IReadOnlyList<PauseOption> PauseOptions { get; }
    public IReadOnlyList<ComfortPlanOption> ComfortPlans { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand ReturnToSavedCommand { get; }

    public void Refresh()
    {
        _snapshot = _control.Snapshot();
        foreach (ComfortPlanOption plan in ComfortPlans)
            plan.IsCurrent = plan.Name == _snapshot.ComfortPlan;
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(BreakStatus));
        OnPropertyChanged(nameof(IsPaused));
        if (_settings is not null)
        {
            DateTime today = DateTime.Today;
            DaySamples = DayPlan.Sample(_settings(), today);
            DayHandles = DayPlan.Handles(_settings(), today);
            OnPropertyChanged(nameof(DaySamples));
            OnPropertyChanged(nameof(DayHandles));
        }
        ResumeCommand.NotifyCanExecuteChanged();
        ReturnToSavedCommand.NotifyCanExecuteChanged();
    }

    public void Dispose() => _control.Changed -= Refresh;

    private PauseOption Pause(string label, TimeSpan duration) => new(label, new RelayCommand(() => _control.Pause(duration)));

    private ComfortPlanOption Plan(string name, string label, string detail) =>
        new(name, label, detail, new RelayCommand(() => _control.SelectComfortPlan(name)));
}
