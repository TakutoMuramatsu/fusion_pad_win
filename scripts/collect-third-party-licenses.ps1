param(
    [Parameter(Mandatory = $true)]
    [string] $Destination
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
Copy-NoticeFile (Join-Path $repositoryRoot "third_party\licenses\H.NotifyIcon-MIT.txt") "H.NotifyIcon-2.3.2-LICENSE.txt"
Copy-NoticeFile (Join-Path $repositoryRoot "third_party\licenses\TaskScheduler-MIT.txt") "TaskScheduler-2.11.0-LICENSE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "newtonsoft.json\13.0.3\LICENSE.md") "Newtonsoft.Json-13.0.3-LICENSE.md"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.windowsappsdk\1.8.251106002\license.txt") "Microsoft.WindowsAppSDK-1.8-LICENSE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.windowsappsdk\1.8.251106002\NOTICE.txt") "Microsoft.WindowsAppSDK-1.8-NOTICE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.windows.sdk.buildtools.msix\1.7.20250829.1\sdk_license.txt") "Microsoft.WindowsSDK-LICENSE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.windows.sdk.buildtools.msix\1.7.20250829.1\NOTICE.txt") "Microsoft.WindowsSDK-NOTICE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.web.webview2\1.0.3179.45\LICENSE.txt") "Microsoft.WebView2-1.0.3179.45-LICENSE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "microsoft.web.webview2\1.0.3179.45\NOTICE.txt") "Microsoft.WebView2-1.0.3179.45-NOTICE.txt"

$dotnetDirectory = Split-Path (Get-Command dotnet -ErrorAction Stop).Source
Copy-NoticeFile (Join-Path $dotnetDirectory "LICENSE.txt") "dotnet-runtime-LICENSE.txt"
Copy-NoticeFile (Join-Path $dotnetDirectory "ThirdPartyNotices.txt") "dotnet-runtime-ThirdPartyNotices.txt"

Write-Output "Third-party license files collected in $licensesPath"
