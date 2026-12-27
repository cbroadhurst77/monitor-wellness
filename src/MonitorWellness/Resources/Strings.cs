using System.Globalization;
using System.Resources;

namespace MonitorWellness.Resources;

/// <summary>User-facing text of the rebuilt UI: one property per entry in Strings.resx.</summary>
public static class Strings
{
    public static ResourceManager ResourceManager { get; } =
        new("MonitorWellness.Resources.Strings", typeof(Strings).Assembly);

    public static string AppName => Get(nameof(AppName));
    public static string ScheduleWhatDrivesTheDayNight => Get(nameof(ScheduleWhatDrivesTheDayNight));
    public static string ScheduleTheSunAtMyLocation => Get(nameof(ScheduleTheSunAtMyLocation));
    public static string ScheduleFixedClockTimesNoLocation => Get(nameof(ScheduleFixedClockTimesNoLocation));
    public static string ScheduleDayStartsHHMm => Get(nameof(ScheduleDayStartsHHMm));
    public static string ScheduleEveningStartsHHMm => Get(nameof(ScheduleEveningStartsHHMm));
    public static string ScheduleTheScreenChangesGraduallyAround => Get(nameof(ScheduleTheScreenChangesGraduallyAround));
    public static string ScheduleLocation => Get(nameof(ScheduleLocation));
    public static string ScheduleDayAndNight => Get(nameof(ScheduleDayAndNight));
    public static string ScheduleTryItLiveMovingA => Get(nameof(ScheduleTryItLiveMovingA));
    public static string ScheduleTryCoolerBrighterA => Get(nameof(ScheduleTryCoolerBrighterA));
    public static string ScheduleTryWarmerDimmerB => Get(nameof(ScheduleTryWarmerDimmerB));
    public static string ScheduleNotSureWhichToPick => Get(nameof(ScheduleNotSureWhichToPick));
    public static string ScheduleBackedByCircadianLightResearch => Get(nameof(ScheduleBackedByCircadianLightResearch));
    public static string ScheduleWhyTheseColorsFullEvidence => Get(nameof(ScheduleWhyTheseColorsFullEvidence));
    public static string ScheduleEveningWarmingDayNightColor => Get(nameof(ScheduleEveningWarmingDayNightColor));
    public static string ScheduleDayColorTemp => Get(nameof(ScheduleDayColorTemp));
    public static string ScheduleK => Get(nameof(ScheduleK));
    public static string ScheduleNightColorTemp => Get(nameof(ScheduleNightColorTemp));
    public static string ScheduleMostScreensShowSmoothColor => Get(nameof(ScheduleMostScreensShowSmoothColor));
    public static string ScheduleDayBrightness => Get(nameof(ScheduleDayBrightness));
    public static string ScheduleNightBrightness => Get(nameof(ScheduleNightBrightness));
    public static string ScheduleNudgeDaytimeBrightnessToMatch => Get(nameof(ScheduleNudgeDaytimeBrightnessToMatch));
    public static string ScheduleAlsoDeepenTowardBedtimeWarmth => Get(nameof(ScheduleAlsoDeepenTowardBedtimeWarmth));
    public static string ScheduleBedtimeHHMm => Get(nameof(ScheduleBedtimeHHMm));
    public static string ScheduleWakeUpTimeHHMm => Get(nameof(ScheduleWakeUpTimeHHMm));
    public static string ScheduleUsefulIfYouGoTo => Get(nameof(ScheduleUsefulIfYouGoTo));
    public static string ScheduleDeepNight => Get(nameof(ScheduleDeepNight));
    public static string ScheduleLaterAtNightOrAt => Get(nameof(ScheduleLaterAtNightOrAt));
    public static string ScheduleDeepNightBrightness => Get(nameof(ScheduleDeepNightBrightness));
    public static string ScheduleDeepNightOverlayColorHex => Get(nameof(ScheduleDeepNightOverlayColorHex));
    public static string ScheduleAlsoSwitchWindowsBetweenLight => Get(nameof(ScheduleAlsoSwitchWindowsBetweenLight));
    public static string ScheduleOffByDefaultWhenOn => Get(nameof(ScheduleOffByDefaultWhenOn));
    public static string LocationSearchForYourTownOr => Get(nameof(LocationSearchForYourTownOr));
    public static string LocationFind => Get(nameof(LocationFind));
    public static string LocationLondonIsCorrect => Get(nameof(LocationLondonIsCorrect));
    public static string LocationPrivacyNothingInMonitorWellness => Get(nameof(LocationPrivacyNothingInMonitorWellness));
    public static string LocationWorldMapLocationPickerClick => Get(nameof(LocationWorldMapLocationPickerClick));
    public static string LocationClickTheMapToSet => Get(nameof(LocationClickTheMapToSet));
    public static string LocationLatitude => Get(nameof(LocationLatitude));
    public static string LocationLongitude => Get(nameof(LocationLongitude));
    public static string OnboardingTitle => Get(nameof(OnboardingTitle));
    public static string OnboardingProgressFormat => Get(nameof(OnboardingProgressFormat));
    public static string OnboardingLocationTitle => Get(nameof(OnboardingLocationTitle));
    public static string OnboardingComfortTitle => Get(nameof(OnboardingComfortTitle));
    public static string OnboardingHotkeyTitle => Get(nameof(OnboardingHotkeyTitle));
    public static string OnboardingLocationIntro => Get(nameof(OnboardingLocationIntro));
    public static string OnboardingSkipLocation => Get(nameof(OnboardingSkipLocation));
    public static string OnboardingNext => Get(nameof(OnboardingNext));
    public static string OnboardingBack => Get(nameof(OnboardingBack));
    public static string OnboardingFinish => Get(nameof(OnboardingFinish));
    public static string OnboardingSafetyNote => Get(nameof(OnboardingSafetyNote));
    public static string OnboardingExtrasNote => Get(nameof(OnboardingExtrasNote));
    public static string OnboardingReminders => Get(nameof(OnboardingReminders));
    public static string OnboardingPlanLabel => Get(nameof(OnboardingPlanLabel));
    public static string OnboardingPlanName => Get(nameof(OnboardingPlanName));
    public static string OnboardingPreviewNote => Get(nameof(OnboardingPreviewNote));
    public static string OnboardingPlanNone => Get(nameof(OnboardingPlanNone));
    public static string OnboardingPlanReading => Get(nameof(OnboardingPlanReading));
    public static string OnboardingPlanBalanced => Get(nameof(OnboardingPlanBalanced));
    public static string OnboardingPlanEarly => Get(nameof(OnboardingPlanEarly));
    public static string OnboardingPlanRecovery => Get(nameof(OnboardingPlanRecovery));
    public static string OnboardingMigraineHotkeyFormat => Get(nameof(OnboardingMigraineHotkeyFormat));
    public static string OnboardingRestoreHotkey => Get(nameof(OnboardingRestoreHotkey));
    public static string OnboardingTray => Get(nameof(OnboardingTray));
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
    public static string ResumeBreaks => Get(nameof(ResumeBreaks));
    public static string FlyoutAddRule => Get(nameof(FlyoutAddRule));
    public static string UnsavedPrompt => Get(nameof(UnsavedPrompt));
    public static string ComfortHeading => Get(nameof(ComfortHeading));
    public static string ReturnToSaved => Get(nameof(ReturnToSaved));
    public static string SaveChanges => Get(nameof(SaveChanges));
    public static string Revert => Get(nameof(Revert));
    public static string ResetToDefaults => Get(nameof(ResetToDefaults));
    public static string ResetConfirm => Get(nameof(ResetConfirm));
    public static string CurrentPlan => Get(nameof(CurrentPlan));
    public static string WindowOpenFailed => Get(nameof(WindowOpenFailed));
    public static string FlyoutMigraineOn => Get(nameof(FlyoutMigraineOn));
    public static string FlyoutRestore => Get(nameof(FlyoutRestore));
    public static string FlyoutOpen => Get(nameof(FlyoutOpen));
    public static string FlyoutExit => Get(nameof(FlyoutExit));
    public static string DayStripName => Get(nameof(DayStripName));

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
    public static string AddRule => Get(nameof(AddRule));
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
    private static System.Text.CompositeFormat? _formatOnboardingProgress;
    public static string OnboardingProgress(int step, int count) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatOnboardingProgress ??= System.Text.CompositeFormat.Parse(OnboardingProgressFormat), step, count);
    private static System.Text.CompositeFormat? _formatOnboardingMigraineHotkey;
    public static string OnboardingMigraineHotkey(string hotkey) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        _formatOnboardingMigraineHotkey ??= System.Text.CompositeFormat.Parse(OnboardingMigraineHotkeyFormat), hotkey);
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

    public static string PlanNone => Get(nameof(PlanNone));
    public static string HistoryOff => Get(nameof(HistoryOff));
    public static string HistoryClearConfirm => Get(nameof(HistoryClearConfirm));
    public static string SettingsImported => Get(nameof(SettingsImported));
    public static string ProfileLoaded => Get(nameof(ProfileLoaded));
    public static string ProfilesHeading => Get(nameof(ProfilesHeading));
    public static string SavedProfiles => Get(nameof(SavedProfiles));
    public static string LoadProfile => Get(nameof(LoadProfile));
    public static string SaveProfileAs => Get(nameof(SaveProfileAs));
    public static string DeleteProfile => Get(nameof(DeleteProfile));
    public static string ProfileHelp => Get(nameof(ProfileHelp));
    public static string DailyPlanHeading => Get(nameof(DailyPlanHeading));
    public static string DailyPlanName => Get(nameof(DailyPlanName));
    public static string DailyPlanHelp => Get(nameof(DailyPlanHelp));
    public static string BackupHeading => Get(nameof(BackupHeading));
    public static string ExportSettings => Get(nameof(ExportSettings));
    public static string ImportSettings => Get(nameof(ImportSettings));
    public static string BackupHelp => Get(nameof(BackupHelp));
    public static string StartupHeading => Get(nameof(StartupHeading));
    public static string StartWithWindows => Get(nameof(StartWithWindows));
    public static string UpdatesHeading => Get(nameof(UpdatesHeading));
    public static string CheckForUpdates => Get(nameof(CheckForUpdates));
    public static string IncludePreReleases => Get(nameof(IncludePreReleases));
    public static string IncludePreReleasesName => Get(nameof(IncludePreReleasesName));
    public static string UpdatesHelp => Get(nameof(UpdatesHelp));
    public static string SupportHeading => Get(nameof(SupportHeading));
    public static string About => Get(nameof(About));
    public static string Troubleshooting => Get(nameof(Troubleshooting));
    public static string StartupDiagnostics => Get(nameof(StartupDiagnostics));
    public static string DiagnosticBundle => Get(nameof(DiagnosticBundle));
    public static string OpenLogs => Get(nameof(OpenLogs));
    public static string Restart => Get(nameof(Restart));
    public static string HistoryKeep => Get(nameof(HistoryKeep));
    public static string HistoryKeepHelp => Get(nameof(HistoryKeepHelp));
    public static string HistoryRating => Get(nameof(HistoryRating));
    public static string HistoryRatingHelp => Get(nameof(HistoryRatingHelp));
    public static string WeeklyHistory => Get(nameof(WeeklyHistory));
    public static string ClearHistory => Get(nameof(ClearHistory));
    public static string ExportHistory => Get(nameof(ExportHistory));
    public static string RunningVersionFormat => Get(nameof(RunningVersionFormat));
    private static System.Text.CompositeFormat? _formatRunningVersion;
    public static string RunningVersion(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatRunningVersion ??= System.Text.CompositeFormat.Parse(RunningVersionFormat), value);
    public static string ProfileLoadFailedFormat => Get(nameof(ProfileLoadFailedFormat));
    private static System.Text.CompositeFormat? _formatProfileLoadFailed;
    public static string ProfileLoadFailed(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatProfileLoadFailed ??= System.Text.CompositeFormat.Parse(ProfileLoadFailedFormat), value);
    public static string ProfileSaveFailedFormat => Get(nameof(ProfileSaveFailedFormat));
    private static System.Text.CompositeFormat? _formatProfileSaveFailed;
    public static string ProfileSaveFailed(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatProfileSaveFailed ??= System.Text.CompositeFormat.Parse(ProfileSaveFailedFormat), value);
    public static string ProfileDeleteConfirmFormat => Get(nameof(ProfileDeleteConfirmFormat));
    private static System.Text.CompositeFormat? _formatProfileDeleteConfirm;
    public static string ProfileDeleteConfirm(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatProfileDeleteConfirm ??= System.Text.CompositeFormat.Parse(ProfileDeleteConfirmFormat), value);
    public static string ProfileDeleteFailedFormat => Get(nameof(ProfileDeleteFailedFormat));
    private static System.Text.CompositeFormat? _formatProfileDeleteFailed;
    public static string ProfileDeleteFailed(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatProfileDeleteFailed ??= System.Text.CompositeFormat.Parse(ProfileDeleteFailedFormat), value);
    public static string SettingsExportedFormat => Get(nameof(SettingsExportedFormat));
    private static System.Text.CompositeFormat? _formatSettingsExported;
    public static string SettingsExported(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatSettingsExported ??= System.Text.CompositeFormat.Parse(SettingsExportedFormat), value);
    public static string SettingsExportFailedFormat => Get(nameof(SettingsExportFailedFormat));
    private static System.Text.CompositeFormat? _formatSettingsExportFailed;
    public static string SettingsExportFailed(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatSettingsExportFailed ??= System.Text.CompositeFormat.Parse(SettingsExportFailedFormat), value);
    public static string HistoryExportedFormat => Get(nameof(HistoryExportedFormat));
    private static System.Text.CompositeFormat? _formatHistoryExported;
    public static string HistoryExported(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatHistoryExported ??= System.Text.CompositeFormat.Parse(HistoryExportedFormat), value);
    public static string HistoryExportFailedFormat => Get(nameof(HistoryExportFailedFormat));
    private static System.Text.CompositeFormat? _formatHistoryExportFailed;
    public static string HistoryExportFailed(string value) => string.Format(System.Globalization.CultureInfo.CurrentCulture, _formatHistoryExportFailed ??= System.Text.CompositeFormat.Parse(HistoryExportFailedFormat), value);

    private static string Get(string name) => ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
