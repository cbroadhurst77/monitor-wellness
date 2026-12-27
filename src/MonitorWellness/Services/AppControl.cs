using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>The actions that need more than one service, supplied by the app.</summary>
internal sealed record AppControlActions(
    Action ToggleMigraine,
    Action EmergencyRestore,
    Action<TimeSpan> Pause,
    Action Resume,
    Action ScheduleTick,
    Action FocusBreak,
    Action EndPreview);

internal sealed class AppControl : IAppControl
{
    private static readonly TimeSpan NearBreak = TimeSpan.FromMinutes(5);

    private readonly PauseService _pause;
    private readonly MigraineModeController _migraine;
    private readonly ComfortPlanCoordinator _comfort;
    private readonly Func<BreakReminderService?> _breaks;
    private readonly Func<string> _statusText;
    private readonly AppControlActions _actions;

    public AppControl(
        PauseService pause,
        MigraineModeController migraine,
        ComfortPlanCoordinator comfort,
        Func<BreakReminderService?> breaks,
        Func<string> statusText,
        AppControlActions actions)
    {
        _pause = pause;
        _migraine = migraine;
        _comfort = comfort;
        _breaks = breaks;
        _statusText = statusText;
        _actions = actions;
        _pause.Changed += RaiseChanged;
        _migraine.StateChanged += RaiseChanged;
    }

    public event Action? Changed;

    public AppSnapshot Snapshot()
    {
        BreakReminderService? breaks = _breaks();
        return new AppSnapshot(
            _statusText(),
            _migraine.IsActive,
            _migraine.IsActive && _migraine.IsMild,
            _pause.IsPaused,
            _comfort.Current,
            breaks?.DescribeStatus() ?? "",
            IsNearOrDue(breaks?.TimeUntilNextReminder),
            breaks?.IsSnoozed ?? false);
    }

    /// <summary>True when the next reminder is within five minutes or overdue; null means no reminder is coming.</summary>
    internal static bool IsNearOrDue(TimeSpan? untilNext) => untilNext <= NearBreak;

    public void ToggleMigraine() => _actions.ToggleMigraine();

    public void ActivateMigraine(bool mild) => _migraine.Activate(mild: mild);

    public void DeactivateMigraine() => _migraine.Deactivate();

    public void EmergencyRestore()
    {
        _actions.EmergencyRestore();
        RaiseChanged(); // the comfort plan is cleared too
    }

    public void Pause(TimeSpan duration)
    {
        _actions.EndPreview(); // otherwise the preview hides the pause
        _actions.Pause(duration);
    }

    public void PauseUntilTomorrow() =>
        Pause(SchedulePause.ComputeUntilTomorrowLocal(DateTime.Now) - DateTime.Now);

    public void Resume() => _actions.Resume();

    public void SelectComfortPlan(string plan)
    {
        _actions.EndPreview();
        if (_comfort.Select(plan))
            AfterComfortPlanChanged();
    }

    public void ReturnToSavedSchedule()
    {
        _actions.EndPreview();
        if (_comfort.ReturnToSavedSchedule())
            AfterComfortPlanChanged();
    }

    public void StartFocusBreak() => _actions.FocusBreak();

    public void TestBreakReminder() => _breaks()?.ShowTestReminder();

    public IReadOnlyList<SnoozeOption> SnoozeOptions => BreakReminderService.SnoozeOptions;

    public void ResumeBreakReminders()
    {
        _breaks()?.Resume();
        RaiseChanged();
    }

    public void Snooze(TimeSpan duration)
    {
        _breaks()?.Snooze(duration);
        RaiseChanged();
    }

    private void AfterComfortPlanChanged()
    {
        _actions.ScheduleTick();
        RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke();
}
