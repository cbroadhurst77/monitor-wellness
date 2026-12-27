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

    public static string MigraineColorInvalid => Get(nameof(MigraineColorInvalid));
    public static string MigraineNeverOff => Get(nameof(MigraineNeverOff));
    public static string HotkeyNeedsModifier => Get(nameof(HotkeyNeedsModifier));
    public static string MigraineTurnOnFull => Get(nameof(MigraineTurnOnFull));
    public static string MigraineTurnOnMild => Get(nameof(MigraineTurnOnMild));
    public static string MigraineTurnOff => Get(nameof(MigraineTurnOff));
    public static string MigraineTryGentle => Get(nameof(MigraineTryGentle));
    public static string MigraineTryStrong => Get(nameof(MigraineTryStrong));
    public static string MigraineTryHelp => Get(nameof(MigraineTryHelp));
    public static string MigraineSafety => Get(nameof(MigraineSafety));
    public static string MigraineEvidenceHeader => Get(nameof(MigraineEvidenceHeader));
    public static string MigraineEvidence => Get(nameof(MigraineEvidence));
    public static string MigraineColorLabel => Get(nameof(MigraineColorLabel));
    public static string MigraineOpacityLabel => Get(nameof(MigraineOpacityLabel));
    public static string MigraineOpacityName => Get(nameof(MigraineOpacityName));
    public static string MigraineOpacityExactName => Get(nameof(MigraineOpacityExactName));
    public static string MigraineContrastLabel => Get(nameof(MigraineContrastLabel));
    public static string MigraineContrastName => Get(nameof(MigraineContrastName));
    public static string MigraineContrastExactName => Get(nameof(MigraineContrastExactName));
    public static string MigraineContrastNone => Get(nameof(MigraineContrastNone));
    public static string MigrainePreviewHelp => Get(nameof(MigrainePreviewHelp));
    public static string MigraineFadeHelp => Get(nameof(MigraineFadeHelp));
    public static string MigraineResponseLabel => Get(nameof(MigraineResponseLabel));
    public static string MigraineResponseName => Get(nameof(MigraineResponseName));
    public static string MigraineResponseGentle => Get(nameof(MigraineResponseGentle));
    public static string MigraineResponseStrong => Get(nameof(MigraineResponseStrong));
    public static string MigraineResponseHelp => Get(nameof(MigraineResponseHelp));
    public static string MigraineAutoOffLabel => Get(nameof(MigraineAutoOffLabel));
    public static string MigraineAutoOffName => Get(nameof(MigraineAutoOffName));
    public static string MigraineAutoOffHelp => Get(nameof(MigraineAutoOffHelp));
    public static string MigraineSoundLabel => Get(nameof(MigraineSoundLabel));
    public static string MigraineSoundHelp => Get(nameof(MigraineSoundHelp));
    public static string MigraineHotkeyLabel => Get(nameof(MigraineHotkeyLabel));
    public static string MigraineHotkeyName => Get(nameof(MigraineHotkeyName));
    public static string MigraineHotkeyHelp => Get(nameof(MigraineHotkeyHelp));
    public static string BreakRemindersHeading => Get(nameof(BreakRemindersHeading));
    public static string BreakRemindLabel => Get(nameof(BreakRemindLabel));
    public static string BreakRemindHelp => Get(nameof(BreakRemindHelp));
    public static string BreakEvery => Get(nameof(BreakEvery));
    public static string BreakIntervalName => Get(nameof(BreakIntervalName));
    public static string BreakHoldCalls => Get(nameof(BreakHoldCalls));
    public static string BreakHoldCallsHelp => Get(nameof(BreakHoldCallsHelp));
    public static string BreakLimitHours => Get(nameof(BreakLimitHours));
    public static string BreakFromName => Get(nameof(BreakFromName));
    public static string BreakAnd => Get(nameof(BreakAnd));
    public static string BreakToName => Get(nameof(BreakToName));
    public static string BreakTimeFormat => Get(nameof(BreakTimeFormat));
    public static string BreakStyleLabel => Get(nameof(BreakStyleLabel));
    public static string BreakStyleName => Get(nameof(BreakStyleName));
    public static string BreakStyleWindow => Get(nameof(BreakStyleWindow));
    public static string BreakStyleNotification => Get(nameof(BreakStyleNotification));
    public static string BreakSoundLabel => Get(nameof(BreakSoundLabel));
    public static string BreakLengthLabel => Get(nameof(BreakLengthLabel));
    public static string BreakLengthName => Get(nameof(BreakLengthName));
    public static string StandUpLabelText => Get(nameof(StandUpLabelText));
    public static string StandUpHelp => Get(nameof(StandUpHelp));
    public static string StandUpIntervalName => Get(nameof(StandUpIntervalName));
    public static string BreakHistoryHeading => Get(nameof(BreakHistoryHeading));
    public static string BreakHistoryLabel => Get(nameof(BreakHistoryLabel));
    public static string BreakHistoryHelp => Get(nameof(BreakHistoryHelp));
    public static string BreakHistoryOff => Get(nameof(BreakHistoryOff));
    public static string BreakExport => Get(nameof(BreakExport));
    public static string NoHistoryToExport => Get(nameof(NoHistoryToExport));
    public static string BreakActionsHeading => Get(nameof(BreakActionsHeading));
    public static string BreakStartFocus => Get(nameof(BreakStartFocus));
    public static string BreakTest => Get(nameof(BreakTest));
    public static string BreakSnoozeHeading => Get(nameof(BreakSnoozeHeading));
    public static string MinutesFormat => Get(nameof(MinutesFormat));
    public static string SecondsFormat => Get(nameof(SecondsFormat));
    public static string HoursFormat => Get(nameof(HoursFormat));
    public static string SummaryExportedFormat => Get(nameof(SummaryExportedFormat));
    public static string SummaryExportFailedFormat => Get(nameof(SummaryExportFailedFormat));

    private static System.Text.CompositeFormat? _countMinutes;

    public static string Minutes(int count) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _countMinutes ??= System.Text.CompositeFormat.Parse(Get("MinutesFormat")), count);
    private static System.Text.CompositeFormat? _countSeconds;

    public static string Seconds(int count) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _countSeconds ??= System.Text.CompositeFormat.Parse(Get("SecondsFormat")), count);
    private static System.Text.CompositeFormat? _countHours;

    public static string Hours(int count) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _countHours ??= System.Text.CompositeFormat.Parse(Get("HoursFormat")), count);
    private static System.Text.CompositeFormat? _pathSummaryExported;

    public static string SummaryExported(string path) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _pathSummaryExported ??= System.Text.CompositeFormat.Parse(Get("SummaryExportedFormat")), path);
    private static System.Text.CompositeFormat? _reasonSummaryExportFailed;

    public static string SummaryExportFailed(string reason) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _reasonSummaryExportFailed ??= System.Text.CompositeFormat.Parse(Get("SummaryExportFailedFormat")), reason);

    public static string ScreensTitle => Get(nameof(ScreensTitle));
    public static string IdentifyScreens => Get(nameof(IdentifyScreens));
    public static string ScreensDimHelp => Get(nameof(ScreensDimHelp));
    public static string ScreensMatchHelp => Get(nameof(ScreensMatchHelp));
    public static string ScreensSafety => Get(nameof(ScreensSafety));
    public static string NoScreens => Get(nameof(NoScreens));
    public static string ExcludeScreen => Get(nameof(ExcludeScreen));
    public static string ColourAccurate => Get(nameof(ColourAccurate));
    public static string DimAmount => Get(nameof(DimAmount));
    public static string ColourOffset => Get(nameof(ColourOffset));
    public static string DimAmountInvalid => Get(nameof(DimAmountInvalid));
    public static string ColourOffsetInvalid => Get(nameof(ColourOffsetInvalid));
    public static string HardwareBrightness => Get(nameof(HardwareBrightness));
    public static string TestHardware => Get(nameof(TestHardware));
    public static string HardwareNeedsTest => Get(nameof(HardwareNeedsTest));
    public static string HardwareChecking => Get(nameof(HardwareChecking));
    public static string HardwareNone => Get(nameof(HardwareNone));
    public static string HardwareCheckFailed => Get(nameof(HardwareCheckFailed));
    public static string RestoreInFullscreen => Get(nameof(RestoreInFullscreen));
    public static string RestoreInFullscreenHelp => Get(nameof(RestoreInFullscreenHelp));
    public static string OverlayOnlyCompatibility => Get(nameof(OverlayOnlyCompatibility));
    public static string OverlayOnlyCompatibilityHelp => Get(nameof(OverlayOnlyCompatibilityHelp));
    public static string HideFromCapture => Get(nameof(HideFromCapture));
    public static string HideFromCaptureHelp => Get(nameof(HideFromCaptureHelp));
    public static string DisplayPassport => Get(nameof(DisplayPassport));
    public static string HardwareTestTitle => Get(nameof(HardwareTestTitle));
    public static string HardwareNoIdentity => Get(nameof(HardwareNoIdentity));
    public static string HardwarePassed => Get(nameof(HardwarePassed));
    public static string AppsTitle => Get(nameof(AppsTitle));
    public static string AppsHelp => Get(nameof(AppsHelp));
    public static string AddLastApp => Get(nameof(AddLastApp));
    public static string NoRules => Get(nameof(NoRules));
    public static string NoAppToAdd => Get(nameof(NoAppToAdd));
    public static string TooManyRules => Get(nameof(TooManyRules));
    public static string RuleEnabled => Get(nameof(RuleEnabled));
    public static string RuleProcess => Get(nameof(RuleProcess));
    public static string RuleTitle => Get(nameof(RuleTitle));
    public static string RuleAction => Get(nameof(RuleAction));
    public static string RulePlan => Get(nameof(RulePlan));
    public static string RemoveRule => Get(nameof(RemoveRule));
    public static string RuleRestore => Get(nameof(RuleRestore));
    public static string RuleUsePlan => Get(nameof(RuleUsePlan));
    public static string RuleNameInvalid => Get(nameof(RuleNameInvalid));
    public static string HardwareSupportedFormat => Get(nameof(HardwareSupportedFormat));
    private static System.Text.CompositeFormat? _formatHardwareSupported;

    public static string HardwareSupported(int supported, int total) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatHardwareSupported ??= System.Text.CompositeFormat.Parse(HardwareSupportedFormat), supported, total);
    public static string PrimaryScreenFormat => Get(nameof(PrimaryScreenFormat));
    private static System.Text.CompositeFormat? _formatPrimaryScreen;

    public static string PrimaryScreen(string name) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatPrimaryScreen ??= System.Text.CompositeFormat.Parse(PrimaryScreenFormat), name);
    public static string HardwareTestConfirmFormat => Get(nameof(HardwareTestConfirmFormat));
    private static System.Text.CompositeFormat? _formatHardwareTestConfirm;

    public static string HardwareTestConfirm(string name) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatHardwareTestConfirm ??= System.Text.CompositeFormat.Parse(HardwareTestConfirmFormat), name);
    public static string HardwareTestUnavailableFormat => Get(nameof(HardwareTestUnavailableFormat));
    private static System.Text.CompositeFormat? _formatHardwareTestUnavailable;

    public static string HardwareTestUnavailable(string reason) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatHardwareTestUnavailable ??= System.Text.CompositeFormat.Parse(HardwareTestUnavailableFormat), reason);
    public static string HardwareTestNotStartedFormat => Get(nameof(HardwareTestNotStartedFormat));
    private static System.Text.CompositeFormat? _formatHardwareTestNotStarted;

    public static string HardwareTestNotStarted(string reason) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatHardwareTestNotStarted ??= System.Text.CompositeFormat.Parse(HardwareTestNotStartedFormat), reason);

    private static string Get(string name) => ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
