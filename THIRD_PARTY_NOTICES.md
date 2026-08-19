# Third-party notices

`fusion_pad_win` is an independent derivative work. The notices below are retained
for inherited source code and libraries redistributed with the Windows executable.
They do not imply endorsement of `fusion_pad_win` by the original authors.

## Inherited source code

### ThreeFingerDragOnWindows

- Source: https://github.com/ClementGre/ThreeFingerDragOnWindows
- License: MIT
- Copyright (c) 2022 Clément Grennerat

`fusion_pad_win` retains portions of the Raw Input/HID parsing, contact tracking,
WinUI application lifecycle, and mouse injection code from this project.

### RawInput.Touchpad

- Source: https://github.com/emoacht/RawInput.Touchpad
- License: MIT
- Copyright (c) 2021 emoacht

Parts of the touchpad Raw Input implementation were originally derived from this
project. The MIT permission text applicable to both inherited projects is included
in [LICENSE](LICENSE).

## Redistributed libraries

The following packages are included directly or transitively in the current
self-contained Windows build. Versions are recorded so that a release can be
audited against its NuGet dependency graph.

| Component | Version | Author/vendor | License |
|---|---:|---|---|
| H.NotifyIcon.WinUI, H.NotifyIcon, H.GeneratedIcons.System.Drawing | 2.3.2 | HavenDV | MIT |
| TaskScheduler | 2.11.0 | David Hall | MIT |
| Newtonsoft.Json | 13.0.3 | James Newton-King | MIT |
| WinUICommunity.Components, Core, LandingPages | 6.9.0 | WinUICommunity | MIT |
| CommunityToolkit.Common | 8.2.1 | Microsoft | MIT |
| CommunityToolkit.WinUI.Animations, Extensions, Media | 8.0.240109 | Microsoft.Toolkit | MIT |
| Nucs.JsonSettings, Nucs.JsonSettings.Autosave | 2.0.2 | Nucs / Eli Belash | MIT |
| Castle.Core | 5.1.1 | Castle Project Contributors | Apache-2.0 |
| Microsoft.Win32.SystemEvents | 9.0.1 | Microsoft | MIT |
| System.Drawing.Common | 9.0.1 | Microsoft | MIT |
| System.Numerics.Tensors | 9.0.0 | Microsoft | MIT |
| System.Diagnostics.EventLog | 8.0.0 | Microsoft | MIT |
| Microsoft.WindowsAppSDK and component packages | 1.8.251106002 | Microsoft | Microsoft Windows App SDK license |
| Microsoft.Windows.SDK.BuildTools | 10.0.26100.4654 | Microsoft | Microsoft Windows SDK license |
| Microsoft.Windows.SDK.BuildTools.MSIX | 1.7.20250829.1 | Microsoft | Microsoft Windows SDK license |
| Microsoft.Web.WebView2 | 1.0.3179.45 | Microsoft | Microsoft software license terms |
| Microsoft.Graphics.Win2D | 1.2.0 | Microsoft | Microsoft software license terms |
| .NET runtime | 10.x release used for publishing | .NET Foundation and contributors | MIT and bundled third-party notices |

Package license metadata and upstream terms:

- H.NotifyIcon: https://github.com/HavenDV/H.NotifyIcon/blob/master/LICENSE
- TaskScheduler: https://github.com/dahall/TaskScheduler/blob/master/license.md
- Newtonsoft.Json: https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md
- WinUICommunity: https://github.com/WinUICommunity/WinUICommunity/blob/main/LICENSE
- Windows Community Toolkit: https://github.com/CommunityToolkit/Windows/blob/main/License.md
- Nucs.JsonSettings: https://github.com/Nucs/JsonSettings/blob/master/LICENSE
- Castle.Core: https://github.com/castleproject/Core/blob/master/LICENSE
- .NET runtime: https://github.com/dotnet/runtime/blob/main/LICENSE.TXT
- Windows App SDK: https://github.com/microsoft/WindowsAppSDK/blob/main/LICENSE
- WebView2: https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3179.45/license

The release build copies the license and notice files supplied by the relevant
NuGet packages, plus the .NET runtime license and third-party notices, into the
`LICENSES` directory beside `fusion_pad_win.exe`.
