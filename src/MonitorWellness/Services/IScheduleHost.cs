using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>What one schedule tick reads or does, so the order of those steps can be tested without the app.</summary>
internal interface IScheduleHost
{
    ScheduleOverrideState Overrides { get; }

    void ReassertOverlay();

    void CheckMigraineAutoRevert();

    bool ExpirePauseIfDue();

    ScheduleDecisionInputs GatherInputs();

    void ActivateFullscreenGuard();

    void ActivateNativeDisplayRule(ApplicationComfortRule rule);

    void ApplySchedule(SensoryComfortSchedule? scheduleOverride);
}
