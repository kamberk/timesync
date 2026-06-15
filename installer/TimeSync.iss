; ============================================================
;  TimeSync - Inno Setup installer skripta
;  Build: otvori u Inno Setup Compiler-u -> Compile
;  Preuzmi Inno Setup: https://jrsoftware.org/isdl.php
; ============================================================

#define MyAppName "TimeSync"
#define MyAppVersion "1.0.0"
#define MyAppExe "TimeSync.exe"

[Setup]
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExe}
Compression=lzma2
SolidCompression=yes
; Aplikacija traži admin prava (postavljanje vremena/lokala)
PrivilegesRequired=admin
OutputBaseFilename=TimeSync_Setup
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern

[Languages]
Name: "srpski"; MessagesFile: "compiler:Languages\SerbianLatin.isl"

[Files]
; Jedan samostalni .exe - nema DLL zavisnosti
Source: "..\bin\Release\TimeSync.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{group}\Deinstaliraj {#MyAppName}"; Filename: "{uninstallexe}"

[Tasks]
; Checkbox koji pita korisnika za pokretanje na startup-u
Name: "autostart"; Description: "Pokreni {#MyAppName} pri pokretanju računara"; GroupDescription: "Dodatne opcije:"

[Run]
; Ponudi pokretanje na kraju instalacije
Filename: "{app}\{#MyAppExe}"; Description: "Pokreni {#MyAppName} sada"; Flags: postinstall nowait skipifsilent

[Code]
// Ako je korisnik čekirao autostart, kreiraj scheduled task posle instalacije
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  ExePath: String;
begin
  if CurStep = ssPostInstall then
  begin
    if WizardIsTaskSelected('autostart') then
    begin
      ExePath := ExpandConstant('{app}\{#MyAppExe}');
      Exec('schtasks.exe',
        '/Create /F /TN "TimeSyncAutoStart" /TR "\"' + ExePath + '\"" /SC ONLOGON /RL HIGHEST',
        '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    end;
  end;
end;

// Pri deinstalaciji ukloni scheduled task
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    Exec('schtasks.exe', '/Delete /F /TN "TimeSyncAutoStart"',
      '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
