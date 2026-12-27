using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

internal sealed record SnoozeChoice(string Label, RelayCommand Command);

/// <summary>The tray flyout: the few actions someone needs without opening the window.</summary>
internal sealed class FlyoutViewModel : ObservableObject, IDisposable
{
    private readonly IAppControl _control;
    private AppSnapshot _snapshot;

    public FlyoutViewModel(IAppControl control, Func<AppSettings>? settings, Action openMain, Action exit, Action addForegroundRule)
    {
        _control = control;
        // Status, day strip, pause and resume are the Today page's, so the two cannot drift apart.
        Today = new TodayViewModel(control, settings);
        _snapshot = control.Snapshot();
        MigraineCommand = new RelayCommand(control.ToggleMigraine);
        RestoreCommand = new RelayCommand(control.EmergencyRestore);
        OpenCommand = new RelayCommand(openMain);
        ExitCommand = new RelayCommand(exit);
        AddRuleCommand = new RelayCommand(addForegroundRule);
        ResumeBreaksCommand = new RelayCommand(control.ResumeBreakReminders);
        SnoozeOptions = control.SnoozeOptions
            .Select(option => new SnoozeChoice(option.Label, new RelayCommand(() => control.Snooze(option.Duration()))))
            .ToList();
        control.Changed += Refresh;
    }

    public TodayViewModel Today { get; }
    public string MigraineLabel => _snapshot.MigraineActive ? Strings.MigraineTurnOff : Strings.FlyoutMigraineOn;
    public bool ShowBreak => _snapshot.BreakNearOrDue || _snapshot.BreakSnoozed;
    public IReadOnlyList<SnoozeChoice> SnoozeOptions { get; }
    public RelayCommand MigraineCommand { get; }
    public RelayCommand RestoreCommand { get; }
    public RelayCommand OpenCommand { get; }
    public RelayCommand ExitCommand { get; }
    public RelayCommand AddRuleCommand { get; }
    public RelayCommand ResumeBreaksCommand { get; }
    public bool BreakSnoozed => _snapshot.BreakSnoozed;

    public void Dispose()
    {
        _control.Changed -= Refresh;
        Today.Dispose();
    }

    private void Refresh()
    {
        _snapshot = _control.Snapshot();
        OnPropertyChanged(nameof(MigraineLabel));
        OnPropertyChanged(nameof(ShowBreak));
        OnPropertyChanged(nameof(BreakSnoozed));
    }
}
