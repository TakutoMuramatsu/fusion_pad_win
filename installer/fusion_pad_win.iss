#define AppName "fusion_pad_win"
#define AppVersion "0.1.10"
#define AppPublisher "Takuto Muramatsu and fusion_pad_win contributors"
#define AppExeName "fusion_pad_win.exe"

[Setup]
AppId={{B0AA8DC7-875D-489B-A91E-CA7FF76522E2}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/TakutoMuramatsu/fusion_pad_win
AppSupportURL=https://github.com/TakutoMuramatsu/fusion_pad_win/issues
AppUpdatesURL=https://github.com/TakutoMuramatsu/fusion_pad_win/releases
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist\installer
OutputBaseFilename=fusion_pad_win-Setup-{#AppVersion}-x64
SetupIconFile=..\src\fusion_pad_win\Assets\icon.ico
UninstallDisplayIcon={app}\{#AppExeName}
LicenseFile=..\LICENSE
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
VersionInfoVersion=0.1.10.0
VersionInfoDescription=Mac-like trackpad gestures for Autodesk Fusion on Windows.
VersionInfoProductName={#AppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[CustomMessages]
english.AutoStart=Start fusion_pad_win automatically when I sign in to Windows
japanese.AutoStart=Windowsへのサインイン時にfusion_pad_winを自動起動する
english.DesktopIcon=Create a desktop shortcut
japanese.DesktopIcon=デスクトップにショートカットを作成する
english.LaunchProgram=Launch fusion_pad_win
japanese.LaunchProgram=fusion_pad_winを起動する

[Tasks]
Name: "startup"; Description: "{cm:AutoStart}"; Flags: checkedonce
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked

[Files]
Source: "..\dist\win-x64-self-contained\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "fusion_pad_win"; ValueData: """{app}\{#AppExeName}"" --startup"; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and (not WizardIsTaskSelected('startup')) then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'fusion_pad_win');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'fusion_pad_win');
end;
