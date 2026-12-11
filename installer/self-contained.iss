[Setup]
AppId=FluentPrayerTimes-SelfContained
AppName=Fluent Prayer Times
AppVersion={#AppVersion}
AppPublisher=Mohamed Elnaggar
AppPublisherURL=https://github.com/Star-Dust-0/fluent-prayer-times
DefaultDirName={autopf}\FluentPrayerTimes
UsePreviousAppDir=yes
DefaultGroupName=Fluent Prayer Times
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=out
OutputBaseFilename=FluentPrayerTimes-v{#AppVersion}-installer-win-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
SetupIconFile=publish\app.ico
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\FluentPrayerTimes.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
#if FileExists(CompilerPath + "Languages\Arabic.isl")
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
#endif
#if FileExists(CompilerPath + "Languages\French.isl")
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
#endif
#if FileExists(CompilerPath + "Languages\German.isl")
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
#endif
#if FileExists(CompilerPath + "Languages\Spanish.isl")
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
#endif
#if FileExists(CompilerPath + "Languages\Turkish.isl")
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
#endif
#if FileExists(CompilerPath + "Languages\Russian.isl")
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
#endif
#if FileExists(CompilerPath + "Languages\Portuguese.isl")
Name: "portuguese"; MessagesFile: "compiler:Languages\Portuguese.isl"
#endif

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: checkedonce
Name: startup; Description: "Run Fluent Prayer Times when Windows starts"; GroupDescription: "Startup:"; Flags: unchecked

[Icons]
Name: "{autoprograms}\Fluent Prayer Times"; Filename: "{app}\FluentPrayerTimes.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Fluent Prayer Times"; Filename: "{app}\FluentPrayerTimes.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\FluentPrayerTimes.exe"; Description: "Launch Fluent Prayer Times"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "FluentPrayerTimes"; ValueData: """{app}\FluentPrayerTimes.exe"" --tray"; Tasks: startup; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "FluentPrayerTimes"; Flags: uninsdeletevalue

[UninstallDelete]
Type: filesandordirs; Name: "{%TEMP}\FluentPrayerTimes-update"

[Messages]
WelcomeLabel2=This edition includes .NET and Windows App Runtime. No runtime download is required.%n%nFluent Prayer Times v{#AppVersion} — brought to you by Instinct

[Code]
function OpenEvent(dwDesiredAccess: LongWord; bInheritHandle: Boolean; lpName: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(hEvent: THandle): Boolean;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(hObject: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';
function OpenMutex(dwDesiredAccess: LongWord; bInheritHandle: Boolean; lpName: String): THandle;
  external 'OpenMutexW@kernel32.dll stdcall';
function WaitForSingleObject(hHandle: THandle; dwMilliseconds: LongWord): LongWord;
  external 'WaitForSingleObject@kernel32.dll stdcall';
function ReleaseMutex(hMutex: THandle): Boolean;
  external 'ReleaseMutex@kernel32.dll stdcall';

function PrepareToInstall(var NeedsRestart: Boolean): String;
var QuitEvent, AppMutex: THandle; WaitResult: LongWord; Code: Integer; LegacyUninstaller: String;
begin
  Result := '';
  QuitEvent := OpenEvent($0002, False, 'FluentPrayerTimes.Quit');
  if QuitEvent <> 0 then begin
    SetEvent(QuitEvent);
    CloseHandle(QuitEvent);
    AppMutex := OpenMutex($00100001, False, 'FluentPrayerTimes.SingleInstance');
    if AppMutex <> 0 then begin
      WaitResult := WaitForSingleObject(AppMutex, 15000);
      if (WaitResult = 0) or (WaitResult = $80) then ReleaseMutex(AppMutex);
      CloseHandle(AppMutex);
      if (WaitResult <> 0) and (WaitResult <> $80) then begin
        Result := 'Please close Fluent Prayer Times and try again.';
        exit;
      end;
    end;
  end;
  LegacyUninstaller := ExpandConstant('{localappdata}\Programs\FluentPrayerTimes-SelfContained\unins000.exe');
  if FileExists(LegacyUninstaller) then begin
    if not Exec(LegacyUninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
      Result := 'Could not upgrade the previous installation. Please close Fluent Prayer Times and try again.';
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var AppDataDir: String;
begin
  if (CurUninstallStep = usPostUninstall) and (not UninstallSilent) then begin
    AppDataDir := ExpandConstant('{userappdata}\FluentPrayerTimes');
    if DirExists(AppDataDir) then begin
      if MsgBox('Do you also want to remove your saved Fluent Prayer Times settings and cached prayer times?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then begin
        DelTree(AppDataDir, True, True, True);
      end;
    end;
  end;
end;
