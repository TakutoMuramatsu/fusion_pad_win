param(
    [string] $Tag = ""
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot

$projectPath = Join-Path $repositoryRoot "src\fusion_pad_win\fusion_pad_win.csproj"
$installerPath = Join-Path $repositoryRoot "installer\fusion_pad_win.iss"
$manifestPath = Join-Path $repositoryRoot "src\fusion_pad_win\Package.appxmanifest"
$aboutPath = Join-Path $repositoryRoot "src\fusion_pad_win\settings\OtherSettings.xaml"

$projectText = Get-Content -Raw -LiteralPath $projectPath
$installerText = Get-Content -Raw -LiteralPath $installerPath
$manifestText = Get-Content -Raw -LiteralPath $manifestPath
$aboutText = Get-Content -Raw -LiteralPath $aboutPath

$projectVersion = [regex]::Match($projectText, '<Version>(\d+\.\d+\.\d+)</Version>').Groups[1].Value
$assemblyVersion = [regex]::Match($projectText, '<AssemblyVersion>(\d+\.\d+\.\d+\.0)</AssemblyVersion>').Groups[1].Value
$installerVersion = [regex]::Match($installerText, '#define AppVersion "(\d+\.\d+\.\d+)"').Groups[1].Value
$installerFileVersion = [regex]::Match($installerText, 'VersionInfoVersion=(\d+\.\d+\.\d+\.0)').Groups[1].Value
$manifestVersion = [regex]::Match(
    $manifestText,
    '<Identity\b(?s:.*?)\bVersion="(\d+\.\d+\.\d+\.0)"').Groups[1].Value
$minimumWindowsVersions = [regex]::Matches(
    $manifestText,
    'TargetDeviceFamily\b[^>]*\bMinVersion="([^"]+)"') | ForEach-Object {
        $_.Groups[1].Value
    }
$aboutVersion = [regex]::Match($aboutText, 'Text="Version (\d+\.\d+\.\d+)"').Groups[1].Value

if([string]::IsNullOrWhiteSpace($projectVersion)){
    throw "The application version could not be read from fusion_pad_win.csproj."
}

$expectedFileVersion = "$projectVersion.0"
$values = [ordered]@{
    Installer = $installerVersion
    About = $aboutVersion
    Assembly = $assemblyVersion
    InstallerFile = $installerFileVersion
    Manifest = $manifestVersion
}

foreach($entry in $values.GetEnumerator()){
    $expected = if($entry.Key -in @('Assembly', 'InstallerFile', 'Manifest')){
        $expectedFileVersion
    } else{
        $projectVersion
    }
    if($entry.Value -ne $expected){
        throw "$($entry.Key) version '$($entry.Value)' does not match '$expected'."
    }
}

if($minimumWindowsVersions.Count -eq 0){
    throw "No TargetDeviceFamily MinVersion values were found in Package.appxmanifest."
}
foreach($minimumWindowsVersion in $minimumWindowsVersions){
    if($minimumWindowsVersion -notmatch '^10\.0\.\d+\.\d+$'){
        throw "Windows MinVersion '$minimumWindowsVersion' is not a Windows platform version."
    }
}

if(-not [string]::IsNullOrWhiteSpace($Tag)){
    $expectedTag = "v$projectVersion"
    if($Tag -ne $expectedTag){
        throw "Tag '$Tag' does not match application version '$expectedTag'."
    }
}

Write-Output "Release metadata is consistent: $projectVersion"
