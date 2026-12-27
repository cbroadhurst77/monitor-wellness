# UI Rebuild, Phases 0 and 1: Spike and Structure Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Decide go/no-go on WPF UI with a throwaway spike, then split `App.xaml.cs` into tested services without changing behaviour.

**Architecture:** The spike lives in its own project under `spikes/` on its own branch and is never merged. The structure work moves logic out of the `App` partial class into small classes that take their Windows-facing actions as delegates or narrow interfaces, so tests run without windows, a tray icon or a display. `App` stays the composition root.

**Tech Stack:** .NET 10, WPF + WinForms `NotifyIcon`, xunit 2.9.3. Spike only: `WPF-UI`, `WPF-UI.Tray`, `CommunityToolkit.Mvvm`.

**Spec:** `docs/superpowers/specs/2026-12-24-ui-rebuild-design.md`

Phases 2–5 (theme, window and flyout, onboarding, release) get their own plan after the spike, because the library they use depends on its result. View models arrive with the pages in that plan.

One narrowing of the spec's Phase 1: there is no separate tray or breaks service. The tray menu is replaced in Phase 3, so only its text and the logic behind it move now, and break logic already sits in `BreakReminderService`.

## Global Constraints

- TFM `net10.0-windows10.0.19041.0`, x64, `TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended.
- CI must pass: Release build with `-warnaserror`, tests, line coverage at least 50%, vulnerable-dependency check, installer compile.
- Pin package versions and add third-party notices. Single-file compression stays off.
- Settings file format unchanged. No new features, no engine rewrite, no telemetry, no new network calls.
- Restore and migraine take no more steps than today. No function is lost.
- Phase 1: behaviour unchanged. All user-visible strings, log messages and history event names stay byte-for-byte.
- Spike is no-go if idle private memory after trim rises more than 20 MB over the same machine's current build, or the installer grows more than 10 MB, or the flyout is not keyboard-usable, or it misbehaves with the overlay. No-go means approach A2 (built-in WPF Fluent theme).
- Repo `CLAUDE.md`: call `om` `recall` for this repo before implementing; `remember` / `record_work` afterwards; never edit vault files.

## Before starting (needs the user)

1. **`om` is not connected** in the planning session. Connect it, or have the user say to proceed without `recall`.
2. **No NuGet source on this machine** (`dotnet nuget list source` returns none), so nothing restores or builds locally. Ask the user to approve adding nuget.org and downloading the packages. Without this, Phase 0 cannot run at all.

## Review Focus

1. The machine sleeps past a pause's end: the schedule resumes on the next tick, not later. (Task 3)
2. Pausing again while already paused: the new end time replaces the old one. (Task 3)
3. "Until tomorrow" chosen just before the schedule's day boundary: the end is in the future, never zero or negative. (Task 3)
4. A long duration or location suffix would push tray text past the 63-character `NotifyIcon.Text` limit: it is shortened, not thrown. (Task 2)
5. Windows refuses or cancels the "Start with Windows" change (UAC declined): the tick and the saved setting show the real state. (Task 5)

---

### Task 0: Spike — WPF UI flyout and one page (throwaway)

**Files:**
- Create: `spikes/WpfUiSpike/WpfUiSpike.csproj`, `App.xaml`, `FlyoutWindow.xaml`, `SchedulePage.xaml` and code-behind
- Create: `docs/superpowers/specs/2026-12-24-ui-spike-result.md` (this file alone goes back to the main branch)

**Interfaces:**
- Consumes: nothing.
- Produces: a recorded decision, `GO (WPF UI)` or `NO-GO (A2)`, with the measurements. The phases 2–5 plan depends on it.

- [ ] **Step 1:** `git switch -c spike/wpf-ui`. Read current WPF UI tray and theme docs with Context7, and pin exact versions in the spike csproj (same TFM and publish settings as the app).
- [ ] **Step 2:** Measure the current app as baseline: publish it the way CI does, record installer size (MB), start it, wait 60 s for the first trim, record private bytes with `(Get-Process MonitorWellness).PrivateMemorySize64`. Take three readings and use the median.
- [ ] **Step 3:** Build the spike: tray icon (left-click and right-click distinct), a flyout with status text, migraine button, pause button with the four durations, restore and Exit, and one page with two sliders. Fake data only; no calls to gamma, DDC/CI or overlay.
- [ ] **Step 4:** Measure the spike the same way. For the installer, add its packaged size over an identical spike built without the three packages to the baseline.
- [ ] **Step 5:** Manual checks, each recorded pass/fail: every flyout control reachable and operable by keyboard; Narrator names each control; Escape and click-away close it; High Contrast readable; correct at 100% and 200% scaling; opens above the real app's overlay in migraine mode without flashing white or being hidden.
- [ ] **Step 6:** Write the result file (numbers, checklist, decision), commit it, and bring only that file to the main branch. Stop and show the user the decision.

---

### Task 1: Status text

**Files:**
- Create: `src/MonitorWellness/Core/StatusText.cs`
- Modify: `src/MonitorWellness/App.xaml.cs:1232-1254` (`ComputeStatusText`)
- Test: `tests/MonitorWellness.Tests/StatusTextTests.cs`

**Interfaces:**
- Consumes: nothing.
- Produces: `internal static string StatusText.Describe(StatusInputs inputs)` and `internal sealed record StatusInputs(bool MigraineActive, bool MigraineMild, DateTime? AutoRevertAtLocal, bool FadingOut, string? OverrideDescription, double SunElevationDegrees, string LocationSuffix)`. `App` fills the inputs; the Deep Night / night / day thresholds stay the `ScheduleCurve` constants used today. If the current method decides phase by anything other than elevation (fixed times), take that value from the same source and add it to the record.

- [ ] **Step 1:** Write failing tests asserting the exact strings:
  - mild, no auto-off → `"Currently: Migraine relief ON (mild) — stays on until you turn it off."`
  - full, auto-off 15:05 → starts `"Currently: Migraine relief ON — turns off automatically at "` and contains the `h:mm tt` time
  - fading → `"Currently: Migraine relief easing off — back to normal shortly."`
  - override description given → returned unchanged, over the day/night text
  - elevation well above / below / deep below the thresholds → `"Currently: Day mode"` / `"Currently: Night mode"` / `"Currently: Deep Night mode"` with the punctuation and suffix the current method produces; between → `"Currently: transitioning between day and night."`
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter StatusTextTests`. Expected: fails to compile, `StatusText` not found.
- [ ] **Step 3:** Move the logic into `Describe`; `ComputeStatusText` becomes input gathering plus one call.
- [ ] **Step 4:** Run the same command. Expected: PASS.
- [ ] **Step 5:** Commit `refactor: extract status text`.

