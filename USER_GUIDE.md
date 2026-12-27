# Monitor Wellness user guide

Monitor Wellness is a local Windows comfort tool. It changes the appearance of your desktop;
it is not a medical device and does not diagnose, treat, or prevent a condition.

## Start here

1. On first run, a three-step welcome asks where you are, offers two optional extras (break
   reminders and a daily comfort plan) and shows the two keyboard shortcuts to remember.
2. **Left-click** the tray icon near the clock to turn Migraine Mode on or off. **Right-click** it
   for the tray panel: what the screen is doing now, Migraine Mode, pause and resume, Restore
   screen, **Open Monitor Wellness** and Exit. When a break is close or due, snooze buttons appear too.
3. **Open Monitor Wellness** shows the main window. Its pages are **Today**, **Schedule**,
   **Migraine Mode**, **Breaks**, **Screens**, **Apps**, **History** and **General**.
4. On the **Schedule** page, set a location. The app uses its sunrise and sunset to move gradually
   between your day, night, and optional deep-night settings.
5. Changes preview on your own displays as you make them. Choose **Save changes** only when it is
   comfortable. **Revert**, or closing the window, discards what you have not saved.
6. Use **Pause warming and dimming** (Today page or tray panel) whenever you need native colour for
   colour-critical work. You can resume it from the same place.

The **Today** page shows the current status, a strip of the day's colour schedule with a marker
for now, pause and resume, and the built-in comfort plans.

## If the screen is difficult to use

Press **Ctrl+Alt+Shift+R** at any time, or choose **Restore screen** in the tray panel
(Emergency Restore Screen). It clears the app's tint and dimming, restores native gamma and any approved hardware
brightness, clears any temporary comfort plan, then pauses the schedule for one hour. This is
the quickest recovery route.

Every screen stays at least 20% visible in every mode, including the schedule, deep night,
Migraine Mode and previews, so no setting can black a screen out.

## How dimming works

By default, Monitor Wellness uses a translucent desktop overlay rather than reducing the
monitor's physical backlight. This keeps the monitor's configured backlight level unchanged.
It may avoid problems that some displays introduce when their backlight is lowered, but the app
cannot measure panel PWM, temporal dithering, spectrum, or medical suitability.

The overlay refreshes only after a short quiet period when Windows reports display-topology
changes. Ordinary app and window switching does not reapply display controls unless you enter
or leave a configured app-aware rule. If you still notice repeated flashes, turn off other
colour-management tools (Windows Night Light, f.lux, or GPU vendor night modes) so only one
tool changes colour. For exclusive-fullscreen, protected video, or HDR content, a normal desktop
overlay may not be visible; use windowed mode or Emergency Restore Screen.

For Remote Desktop, virtual-monitor software, and USB/indirect display paths, the **Screens**
page enables overlay-only compatibility mode by default. It avoids gamma-ramp
and physical-brightness commands on displays Windows explicitly identifies that way, while
keeping the reversible overlay dimmer available. Turn it off only after testing that exact
display path yourself.

## Display Capability Passport

Open **Screens → Display capability passport**. The report is local and
read-only. It shows the active displays Windows exposes to the app, stable hardware identity,
DDC/CI eligibility, HDR state, ambient-light-sensor availability, and the recommended brightness
backend.

Use it as an explanation of what this PC can expose—not a display-health or medical report.
An `unknown` result for PWM, dithering, spectral output, or medical suitability is intentional.

Use **Refresh** after docking, waking, or changing monitor settings. Use **Copy report** to put
the read-only report on the clipboard for a support request. The report also shows session-only
Flicker Guard counters: display-topology signals, coalesced refreshes, and unrelated
foreground-window display writes the app avoided. These counters contain no window titles,
settings, or personal content.

## Optional hardware brightness

External monitors that expose DDC/CI may offer physical brightness control in
the **Screens** page. It is off by default.

1. Check the Passport or the screen's card for availability.
2. Choose **Test hardware brightness** for that specific screen.
3. Confirm that the small, temporary change is safe and that it restores correctly.
4. Tick **Use the screen's own brightness control** and choose **Save changes** to opt in.

Approval follows the monitor's stable physical identity, not a temporary display number. If a
hardware command fails, the app quarantines that monitor and returns to the overlay fallback.
Hardware brightness is never set below 45%; lower settings are made up with the overlay.
Compatibility displays are kept out of DDC/CI control while overlay-only compatibility mode is
enabled, even if a driver appears to expose it.

