# Changelog

User-facing changes only — written for someone deciding whether to update, not a developer
picking the project back up. See [IMPLEMENTATION.md](IMPLEMENTATION.md) for the full
development log (architecture decisions, bugs found, why things work the way they do) and
[TECHNICAL_UX_REVIEW.md](TECHNICAL_UX_REVIEW.md) for the independent gap analysis driving
recent work.

## Unreleased

## 0.3.0 — A new window, tray panel and welcome

- **One window replaces Settings.** Pages for Today, Schedule, Migraine Mode, Breaks, Screens, Apps, History and General, with Save changes, Revert and Reset to defaults always in reach. The Today page shows what the screen is doing, the day's colour schedule, pause and resume, and the comfort plans.
- **Right-clicking the tray icon opens a panel instead of a long menu.** Migraine Mode, pause, Restore screen, Open and Exit, plus snooze when a break is due. Left-click still toggles Migraine Mode, and the hotkeys are unchanged.
- **A three-step welcome** for location, optional extras and the two shortcuts worth knowing.
- **A new look** that follows Windows light, dark and High Contrast themes.
- **No screen can be blacked out any more.** Every screen stays at least 20% visible in every mode (before, only the primary display did, and only for the normal schedule). Brightness sliders stop at 20%, migraine opacity stops at 80% (including the "Strong" preset), and the temporary 0% preview is gone. Lower saved values still load and are held at the limit. Migraine Mode and schedule previews now hand hardware brightness back without freezing the app: the tint appears at once, held light enough that the two kinds of dimming cannot take a screen below 20%, and reaches full strength when the monitor has been restored. A monitor that stops answering gets only as much overlay as keeps it that visible, so it can stay brighter than you set it until it responds.
- **Mild Migraine Mode is never brighter than the schedule already has the screen.**
- **Hardware brightness never goes below 45%.** Below that the overlay does the rest, so a low setting no longer shows at full brightness while the monitor is being written to. A monitor that could not be given its own brightness back is still treated as dimmed, and one that refused earlier is counted again as soon as it is asked again.

## 0.2.17 — Settings import keeps your app rules, refreshed docs