---

### Task 2: Tray text

**Files:**
- Create: `src/MonitorWellness/Core/TrayText.cs`
- Modify: `src/MonitorWellness/App.xaml.cs` (every assignment of `_trayIcon.Text`: in `OnMigraineStateChanged` 1191-1221, `PauseScheduleFor` 1337-1354, `RunScheduleTick` 1443-1525, plus any others `Grep "_trayIcon.Text"` shows)
- Test: `tests/MonitorWellness.Tests/TrayTextTests.cs`

**Interfaces:**
- Produces, all in `internal static class TrayText`, each returning at most 63 characters:
  - `string Migraine(bool active, bool mild, DateTime? autoOffLocal, bool fadingOut)`
  - `string Paused(DateTime untilLocal)`
  - `string Schedule(int kelvin, bool fixedTimes, double sunElevationDegrees, bool locationUnconfirmed)`
  - `string Limit(string text)`
  - `string NativeDisplayFullscreen()` = `"Monitor Wellness — native display for fullscreen app"` (`App.xaml.cs:1580`)
  - `string NativeDisplayRule(string processName)` = `"Monitor Wellness — native display for {processName}"` (`App.xaml.cs:1592`); a long process name goes through `Limit`

- [ ] **Step 1:** Write failing tests: `Migraine(true, true, 14:30, false)` = `"Monitor Wellness — Migraine Mode ON (Mild) (auto-off 14:30)"`; `Migraine(false, false, null, true)` = `"Monitor Wellness — fading back to normal"`; `Migraine(false, false, null, false)` = `"Monitor Wellness"`; `Paused(14:30)` = `"Monitor Wellness — paused until 14:30"`; `Schedule(...)` matches the current format for fixed times, sun angle and `· set location`; every method with its longest arguments returns `Length <= 63`; `Limit(new string('x', 80)).Length == 63`.
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter TrayTextTests`. Expected: FAIL, type not found.
- [ ] **Step 3:** Implement, copying the current format strings and any existing truncation from the call sites.
- [ ] **Step 4:** Run again. Expected: PASS.
- [ ] **Step 5:** Commit `refactor: extract tray text`.

---

### Task 3: Pause service

**Files:**
- Create: `src/MonitorWellness/Services/PauseService.cs`
- Modify: `src/MonitorWellness/App.xaml.cs:1337-1367,1420-1428`; `src/MonitorWellness/App.TrayMenu.cs` (pause and resume items)
- Test: `tests/MonitorWellness.Tests/PauseServiceTests.cs`

**Interfaces:**
- Consumes: `ScheduleOverrideState`, `SchedulePause` (existing); `TrayText.Paused` (Task 2).
- Produces: `internal sealed class PauseService` with constructor `(ScheduleOverrideState overrides, Func<DateTime> utcNow)`; `void Pause(TimeSpan duration)`; `void Resume()`; `bool ExpireIfDue()`; `bool IsPaused`; `event Action? Changed`. `App` subscribes to `Changed` for the `DispatcherTimer`, menu item enablement and tray text, and keeps the log line and `"SchedulePaused"` history event (with seconds, only when `HistoryTrackingEnabled`).

- [ ] **Step 1:** Write failing tests with a settable clock:
  - `Pause(1 h)` sets `PauseUntilUtc` to now + 1 h and raises `Changed` once
  - clock advanced 9 h (slept) → `ExpireIfDue()` true, not paused
  - `Pause(2 h)` then `Pause(30 min)` → end is now + 30 min
  - `Resume()` when not paused does not throw
  - duration `SchedulePause.ComputeUntilTomorrowLocal(t) - t` is positive for `t` one minute either side of the boundary it uses
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter PauseServiceTests`. Expected: FAIL, type not found.
- [ ] **Step 3:** Implement and rewire `App`. `Resume` still ends with `RunScheduleTick()` as today.
- [ ] **Step 4:** Run again, then `dotnet build -c Release -warnaserror`. Expected: PASS, 0 warnings.
- [ ] **Step 5:** Commit `refactor: extract pause service`.

