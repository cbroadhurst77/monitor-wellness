# UI Rebuild, Phases 2–5 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the settings window and long tray menu with a themed main window, a tray flyout and a three-step onboarding, then release it.

**Architecture:** One view model per page, talking to two seams: `IAppControl` (live actions and status, implemented over `App`'s services) and `SettingsSession` (the draft, validation and save that `SettingsWindow` does today). Pages move one at a time; the old window stays reachable until every item has a new home, then it is deleted.

**Tech Stack:** .NET 10 WPF, WPF UI 4.3.0, CommunityToolkit.Mvvm 8.4.2, xunit 2.9.3. WinForms `NotifyIcon` stays for the tray.

**Spec:** `docs/superpowers/specs/2026-12-24-ui-rebuild-design.md`. Read it with this plan. The item-to-page mapping table there is binding.

## Global Constraints

- No `Core/` engine rewrite. No new features except the day strip and clearer display of existing state. Settings file format unchanged.
- Restore and migraine mode never take more steps than today. Single left-click on the tray icon still toggles migraine. Hotkeys unchanged; the restore hotkey is registered independently of any window.
- No telemetry, no new network calls, no health-benefit claims (dimming and warming are comfort settings).
- Pin `WPF-UI` 4.3.0 and `CommunityToolkit.Mvvm` 8.4.2; add both to `ATTRIBUTIONS.md` (MIT). Single-file compression stays off.
- Colours, Dark/Light: Window `#1C2320`/`#E9EEEA`; Surface `#252E2A`/`#F6F8F6`; Text `#DCE5DF`/`#1F2A24`; Muted `#9DADA3`/`#53635A`; Action `#8DC3A0`/`#2F6B4A`; Warmth (data only) `#D9A45B`/`#B87A2E`. High Contrast uses system colours. No pure white, no flashing, motion only in response to the user.
- Segoe UI Variable, tabular figures, sentence case, the app's own accent (not the system accent), no translucent backdrop behind text.
- The migraine/blackout overlay is not themed.
- View models never touch Win32 or WPF controls.
- Actionable failures appear in place and say what happened and what to do; balloons only for events with no window.
- Every string in new or restyled UI comes from `Resources/Strings.resx` from the task that creates it.
- No existing test is deleted without a replacement covering the same behaviour.
- `TreatWarningsAsErrors` stays on; line coverage ≥ 50%.
- Each phase is its own branch and PR from `master` (after PR #15 merges) and ships on its own.
- The repo's `CLAUDE.md` asks for `recall` before non-trivial work. If the `om` tools are unavailable, say so in the PR.
- Phase gate, every phase: `./tools/Get-Coverage.ps1 -Minimum 50` passes; manual pass with keyboard only, Narrator, High Contrast, 100% and 200% scaling, and the overlay active while the flyout and window are open. Record results in the PR.

## Review Focus

1. Settings change underneath an open draft (hotkey, onboarding, profile load, app-owned state) → Save loses nothing and only one editor is ever open. (Tasks 4, 5)
2. A preview is on screen when the user navigates away, closes, exits or hits emergency restore → the screen returns to the schedule. (Tasks 4, 6)
3. "Add rule for the app in front" runs after our own window or flyout has focus → it records the previous app, never MonitorWellness. (Task 8)
4. Schedule times that wrap midnight, are blank or equal, or a latitude where the sun never crosses a threshold → the day strip draws, hides what it cannot place, and never throws. (Task 6)
5. Taskbar on any edge, mixed-DPI monitors, or a tray click on a second screen → the flyout opens wholly on screen. (Task 10)

## Decisions for you to confirm

- **No `WPF-UI.Tray`.** The spec lists it, but the existing WinForms `NotifyIcon` already does left-click, right-click and balloons. One less dependency.
- **Onboarding's three steps** have no home in the spec for today's safety note or the breaks/default-plan step. Task 11 puts both on the comfort step.
- **Release version** is 0.3.0.

## File Structure

All under `src/MonitorWellness/` unless shown.

| Path | Responsibility |
|---|---|
| `Theme/Palette.{Light,Dark,HighContrast}.xaml`, `Theme/Controls.xaml` | `MW.*` brushes; app control styles |
| `Theme/ThemeService.cs` | Picks and applies the theme |
| `Resources/Strings.resx`, `Resources/Strings.cs` | UI text; one public static property per key |
| `Services/IAppControl.cs`, `Services/AppControl.cs` | Live actions and status snapshot |
| `Services/SettingsSession.cs` | Draft, validation, save, preview lifetime |
| `ViewModels/*.cs` | One per page, plus flyout and onboarding |
| `Views/MainWindow.xaml`, `Views/Pages/*.xaml`, `Views/FlyoutWindow.xaml`, `Views/DayStrip.cs` | Views |
| `Core/DayPlan.cs` | Samples the schedule over 24 h |

---

## Phase 2: Theme

### Task 1: Palette and theme service

**Files:**
- Create: `Theme/Palette.Light.xaml`, `Theme/Palette.Dark.xaml`, `Theme/Palette.HighContrast.xaml`, `Theme/Controls.xaml`, `Theme/ThemeService.cs`, `Resources/Strings.resx`, `Resources/Strings.cs`
- Modify: `MonitorWellness.csproj`, `App.xaml`, `Core/ThemeDetector.cs`, `ATTRIBUTIONS.md`
- Test: `tests/MonitorWellness.Tests/ThemeTests.cs`, `StringsTests.cs`

**Interfaces:**
- Produces: `enum AppThemeKind { Light, Dark, HighContrast }`; `static AppThemeKind ThemeService.Resolve(bool systemDark, bool highContrast)`; `static void ThemeService.Apply(AppThemeKind kind)`; brush keys `MW.Window`, `MW.Surface`, `MW.Text`, `MW.Muted`, `MW.Action`, `MW.Warmth`.

- [ ] **Step 1: Write failing tests**

```csharp
[Theory]
[InlineData(false, false, AppThemeKind.Light)]
[InlineData(true, false, AppThemeKind.Dark)]
[InlineData(true, true, AppThemeKind.HighContrast)]
[InlineData(false, true, AppThemeKind.HighContrast)]
public void ResolvePicksTheme(bool dark, bool highContrast, AppThemeKind expected);

[Theory] // load each palette with XDocument
public void PaletteHasExactSpecColours(string file, string key, string hex);   // all 12 values above
public void TextAndMutedMeetContrast();          // Light and Dark: Text, Muted, Action on Window and Surface >= 4.5
public void HighContrastPaletteUsesOnlySystemColours(); // no "#" literal
public void NoPaletteUsesPureWhite();
public void EveryStringsPropertyHasAResxEntryAndViceVersa();
```

- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests/MonitorWellness.Tests.csproj --filter "FullyQualifiedName~ThemeTests|FullyQualifiedName~StringsTests"`. Expected: FAIL (types missing).
- [ ] **Step 3:** Add the two pinned packages and notices. Write palettes, `Strings`, and `ThemeService`. `Apply` calls `ApplicationThemeManager.Apply(ApplicationTheme.{Light|Dark|HighContrast})`, swaps the palette dictionary, then `ApplicationAccentColorManager.Apply(action, theme)` so the system accent is overridden. Check Context7 `/lepoco/wpfui` 4.3.0 for the `updateAccent` argument before writing it.
- [ ] **Step 4:** Point `ThemeDetector.ApplyDarkThemeIfNeeded` and `EnableLiveThemeUpdates` at `ThemeService`, so existing callers follow live Windows theme and High Contrast changes.
- [ ] **Step 5:** Run the tests. Expected: PASS.
- [ ] **Step 6:** Commit `feat: add the themed palette and theme service`.

### Task 2: Restyle the remaining windows

**Files:**
- Modify: `AboutWindow`, `BlackoutPreviewDialog`, `BreakFocusWindow`, `BreakPromptWindow`, `DisplayCapabilityWindow`, `HardwareBrightnessTestDialog`, `MigraineRatingWindow`, `ProfileNameDialog`, `TroubleshootingWindow`, `OnboardingWindow`, `SettingsWindow` (`.xaml`); `QA_CHECKLIST.md`
- Delete: `Theme/BaseTheme.xaml`, `Theme/DarkTheme.xaml`
- Test: `tests/MonitorWellness.Tests/WindowThemeTests.cs`

**Interfaces:**
- Consumes: Task 1 brush keys.

- [ ] **Step 1: Write failing tests** (STA, one `[Theory]` over the three theme kinds)

```csharp
public void NoWindowXamlHardCodesAColour(string xamlFile);   // no Foreground/Background/BorderBrush="#..." or named colour except Transparent
public void EveryWindowConstructsUnder(AppThemeKind kind);
public void OverlayWindowKeepsItsOwnBackground();            // app-level dictionaries do not restyle the overlay
```

Keep the existing `AccessibilityMarkupTests` assertions passing unchanged.

- [ ] **Step 2:** Run the filter `FullyQualifiedName~WindowThemeTests`. Expected: FAIL on the hard-coded colours.
- [ ] **Step 3:** Move `MW.HelperText`, `MW.SafetyText`, `MW.WarningText` and the wrapping `CheckBox` style into the palettes and `Controls.xaml`; replace literals; keep window layout and control names.
- [ ] **Step 4:** Run the filter, then `./tools/Get-Coverage.ps1 -Minimum 50`. Expected: PASS.
- [ ] **Step 5:** Phase gate manual pass. The phase is done when keyboard and Narrator pass.
- [ ] **Step 6:** Commit `feat: restyle all windows for dark, light and High Contrast`.

---

## Phase 3: Main window, then flyout

### Task 3: `IAppControl`

**Files:**
- Create: `Services/IAppControl.cs`, `Services/AppControl.cs`
- Modify: `App.xaml.cs`, `App.TrayMenu.cs`, `BreakReminderService.cs`
- Test: `tests/MonitorWellness.Tests/AppControlTests.cs`, `FakeAppControl.cs`

**Interfaces:**
- Produces:

```csharp
internal sealed record AppSnapshot(string StatusText, bool MigraineActive, bool MigraineMild,
    bool Paused, string? ComfortPlan, string BreakStatus, bool BreakNearOrDue);
internal sealed record SnoozeOption(string Label, Func<TimeSpan> Duration);
internal interface IAppControl
{
    event Action? Changed;
    AppSnapshot Snapshot();
    void ToggleMigraine(); void ActivateMigraine(bool mild); void DeactivateMigraine();
    void EmergencyRestore();
    void Pause(TimeSpan duration); void PauseUntilTomorrow(); void Resume();
    void SelectComfortPlan(string plan); void ReturnToSavedSchedule();
    void StartFocusBreak(); void TestBreakReminder();
    IReadOnlyList<SnoozeOption> SnoozeOptions { get; } void Snooze(TimeSpan duration);
}
```

`BreakNearOrDue`: next reminder within 5 minutes, or overdue.

- [ ] **Step 1: Write failing tests:** `PauseRaisesChangedAndSnapshotSaysPaused`; `ResumeClearsPause`; `ActivateMildIsReportedMild`; `SnoozeOptionsAre30MinutesOneHourAndUntilMorning`; `EmergencyRestoreWorksWithNoWindowOpen`; `BreakNearOrDueIsTrueAtFiveMinutesAndFalseAtSix`.
- [ ] **Step 2:** Run filter `FullyQualifiedName~AppControlTests`. Expected: FAIL.
- [ ] **Step 3:** Implement `AppControl` by moving the bodies behind today's menu handlers; the tray menu calls `IAppControl`. `BuildSnoozeMenu` builds from `SnoozeOptions`.
- [ ] **Step 4:** Run the filter. Expected: PASS.
- [ ] **Step 5:** Commit `refactor: put live app actions behind IAppControl`.

### Task 4: `SettingsSession`

**Files:**
- Create: `Services/SettingsSession.cs`
- Modify: `SettingsWindow.xaml.cs`, `SettingsWindow.Preview.cs`
- Test: `tests/MonitorWellness.Tests/SettingsSessionTests.cs`

**Interfaces:**
- Produces: `SettingsSession(AppSettings target, IGammaSource gamma, IPreviewOverlay overlay, Action onSaved)` with `AppSettings Draft { get; }`, `bool IsDirty`, `bool TrySave(out string error)`, `void Revert()`, `void ResetToDefaults()`, `void Preview(int kelvin, double brightness)`, `void EndPreview()`, `void Dispose()` (ends preview).

- [ ] **Step 1: Write failing tests:** `SaveKeepsAppOwnedStateChangedSinceOpen` (change onboarding flag on target after opening → still set after save); `SaveRejectsKelvinOutsideGammaSafeRange`, `SaveRejectsBrightnessBelowMinimum`, `SaveRejectsBadBreakHours` (each: returns false, non-empty error, target unchanged); `RevertRestoresDraft`; `DisposeEndsPreview`; `EndPreviewNeverThrowsWhenOverlayThrows`; `ZeroBrightnessPreviewIsNotAppliedWithoutConfirmation`.
- [ ] **Step 2:** Run filter `FullyQualifiedName~SettingsSessionTests`. Expected: FAIL.
- [ ] **Step 3:** Move draft, `AdoptAppOwnedState`, save and the validation now in `TryParseAll` into the session, validating the draft object. `SettingsWindow` keeps only text parsing and calls the session. The 100 ms throttle and `BlackoutPreviewDialog` behaviour are unchanged.
- [ ] **Step 4:** Run the filter and `FullyQualifiedName~SettingsWindow`. Expected: PASS.
- [ ] **Step 5:** Commit `refactor: extract the settings session from the settings window`.

### Task 5: Main window shell and Today page

**Files:**
- Create: `Views/MainWindow.xaml(.cs)`, `Views/Pages/TodayPage.xaml(.cs)`, `ViewModels/MainViewModel.cs`, `ViewModels/TodayViewModel.cs`
- Modify: `App.xaml.cs`, `App.TrayMenu.cs`, `Core/MemoryTrimmer.cs`
- Test: `tests/MonitorWellness.Tests/TodayViewModelTests.cs`, `MainWindowTests.cs`, `MemoryTrimTests.cs`

**Interfaces:**
- Consumes: `IAppControl`, `SettingsSession`, `ThemeService`.
- Produces: `enum AppPage { Today, Schedule, Migraine, Breaks, Screens, Apps, History, General }`; `App.OpenMainWindow(AppPage page = AppPage.Today)`; `MainViewModel.IsMoved(AppPage)`; `MemoryTrimPolicy.ShouldTrimNow(bool anyAppWindowOpen)`.

- [ ] **Step 1: Write failing tests:** `TodayShowsStatusAndUpdatesOnChanged`; `PauseCommandsAre30Min1h2hUntilTomorrow`; `ResumeIsEnabledOnlyWhenPaused`; `ComfortPlansAreFivePlusReturnToSaved`; `UnmovedPageOpensOldSettingsWindow`; `OpeningMainWindowTwiceReusesIt`; `OnlyOneEditorIsOpen` (opening old window while the new one holds unsaved edits focuses the new one); `NoTrimWhileMainWindowOrFlyoutIsOpen`.
- [ ] **Step 2:** Run those filters. Expected: FAIL.
- [ ] **Step 3:** `ui:FluentWindow` with `ui:TitleBar` and a `ui:NavigationView` rail of eight items; a shared Save / Revert / Reset bar shown when the session is dirty. Open sets `SettingsPreviewActive`, close clears it and reruns the tick, as `OpenSettingsWindow` does. Tray item "Settings" becomes "Open Monitor Wellness". Window failure shows a balloon and leaves restore working.
- [ ] **Step 4:** Run the filters. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add the main window and Today page`.

### Task 6: Day strip and Schedule page

**Files:**
- Create: `Core/DayPlan.cs`, `Views/DayStrip.cs`, `Views/Pages/SchedulePage.xaml(.cs)`, `ViewModels/ScheduleViewModel.cs`
- Modify: `Core/ScheduleTargetCalculator.cs`, `App.xaml.cs` (near line 1274), `Views/Pages/TodayPage.xaml`
- Test: `tests/MonitorWellness.Tests/DayPlanTests.cs`, `ScheduleViewModelTests.cs`

**Interfaces:**
- Produces: `static ScheduleTargetInputs ScheduleTargetInputs.From(AppSettings settings, double solarElevationDegrees, DateTime nowLocal)`; `record DaySample(TimeSpan Time, int Kelvin, double Brightness)`; `static IReadOnlyList<DaySample> DayPlan.Sample(AppSettings settings, DateTime localDate, int stepMinutes = 10)`; `record DayHandle(string Setting, TimeSpan Time, bool Draggable)`.

- [ ] **Step 1: Write failing tests**

```csharp
public void SampleCoversTheDayIn144Steps();
public void SampleMatchesTheLiveCalculatorAtEachStep();   // same Kelvin and brightness, no ambient adjustment
public void BedtimeAcrossMidnightStaysDimUntilWake();     // bed 23:30, wake 07:00
[Theory] public void BlankOrEqualBedAndWakeDoNotThrow(string? bed, string? wake);
[Theory] public void PolarLatitudesDoNotThrow(double latitude);  // 89.9, -89.9, on 21 June and 21 December
public void SunModeHandlesAreNotDraggable();
public void FixedModeHandlesAreDraggable();
public void DraggingAHandleUpdatesTheTimeFieldAndDraft(); // snaps to 5 minutes
public void TryCoolerAndWarmerEndPreviewOnNavigateAway();
```

- [ ] **Step 2:** Run filters `DayPlanTests|ScheduleViewModelTests`. Expected: FAIL.
- [ ] **Step 3:** Move the settings-to-inputs mapping into `From` and make `App` use it, so there is one copy. `DayStrip` draws samples, a "now" marker and handles; handles also move with arrow keys and have UIA names with their time. The page carries every control of today's Schedule tab plus location and schedule source, including the keyboard map.
- [ ] **Step 4:** Run the filters. Expected: PASS. Show the read-only strip on Today.
- [ ] **Step 5:** Commit `feat: add the day strip and Schedule page`.

### Task 7: Migraine and Breaks pages

**Files:**
- Create: `Views/Pages/{MigrainePage,BreaksPage}.xaml(.cs)`, `ViewModels/{MigraineViewModel,BreaksViewModel}.cs`
- Test: `tests/MonitorWellness.Tests/{MigraineViewModelTests,BreaksViewModelTests}.cs`

**Interfaces:**
- Consumes: `IAppControl`, `SettingsSession`.

- [ ] **Step 1: Write failing tests:** `ActivateFullAndMildCallControl`; `DeactivateEnabledOnlyWhenActive`; `GentlePresetSets050And008`, `StrongPresetSets085And022`; `ContrastClampedTo0To03`; `AutoRevertRange0To240`; `BreakDependentsDisabledWhenRemindersOff`; `IntervalRange5To60`, `FocusRange10To120`, `StandUpRange30To180`; `SnoozeCommandsMatchControlOptions`.
- [ ] **Step 2:** Run those filters. Expected: FAIL.
- [ ] **Step 3:** Carry over every control of the two old tabs and their safety text verbatim (including "not a medical device") into `Strings`, plus the hotkey box and the break actions from the menu.
- [ ] **Step 4:** Run the filters. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add the Migraine and Breaks pages`.

### Task 8: Screens and Apps pages

**Files:**
- Create: `Views/Pages/{ScreensPage,AppsPage}.xaml(.cs)`, `ViewModels/{ScreensViewModel,AppsViewModel}.cs`, `Services/ForegroundAppTracker.cs`
- Modify: `App.xaml.cs` (`CaptureForegroundApplicationRule`)
- Test: `tests/MonitorWellness.Tests/{ScreensViewModelTests,AppsViewModelTests}.cs`

**Interfaces:**
- Produces: `ForegroundAppTracker(Func<string?> readForeground, string ownProcessName)` with `void Capture()` and `string? LastOtherApp { get; }`.

- [ ] **Step 1: Write failing tests:** `CaptureIgnoresOwnProcess`; `CaptureKeepsPreviousWhenForegroundUnreadable`; `AddRuleUsesLastOtherApp`; `AddRuleWithNoCapturedAppShowsInPlaceError`; `ScreensListsExcludeColourAccurateDimKelvinHardware`; `MultiplierOutside0To5Rejected`; `NoMonitorsShowsEmptyState`; `SlowCapabilityProbeDoesNotBlockConstruction`.
- [ ] **Step 2:** Run those filters. Expected: FAIL.
- [ ] **Step 3:** Call `Capture()` on tray mouse-down, before any of our windows activates. Carry over the Monitors tab, identify, the capability passport button and the app rules list.
- [ ] **Step 4:** Run the filters. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add the Screens and Apps pages`.

### Task 9: History and General pages; delete the old settings window

**Files:**
- Create: `Views/Pages/{HistoryPage,GeneralPage}.xaml(.cs)`, `ViewModels/{HistoryViewModel,GeneralViewModel}.cs`
- Delete: `SettingsWindow*.xaml`, `SettingsWindow*.cs`
- Modify: `App.xaml.cs` (all `OpenSettingsWindow*` callers)
- Test: new view model tests; port `AccessibilityMarkupTests`, `BreaksTabAndOnboardingTests`, `ImportCoverageTests`, `SettingsWindowFakeTests`, `SettingsWindowXamlTests`

**Interfaces:**
- Consumes: everything above.

- [ ] **Step 1:** List each test in the five files and name its replacement in the commit message. Write the replacements first; add `LoadProfileMarksDraftDirty`, `ImportOfBadFileShowsErrorAndKeepsDraft`, `ClearHistoryAsksFirst`, `StartWithWindowsShowsWarningFromResult`, `UacDeclineLeavesToggleOff`.
- [ ] **Step 2:** Run them. Expected: FAIL.
- [ ] **Step 3:** Build the two pages per the spec's mapping table (General: profiles, import/export, start with Windows with `StartupChangeResult.Note`/`Warning`, diagnostics, about, troubleshooting, restart, updates).
- [ ] **Step 4:** Delete the old window and `IsMoved`. Run `./tools/Get-Coverage.ps1 -Minimum 50`. Expected: PASS.
- [ ] **Step 5:** Commit `feat: finish the main window and remove the old settings window`.

### Task 10: Tray flyout

**Files:**
- Create: `Views/FlyoutWindow.xaml(.cs)`, `ViewModels/FlyoutViewModel.cs`, `Views/FlyoutPlacement.cs`
- Modify: `App.xaml.cs` (tray mouse handlers), `App.TrayMenu.cs`
- Test: `tests/MonitorWellness.Tests/{FlyoutViewModelTests,FlyoutPlacementTests}.cs`

**Interfaces:**
- Produces: `static Point FlyoutPlacement.For(Rect workArea, Point click, Size flyout)` (all in device-independent units of the clicked screen).

- [ ] **Step 1: Write failing tests:** `MigraineButtonUsesSavedLevel`; `MigraineButtonReadsTurnOffWhenActive`; `SnoozeShownOnlyWhenBreakNearOrDue`; `PauseOffersSameFourDurations`; `PlacementStaysInsideWorkArea` (theory: taskbar bottom, top, left, right; click at each corner; secondary screen with negative X); `OversizedFlyoutIsPinnedToWorkAreaOrigin`.
- [ ] **Step 2:** Run those filters. Expected: FAIL.
- [ ] **Step 3:** 360 wide, `ShowInTaskbar=False`, topmost, `ui:TitleBar`, no translucent backdrop, hides on Escape and deactivation. Tab order follows the screen, Exit last (the spike had Exit before Schedule). Contents: status, day strip, migraine button, pause, restore screen, "Open Monitor Wellness", Exit.
- [ ] **Step 4:** Right-click opens the flyout; left-click still toggles migraine. Run the filters. Expected: PASS.
- [ ] **Step 5:** Manual: the spike's unrun checks (Enter/Space, Narrator, High Contrast, 100%/200%, above the overlay with no white flash, left vs right click). If keyboard or Narrator use is poor, right-click shows a native menu instead: Open, Migraine mode, Pause, Restore screen, Exit. Either way remove the long menu.
- [ ] **Step 6:** Commit `feat: replace the tray menu with the flyout`.

---

## Phase 4: Onboarding and text

### Task 11: Three-step onboarding

**Files:**
- Modify: `OnboardingWindow.xaml(.cs)`, `App.xaml.cs` (`ShowFirstRunOnboarding`, restore hotkey message)
- Create: `ViewModels/OnboardingViewModel.cs`
- Test: `tests/MonitorWellness.Tests/OnboardingViewModelTests.cs`

**Interfaces:**
- Consumes: `SettingsSession.Preview/EndPreview`, `Strings`.

- [ ] **Step 1: Write failing tests:** `HasThreeStepsLocationComfortHotkey`; `ComfortStepCarriesSafetyNoteRemindersAndDefaultPlan`; `SkippingKeepsLondonDefaultAndSaysSo`; `ClosingMidPreviewEndsPreview`; `FinishAppliesChoicesOnce`; `HotkeyStepNamesCtrlAltShiftR`.
- [ ] **Step 2:** Run the filter. Expected: FAIL.
- [ ] **Step 3:** Build the three steps, reusing the location controls from Task 6.
- [ ] **Step 4:** Run the filter and `StringsTests`. Expected: PASS. Sweep `Views/` for literal `Text=`/`Content=`/`Header=` strings and move any into `Strings`.
- [ ] **Step 5:** Run `QA_CHECKLIST.md` at 200%. Commit `feat: three-step onboarding`.

---

## Phase 5: Release

### Task 12: Documentation, checks, version 0.3.0

**Files:**
- Modify: `USER_GUIDE.md`, `README.md`, `QA_CHECKLIST.md`, `LOCALIZATION_AND_ACCESSIBILITY.md`, `CHANGELOG.md`, `docs/index.html`, `MonitorWellness.csproj`, `installer/MonitorWellness.iss` (if it states the version)

- [ ] **Step 1:** Update the docs to the new window, flyout and onboarding; set version 0.3.0.
- [ ] **Step 2:** Run `./tools/Get-Coverage.ps1 -Minimum 50`, `./tools/Test-VulnerableDependencies.ps1 -ProjectPath tests/MonitorWellness.Tests/MonitorWellness.Tests.csproj`, `./tools/Test-ReleasePackage.ps1 -CompileInstaller` (needs Inno Setup; CI if absent). Expected: all pass.
- [ ] **Step 3:** Measure idle private memory and installer size against 0.2.17; report both.
- [ ] **Step 4:** Hardware check on the laptop: migraine, every pause and resume, Ctrl+Alt+Shift+R, start with Windows including declining UAC, sleep/wake while paused, upgrade over 0.2.17 keeping settings.
- [ ] **Step 5:** Commit `chore: release 0.3.0`. Publishing the release waits for the owner's go-ahead.
