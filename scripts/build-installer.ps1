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

& $licenseScript `
    -Destination $publishDirectory `
    -InnoSetupDirectory (Split-Path -Parent $iscc)

& $iscc $installerScript
if($LASTEXITCODE -ne 0){
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
}

$installerDefinition = Get-Content -Raw -LiteralPath $installerScript
$versionMatch = [regex]::Match($installerDefinition, '#define AppVersion "([^"]+)"')
if(-not $versionMatch.Success){
    throw "AppVersion was not found in installer\fusion_pad_win.iss."
}

$appVersion = $versionMatch.Groups[1].Value
$installerDirectory = Join-Path $repositoryRoot "dist\installer"
$versionedInstaller = Join-Path $installerDirectory "fusion_pad_win-Setup-$appVersion-x64.exe"
$stableInstaller = Join-Path $installerDirectory "fusion_pad_win-Setup-x64.exe"
$checksumFile = Join-Path $installerDirectory "SHA256SUMS.txt"

if(-not (Test-Path -LiteralPath $versionedInstaller)){
    throw "Expected installer was not created: $versionedInstaller"
}

Copy-Item -Force -LiteralPath $versionedInstaller -Destination $stableInstaller

$checksumLines = @($versionedInstaller, $stableInstaller) | ForEach-Object {
    $item = Get-Item -LiteralPath $_
    $hash = Get-FileHash -Algorithm SHA256 -LiteralPath $item.FullName
    "$($hash.Hash.ToLowerInvariant())  $($item.Name)"
}
$checksumLines | Set-Content -Encoding ascii -LiteralPath $checksumFile

Write-Output "Installer and checksums created in dist\installer."