---

### Task 4: Schedule runner

**Files:**
- Create: `src/MonitorWellness/Services/ScheduleRunner.cs`, `Services/IScheduleHost.cs`
- Modify: `src/MonitorWellness/App.xaml.cs:1264-1328,1443-1525`
- Test: `tests/MonitorWellness.Tests/ScheduleRunnerTests.cs`

**Interfaces:**
- Consumes: `PauseService.ExpireIfDue()` (Task 3); `SchedulePolicy.Decide(ScheduleDecisionInputs)` (existing).
- Produces: `internal sealed class ScheduleRunner(IScheduleHost host)` with `void Tick()`. `IScheduleHost` has one member per thing `RunScheduleTick` reads or does: overlay reassert, migraine auto-revert check, pause expiry, gathering `ScheduleDecisionInputs`, the fullscreen guard, the native-display rule, and compute-and-apply for an override. Member signatures use the types those calls use today. `App` implements the interface; `ComputeScheduleTarget` stays where it is.

- [ ] **Step 1:** Write failing tests with a recording fake host: overlay reassert and auto-revert happen on every tick, in that order, before anything else; when pause expiry returns true nothing further is called; a Skip decision applies nothing; a fullscreen-guard decision calls only the guard; a native-rule decision calls only the rule; a manual-plan decision applies that plan once.
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter ScheduleRunnerTests`. Expected: FAIL, type not found.
- [ ] **Step 3:** Move the body of `RunScheduleTick` into `Tick()`, keeping log messages and `ActiveComfortPlanRuleDescription` updates; `RunScheduleTick()` becomes `_scheduleRunner.Tick()`.
- [ ] **Step 4:** Run again, then the Release build. Expected: PASS, 0 warnings.
- [ ] **Step 5:** Commit `refactor: extract schedule runner`.

---

### Task 5: Start-with-Windows service

**Files:**
- Create: `src/MonitorWellness/Services/StartupService.cs`
- Modify: `src/MonitorWellness/App.TrayMenu.cs` (Start with Windows handler and `ResolveAutoStartStateAsync`)
- Test: `tests/MonitorWellness.Tests/StartupServiceTests.cs`

**Interfaces:**
- Consumes: `AutoStartManager.Register` / `Unregister` / `LastRegistrationNote` (existing), passed in as delegates matching their signatures.
- Produces: `internal sealed class StartupService` with `StartupChangeResult SetEnabled(bool enabled)` (`Register` and `Unregister` both return `bool`, synchronously) and `internal sealed record StartupChangeResult(bool EnabledNow, string? Note, string? Warning)`. It updates `AutoStartEnabled` and saves only on success.

- [ ] **Step 1:** Write failing tests with fake delegates and an in-memory save: success sets the setting and saves once; registration returning false or throwing (UAC declined) leaves the setting unchanged, saves nothing, `EnabledNow` is the previous value and `Warning` is the current balloon text; a registration note is passed through as `Note`.
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter StartupServiceTests`. Expected: FAIL, type not found.
- [ ] **Step 3:** Implement; the menu handler sets its tick from `EnabledNow` and shows balloons from `Note` / `Warning`.
- [ ] **Step 4:** Run again, then the Release build. Expected: PASS, 0 warnings.
- [ ] **Step 5:** Commit `refactor: extract start-with-Windows service`.

