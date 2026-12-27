# Monitor Wellness — Manual QA Checklist

This is the "test it on real hardware I don't have" gap called out when assessing
commercial readiness: this app has so far only been run and clicked through on one
development machine. Before charging money for it, run through this on at least a
handful of genuinely different machines — a free (your own time) but real requirement.

Track results as: machine description → date → pass/fail/notes. Any FAIL below is a
release blocker; anything under "Nice to confirm" is lower priority.

## Machines to cover (aim for as much variety as you have access to)

- [ ] An **Intel** integrated GPU machine
- [ ] An **AMD** GPU machine
- [ ] An **Nvidia** GPU machine
- [ ] At least one machine on **Windows 11**, one on **Windows 10** (1903+)
- [ ] A **laptop** (ideally one with a real ambient light sensor, to test that feature
      for real rather than relying on the "no sensor found" fallback path)
- [ ] A machine with an **HDR display turned on** (the app's own code and UI already
      flag this as untested — confirm what actually happens, good or bad)
- [ ] A genuine **multi-monitor** setup with mixed resolutions/DPI
- [ ] A machine with **f.lux or Windows Night Light** already running (conflict
      detection — confirm the balloon fires and the wording makes sense)

## Install / uninstall

- [ ] Fresh install via `MonitorWellness-Setup-X.Y.Z.exe` completes without error
- [ ] Desktop shortcut task (if selected) is created; app launches from it
- [ ] Auto-start is **not** registered by installation alone (check Task Scheduler for the
      absence of the "MonitorWellness" task)
- [ ] Explicitly enable **Start with Windows** on the General page, approve the UAC prompt,
      and verify the task targets the installed executable with limited rights
