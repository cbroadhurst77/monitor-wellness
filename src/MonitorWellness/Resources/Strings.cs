using System.Globalization;
using System.Resources;

namespace MonitorWellness.Resources;

/// <summary>User-facing text of the rebuilt UI: one property per entry in Strings.resx.</summary>
public static class Strings
{
    public static ResourceManager ResourceManager { get; } =
        new("MonitorWellness.Resources.Strings", typeof(Strings).Assembly);

    public static string AppName => Get(nameof(AppName));
    public static string CurrentPage => Get(nameof(CurrentPage));
    public static string PlanBalanced => Get(nameof(PlanBalanced));
    public static string PlanBalancedDetail => Get(nameof(PlanBalancedDetail));
    public static string PlanReading => Get(nameof(PlanReading));
    public static string PlanReadingDetail => Get(nameof(PlanReadingDetail));
    public static string PlanColourCritical => Get(nameof(PlanColourCritical));
    public static string PlanColourCriticalDetail => Get(nameof(PlanColourCriticalDetail));
    public static string PlanEarlySensitivity => Get(nameof(PlanEarlySensitivity));
    public static string PlanEarlySensitivityDetail => Get(nameof(PlanEarlySensitivityDetail));
    public static string PlanRecovery => Get(nameof(PlanRecovery));
    public static string PlanRecoveryDetail => Get(nameof(PlanRecoveryDetail));
    public static string PageToday => Get(nameof(PageToday));
    public static string PageSchedule => Get(nameof(PageSchedule));
    public static string PageMigraine => Get(nameof(PageMigraine));
    public static string PageBreaks => Get(nameof(PageBreaks));
    public static string PageScreens => Get(nameof(PageScreens));
    public static string PageApps => Get(nameof(PageApps));
    public static string PageHistory => Get(nameof(PageHistory));
    public static string PageGeneral => Get(nameof(PageGeneral));
    public static string PauseHeading => Get(nameof(PauseHeading));
    public static string Pause30Minutes => Get(nameof(Pause30Minutes));
    public static string Pause1Hour => Get(nameof(Pause1Hour));
    public static string Pause2Hours => Get(nameof(Pause2Hours));
    public static string PauseUntilTomorrow => Get(nameof(PauseUntilTomorrow));
    public static string Resume => Get(nameof(Resume));
    public static string ComfortHeading => Get(nameof(ComfortHeading));
    public static string ReturnToSaved => Get(nameof(ReturnToSaved));
    public static string SaveChanges => Get(nameof(SaveChanges));
    public static string Revert => Get(nameof(Revert));
    public static string ResetToDefaults => Get(nameof(ResetToDefaults));
    public static string SaveOrRevertFirst => Get(nameof(SaveOrRevertFirst));
    public static string CurrentPlan => Get(nameof(CurrentPlan));
    public static string WindowOpenFailed => Get(nameof(WindowOpenFailed));

    public static string DeepNightColorInvalid => Get(nameof(DeepNightColorInvalid));
    public static string WakeTimeInvalid => Get(nameof(WakeTimeInvalid));
    public static string WakeTimeSameAsBedtime => Get(nameof(WakeTimeSameAsBedtime));

    private static string Get(string name) => ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
