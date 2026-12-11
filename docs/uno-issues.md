# Uno Platform issues met in this app

Gaps and behaviour differences from WinUI found while building the app. Each entry says
what was seen, on which head and Uno.Sdk, and what the app does about it.

## Open ComboBox items are missing from UI Automation (Skia desktop on Windows)

- **Seen:** Uno.Sdk 7.1.0-dev.70, `net11.0-desktop`, 2026-12-11.
- **What:** Expanding the Settings theme `ComboBox` through UIA works, but its items never
  appear in the automation tree, and the ComboBox has no value pattern. WinUI exposes the
  open items as list items that automation can select.
- **Impact:** Automation and screen readers cannot pick a value without keystrokes.
- **Workaround:** None in the app; UI scripts post Down/Enter to the window.
- **Status:** Not yet compared against WinUI side by side or filed upstream.