- [ ] **Reboot the machine** and confirm the app starts on logon only after that explicit
      opt-in (see the app's "Auto-start Diagnostics" panel for this distinction)
- [ ] Uninstall removes the Start Menu entries, shortcut, and scheduled task
- [ ] Uninstall does **not** delete `%AppData%\MonitorWellness\` (settings/history are
      user data, kept deliberately — confirm this is still the desired behavior)
- [ ] Reinstalling after uninstall picks up the previous settings

## First run

- [ ] The welcome appears only on first run and has three steps (location, extras, shortcuts);
      Back, Next, skipping the location and Finish all work, and nothing changes unless chosen
- [ ] At 100% and 200% scaling every step fits on screen with nothing clipped
- [ ] HDR / f.lux / hotkey-conflict / auto-start-drift balloons (whichever apply on
      that machine) appear staggered, not all at once, and only after the welcome closes

## Tray panel

- [ ] Left-click the tray icon toggles Migraine Mode; right-click opens the panel
- [ ] The panel is wholly on screen with the taskbar on each edge and on mixed-DPI monitors,
      and closes on Escape or clicking elsewhere
- [ ] Every panel action works, including snooze when a break is due, Open and Exit

## Main window

- [ ] Opens from the tray panel; all eight pages are reachable by mouse and keyboard
- [ ] Every slider on the Schedule and Migraine Mode pages live-previews on the real screen,
      smoothly, while dragging (not just after release)
- [ ] Previews end on changing page, closing the window and exiting the app
- [ ] Save changes, Revert, closing without saving and Reset to defaults behave as expected
- [ ] Day, Night and Deep-night brightness sliders stop at 20% and Migraine opacity stops at
      80%; typing a value beyond either limit is held at the limit
- [ ] For each detected DDC/CI display, run **Test hardware brightness**. Confirm the backlight
      dims only modestly, returns to its exact original value on every dialog exit path, and only
      then opt in and Save changes
- [ ] Confirm a previously approved hardware-brightness monitor is still correctly identified
      after reconnecting through a dock or different port; its approval must follow the physical
      monitor, not a `DISPLAYn` number
- [ ] On a hybrid-GPU or docked machine, confirm every active display receives a distinct
      physical identity before enabling scheduled hardware brightness. If Windows reports a
      duplicate identity, Monitor Wellness must keep hardware brightness disabled for all
      matching displays and retain the overlay fallback.
- [ ] Force or simulate one DDC/CI command failure. Confirm the monitor is quarantined, no
      further automatic hardware commands are attempted, and overlay dimming remains usable
- [ ] Kelvin safety warning appears/disappears correctly at the low end of the Day/Night
      sliders
- [ ] Hex-color and bedtime fields show inline warnings (not a popup) for invalid input
- [ ] Today page: status and day strip match what the screen is doing, including after midnight
- [ ] With Windows set to dark mode: open the main window, tray panel, welcome, About and
      Troubleshooting — confirm readable text in all of them
- [ ] Flip Windows' light/dark theme **while a window is already open** — confirm it
      re-themes live rather than needing a reopen
- [ ] Turn on a Windows High Contrast theme: every window and page uses the system colours and
      stays readable, including while already open
- [ ] Tab through every window with the keyboard and again with Narrator: focus is visible,
      order is sensible and every control is announced with a name
- [ ] Change a screen's Dim amount and Colour offset. Confirm the edit previews live, invalid
      text falls back safely, and Save changes preserves the matched result
- [ ] Add an application comfort rule (e.g. `notepad.exe`), save, and switch to that app.
      Confirm overlays, gamma changes, and opted-in hardware brightness restore; switch away
      and confirm the normal schedule resumes without flashing

## Migraine Mode

- [ ] Tray left-click, hotkey, tray panel and Migraine Mode page all trigger it; visual change is instant
- [ ] Set the default response to Gentle, then use tray left-click and the global hotkey;
      confirm both use the gentler response while **Turn on (full comfort)** remains full intensity
- [ ] Deactivation always fades smoothly over ~20s, never abrupt
- [ ] Auto-revert timer (if set) actually fires
- [ ] Rating prompt appears after deactivation when both History and the rating prompt
      are enabled; "Don't ask again" actually stops future prompts

## Multi-monitor / topology changes

- [ ] Unplug/replug a monitor (or change display arrangement) while the app is running
      — confirm gamma/overlay rebuild without a crash and without leaving a stuck tint
      on any screen
- [ ] Sleep/resume: confirm color and dim state are correctly reapplied on wake
- [ ] If a DDC/CI monitor is opted in, unplug/replug it, use Emergency Restore Screen, and
      exit the app; confirm its original physical brightness is restored in each case
- [ ] While dimming is active, repeatedly open/close ordinary windows, notifications, Game
      Bar, and an always-on-top app; confirm the screen never flashes or pulses
- [ ] Confirm the normal schedule never dims any display below 20% visible, even with a
      per-monitor dim multiplier above 1.0

- [ ] On a mixed setup where one display rejects gamma control (remote/virtual/USB/indirect
      or a driver that refuses the ramp), confirm the scheduled dim still darkens that display
      and the 20% floor still holds
- [ ] HDR on/off and driver gamma-ramp rejection: confirm no stuck colour, and the debug log
      records the rejection
- [ ] Dock/undock and remote-desktop connect/disconnect: confirm the schedule resumes
- [ ] For any failure record: Windows version, GPU/driver, display path, expected vs observed

## Emergency recovery (release blocker)

- [ ] Press `Ctrl+Alt+Shift+R` while the schedule is dimming: all adjusted monitors become
      immediately usable, gamma returns to native, and the tray panel says the schedule is paused
      for one hour
- [ ] Trigger Emergency Restore Screen while Migraine Mode is active or fading: it must stop
      the effect immediately and it must not reappear during the pause
- [ ] Deliberately reserve `Ctrl+Alt+Shift+R` in another application before launching Monitor
      Wellness: confirm the startup warning appears and the tray panel's Restore screen
      still works
- [ ] On an HDR display and while playing protected/exclusive-fullscreen video, confirm the
      recovery action leaves the desktop usable afterward; document any overlay limitation

## Update checker (new — see General → Updates)

- [ ] Off by default — confirm no network call happens unless explicitly turned on
      (check Task Manager / a network monitor, or just trust the code path if you've
      read it)
- [ ] With it on, confirm a balloon appears if a newer GitHub release exists, and that
      clicking it opens the release page in a browser
- [ ] Confirm it does **not** re-check more than once/day across repeated app restarts

## Nice to confirm (lower priority)

- [ ] Export/Import Settings round-trips correctly
- [ ] Export History (CSV) opens cleanly in Excel/a text editor
- [ ] Profiles: Save As / Load / Delete all work as expected
- [ ] Break reminder balloon fires on schedule and is skipped during Migraine Mode
- [ ] Break reminder is also skipped while a full-screen app is foreground and after two or
      more minutes away from the keyboard; it must not produce an immediate catch-up balloon
      on return
- [ ] Start a 20-second focus break from the Breaks page. Confirm the timer is optional, can be
      dismissed with the button or Escape, and never dims the screen or captures input
