param(
    [Parameter(Mandatory = $true)]
    [string] $Destination
)

$ErrorActionPreference = "Stop"

$destinationPath = [System.IO.Path]::GetFullPath($Destination)
$licensesPath = Join-Path $destinationPath "LICENSES"
New-Item -ItemType Directory -Path $licensesPath -Force | Out-Null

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

Copy-NoticeFile (Join-Path $nugetRoot "castle.core\5.1.1\LICENSE") "Castle.Core-5.1.1-NOTICE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "castle.core\5.1.1\ASL - Apache Software Foundation License.txt") "Apache-2.0.txt"
Copy-NoticeFile (Join-Path $nugetRoot "newtonsoft.json\13.0.3\LICENSE.md") "Newtonsoft.Json-13.0.3-LICENSE.md"
Copy-NoticeFile (Join-Path $nugetRoot "winuicommunity.core\6.9.0\LICENSE") "WinUICommunity-6.9.0-LICENSE.txt"
Copy-NoticeFile (Join-Path $nugetRoot "communitytoolkit.common\8.2.1\License.md") "CommunityToolkit-8.2.1-LICENSE.md"
Copy-NoticeFile (Join-Path $nugetRoot "communitytoolkit.common\8.2.1\ThirdPartyNotices.txt") "CommunityToolkit-8.2.1-NOTICES.txt"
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