---

### Task 6: Migraine and break announcements, then verify the phase

**Files:**
- Create: `src/MonitorWellness/Services/MigraineAnnouncer.cs`
- Modify: `src/MonitorWellness/App.xaml.cs:1191-1221`
- Test: `tests/MonitorWellness.Tests/MigraineAnnouncerTests.cs`

**Interfaces:**
- Consumes: `TrayText.Migraine` (Task 2).
- Produces: `internal sealed class MigraineAnnouncer` with `MigraineAnnouncement OnStateChanged(bool active, bool mild, DateTime? autoOffLocal, bool fadingOut)` and `internal sealed record MigraineAnnouncement(string? Balloon, bool ShowActiveIcon, string TrayText)`.

Breaks already live in `BreakReminderService`; only window creation (`ShowBreakPrompt`, `ShowBreakFocusWindow`) remains in `App`, and it stays until the Breaks page is built.

- [ ] **Step 1:** Write failing tests: off→on full gives balloon `"Migraine relief turned ON — the normal day/night schedule is paused until you turn it off."`; mild includes `"(mild)"` in the same place as today; a second call while still on gives `Balloon == null`; off then on again gives a balloon; `ShowActiveIcon` follows `active`.
- [ ] **Step 2:** Run `dotnet test tests/MonitorWellness.Tests --filter MigraineAnnouncerTests`. Expected: FAIL, type not found.
- [ ] **Step 3:** Implement, taking over `_migraineWasActive`; the balloon stays 6000 ms Info.
- [ ] **Step 4:** Run the whole suite (the change set is broad) and `tools/Get-Coverage.ps1 -Minimum 50`. Expected: 764 existing tests plus the new ones pass, coverage at or above 55.1%.
- [ ] **Step 5:** Manual pass on a real monitor: left-click migraine on/off, each pause duration and resume, restore hotkey, Start with Windows, sleep and wake while paused. Compare with v0.2.17.
- [ ] **Step 6:** Commit `refactor: extract migraine announcer`; `record_work` if `om` is connected. Review the diff and run `/code-review` before opening a PR.
