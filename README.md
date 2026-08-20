# fusion_pad_win

Mac-like trackpad gestures for Autodesk Fusion on Windows.

Official repository: [TakutoMuramatsu/fusion_pad_win](https://github.com/TakutoMuramatsu/fusion_pad_win)

`fusion_pad_win` is a lightweight Windows tray application that reads Windows
Precision Touchpad Raw Input and converts two-finger gestures to Autodesk Fusion's
standard mouse navigation input. Input is injected only while `Fusion360.exe` owns
the foreground window and the pointer is over Fusion's 3D canvas.

| Precision Touchpad gesture | Autodesk Fusion operation | Injected input |
|---|---|---|
| Two-finger translate | Pan | Middle mouse drag |
| Shift + two-finger translate | Orbit | Physical Shift + middle mouse drag |
| Two-finger pinch | Zoom | Mouse wheel |
| Two fingers over Browser, Data panel, or other Fusion UI | Native scrolling | None |
| One finger or any gesture outside Fusion | Normal Windows behavior | None |

## Fusion setup

In Autodesk Fusion, configure:

1. **Preferences → General → Pan, Zoom, Orbit shortcuts → Fusion**
2. Turn **Use Windows touchpad for gestures** off.

With this preset, Fusion maps middle mouse drag to Pan, Shift + middle mouse drag
to Orbit, and mouse wheel to Zoom.

## Configuration

Open Settings from the notification-area icon. The left navigation is organized as:

- **Fusion の設定** — Fusion preference steps and gesture mapping
- **タッチパッド** — Pan, Orbit, and Zoom sensitivity; independent Pan and Orbit
  X/Y inversion; Zoom inversion
- **ログ** — low-frequency gesture diagnostics and log export
- **アプリ** — Windows 自動起動と管理者権限での実行
- **About** — version information and project links
- **ライセンス** — the full MIT License text and original-project attribution

Touchpad settings are applied immediately and saved to
`%LOCALAPPDATA%\fusion_pad_win\preferences.json` when Settings closes. Low-level
classification thresholds, dead zones, dominance, wheel step, and timeout remain
centralized in
[`GestureSettings.cs`](src/fusion_pad_win/settings/GestureSettings.cs).

## Safety and input scope

- Pan/Orbit versus Zoom classification is fixed after the start dead zone and remains
  stable until the two contacts end, change identity, time out, or Fusion loses focus.
- The Fusion surface below the cursor is classified once when two contacts begin.
  Only the 3D canvas enables navigation conversion; Browser, Data panel, toolbars,
  palettes, and other controls retain Fusion's native scrolling for the full gesture.
- During a Pan/Orbit drag, pressing or releasing physical Shift immediately switches
  between Orbit and Pan without requiring the fingers to be lifted.
- During Pan/Orbit, a click-through cursor copy remains fixed at the starting point
  while the hidden native cursor supplies the relative movement required by Fusion.
- Every cancellation path releases an injected middle mouse button.
- Same-direction native touchpad wheel inertia is suppressed for a bounded quiet
  period after a two-finger gesture ends, preventing a fast Pan/Orbit release from
  turning into Fusion Zoom. A changed direction or foreground ends suppression.
- No cursor, button, or wheel input is injected outside Autodesk Fusion.
- A low-level mouse hook suppresses Windows' duplicate native wheel input only while
  Fusion owns the same foreground window and exactly two touchpad contacts are being
  processed. The hook runs on a dedicated message thread so Raw Input and cursor
  injection never wait behind it. Injected wheel events and all wheel events outside
  that scope pass.

Debug builds log contact coordinates, center/distance deltas, classification values,
Shift state, gesture state, middle-button transitions, and wheel accumulation.

## Build

Open [`fusion_pad_win.sln`](fusion_pad_win.sln) in Visual Studio 2022 with the .NET
10 SDK, Windows App SDK, and Windows application development workload installed, or
build from a Developer PowerShell:

```powershell
dotnet build fusion_pad_win.sln -c Debug -p:Platform=x64
```

The main output assembly and executable are named `fusion_pad_win` and
`fusion_pad_win.exe`.

## Repository layout

```text
fusion_pad_win/
├─ src/
│  ├─ fusion_pad_win/          # tray app, gesture engine, settings UI
│  └─ fusion_pad_win.Elevator/ # optional elevated-startup helper
├─ installer/                  # Inno Setup definition
├─ scripts/                    # build, icon, and license collection scripts
├─ LICENSE
├─ THIRD_PARTY_NOTICES.md
└─ fusion_pad_win.sln
```

## Install and start with Windows

The recommended distribution is the per-user installer generated at
`dist/installer/fusion_pad_win-Setup-0.1.23-x64.exe`. It does not require
administrator privileges and installs the app under
`%LOCALAPPDATA%\Programs\fusion_pad_win`.

The installer enables **Start with Windows** by default. This can be disabled
during installation or changed later from **アプリ → Windows 起動時に自動起動**.
Uninstalling the app removes its normal per-user startup registration.

While running, `fusion_pad_win` appears in the Windows notification area. Windows
may initially place it under the **Show hidden icons** (`^`) menu; it can be pinned
from **Settings → Personalization → Taskbar → Other system tray icons**.

For lightweight Release-build diagnostics, startup status is written to
`%LOCALAPPDATA%\fusion_pad_win\fusion_pad_win-status.log`. It records notification
icon creation, Precision Touchpad detection, Raw Input registration, the first
touch input, and Fusion foreground detection. Fatal errors are written separately
to `fusion_pad_win-error.log` in the same directory.

To rebuild the installer, install Inno Setup 6 or 7 and run:

```powershell
.\scripts\build-installer.ps1
```

## Repository and license

`fusion_pad_win` is maintained in a fresh, standalone Git repository. It is not a
GitHub fork, and the commit history of the projects credited below is not included
in this repository. It is not affiliated with or endorsed by Autodesk or those
projects' maintainers.

This project is based on
[ClementGre/ThreeFingerDragOnWindows](https://github.com/ClementGre/ThreeFingerDragOnWindows)
and retains its Raw Input/HID parsing, contact tracking, WinUI lifecycle, and
`SendInput` mouse injection foundations.

The Precision Touchpad parsing foundation also contains code derived from
[emoacht/RawInput.Touchpad](https://github.com/emoacht/RawInput.Touchpad).

Copyright for the original works remains with their respective authors. New work is
copyright Takuto Muramatsu and `fusion_pad_win` contributors. The project is
distributed under the [MIT License](LICENSE); dependency and inherited-code notices
are retained in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