- **Importing a settings file no longer drops your application rules or the overlay-only compatibility preference.** Both were written by Export but silently ignored by Import (so a restored or moved configuration lost its per-app comfort rules and reset the compatibility option). A new test imports a file in which every setting has a non-default value and fails, naming the setting, if any of them does not arrive, so a future setting cannot be forgotten the same way. The settings an import deliberately leaves alone (first-run and one-time flags, the auto-start flag, the update-check time, and hardware-brightness approvals, which must never come from another PC's file) are listed with the reason.
- **The README and the public landing page are up to date.** The landing page now describes break reminders, the stand-up reminder, the remembered comfort plan, the optional history and the theme option, and says what the reminders read (locally, never the microphone or camera themselves). The README no longer states a version number or a test count. Tests keep both from going stale again.
- **Under the hood:** building the Settings window no longer probes your monitors' hardware-brightness support when tests build it (a slow real round trip, which made the test suite slow and intermittently unreliable), and the tests that read the shared data folder run one at a time.

## 0.2.16 — Your comfort plan is remembered, a Breaks tab

- **The comfort plan you pick is remembered.** A plan chosen from the tray (or "Return to saved schedule", or Emergency Restore) now lasts until midnight and survives a restart, instead of resetting every time the app starts. A new **Start each day with a comfort plan** setting (Settings > Profiles & History) applies your usual plan each morning and whenever the app starts, and changing it takes effect at once if you have not chosen anything today. Your log showed the Reading plan being picked again on most days.
- **The break prompt has an "I already took one" button.** For when you rested already (after a call, say): it counts as a break taken and restarts the count, instead of being skipped. If you skip three break (or stand-up) reminders in a row, the app offers, once a day, to make them less frequent and opens Settings > Breaks when you click it.
- **Settings has a Breaks tab.** Break reminders, the stand-up reminder and the break history moved out of the crowded Monitors tab (now just Monitors) into their own tab, and the first-run welcome has an optional "Breaks and comfort" step to switch on eye-rest reminders and pick a daily comfort plan (nothing changes unless you choose).
- **The Settings window is now covered by automated tests** that open the real window over fake displays (nothing appears on screen and your screens are untouched), so a change to it can be checked without trying it by hand. The user guide is updated for all of the above.

## 0.2.15 — Stand-up breaks, break history, a clearer tray

- **The tray menu says when your next break is due, and why one is waiting.** A line such as "Next break in about 12 min", "A break is due — waiting for your call to end", "Break reminders snoozed until 14:00" or "Outside your reminder hours (back at 08:00)". A new **Show a test reminder** item shows the reminder exactly as a real one would arrive (window or notification, with the sound if on), so you can check where it appears and how it looks.
- **Start-up is timed, and two slow steps no longer hold up the tray icon.** Every start now logs how long each step took (and flags any over a second), so a slow start says where the time went. The ambient-light sensor, which once stalled the app for 28 seconds right after a boot, is now opened in the background, and the check of whether "Start with Windows" is registered no longer runs before the tray menu appears (the menu first shows your saved choice, then corrects itself).
- **An optional stand-up reminder.** A second, longer-interval reminder (every 30 to 180 minutes; off by default) asks you to stand up and move. Three minutes away from the computer counts as having done so, it waits for calls and full-screen apps like the eye reminder, and if both come due together you get just the stand-up one (it rests your eyes too). The tray status line shows both.
- **Optional break and screen-time history, with a daily CSV export.** Off by default and local. Records reminders shown, whether you took, skipped or snoozed them, and time at the computer. Settings > Profiles & History shows the last 7 days in plain words and exports one row per day. Once there are about two weeks of records (at least three days with and three without Migraine Mode) it also compares those days, describing your own records and saying plainly that it is not a finding about cause.
- **An optional light/dark theme that follows the schedule.** Windows switches to its dark theme as evening comes in and back to light in the morning, using the same sun times (or fixed times) as the colour schedule. It changes only at that turn of the day, so a manual switch in between is not undone, it never touches High Contrast, and turning it off leaves the current theme.
- **Settings that had to be repaired are saved**, so you see the "some values were reset" notice once, not at every launch (the original file is still kept as a copy).
- **"Test HW" no longer freezes the Settings window.** The hardware-brightness test opens, dims and restores the monitor in the background.
- **Under the hood:** the code that writes the schedule to the displays can now be tested with fake monitors (12 new tests, checked by breaking the real code on purpose), and README, PRIVACY and ENTERPRISE_DEPLOYMENT describe the history and theme options.
- Documentation updated for call awareness, reminder hours, the prompt window and the tray Restart: the README, PRIVACY.md (what is read and what is not) and ENTERPRISE_DEPLOYMENT.md (registry keys read, command-line switches).

## 0.2.14 — Reminders that wait for your calls

- **Break reminders can wait for your calls.** While a camera is in use, or a microphone is in use by a calling app (Teams, Zoom, Webex, Skype, Slack, Discord, WhatsApp, a browser and similar), a reminder that comes due waits and is shown when the call ends, or after 90 minutes at most. Recorders and other tools that keep the microphone open all day do not count. It uses Windows' own record of which apps use the microphone and camera; nothing is recorded or sent. Turn it off in Settings > Monitors & Breaks.
- **Reminder hours.** "Only remind me between these times" (for example 08:00 to 18:00, or hours that run past midnight). Nothing is counted outside them, so the first reminder of the day is a full interval after they begin.
- **The reminder window appears on the monitor you are working on**, in its bottom-right corner (it was always on the main monitor).
- **Choose how to be reminded.** A small window (recommended) or a quiet notification only. An optional short sound, off by default.
- **Choose how long the break is** (10 to 120 seconds; 20 by default). The reminder, the Start button, the focus-break window and the tray menu all follow it.
- **A "Restart Monitor Wellness" item in the tray menu**, next to Exit. Closing the app, restarting it, or Windows signing out now gives the displays back straight away, and the log records the sequence.

## 0.2.13 — Break reminders that fire when they should

- **The break reminder no longer treats reading as a break.** Pauses in keyboard and mouse use of up to 5 minutes (reading, a video, a call) now count as time at the screen; only 5 minutes or more away restarts the count. A reminder that comes due while you have not touched the keyboard for 2 minutes is held until you are back, and dropped if you leave for good, so it no longer pops up on an empty screen.
- **Clicking a notification can no longer do something an earlier notification offered.** Every notification now clears what the previous one would have done on click (before, only the update and break notifications did), so a later one could still open an old release page.
- **The break prompt is left out of screen sharing and recordings** (using the same "hide the dimming overlay from screen capture" setting), so colleagues on a call do not see it.
- **A display that had its colour changed is handed back reliably.** Excluded, colour-accurate and HDR/remote displays are now returned to their native colour even after a display change or a failed colour write had cleared the app's record of changing them.
- **Settings shows the right per-monitor values on first open after upgrading**, even before the app has converted old display-number entries.

## 0.2.12 — Break reminders you can act on, steadier monitor settings

- **The break reminder now counts the time you are actually at the computer.** It used to fire on a fixed timer, so it could remind you a minute after you sat back down, or skip a whole cycle because you happened to be idle at that moment. Stepping away (2 minutes without keyboard or mouse), sleep, and taking a break all restart the count.
- **A reminder that was held back is shown when the reason ends.** If migraine mode, a fullscreen app or a snooze held it back, it now appears as soon as that clears instead of being skipped until the next cycle.
- **The reminder is a small window with buttons.** Start 20 seconds, In 5 minutes, or Skip, in the corner of the screen. It does not take focus from what you are typing, always appears (unlike a notification, which Focus Assist can hide), and goes away by itself after a minute. If it cannot be shown, the old notification is used. Finishing the 20-second timer counts as a break.
- **Snooze fixes.** "Until tomorrow" is now "Until morning (8:00)" (it used to end at midnight), the snooze items are greyed out when reminders are off, and saving unrelated settings no longer restarts the countdown.
- **Per-monitor settings follow the monitor, not Windows' display number.** Exclude, Color-accurate, dim multiplier and Kelvin offset are now stored against each monitor's hardware identity, so a dock, a new cable or a reboot can no longer move a setting onto a different screen. Existing settings are converted the first time each monitor is seen, and settings for monitors that are not connected are kept when you save.
- **Hardware (DDC/CI) brightness can no longer freeze the app.** Talking to a monitor now happens on a background thread. A monitor that is slow or hangs no longer delays the tray menu or the migraine and emergency-restore shortcuts; if it does not answer within 10 seconds the overlay dims that display instead.
- **One bad value no longer resets all your settings.** If a value in settings.json is out of range or the wrong type, only that value goes back to its default, you are told which, and the original file is kept. The previous settings are also kept as settings.json.bak, and the settings and the crash-recovery file are flushed to disk when saved, so a power cut cannot leave them empty.
- **Saving Settings no longer undoes things the app recorded meanwhile**, including a monitor that was just switched back to the overlay after a hardware-brightness failure.
- **Display fixes.** A monitor you exclude, or an HDR or remote display, is handed back to its native colour even if migraine mode had tinted it. The dimming overlay is raised back above other always-on-top windows every 30 seconds and re-checks its real size, and migraine relief is applied before anything is written to disk. After sleep the display is reapplied once monitors have settled.
- **Smaller changes.** Ambient-light brightness now changes at the same speed however often it is recalculated. A failure while migraine mode fades out ends the fade after three tries instead of repeating. The log no longer loses lines when several things write at once.

## 0.2.11 — Faster colour repair

- **Fewer redundant colour writes.** The 30-second tick used to rewrite every display's colour ramp (about 10 ms of driver work per display, on the UI thread). A display is now written only when the requested colour changed or the display no longer holds what we last set (another program reset it), and at least every 10 minutes regardless. Display changes, resume and unlock still rebuild the controllers and write for real.
- **Less disk work during display-change bursts.** The crash-recovery journal is rewritten only when a display is added or removed, not on every layout notification (they arrived every ~6 seconds for minutes in one log).
- **One display rebuild per burst.** Display-change notifications are now debounced (400 ms) in the gamma manager too, like the overlays and the schedule reapply already were, instead of rebuilding the controllers for every notification.
- **Quieter log.** The 30-minute break-reminder tick is logged when its outcome changes, plus every 6 hours, instead of every time (it was about a fifth of the log).
- **Colour reset by another program is fixed in seconds, not up to 30.** Every 5 seconds the app reads each display's ramp (about 1.5 ms) and reapplies its colour only if something else changed it (a game exiting, Night Light, an HDR toggle). Measured: recovery in 0.4–3.1 s. If something keeps resetting it (another colour tool), the quick check stands down for 10 minutes after 3 repairs in a minute so the two don't flicker, and the regular 30-second schedule carries on. Restoring the native colour (pause, native-display rule) turns the quick repair off, so it never forces our colour back.
- **A failed update check is retried sooner.** A timeout or offline start used to count as "checked today" and delay the next attempt by a day. It is now retried at the next 6-hour poll or launch.

## 0.2.10 — Memory update

### Changed
- The app now gives its idle memory back to Windows: once shortly after it starts and then about every
  10 minutes (not while Settings is open). In testing, the memory Task Manager shows for the idle app
  dropped from about 190 MB to about 65 MB. It only changes what is kept in RAM; anything the app needs
  is brought back on demand.
- The app file is no longer compressed (undoing the compression added in 0.2.7). Compressed, the app
  was unpacked into memory when it ran and used about 68 MB more RAM, and the installer download was
  about 20 MB larger. The app file on disk is back to about 190 MB, and the installer back to about
  53 MB.

## 0.2.9 — Faster startup and update-check update

### Changed
- The dimming overlay is now only on screen while it is actually dimming or tinting. In full daytime
  there are no overlay windows over your monitors at all (before, three invisible full-screen windows
  sat on top of everything all day). The app starts about 3 to 4 seconds faster (about 5 s before,
  about 2 s after, in tests on three monitors). (An earlier version of this note also claimed about
  120 MB less memory; that came from comparing differently packaged builds and was wrong.)
- Trade-off: because the overlay is no longer permanently on screen, the dimming part of migraine mode
  now appears about a quarter of a second after the shortcut (about 0.27 s in testing; the colour and
  contrast change is still immediate). The overlay windows are prepared in the background shortly after
  the app starts so it stays that quick.

### Fixed
- The update check can now find newer versions. It asked GitHub only for the "latest" release,
  which skips pre-releases, so it kept reporting 0.2.2 as the newest version and could never tell
  anyone about 0.2.5 to 0.2.8. It now looks at recent releases and includes pre-releases by
  default (Settings > Profiles & History, "Include pre-releases"; the update check itself is still
  off unless you turn it on).
- Changing the migraine shortcut to one another app already uses no longer leaves you with no
  shortcut: the new one is tried first, and if it is taken the previous one is kept and you are
  told.
- Setting up or removing "Start with Windows" now runs Windows' own `schtasks.exe` by its full
  system path instead of searching the app's folder first, which closes a way for a planted file
  to run when the app is used from a folder you can write to (such as Downloads).

## 0.2.8 — Display recovery and diagnostics update

### Fixed
- After the display layout changes (docking, a monitor waking, a resolution or HDR change) or you
  unlock your PC, the screen colour is now put back within about two seconds. Before, it could sit
  at neutral for up to 30 seconds until the next scheduled update, and Windows sometimes rejected the
  first colour change because the app was still holding an out-of-date connection to that display.
- If the app crashes on a background thread, the error is now written to the log (it used to leave
  no trace) and the app first tries to put your screen colour and monitor brightness back to normal.
- Error details in the log now include line numbers, which makes problems much quicker to track down.

### Changed
- Displays running in Windows HDR are now detected individually and at any time, not only at
  startup. While HDR is on for a display, Monitor Wellness only dims it and does not change its
  colour (colour changes are not reliable there), and tells you once when that happens. Turning HDR
  off brings colour warmth back. This follows the existing "overlay-only compatibility mode"
  setting, so you can switch it off if you would rather try colour changes on HDR.
- Internal: every file the app keeps now comes from one data-folder setting, which lets the
  settings, profiles, history and diagnostic-bundle code be tested for real. Test coverage of those
  went from none to about 80-90%.

## 0.2.7 — Recovery, reliability and schedule update

### Fixed
- If Monitor Wellness is closed abruptly (killed, crashed, or the PC loses power) while it has
  changed your screen colour or a monitor's own brightness, it now puts both back the next time
  it starts. Previously a monitor's dimmed brightness could be remembered as its "normal".
- Native/restore now returns a calibrated display to its colour-calibration curve instead of a
  plain linear one, so colour-accurate monitors keep their calibration when the schedule is
  paused, excluded, or the app exits.
- A "pause until tomorrow" or migraine auto-off that ended while the PC was asleep is now ended
  as soon as the PC wakes, rather than running on.
- After waking from sleep, migraine mode keeps its Mild setting and its auto-off time instead
  of restarting as a Full activation with a fresh timer.
- A single hiccup talking to a monitor (common right after wake or a dock change) no longer
  turns off hardware brightness for good: the app re-connects to the monitor and retries, and a
  monitor you had approved is retried automatically a few times (30 minutes, 2 hours, 12 hours)
  before it asks you to re-test it.

- Exporting a diagnostic bundle and opening the Display Capability Passport no longer freeze the
  tray while the app probes each monitor; they run in the background.
- Less constant background work: the app no longer looks up the foreground window every two
  seconds when you have no app rules and the full-screen guard is off, and the monitor list is
  reused for a couple of seconds instead of being re-queried several times a second during the
  migraine fade-out.
- The Windows account name is removed from file paths in the debug log and in diagnostic bundles
  (including lines already in an existing log when a bundle is made).
- The "Today: sunrise / sunset" line in Settings now uses your own calendar day, not the UTC
  date, which was wrong for some locations far from Greenwich.
- The auto-start diagnostics now say what the last result means (for example "the task is
  running now") instead of showing a bare number.
- No more false "auto-start seems to have been turned off" warnings at logon, and a faster
  start: the app now asks Windows' Task Scheduler directly instead of waiting on a slow command,
  and a check that can't complete is treated as "unknown", never as "off". A task that exists
  but has been disabled is now reported as disabled.
- A sensor that keeps failing (such as an ambient-light sensor) is now retried less often and
  logged once with its real error, instead of filling the log with identical lines.
- When Windows rejects a colour change, the app now re-creates its connection to that display
  and retries once, and the log says whether it was a transient state or a value that is
  genuinely too warm (it previously blamed the hardware for ordinary 5,000K values).
- "Start with Windows" no longer silently fails when the administrator prompt is cancelled or
  blocked, and no longer sets up auto-start for the wrong account when a different
  administrator approves the prompt. In both cases it now uses a standard entry for your own
  account and tells you it did.
- If your settings file can't be read (for example a hand-edited value is out of range),
  Monitor Wellness now keeps a dated copy (`settings.invalid-<date>.json`) and tells you,
  instead of quietly overwriting it with defaults the next time you save.
- The update check now also runs for a copy of the app that stays open for days, not only at
  startup, and tells you about each new release once.
- Upgrading while Monitor Wellness is running no longer fails or needs a reboot: the installer
  asks to close it first.

### Changed
- If you never chose a location, the app now says so instead of quietly using London's sunrise
  and sunset: a notice in Settings (with a "London is correct" button), a note in the status
  line and the tray tooltip, and a single reminder balloon on a later start. It goes away as soon
  as you pick your place or confirm London.
- Internal tidy-up with no change to how the app behaves: the schedule's decision order, the
  display-writing code, the break reminder and the tray menu were moved out of the largest source
  files, the settings window was split by topic, and the tests now run against the real app
  assembly.
- The dimming overlay is now hidden from screenshots, screen recordings and screen sharing, so
  other people see your real screen, not your dimmed and tinted view. This is on by default
  (Settings > Display); turn it off to capture exactly what you see. Needs Windows 10 version
  2004 or later.
- The standalone app file is about 60% smaller (82 MB instead of 199 MB) and the installed app takes about 110 MB less disk space, because it is now compressed inside its single file. The installer download is about 20 MB larger than before (74 MB instead of 53 MB), since an already-compressed app can't be compressed further by the installer.

### Added
- **Fixed clock times instead of the sun** (Settings > Schedule): choose when your day starts and
  when the evening starts, and no location is needed. The screen changes gradually around those
  times the way it does around sunrise and sunset, and deepens into night about two hours after
  the evening starts. It works for night shifts too (set the day to start in the evening).
- **Wake-up time** next to bedtime: the bedtime warmth and dimming now ends when you wake (easing
  off over half an hour) instead of always holding for about ten hours after bedtime. Leave it
  blank to keep the old behaviour.
- `MonitorWellness.exe --restore` (and a Start Menu shortcut, "Restore display (emergency)")
  puts your screen colour and any changed monitor brightness back to normal without starting
  the tray app.

## 0.2.6 — Maintenance update

### Changed
- No change to how the app looks or behaves. Internal tidy-up: the break-reminder snooze rules
  and the day/night schedule calculation were moved into separately tested components, and
  CI now builds and checks the installer on every release.

## 0.2.5 — Compatibility and reliability update

### Added
- Overlay-only compatibility mode is on by default for displays Windows explicitly identifies
  as Remote Desktop, virtual, USB, or indirect. It keeps gamma-ramp and physical-brightness
  commands away from those less predictable display paths while retaining the reversible
  dimmer overlay.
- Application-aware comfort rules can now apply a temporary built-in comfort plan while a
  chosen app or title-matched window is in the foreground. This does not save or overwrite the
  person's normal schedule; switching away restores it automatically.
- The tray menu now offers **Temporary Comfort Plan** for an immediate, non-persistent switch
  to Balanced, Reading, Colour-critical, Early sensitivity, or Recovery. Emergency Restore
  clears the temporary plan as part of returning the display to normal.
- The optional local History summary now compares the last seven days of recorded activity with
  the preceding seven days, while clearly distinguishing these personal records from medical
  insight.
- Break reminders can be snoozed from the tray for 30 minutes, an hour, or until tomorrow.
  Snoozes are session-only and do not alter saved preferences.
- Add Foreground App Rule captures the target executable from the tray without copying a window
  title, making application-aware rules quicker to set up without collecting document names.
- Optional fullscreen presentation guard restores the native display for fullscreen content and
  safely resumes afterward.
- Display Capability Passport now refreshes, copies its local report to the clipboard, and
  exposes privacy-preserving Flicker Guard session counters.
- Profiles & History now shows an optional weekly view of your own history (activations per
  week, and average helpfulness once a week has at least 3 ratings), with the date range and
  sample counts. Sparse data is shown as counts, not averages. It stays on your computer and is
  a personal record, not medical insight.

### Improved
- Switching between unrelated apps or windows no longer re-applies gamma and overlay state.
  This reduces unnecessary display churn while preserving immediate changes when an
  application-aware rule begins or ends.

### Fixed
- Scheduled dimming now reaches every active display that has a dim overlay, even when Windows
  refuses a gamma-ramp device context for it. Colour temperature still applies only to
  gamma-capable displays; exclusions and the primary-display brightness floor are unchanged.

### Changed
- Built and published on .NET 10 LTS (.NET 8 reached end of support on 10 November 2026). The
  release stays self-contained: no separate .NET install is needed.

## 0.2.3 — Sensory safety and comfort update

### Added
- **Display Capability Passport** under Diagnostics: a local, read-only explanation of the
  active displays, stable identity, HDR state, ambient-light availability, DDC/CI eligibility,
  and the safest brightness backend. It explicitly leaves PWM, temporal dithering, spectrum,
  and medical suitability as unknown when software cannot measure them.
- Five editable built-in comfort plans: Balanced, Reading, Colour-critical, Early sensitivity,
  and Recovery. They are previews and starting points, not treatment recommendations.
- Optional window-title conditions for application-aware comfort rules. A matching
  title-specific rule now takes precedence over a general rule for the same executable.
- Enterprise deployment and localisation/accessibility implementation guidance.

### Improved
- Display-topology notifications are coalesced before overlays rebuild, and unchanged overlay
  bounds are not repositioned. This reduces unnecessary topmost-window churn that could look
  like a flash during docking, app switching, or Windows display changes.
- CI now treats build warnings as errors.

## 0.2.2 — UX and reliability update

### Added
- An opt-in break reminder (the 20-20-20 rule): every N minutes, a tray balloon suggests
  looking at something ~20 feet away for ~20 seconds. Off by default; automatically skipped
  while Migraine Mode is active.
- An optional "how helpful was that?" prompt (1-5, or skip) after each Migraine Mode use, so
  the local History summary can show whether it's actually helping, not just how often it's
  used. Fully local and opt-in, alongside the existing history tracking.
- "Try Cooler & Brighter (A)" / "Try Warmer & Dimmer (B)" preset buttons for the Day/Night
  schedule, so the color temp/brightness values can be judged experientially first — the same
  idea already available for Migraine Mode's intensity.
- Export/Import Settings in the Settings window — back up everything (location, per-monitor
  setup, and preferences) to a file, or move it to another PC.
- Windows High Contrast mode is now respected: this app's own dark-theme styling steps aside
  and leaves system colors alone when High Contrast is on, rather than overriding them.
- Single-click the tray icon to toggle Migraine Mode instantly — no need to open the menu.
- "Help / About..." tray menu item reopens the welcome/onboarding screen at any time.
- "Open Logs Folder" tray menu item, for anyone filing a bug report.
- A collapsible "Why these colors?" section in Settings, next to the Day/Night Schedule and
  Migraine Mode sections, explaining what the underlying research does and doesn't show.
- A privacy note directly in Settings (previously only in the README).
- Exact numeric entry alongside every Day/Night/Migraine slider — type or paste a specific
  value instead of only dragging.
- Column headers above the per-monitor settings list, so the two number boxes per row are
  labeled instead of only explained by a hover tooltip.
- A startup warning if f.lux also appears to be running (it writes to the same underlying
  color-adjustment state this app does, and the two can visibly conflict).
- The app now refuses to run a second copy of itself at once, showing a message instead —
  previously two copies could run simultaneously and fight over the same monitors.
- A "Don't ask again" option directly on the post-Migraine-Mode rating prompt, so opting out
  doesn't require finding the same checkbox in Settings afterward.

### Fixed
- Settings window text (the privacy note, the "Why these colors?" evidence summaries, and
  every helper caption) is now larger and higher-contrast — much of it was small, low-contrast
  gray text that fell below accessible-contrast guidelines, which worked against the app's own
  purpose of reducing eye strain.
- The location search box and the world-map location picker now have proper labels for screen
  readers; previously the search box relied on a hover tooltip only, and the map had no
  accessible name at all.
- The welcome screen's "Migraine Mode gives instant relief" line has been softened to match
  the more careful language already used in the README and EVALUATION.md — describing what
  the tint is based on, not asserting a guaranteed clinical benefit.
- A rare internal error no longer silently leaves the app in an unrecovered state forever; it
  now attempts to recover automatically, and shows a visible warning if errors keep recurring.
- The HDR warning now actually works — a struct-layout mistake meant it likely never fired,
  even on an HDR-enabled display.
- Toggling "keep a local history" or "match ambient light" in Settings and then clicking
  Cancel now genuinely discards the change, matching what the window already told you it does.
- Excluding a monitor while the Settings window is open and a slider is being dragged no
  longer changes that monitor's color — it's now skipped entirely, as the checkbox describes.

## 0.1.0 — Initial release

- Day/night color temperature and brightness scheduling based on your location's real
  sunrise/sunset, with a third "deep night" bedtime-like phase.
- Migraine Mode: instant activation via hotkey or tray menu, with a research-backed muted
  green tint, contrast reduction, mild/full intensity presets, and an optional auto-off timer.
- Location entry by search, world-map click, or exact coordinates.
- Per-monitor overrides: exclude a monitor, keep one color-accurate, scale its dimming, or
  offset its color temperature independently of the rest.
- Pause the schedule for a fixed duration or until tomorrow.
- Saved profiles for quickly switching between preference sets.
- Portable — run the exe directly, with an in-app "Start with Windows" toggle that needs no
  separate installer.
- Dark mode for the Settings/onboarding windows, following the Windows app theme setting.
- No telemetry, no accounts, no network calls except an explicit, user-triggered location
  search.
