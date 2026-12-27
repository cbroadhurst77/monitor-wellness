# UI rebuild: WPF UI and MVVM

Status: **approved** 2026-12-24. Phases 0 (spike) and 1 (structure) are built; phases 2 to 5 are not.
Base: `master` at `d6696a3` (v0.2.17).

## Intent

Make Monitor Wellness look modern and be easy to use, without weakening what it does when someone needs it fast. The current window exposes the app's internals: five dense tabs, a long tray menu (about 14 entries plus submenus) and no single view of what the screen is doing now.

## Goals

1. The first thing shown is what the screen is doing now and when it next changes.
2. Migraine mode, pause and restore are each one obvious action.
3. Settings are grouped by what a person wants to do, in plain words. Technical detail sits under "Advanced".
4. Comfortable for sensitive eyes: dark, light and High Contrast; no pure white; no flashing; motion only in response to the user.
5. Keyboard and Narrator can complete every task.
6. View logic is testable without opening windows.

## Non-goals

- Rewriting the engine (`Core/`): gamma, overlay, schedule, monitor control.
- New features, apart from the day strip and showing existing state better. Weekday schedules, greyscale, localisation, signing and winget are separate work.
- Leaving WPF, or supporting other operating systems.
- Changing the settings file format. Existing settings must load unchanged.

## Anti-goals

This fails, even if it looks good, if:

- restoring the screen or starting migraine mode takes more steps than today;
- any current function disappears without a new home;
- idle memory or installer size grows noticeably without that being accepted;
- the app gains telemetry or new network calls;
- the wording claims health benefits. `EVALUATION.md` finds them unproven, so dimming and warming are described as comfort settings.

## Constraints

- .NET 10, `net10.0-windows10.0.19041.0`, x64, warnings as errors.
- CI must stay green: build, tests, line coverage at least 50% (55.1% today, 764 tests), vulnerable-dependency check, installer compile.
- These would be the first third-party runtime packages: `WPF-UI`, `WPF-UI.Tray` (MIT) and `CommunityToolkit.Mvvm` (MIT). Add their notices and pin versions.
- Proprietary licence, unsigned, per-user installer.
- Single-file compression stays off (it raised private memory from 120 MB to 188 MB).
- The repo's `CLAUDE.md` requires `recall` in Obsidian (`om`) before implementing. That was not available while writing this, so do it before planning.
- The machine used for this design has no NuGet source configured, so it cannot restore packages. The spike needs a source added, or a machine that has one.

## Approaches

| | What it means | For | Against |
|---|---|---|---|
| **A. WPF + WPF UI + MVVM (chosen)** | Keep the app, replace the views | Modern Windows 11 look, navigation control and tray support; engine and most tests kept | New dependency; views rewritten |
| A2. Built-in WPF Fluent theme | No UI package | No dependency | Experimental (`WPF0001`), no navigation control |
| B. WinUI 3 | New front end | Microsoft's newest UI stack | Every view rewritten, no built-in tray icon, extra runtime size |
| C. Avalonia or Tauri | New front end | Cross-platform | Rewrite, and the engine is Windows-only anyway |

A2 is the fallback if the spike rules out WPF UI.

## Design

### Tray

Single left-click **keeps toggling migraine mode**. The code does this on purpose, for someone mid-aura, so the redesign does not take it over.

Right-click opens a **flyout** instead of today's menu, containing: current status, the day strip, migraine button, pause (the same four durations), restore screen, "Open Monitor Wellness" and Exit. The global hotkeys are unchanged.

This changes an earlier sketch, which had the flyout on left-click. If the spike finds the flyout poor with a keyboard or Narrator, right-click shows a short native menu instead (Open, Migraine mode, Pause, Restore screen, Exit).

### Where each tray item goes

| Today | New home |
|---|---|
| Toggle Migraine Mode | Left-click, flyout |
| Emergency Restore Screen | Flyout |
| Activate Full, Activate Mild, Deactivate | Migraine page; flyout button uses the saved level and becomes "Turn off" when active |
| Pause Schedule, Resume Schedule | Flyout, Today |
| Break status, focus break, test reminder, snooze | Breaks page; flyout shows status and snooze when a break is near or due |
| Quick Comfort Plans | Today |
| Identify Monitors, Display Capability Passport | Screens |
| Add Foreground App Rule | Apps. It must capture the app that was in front **before** our window opened |
| Start with Windows (including UAC and drift warning) | General |
| Auto-start Diagnostics, Export Diagnostic Bundle, Open Logs Folder, About, Troubleshooting, Restart | General |
| Settings | "Open Monitor Wellness" |
| Exit | Flyout |

