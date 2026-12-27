# Monitor Wellness

A Windows tray app that adjusts monitor color temperature and brightness across multiple
displays based on sunrise/sunset, with a dedicated **migraine mode** you can trigger the
moment a migraine or aura starts.

Rebuilt from an earlier PowerShell + f.lux + AutoHotkey prototype into a standalone .NET/WPF
application — no dependency on third-party tools.

**This is not a medical device and is not a substitute for professional medical care.**
Migraine mode's color choice is based on published research on light and migraine
photophobia (see below), but that research studied ambient light exposure, not a screen
overlay — this app applies the same underlying idea through the best mechanism available in
software, not a reproduction of the clinical studies. If you experience migraines, talk to a
doctor about treatment; use this as one comfort tool alongside that, not instead of it.

No telemetry, no accounts, no ads. Settings and diagnostic logs stay local in
`%AppData%\MonitorWellness\`. There are exactly two network calls in the whole app, and both
require you to either click something or opt in first — see [PRIVACY.md](PRIVACY.md).

## Features

- Smooth day/night color temperature and brightness scheduling based on your location's
  actual sunrise/sunset (not a fixed clock time), with today's sunrise/sunset times shown
  right in the settings window
- Find your location by searching a town/postcode, clicking a world map, or entering exact
  coordinates — whichever's easiest
- Per-monitor overrides — exclude a monitor entirely, or scale how much it dims relative to
  the others
- **Migraine mode**: instant activation (a muted green tint, heavy dim, and contrast
  reduction, no fade-in delay — green rather than the warm tint you might expect, based on
  research on light and migraine photophobia; see [EVALUATION.md](EVALUATION.md)) via a
  global hotkey or the tray panel, with a gradual fade back to normal on deactivation, and an
  optional auto-off timer (disabled by default — a real migraine can last hours)
- Choose the hotkey/tray's default **Gentle** (early sensitivity) or **Strong** (full
  configured comfort) response; the local history distinguishes the two without making
  medical claims about either
- **Pause the schedule** for 30 min / 1 hour / 2 hours / until tomorrow — useful for
  color-sensitive work like photo/video editing
- **Emergency Restore Screen** via `Ctrl+Alt+Shift+R` or the tray panel — immediately clears
  dim/tint overlays, restores native gamma, and pauses scheduling for one hour
- Every screen stays at least 20% visible in every mode: the schedule, deep night, migraine
  relief and previews
- A tray panel for everyday actions and one main window (Today, Schedule, Migraine Mode, Breaks,
  Screens, Apps, History, General), with live sliders — color/brightness/contrast changes preview directly on
  your real screens before you commit to saving them
- **Portable**: run the downloaded exe directly with no installer, and optionally enable
  "Start with Windows" on the General page — no admin install required to try it
- "Identify Monitors" — flashes each display's internal name on-screen, since Windows'
  on-screen monitor numbers don't reliably match device enumeration order
- Optional **hardware brightness** for compatible external displays: every monitor must pass
  a reversible test first; approval follows its physical Windows device identity, and a failed
  command automatically quarantines the monitor and returns to the safer overlay fallback
- **Application-aware comfort rules**: either restore the native display or temporarily apply
  a built-in comfort plan while a selected editor, game, meeting, document, or media app is
  foreground, then safely resume the saved schedule; capture a foreground app directly from
  the tray instead of typing its executable name
- Optional **fullscreen presentation guard**: restore the native display during a fullscreen
  presentation, video, or game, then resume safely when leaving fullscreen
- Ambient-light compensation is optional, sensor-only, and rate-limited so changes in room
  lighting adapt gradually; per-monitor dim and Kelvin matching adjustments preview live
- Optional update check (General → Updates, **off by default**) —
  once a day at most, checks for a newer release (pre-releases included unless you turn that
  off) and links to it; never downloads or installs anything automatically
- Optional **20-20-20 break reminders** that count the time you are actually at the computer
  (not a fixed timer) and appear as a small window on the monitor you are using, with Start /
  In 5 minutes / Skip (or as a quiet notification, with an optional sound). They wait while
  Migraine Mode is on, during full-screen work, while you are on a call (a camera in use, or the
  microphone in use by a calling app — read locally from Windows' own privacy records, nothing is
  recorded or sent), and outside hours you choose; the break length is yours to set (10–120 seconds,
  20 by default). An optional second reminder, off by default, asks you to **stand up and move** every
  30–180 minutes (three minutes away from the computer counts as having done so). The app shows
  when the next break is due (or why it is waiting), can show a test reminder, start a simple
  always-dismissible focus timer, and snooze for the session
- Optional, local **break and screen-time history** (off by default): reminders shown, breaks taken, time at
  the computer, next to your Migraine Mode records, with a plain summary on the History page, a daily-summary CSV
  export, and — once there are a couple of weeks of records — a careful comparison of days with and without
  Migraine Mode that describes your own records and never claims a cause
- Optional **light/dark theme that follows the schedule** (off by default): Windows switches to its dark theme
  as evening comes in and back to light in the morning, only at that turn of the day so a manual switch is
  never undone; it never touches High Contrast
- **Display Capability Passport** in Diagnostics: a local, read-only explanation of each
  display's physical identity, DDC/CI eligibility, HDR state, and safest brightness backend;
  copy or refresh it for support, and view local Flicker Guard counters; it deliberately reports
  PWM, temporal dithering, spectrum, and medical suitability as unknown
- Built-in sensory comfort plans for balanced work, reading, colour-critical work, early
  sensitivity, and recovery—choose one temporarily on the Today page;
  comfort starting points, not treatment recommendations

## A note on how dimming works

Brightness uses a semi-transparent overlay by default rather than lowering a monitor's physical
backlight. Some monitors and laptops use PWM (pulse-width modulation) while dimming their
backlight, which some people find uncomfortable at low brightness; software cannot determine
whether a particular panel does. Compatible external monitors may instead use opt-in DDC/CI
hardware brightness, but only after a reversible test. That approval is tied to the physical
monitor rather than a transient Windows display number; any failed command quarantines the
monitor and immediately returns to the overlay fallback.

Some exclusive-fullscreen, protected-video, and HDR paths remain outside an ordinary desktop
window's control; use Emergency Restore Screen if a display ever becomes difficult to use.

## Known conflicts with other color-management tools

Color temperature is applied via the same OS-level gamma ramp mechanism Windows Night Light,
f.lux, and some GPU vendor "night mode"/color utilities also use. Two tools writing to that
state at once can cause visible flickering or color that "randomly" reverts. Monitor Wellness
warns you on startup if f.lux appears to be running (a reliable check); it does not attempt to
detect Windows Night Light's on/off state, since that would require parsing an undocumented,
unofficial registry format with no way to verify it holds across Windows versions — if your
screen color seems to fight itself, check Night Light and any GPU vendor color/night-mode
utility and turn off all but one.

## Status

See [CHANGELOG.md](CHANGELOG.md) for the current version and what changed in each release. A
full UX/accessibility audit pass has landed (see
[UX_AUDIT_IMPLEMENTATION_TRACKER.md](UX_AUDIT_IMPLEMENTATION_TRACKER.md)) and the app has been
built, covered by an extensive automated test suite (including tests that open the real main
window over fake displays, so the screens are never touched), and run for real on one Windows 11
3-monitor dev machine. Not yet: code-signed, tested on other hardware (GPU vendors, HDR displays, a
machine with a real ambient-light sensor — see [QA_CHECKLIST.md](QA_CHECKLIST.md) for exactly
what's outstanding), or reviewed by a lawyer (the EULA/Privacy Policy below are DIY drafts, not
legal advice). See [IMPLEMENTATION.md](IMPLEMENTATION.md) for the full build log and
architecture decisions, and [EVALUATION.md](EVALUATION.md) for an honest assessment of
engineering maturity and the actual strength of the scientific claims behind the
color/brightness choices — including where evidence is solid, where it's mixed, and where a
design choice is a reasonable comfort feature rather than a proven intervention.

Commercial release prerequisites, including code signing, external hardware QA, localisation,
and enterprise deployment decisions, are tracked in [RELEASE_READINESS.md](RELEASE_READINESS.md).
Practical enterprise and localisation/accessibility implementation standards are in
[ENTERPRISE_DEPLOYMENT.md](ENTERPRISE_DEPLOYMENT.md) and
[LOCALIZATION_AND_ACCESSIBILITY.md](LOCALIZATION_AND_ACCESSIBILITY.md).

## Support

Bug reports and questions: [GitHub Issues](https://github.com/cbroadhurst77/monitor-wellness/issues).
For day-to-day setup, safety recovery, hardware-brightness testing, and accessibility guidance,
see the [User Guide](USER_GUIDE.md).

## Documentation map

Current, user-facing: this README, [USER_GUIDE.md](USER_GUIDE.md), [CHANGELOG.md](CHANGELOG.md),
[PRIVACY.md](PRIVACY.md), [ENTERPRISE_DEPLOYMENT.md](ENTERPRISE_DEPLOYMENT.md),
[LOCALIZATION_AND_ACCESSIBILITY.md](LOCALIZATION_AND_ACCESSIBILITY.md).

Development log and decisions (kept up to date): [IMPLEMENTATION.md](IMPLEMENTATION.md),
[QA_CHECKLIST.md](QA_CHECKLIST.md), [RELEASE_READINESS.md](RELEASE_READINESS.md).

Review history (point-in-time snapshots; findings may since have been fixed, so verify against
the code before treating any item as open): [TECHNICAL_UX_REVIEW.md](TECHNICAL_UX_REVIEW.md),
[INDEPENDENT_REAUDIT.md](INDEPENDENT_REAUDIT.md), [GAP_ANALYSIS_2026-07.md](GAP_ANALYSIS_2026-07.md),
[UX_AUDIT_IMPLEMENTATION_TRACKER.md](UX_AUDIT_IMPLEMENTATION_TRACKER.md),
[EVALUATION.md](EVALUATION.md). Source comments cite these files by name, so they stay in the
repository root.

## Building from source

Requires the .NET 10 SDK (LTS) and Windows.

```bash
dotnet build src/MonitorWellness/MonitorWellness.csproj -c Debug
```

To produce a self-contained single-file executable (no separate .NET runtime install
required to run it):

```powershell
dotnet publish src/MonitorWellness/MonitorWellness.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish
```

That output is fully portable — copy `MonitorWellness.exe` anywhere and run it directly, no
installer or admin rights needed. Use "Start with Windows" on the General page afterward if you
want it to launch automatically (that one step does need administrator approval, since it
registers a Task Scheduler entry — everything else about running the app doesn't).

CI runs `tools/Test-ReleasePackage.ps1`, which performs this exact publish and verifies the
exe exists, its version matches the csproj and installer, and it is self-contained. Run it
locally before tagging; add `-CompileInstaller` (needs Inno Setup 6) to also build the installer.
CI compiles the installer on master pushes and `v*` tags. No signing credentials are required.

## Building the installer

Requires [Inno Setup](https://jrsoftware.org/isinfo.php) 6+. Build the publish output above
first, then:

```powershell
"C:\path\to\Inno Setup 6\ISCC.exe" installer\MonitorWellness.iss
```

Produces `dist/MonitorWellness-Setup-<version>.exe`. The installer requires administrator
privileges to write to Program Files — expect a UAC prompt. It does not enable auto-start.
Users who want that behavior can explicitly choose **Start with Windows** on the General page,
which requests its own UAC approval.

## Release gate

Commercial releases must be Authenticode-signed and timestamped before distribution. This
project does not have a code-signing certificate yet, so no release has been signed. When one
exists, [tools/Sign-Release.ps1](tools/Sign-Release.ps1) does the signing (certificate from a .pfx
file, or from the `SIGNING_PFX_BASE64` / `SIGNING_PFX_PASSWORD` secrets in CI); sign the exe, rebuild
the installer from the signed exe, sign the installer, then verify both their signatures, versions,
and SHA-256 hashes before publishing:

```powershell
.\tools\Verify-Release.ps1 `
  -ApplicationPath .\publish\MonitorWellness.exe `
  -InstallerPath .\dist\MonitorWellness-Setup-<version>.exe `
  -ExpectedVersion <version> `
  -ManifestPath .\dist\MonitorWellness-<version>-release-manifest.json
```

The script intentionally fails for unsigned, invalidly signed, or version-mismatched artifacts.

## Why Task Scheduler instead of a Registry Run key for auto-start?

More robust across some edge cases a Run key doesn't handle well, and easier to cleanly
remove on uninstall. Registering it needs one UAC prompt; if that is cancelled or blocked by
IT policy (or a different administrator approves it), Monitor Wellness falls back to a
standard per-user Run entry for your own account and tells you. See [IMPLEMENTATION.md](IMPLEMENTATION.md) for the full reasoning behind
this and other architecture decisions (gamma ramp vs. DDC/CI, overlay window design, why
settings live in a JSON file instead of the registry, etc.).

## License

Proprietary as of v0.2.0 (31 July 2026) — see [LICENSE](LICENSE) and [EULA.md](EULA.md).
Versions published before that date remain available under the MIT License they were
originally released under; see LICENSE for the historical MIT text and the exact cutover.
Bundles one third-party asset (the location picker's world map) under its own license — see
[ATTRIBUTIONS.md](ATTRIBUTIONS.md).
