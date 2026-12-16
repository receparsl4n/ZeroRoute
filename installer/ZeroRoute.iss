#ifndef Version
  #error "Use scripts/package.ps1"
#endif
[Setup]
AppId={{66A01078-C88C-48F5-9EF3-B440213E82DA}
AppName=ZeroRoute
AppVersion={#Version}
AppPublisher=ZeroRoute contributors
VersionInfoTextVersion={#Version}
VersionInfoProductTextVersion={#Version}
DefaultDirName={localappdata}\Programs\ZeroRoute
DefaultGroupName=ZeroRoute
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0.19041
Compression=lzma2/fast
SolidCompression=yes
OutputDir={#Output}
OutputBaseFilename=ZeroRoute-v{#Version}-x64-Setup
SetupIconFile=..\assets\icons\ZeroRoute.ico
UninstallDisplayIcon={app}\ZeroRoute.exe
WizardStyle=modern
DisableProgramGroupPage=yes
CloseApplications=no
RestartApplications=no
AppMutex=Local\ZeroRoute.Desktop.46109
DisableWelcomePage=no
UsePreviousTasks=no
[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "{#Stage}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\ZeroRoute"; Filename: "{app}\ZeroRoute.exe"
Name: "{autodesktop}\ZeroRoute"; Filename: "{app}\ZeroRoute.exe"; Tasks: desktopicon
[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ZeroRoute', Command) then
      if CompareText(Command, '"' + ExpandConstant('{app}\ZeroRoute.exe') + '"') = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ZeroRoute');
end;
