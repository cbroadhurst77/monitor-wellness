using MonitorWellness.Core;
using MonitorWellness.Services;

namespace MonitorWellness.Tests;

public sealed class ScheduleRunnerTests
{
    private sealed class FakeHost : IScheduleHost
    {
        public List<string> Calls { get; } = [];
        public ScheduleOverrideState Overrides { get; } = new();
        public bool PauseExpires { get; init; }
        public ScheduleDecisionInputs Inputs { get; init; } = Inputs();

        public void ReassertOverlay() => Calls.Add("reassert");
        public void CheckMigraineAutoRevert() => Calls.Add("autoRevert");
        public bool ExpirePauseIfDue()
        {
            Calls.Add("expire");
            return PauseExpires;
        }
        public ScheduleDecisionInputs GatherInputs()
        {
            Calls.Add("gather");
            return Inputs;
        }
        public void ActivateFullscreenGuard() => Calls.Add("guard");
        public void ActivateNativeDisplayRule(ApplicationComfortRule rule) => Calls.Add($"native:{rule.ProcessName}");
        public SensoryComfortSchedule? AppliedOverride { get; private set; }

        public void ApplySchedule(SensoryComfortSchedule? scheduleOverride)
        {
            AppliedOverride = scheduleOverride;
            Calls.Add(scheduleOverride is null ? "apply:saved" : "apply:override");
        }
    }

    private static ScheduleDecisionInputs Inputs(
        bool paused = false,
        bool fullscreen = false,
        ApplicationComfortRule? rule = null,
        string? manualPlan = null) => new(
            MigraineSuspendsSchedule: false,
            SettingsPreviewActive: false,
            Paused: paused,
            FullscreenGuardEnabled: true,
            IsForegroundFullscreen: () => fullscreen,
            FindForegroundRule: () => rule,
            ManualComfortPlanName: manualPlan);

    private static FakeHost Tick(FakeHost host)
    {
        new ScheduleRunner(host).Tick();
        return host;
    }

    [Fact]
    public void Tick_ReassertsThenAutoReverts_BeforeAnythingElse()
    {
        var host = Tick(new FakeHost());

        Assert.Equal(["reassert", "autoRevert", "expire", "gather", "apply:saved"], host.Calls);
    }

    [Fact]
    public void Tick_PauseExpired_DoesNothingFurther()
    {
        var host = Tick(new FakeHost { PauseExpires = true });

        Assert.Equal(["reassert", "autoRevert", "expire"], host.Calls);
    }

    [Fact]
    public void Tick_SkipDecision_AppliesNothing()
    {
        var host = Tick(new FakeHost { Inputs = Inputs(paused: true) });

        Assert.Equal(["reassert", "autoRevert", "expire", "gather"], host.Calls);
    }

    [Fact]
    public void Tick_FullscreenGuard_CallsOnlyTheGuard()
    {
        var host = new FakeHost { Inputs = Inputs(fullscreen: true) };
        host.Overrides.ActiveComfortPlanRuleDescription = "old";

        Tick(host);

        Assert.Equal(["reassert", "autoRevert", "expire", "gather", "guard"], host.Calls);
        Assert.Null(host.Overrides.ActiveComfortPlanRuleDescription);
    }

    [Fact]
    public void Tick_NativeDisplayRule_CallsOnlyTheRule()
    {
        var rule = new ApplicationComfortRule { ProcessName = "game", Action = ApplicationComfortActions.RestoreNativeDisplay };
        var host = new FakeHost { Inputs = Inputs(rule: rule) };
        host.Overrides.FullscreenPresentationGuardActive = true;

        Tick(host);

        Assert.Equal(["reassert", "autoRevert", "expire", "gather", "native:game"], host.Calls);
        Assert.False(host.Overrides.FullscreenPresentationGuardActive);
    }

    [Fact]
    public void Tick_ApplicationComfortRule_AppliesItsPlanAndDescribesIt()
    {
        var rule = new ApplicationComfortRule
        {
            ProcessName = "game",
            Action = ApplicationComfortActions.ApplySensoryComfortPlan,
            ComfortPlanName = SensoryComfortPlans.Reading
        };
        var host = new FakeHost { Inputs = Inputs(rule: rule) };

        Tick(host);

        Assert.True(SensoryComfortPlans.TryGetSchedule(SensoryComfortPlans.Reading, out var expected));
        Assert.Equal(["reassert", "autoRevert", "expire", "gather", "apply:override"], host.Calls);
        Assert.Equivalent(expected, host.AppliedOverride);
        Assert.Equal($"{SensoryComfortPlans.Reading} comfort plan for game", host.Overrides.ActiveComfortPlanRuleDescription);
    }

    [Fact]
    public void Tick_ManualPlan_AppliesThatPlanOnce()
    {
        var host = new FakeHost { Inputs = Inputs(manualPlan: SensoryComfortPlans.Reading) };
        host.Overrides.ActiveComfortPlanRuleDescription = "old";
        host.Overrides.ActiveNativeDisplayRuleProcessName = "game";

        Tick(host);

        Assert.Equal(["reassert", "autoRevert", "expire", "gather", "apply:override"], host.Calls);
        Assert.Null(host.Overrides.ActiveComfortPlanRuleDescription);
        Assert.Null(host.Overrides.ActiveNativeDisplayRuleProcessName);
    }
}
