# Privacy policy for fusion_pad_win

Last updated: August 19, 2026

`fusion_pad_win` is a local Windows utility that converts Precision Touchpad Raw
Input into Autodesk Fusion navigation input while Fusion is in the foreground.

## Data handling

- The application does not include telemetry, analytics, advertising, cloud
  functionality, user accounts, or automatic network communication.
- Touch contact coordinates and generated mouse input are processed locally and are
  not transmitted.
- Settings are stored locally in
  `%LOCALAPPDATA%\fusion_pad_win\preferences.json`.
- If diagnostics are enabled, local status, gesture, and error logs may contain
  device/input state needed for troubleshooting. These logs remain under
  `%LOCALAPPDATA%\fusion_pad_win` unless the user chooses to share them.
- Windows startup settings are stored in the current user's Windows configuration.

## Permissions

The normal per-user installation does not require administrator privileges. If the
user explicitly enables elevated startup, Windows Task Scheduler is used so the app
can receive input while an elevated Fusion window is active.

## Contact

Questions and privacy concerns can be reported through the independent project's
[GitHub issue tracker](https://github.com/TakutoMuramatsu/fusion_pad_win/issues).
