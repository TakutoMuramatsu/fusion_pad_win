param(
    [string] $Configuration = "Release",
    [string] $RuntimeIdentifier = "win-x64"
)

$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repositoryRoot "src\fusion_pad_win\fusion_pad_win.csproj"
$publishDirectory = Join-Path $repositoryRoot "dist\win-x64-self-contained"
$installerScript = Join-Path $repositoryRoot "installer\fusion_pad_win.iss"
$licenseScript = Join-Path $repositoryRoot "scripts\collect-third-party-licenses.ps1"

$dotnet = Get-Command dotnet -ErrorAction Stop
$isccCandidates = @(
    (Join-Path ${env:LOCALAPPDATA} "Programs\Inno Setup 7\ISCC.exe"),
    (Join-Path ${env:LOCALAPPDATA} "Programs\Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles} "Inno Setup 7\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 7\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles} "Inno Setup 6\ISCC.exe")
)
$iscc = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1

if(-not $iscc){
    throw "Inno Setup compiler (ISCC.exe) was not found. Install Inno Setup 7 and run this script again."
}

& $dotnet.Source publish $projectPath `
    --configuration $Configuration `
    --runtime $RuntimeIdentifier `
    --self-contained true `
    -p:Platform=x64 `
    -p:WindowsPackageType=None `
    -p:WindowsAppSDKSelfContained=true `
    -o $publishDirectory

if($LASTEXITCODE -ne 0){
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

& $licenseScript -Destination $publishDirectory

& $iscc $installerScript
if($LASTEXITCODE -ne 0){
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
}

Write-Output "Installer created in dist\installer."
