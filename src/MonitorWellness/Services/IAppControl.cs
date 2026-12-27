namespace MonitorWellness.Services;

/// <summary>What the windows show about the app right now.</summary>
internal sealed record AppSnapshot(
    string StatusText,
    bool MigraineActive,
    bool MigraineMild,
    bool Paused,
    string? ComfortPlan,
    string BreakStatus,
    bool BreakNearOrDue,
    bool BreakSnoozed = false);

internal sealed record SnoozeOption(string Label, Func<TimeSpan> Duration);

/// <summary>The live actions the tray menu and the windows share, so each has one implementation.</summary>
internal interface IAppControl
{
    event Action? Changed;

    AppSnapshot Snapshot();

    void ToggleMigraine();
    void ActivateMigraine(bool mild);
    void DeactivateMigraine();
    void EmergencyRestore();
    void Pause(TimeSpan duration);
    void PauseUntilTomorrow();
    void Resume();
    void SelectComfortPlan(string plan);
    void ReturnToSavedSchedule();
    void StartFocusBreak();
    void TestBreakReminder();
    IReadOnlyList<SnoozeOption> SnoozeOptions { get; }
    void ResumeBreakReminders();
    void Snooze(TimeSpan duration);
}