Balloon notifications and their click actions stay as they are.

### Main window

A side rail with eight pages.

| Page | Comes from today's |
|---|---|
| Today | new: status, day strip, pause, comfort plans |
| Schedule | Schedule tab, location and schedule source |
| Migraine | Migraine Mode tab, hotkey |
| Breaks | Breaks tab |
| Screens | Monitors tab, hardware brightness, identify, capability passport |
| Apps | app rules |
| History | history part of Profiles & History |
| General | profiles, import and export, start with Windows, diagnostics, about |

The **day strip** is the one signature element: a 24-hour band coloured by planned warmth and brightness, with a "now" marker and handles for the warm and deep-night times. Every value it sets is also editable with a time field, so it works without a mouse. Where the schedule source works a time out itself (for example from location), that time is shown but cannot be dragged. It uses the same calculation as the running schedule (`ComputeScheduleTarget`), never a second copy.

Saving, preview, validation and revert keep today's behaviour. Changing that is out of scope.

### Other windows

Break prompt, break focus, migraine rating, blackout preview, brightness test, profile name, About, Troubleshooting and Display Capability are restyled with the same theme. Their behaviour does not change. Onboarding becomes three steps: location, live comfort preview, hotkey and restore shortcut. The overlay window is not themed.

### Theme

| Role | Dark | Light |
|---|---|---|
| Window | `#1C2320` | `#E9EEEA` |
| Surface | `#252E2A` | `#F6F8F6` |
| Text | `#DCE5DF` | `#1F2A24` |
| Muted text | `#9DADA3` | `#53635A` |
| Action | `#8DC3A0` | `#2F6B4A` |
| Warmth data only | `#D9A45B` | `#B87A2E` |

Follows the Windows light or dark setting. In High Contrast, system colours replace all of these. Segoe UI Variable with tabular figures. Sentence case. The app's own accent is used, not the system accent, and no translucent backdrop behind text unless the spike shows it stays readable.

### Structure

- Split `App.xaml.cs` (1,630 lines) into services for tray, schedule, migraine, breaks and startup, wired through a small host.
- One view model per page. View models never touch Win32 or WPF controls; they call services.
- The memory trimmer must treat the flyout and main window like today's settings window, and not trim while either is open.

### Errors

Failures the user can act on appear in place, saying what happened and what to do. Balloons remain for events with no window open. A failure in the new UI must never block restore: its hotkey is registered independently of any window.

## Testing

- New unit tests for view models and the flyout's state.
- Six test files are tied to today's UI: `AccessibilityMarkupTests`, `BreaksTabAndOnboardingTests`, `ImportCoverageTests`, `MemoryTrimTests`, `SettingsWindowFakeTests`, `SettingsWindowXamlTests`. Port what each one protects; delete none without a replacement.
- Manual pass per phase: keyboard only, Narrator, High Contrast, 100% and 200% scaling, overlay active while the flyout and window are open.

## Phases

Each phase ships on its own with CI green.

| Phase | Content | Done when |
|---|---|---|
| 0. Spike (throwaway) | Flyout and one page in WPF UI | Measurements and a go or no-go recorded |
| 1. Structure | Split `App.xaml.cs`, host, view models | Behaviour unchanged, new tests pass |
| 2. Theme | Dark, light and High Contrast; other windows restyled. Today's tray menu stays | Keyboard and Narrator pass |
| 3. Window, then flyout | Pages one at a time; the flyout replaces the menu once every item has its new home | Old settings window and long menu deleted |
| 4. Onboarding and text | Three steps, strings in resources | QA checklist passes at 200% |
| 5. Release | Docs, hardware check | Version released |

Until phase 3 finishes, pages not yet moved open the old settings window.

**Spike limits (my proposal):** no-go if idle private memory after trimming rises more than 20 MB over the same machine's current build, or the installer grows more than 10 MB, or the flyout cannot be used by keyboard, or it misbehaves with the overlay active. A no-go means A2.

## Calls I made for you to check

1. Left-click stays a migraine toggle; the flyout moves to right-click.
2. The spike limits above.
3. The app's own accent colour instead of the Windows accent.
4. Signing, winget and new features are left out of this work.
5. Save and preview behaviour is carried over as it is.
6. No brightness slider in the flyout. The earlier sketch had one, but the tray has none today, and it would need new rules for how it interacts with the schedule.

## Left to the builder

Service and view-model boundaries, control choice, page layout detail within the table above, spacing and type sizes, and test organisation.
