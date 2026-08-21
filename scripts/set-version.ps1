param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot

function Update-VersionText {
    param(
        [Parameter(Mandatory = $true)] [string] $RelativePath,
        [Parameter(Mandatory = $true)] [string] $Pattern,
        [Parameter(Mandatory = $true)] [string] $Replacement
    )

    $path = Join-Path $repositoryRoot $RelativePath
    $content = Get-Content -Raw -LiteralPath $path
    if(-not [regex]::IsMatch($content, $Pattern)){
        throw "Version pattern was not found in $RelativePath"
    }
    $updated = [regex]::Replace($content, $Pattern, $Replacement)
    if($updated -ne $content){
        Set-Content -Encoding utf8 -LiteralPath $path -Value $updated -NoNewline
    }
}

Update-VersionText "installer\fusion_pad_win.iss" '#define AppVersion "\d+\.\d+\.\d+"' "#define AppVersion `"$Version`""
Update-VersionText "installer\fusion_pad_win.iss" 'VersionInfoVersion=\d+\.\d+\.\d+\.0' "VersionInfoVersion=$Version.0"
Update-VersionText "src\fusion_pad_win\fusion_pad_win.csproj" '<Version>\d+\.\d+\.\d+</Version>' "<Version>$Version</Version>"
Update-VersionText "src\fusion_pad_win\fusion_pad_win.csproj" '<AssemblyVersion>\d+\.\d+\.\d+\.0</AssemblyVersion>' "<AssemblyVersion>$Version.0</AssemblyVersion>"
Update-VersionText `
    "src\fusion_pad_win\Package.appxmanifest" `
    '(<Identity\b(?s:.*?)\bVersion=")\d+\.\d+\.\d+\.0(")' `
    "`${1}$Version.0`${2}"
Update-VersionText "src\fusion_pad_win\settings\OtherSettings.xaml" 'Text="Version \d+\.\d+\.\d+"' "Text=`"Version $Version`""

Write-Output "fusion_pad_win version updated to $Version."
