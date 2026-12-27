# UI spike result: WPF UI

**Date:** 2026-12-24
**Decision:** GO (WPF UI), provisional until the checks marked "not run" below are done.

Versions: WPF-UI 4.3.0, WPF-UI.Tray 4.3.0, CommunityToolkit.Mvvm 8.4.2. Base commit d6696a3.

## Measurements

| Measure | Current app | Spike | Spike without the packages | Added by packages | Limit |
|---|---|---|---|---|---|
| Published exe, bytes | 199,670,809 | 205,261,769 | 198,441,977 | 6,819,792 | |
| Compressed (xz -9), bytes | 53,252,328 | 54,394,200 | 52,493,092 | 1,901,108 (about 1.9 MB) | 10 MB |
| Private memory after 60 s idle, median of 3 | 103.3 MB | 70.9 MB | 63.2 MB | about 7.7 MB | 20 MB |

The spike has none of the app's features, so compare it with the package-free spike, not with the app.

## Checks

| Check | Result |
|---|---|
| Every flyout button reachable with Tab, and focus stays in the flyout | Pass. Order puts Exit before Schedule; fix in the real flyout. |
| Operating each control with Enter or Space | Not run |
| Every focusable control has a UI Automation name (flyout and sliders) | Pass |
| Narrator reads each control | Not run |
| Escape closes the flyout | Pass |
| Click-away closes the flyout | Pass (focus moved to another window) |
| High Contrast readable | Not run. The spike forces the Light theme, so expect work here. |
| Correct at 100% and 200% scaling | Not run |
| Opens above the migraine-mode overlay without a white flash | Not run |
| Tray icon: left-click and right-click behave differently | Not run |

## Findings for the real build

- The Schedule window has no title bar, so no visible close button. A `FluentWindow` needs a `ui:TitleBar`.
- The flyout has `ShowInTaskbar=False`, so `Process.MainWindowHandle` is zero. Test scripts must enumerate windows by process id.

## Rulings

- Inno Setup is not installed, so installer growth is estimated with xz -9 (the same LZMA family). Cost if wrong: small; the margin is about 8 MB.
- No `om` recall or record was done: the `om` tools are not connected in this session.
