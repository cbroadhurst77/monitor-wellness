using MonitorWellness.Core;

namespace MonitorWellness.Services;

internal sealed class ScheduleRunner(IScheduleHost host)
{
    public void Tick()
    {
        host.ReassertOverlay();
        host.CheckMigraineAutoRevert();

        if (host.ExpirePauseIfDue())
        {
            return;
        }

        ScheduleDecision decision = SchedulePolicy.Decide(host.GatherInputs());

        // Migraine mode, a live settings preview, or an explicit pause owns the gamma ramp + overlay right now.
        if (decision.Action == ScheduleActionKind.Skip)
        {
            return;
        }

        ScheduleOverrideState overrides = host.Overrides;

        if (decision.Action == ScheduleActionKind.FullscreenGuard)
        {
            overrides.ActiveComfortPlanRuleDescription = null;
            host.ActivateFullscreenGuard();
            return;
        }

        if (overrides.FullscreenPresentationGuardActive)
        {
            DebugLog.Write("Fullscreen presentation guard ended; resuming the selected schedule or application rule.");
            overrides.FullscreenPresentationGuardActive = false;
        }

        if (decision.Action == ScheduleActionKind.NativeDisplayRule)
        {
            overrides.ActiveComfortPlanRuleDescription = null;
            host.ActivateNativeDisplayRule(decision.NativeDisplayRule!);
            return;
        }

        if (overrides.ActiveNativeDisplayRuleProcessName is not null)
        {
            DebugLog.Write($"Application comfort rule ended for {overrides.ActiveNativeDisplayRuleProcessName}; resuming the schedule.");
            overrides.ActiveNativeDisplayRuleProcessName = null;
        }

        switch (decision.OverrideSource)
        {
            case ScheduleOverrideSource.ManualPlan:
                overrides.ActiveComfortPlanRuleDescription = null;
                break;
            case ScheduleOverrideSource.ApplicationRule:
                if (!string.Equals(overrides.ActiveComfortPlanRuleDescription, decision.RuleDescription, StringComparison.Ordinal))
                {
                    DebugLog.Write($"Application comfort rule active: {decision.RuleDescription}.");
                }

                overrides.ActiveComfortPlanRuleDescription = decision.RuleDescription;
                break;
            default:
                if (overrides.ActiveComfortPlanRuleDescription is not null)
                {
                    DebugLog.Write($"Application comfort rule ended for {overrides.ActiveComfortPlanRuleDescription}; resuming the saved schedule.");
                    overrides.ActiveComfortPlanRuleDescription = null;
                }

                break;
        }

        host.ApplySchedule(decision.Override);
    }
}