## Comfort plans and profiles

On the **Today** page, use **Comfort plans** to choose Balanced,
Reading, Colour-critical, Early sensitivity, or Recovery. These are starting points, not
treatment recommendations. A plan does not alter your saved settings: it stays active until you
choose **Return to saved schedule**, select a different plan, or use Emergency Restore Screen, and
your choice is remembered until
midnight, even if the app restarts. A matching application rule set to **Restore native display**
still takes precedence for colour-critical work.

If you pick the same plan most days, set **General → Start each day with a comfort plan**.
It is applied each morning and whenever the app starts, as if you had picked it yourself; anything you pick yourself replaces it until midnight.

For work that needs an actually unmodified display, use **Restore native display** in an
application rule or pause warming and dimming. The Colour-critical plan is a least-adjusted comfort
starting point, not a substitute for native colour management.

Profiles, on the **General** page, save colour, brightness, and Migraine Mode choices for quick switching. Location,
monitor setup, and break reminders stay outside profiles so a profile cannot silently change
your display identity or reminder behaviour.

## App-aware comfort rules

On the **Apps** page, add an executable name such as `photoshop.exe` or
`powerpnt`. For each rule, choose either **Restore native display** (useful for colour-critical
work) or **Use comfort plan** (for example, Reading while Word is active). A comfort plan is
temporary: it does not alter saved settings, and the normal schedule resumes after you switch
away.

To avoid typing an executable name, use the app, then open Monitor Wellness and choose **Add the
app I was just using** on the Apps page. The app captures only the executable name; it never
copies the current window title, which you can choose to add manually as an optional condition.

An optional window-title phrase narrows a rule to a named meeting, presentation, or document.
For the same executable, a matching title-specific rule takes precedence over the general rule.
Window titles are used locally for matching only; they are not included in diagnostic bundles.

## Migraine Mode and breaks

Left-click the tray icon, use the tray panel or the **Migraine Mode** page, or use the configured
hotkey to toggle Migraine
Mode. It activates immediately and fades out gradually when deactivated to avoid an abrupt
brightness transition. Choose Gentle or Strong as a personal comfort preference; neither is a
medical treatment.

## Break reminders

The optional 20-20-20 reminder is off by default; turn it on, and choose how it behaves, in
on the **Breaks** page. It counts the time you are actually at the computer (not a fixed timer):
stepping away for five minutes, sleeping the PC or taking a break restarts the count. When it is
time, a small window appears in the corner of the monitor you are using with **Start 20 seconds**,
**I already took one**, **In 5 minutes** and **Skip** (or a quiet notification, if you prefer, with
an optional sound). It stays out of screen sharing by default.

A due reminder waits, and appears when the reason ends, while Migraine Mode is on, during
full-screen work, while you are on a call (a camera in use, or the microphone in use by a calling
app), when you have not touched the keyboard for two minutes, and outside any hours you set. If you
skip three in a row, the app offers to make them less frequent.

You can also add a **stand-up reminder** (every 30 to 180 minutes; three minutes away from the
computer counts as having stood up) and choose the break length. The **Breaks** page shows when the next
break is due, or why one is waiting, and has **Show a test reminder**, a dismissible focus timer, and
**Snooze reminders** (30 minutes, an hour, or until 08:00; snoozes are local to the current
session and clear if reminders are disabled). An optional local break history, off by default, is
kept next to the Migraine Mode history, with a daily CSV export, on the **Breaks** page.

## Fullscreen presentations

On the **Screens** page, you can opt in to the fullscreen presentation guard. It
temporarily restores native gamma, dimming, and approved hardware brightness when Windows
identifies a fullscreen presentation, video, or game. It is off by default: leave it off if you
need your comfort settings during fullscreen work. Migraine Mode and Emergency Restore remain
available independently.

## Privacy, support, and accessibility

Settings, optional local history, and logs remain on this PC. Location search happens only when
you ask it to; update checks are opt-in. See [PRIVACY.md](PRIVACY.md) for the full policy.

When local history is enabled, the **History** page compares activations in the last seven days
with the preceding seven days. It is a private activity record to help you notice your own use,
not a symptom tracker, diagnosis, or medical insight.

The app supports keyboard operation, Windows contrast themes, colour filters, and scaling, but
it currently ships in English only. For a problem report, use **General → Export
Diagnostic Bundle**, review the bundle before sharing it, and include your Windows, monitor, and
GPU details.
