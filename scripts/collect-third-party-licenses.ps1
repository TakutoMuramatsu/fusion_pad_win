param(
    [Parameter(Mandatory = $true)]
    [string] $Destination,
    [Parameter(Mandatory = $true)]
    [string] $InnoSetupDirectory
)

$ErrorActionPreference = "Stop"

$destinationPath = [System.IO.Path]::GetFullPath($Destination)
$licensesPath = Join-Path $destinationPath "LICENSES"
New-Item -ItemType Directory -Path $licensesPath -Force | Out-Null
Get-ChildItem -LiteralPath $licensesPath -File | Remove-Item -Force

function Copy-NoticeFile {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Source,
        [Parameter(Mandatory = $true)]
        [string] $Name
    )

    if(-not (Test-Path -LiteralPath $Source -PathType Leaf)){
        throw "Required third-party notice was not found: $Source"
    }

    Copy-Item -LiteralPath $Source -Destination (Join-Path $licensesPath $Name) -Force
}

$nugetRoot = if($env:NUGET_PACKAGES){
    [System.IO.Path]::GetFullPath($env:NUGET_PACKAGES)
} else {
    Join-Path ([Environment]::GetFolderPath("UserProfile")) ".nuget\packages"
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot

$retainedNotices = @(
    @{ Path = "third_party\licenses\ThreeFingerDragOnWindows-MIT.txt"; Name = "ThreeFingerDragOnWindows-MIT.txt" },
    @{ Path = "third_party\licenses\RawInput.Touchpad-MIT.txt"; Name = "RawInput.Touchpad-MIT.txt" },
    @{ Path = "third_party\licenses\H.NotifyIcon-MIT.txt"; Name = "H.NotifyIcon-2.3.2-LICENSE.txt" },
    @{ Path = "third_party\licenses\TaskScheduler-MIT.txt"; Name = "TaskScheduler-2.11.0-LICENSE.txt" },
    @{ Path = "third_party\licenses\Microsoft.Graphics.Win2D-1.2.0-license-info.txt"; Name = "Microsoft.Graphics.Win2D-1.2.0-license-info.txt" }
)

foreach($notice in $retainedNotices){
    Copy-NoticeFile (Join-Path $repositoryRoot $notice.Path) $notice.Name
}

$packageNotices = @(
    @{ Path = "newtonsoft.json\13.0.3\LICENSE.md"; Name = "Newtonsoft.Json-13.0.3-LICENSE.md" },
    @{ Path = "microsoft.windowsappsdk\1.8.251106002\license.txt"; Name = "Microsoft.WindowsAppSDK-1.8.251106002-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk\1.8.251106002\NOTICE.txt"; Name = "Microsoft.WindowsAppSDK-1.8.251106002-NOTICE.txt" },
    @{ Path = "microsoft.windowsappsdk.ai\1.8.39\license.txt"; Name = "Microsoft.WindowsAppSDK.AI-1.8.39-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.base\1.8.250831001\license.txt"; Name = "Microsoft.WindowsAppSDK.Base-1.8.250831001-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.base\1.8.250831001\NOTICE.txt"; Name = "Microsoft.WindowsAppSDK.Base-1.8.250831001-NOTICE.txt" },
    @{ Path = "microsoft.windowsappsdk.dwrite\1.8.25090401\license.txt"; Name = "Microsoft.WindowsAppSDK.DWrite-1.8.25090401-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.foundation\1.8.251104000\license.txt"; Name = "Microsoft.WindowsAppSDK.Foundation-1.8.251104000-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.interactiveexperiences\1.8.251104001\license.txt"; Name = "Microsoft.WindowsAppSDK.InteractiveExperiences-1.8.251104001-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.ml\1.8.2109\license.txt"; Name = "Microsoft.WindowsAppSDK.ML-1.8.2109-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.ml\1.8.2109\ThirdPartyNotices.txt"; Name = "Microsoft.WindowsAppSDK.ML-1.8.2109-ThirdPartyNotices.txt" },
    @{ Path = "microsoft.windowsappsdk.runtime\1.8.251106002\license.txt"; Name = "Microsoft.WindowsAppSDK.Runtime-1.8.251106002-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.runtime\1.8.251106002\NOTICE.txt"; Name = "Microsoft.WindowsAppSDK.Runtime-1.8.251106002-NOTICE.txt" },
    @{ Path = "microsoft.windowsappsdk.widgets\1.8.250904007\license.txt"; Name = "Microsoft.WindowsAppSDK.Widgets-1.8.250904007-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.winui\1.8.251105000\license.txt"; Name = "Microsoft.WindowsAppSDK.WinUI-1.8.251105000-LICENSE.txt" },
    @{ Path = "microsoft.windowsappsdk.winui\1.8.251105000\NOTICE.txt"; Name = "Microsoft.WindowsAppSDK.WinUI-1.8.251105000-NOTICE.txt" },
    @{ Path = "microsoft.windows.sdk.buildtools.msix\1.7.20250829.1\sdk_license.txt"; Name = "Microsoft.WindowsSDK-1.7.20250829.1-LICENSE.txt" },
    @{ Path = "microsoft.windows.sdk.buildtools.msix\1.7.20250829.1\NOTICE.txt"; Name = "Microsoft.WindowsSDK-1.7.20250829.1-NOTICE.txt" },
    @{ Path = "microsoft.web.webview2\1.0.3179.45\LICENSE.txt"; Name = "Microsoft.WebView2-1.0.3179.45-LICENSE.txt" },
    @{ Path = "microsoft.web.webview2\1.0.3179.45\NOTICE.txt"; Name = "Microsoft.WebView2-1.0.3179.45-NOTICE.txt" },
    @{ Path = "microsoft.win32.systemevents\9.0.1\LICENSE.TXT"; Name = "Microsoft.Win32.SystemEvents-9.0.1-LICENSE.txt" },
    @{ Path = "microsoft.win32.systemevents\9.0.1\THIRD-PARTY-NOTICES.TXT"; Name = "Microsoft.Win32.SystemEvents-9.0.1-ThirdPartyNotices.txt" },
    @{ Path = "system.diagnostics.eventlog\8.0.0\LICENSE.TXT"; Name = "System.Diagnostics.EventLog-8.0.0-LICENSE.txt" },
    @{ Path = "system.diagnostics.eventlog\8.0.0\THIRD-PARTY-NOTICES.TXT"; Name = "System.Diagnostics.EventLog-8.0.0-ThirdPartyNotices.txt" },
    @{ Path = "system.drawing.common\9.0.1\LICENSE.TXT"; Name = "System.Drawing.Common-9.0.1-LICENSE.txt" },
    @{ Path = "system.drawing.common\9.0.1\THIRD-PARTY-NOTICES.TXT"; Name = "System.Drawing.Common-9.0.1-ThirdPartyNotices.txt" },
    @{ Path = "system.numerics.tensors\9.0.0\LICENSE.TXT"; Name = "System.Numerics.Tensors-9.0.0-LICENSE.txt" },
    @{ Path = "system.numerics.tensors\9.0.0\THIRD-PARTY-NOTICES.TXT"; Name = "System.Numerics.Tensors-9.0.0-ThirdPartyNotices.txt" }
)

foreach($notice in $packageNotices){
    Copy-NoticeFile (Join-Path $nugetRoot $notice.Path) $notice.Name
}

Copy-NoticeFile (Join-Path $InnoSetupDirectory "LICENSE.TXT") "InnoSetup-LICENSE.txt"

$dotnetDirectory = Split-Path (Get-Command dotnet -ErrorAction Stop).Source
Copy-NoticeFile (Join-Path $dotnetDirectory "LICENSE.txt") "dotnet-runtime-LICENSE.txt"
Copy-NoticeFile (Join-Path $dotnetDirectory "ThirdPartyNotices.txt") "dotnet-runtime-ThirdPartyNotices.txt"

Write-Output "Third-party license files collected in $licensesPath"
