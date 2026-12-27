using MonitorWellness.Services;

namespace MonitorWellness.Tests;

/// <summary>Records what a view model asked the app to do.</summary>
internal sealed class FakeAppControl : IAppControl
{
    public List<string> Calls { get; } = new();

    public AppSnapshot State { get; set; } = new("Normal schedule", false, false, false, null, "Break reminders are off", false);

    public event Action? Changed;

    public void RaiseChanged() => Changed?.Invoke();

    public AppSnapshot Snapshot() => State;
    public void ToggleMigraine() => Calls.Add("ToggleMigraine");
    public void ActivateMigraine(bool mild) => Calls.Add($"ActivateMigraine:{(mild ? "mild" : "full")}");
    public void DeactivateMigraine() => Calls.Add("DeactivateMigraine");
    public void EmergencyRestore() => Calls.Add("EmergencyRestore");
    public void Pause(TimeSpan duration) => Calls.Add($"Pause:{duration.TotalMinutes:0}");
    public void PauseUntilTomorrow() => Calls.Add("PauseUntilTomorrow");
    public void Resume() => Calls.Add("Resume");
    public void SelectComfortPlan(string plan) => Calls.Add($"SelectComfortPlan:{plan}");
    public void ReturnToSavedSchedule() => Calls.Add("ReturnToSavedSchedule");
    public void StartFocusBreak() => Calls.Add("StartFocusBreak");
    public void TestBreakReminder() => Calls.Add("TestBreakReminder");

    public IReadOnlyList<SnoozeOption> SnoozeOptions { get; } =
    [
        new("30 minutes", () => TimeSpan.FromMinutes(30)),
        new("1 hour", () => TimeSpan.FromHours(1)),
    ];

    public void ResumeBreakReminders() => Calls.Add("ResumeBreakReminders");
    public void Snooze(TimeSpan duration) => Calls.Add($"Snooze:{duration.TotalMinutes:0}");
}
