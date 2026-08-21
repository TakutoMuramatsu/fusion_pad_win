# Third-party notices

`fusion_pad_win` is an independently maintained derivative work. The notices
below are retained for inherited source code and libraries redistributed with
the Windows executable. They do not imply endorsement of `fusion_pad_win` by
the original authors or vendors. See [ATTRIBUTION.md](ATTRIBUTION.md) for the
source-provenance summary.

## Inherited source code

### ThreeFingerDragOnWindows

- Source: https://github.com/ClementGre/ThreeFingerDragOnWindows
- License: MIT
- Copyright (c) 2022 Clément Grennerat
- Retained license: [ThreeFingerDragOnWindows-MIT.txt](third_party/licenses/ThreeFingerDragOnWindows-MIT.txt)

`fusion_pad_win` retains portions of the Raw Input/HID parsing, contact tracking,
WinUI application lifecycle, and mouse injection code from this project.

### RawInput.Touchpad

- Source: https://github.com/emoacht/RawInput.Touchpad
- License: MIT
- Copyright (c) 2021 emoacht
- Retained license: [RawInput.Touchpad-MIT.txt](third_party/licenses/RawInput.Touchpad-MIT.txt)

Parts of the touchpad Raw Input implementation were originally derived from this
project. Each upstream license is preserved separately from the
[`fusion_pad_win` project license](LICENSE), so its original copyright notice
travels with source and binary distributions.

## Redistributed libraries

The following packages are included directly or transitively in the current
self-contained Windows build. Versions are recorded so that a release can be
audited against its NuGet dependency graph.

| Component | Version | Author/vendor | License |
|---|---:|---|---|
| H.NotifyIcon.WinUI, H.NotifyIcon, H.GeneratedIcons.System.Drawing | 2.3.2 | HavenDV | MIT |
| TaskScheduler | 2.11.0 | David Hall | MIT |
| Newtonsoft.Json | 13.0.3 | James Newton-King | MIT |
| Microsoft.Win32.SystemEvents | 9.0.1 | Microsoft | MIT |
| System.Drawing.Common | 9.0.1 | Microsoft | MIT |
| System.Numerics.Tensors | 9.0.0 | Microsoft | MIT |
| System.Diagnostics.EventLog | 8.0.0 | Microsoft | MIT |
| Microsoft.WindowsAppSDK | 1.8.251106002 | Microsoft | Package-supplied Windows App SDK terms and notices |
| Microsoft.WindowsAppSDK.AI | 1.8.39 | Microsoft | Package-supplied Windows App SDK terms |
| Microsoft.WindowsAppSDK.Base | 1.8.250831001 | Microsoft | Package-supplied Windows App SDK terms and notices |
| Microsoft.WindowsAppSDK.DWrite | 1.8.25090401 | Microsoft | Package-supplied Windows App SDK terms |
| Microsoft.WindowsAppSDK.Foundation | 1.8.251104000 | Microsoft | Package-supplied Windows App SDK terms |
| Microsoft.WindowsAppSDK.InteractiveExperiences | 1.8.251104001 | Microsoft | Package-supplied Windows App SDK terms |
| Microsoft.WindowsAppSDK.ML | 1.8.2109 | Microsoft and listed third parties | Package-supplied terms and third-party notices |
| Microsoft.WindowsAppSDK.Runtime | 1.8.251106002 | Microsoft | Package-supplied Windows App SDK terms and notices |
| Microsoft.WindowsAppSDK.Widgets | 1.8.250904007 | Microsoft | Package-supplied Windows App SDK terms |
| Microsoft.WindowsAppSDK.WinUI | 1.8.251105000 | Microsoft | Package-supplied Windows App SDK terms and notices |
| Microsoft.Windows.SDK.BuildTools | 10.0.26100.4654 | Microsoft | Microsoft Windows SDK license |
| Microsoft.Windows.SDK.BuildTools.MSIX | 1.7.20250829.1 | Microsoft | Microsoft Windows SDK license |
| Microsoft.Web.WebView2 | 1.0.3179.45 | Microsoft | Microsoft software license terms |
| Microsoft.Graphics.Win2D | 1.2.0 | Microsoft | Microsoft software license terms |
| .NET runtime | 10.x release used for publishing | .NET Foundation and contributors | MIT and bundled third-party notices |
| Inno Setup installer runtime | Release compiler version | Jordan Russell, Martijn Laan, and contributors | Inno Setup License |

Package license metadata and upstream terms:

- H.NotifyIcon: https://github.com/HavenDV/H.NotifyIcon/blob/master/LICENSE.md
- TaskScheduler: https://github.com/dahall/TaskScheduler/blob/master/license.md
- Newtonsoft.Json: https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md
- .NET runtime: https://github.com/dotnet/runtime/blob/main/LICENSE.TXT
- Windows App SDK: https://github.com/microsoft/WindowsAppSDK/blob/main/LICENSE
- Windows App SDK ML: https://www.nuget.org/packages/Microsoft.WindowsAppSDK.ML/1.8.2109
- WebView2: https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3179.45/license
- Win2D: https://www.nuget.org/packages/Microsoft.Graphics.Win2D/1.2.0
- Inno Setup: https://github.com/jrsoftware/issrc/blob/main/license.txt

## Binary-distribution notices

The release build copies all repository-retained source licenses and the
available package-supplied license/notice files into the `LICENSES` directory
beside `fusion_pad_win.exe`. This includes the Windows App SDK ML third-party
notice covering the ML runtime files present in the self-contained build, plus
the relevant .NET runtime third-party notices. The installer build also copies
the license from the exact Inno Setup compiler installation used for that build.

`Microsoft.Graphics.Win2D` 1.2.0 does not contain a standalone license file in
its NuGet archive. Its declared license metadata is retained in
[Microsoft.Graphics.Win2D-1.2.0-license-info.txt](third_party/licenses/Microsoft.Graphics.Win2D-1.2.0-license-info.txt)
for auditability; the referenced Microsoft terms remain controlling.

The collection script treats a missing required notice as a build failure. When
a dependency version changes, update this document and
`scripts/collect-third-party-licenses.ps1` together.
