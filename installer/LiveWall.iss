; LiveWall 1.0.0 per-user installer (Inno Setup 6.7.4).
; The setup, uninstaller and application are intentionally unsigned for the first release.
#define MyAppName "LiveWall"
#define MyAppVersion "1.0.0"
#define MyAppExeName "LiveWall.exe"
#define MyAppPublisher "LiveWall contributors"
#define StageDir "..\artifacts\stage5\LiveWall-1.0.0-win64"

[Setup]
AppId={{9D8E2F6B-3C4A-4F19-9B7D-6E2A8C15F0D4}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Copyright (C) 2027 LiveWall contributors
VersionInfoVersion=1.0.0.0
VersionInfoCompany=LiveWall contributors
VersionInfoDescription=LiveWall installer
VersionInfoProductName=LiveWall
VersionInfoProductVersion=1.0.0
VersionInfoProductTextVersion=1.0.0
VersionInfoOriginalFileName=LiveWall-1.0.0-setup.exe
DefaultDirName={localappdata}\Programs\LiveWall
DefaultGroupName=LiveWall
DisableProgramGroupPage=yes
AllowNoIcons=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
OutputDir=..\artifacts\stage5
OutputBaseFilename=LiveWall-1.0.0-setup
SetupIconFile=..\src\LiveWall.App\Assets\livewall.ico
UninstallDisplayIcon={app}\LiveWall.exe
UninstallDisplayName=LiveWall
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
SetupLogging=yes
CloseApplications=no
RestartApplications=no

[Languages]
Name: "chinesesimplified"; MessagesFile: "languages\ChineseSimplified.isl"

[CustomMessages]
DotNetMissing=LiveWall 需要 .NET Framework 4.8 或更高版本。请安装后再运行安装程序。
AppRunning=LiveWall 正在运行。请先在系统托盘右键 LiveWall 并选择“退出 LiveWall”，然后重新运行安装程序。

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\LiveWall"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\LiveWall"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,LiveWall}"; Flags: nowait postinstall skipifsilent

[Code]
function IsDotNet48Installed(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
    and (Release >= 528040);
  if not Result then
    Result := RegQueryDWordValue(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
      and (Release >= 528040);
end;

function IsLiveWallRunning(): Boolean;
var
  ResultCode: Integer;
begin
  Result := False;
  if Exec(ExpandConstant('{cmd}'),
    '/C tasklist.exe /FI "IMAGENAME eq LiveWall.exe" /NH | findstr.exe /I /C:"LiveWall.exe" >nul',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    Result := ResultCode = 0;
  end;
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not IsDotNet48Installed() then
  begin
    MsgBox(ExpandConstant('{cm:DotNetMissing}'), mbError, MB_OK);
    Result := False;
    Exit;
  end;
  if IsLiveWallRunning() then
  begin
    MsgBox(ExpandConstant('{cm:AppRunning}'), mbError, MB_OK);
    Result := False;
  end;
end;

function InitializeUninstall(): Boolean;
begin
  Result := True;
  if IsLiveWallRunning() then
  begin
    MsgBox(ExpandConstant('{cm:AppRunning}'), mbError, MB_OK);
    Result := False;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Existing: String;
  AppExe: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    AppExe := ExpandConstant('{app}\LiveWall.exe');
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'LiveWall', Existing) then
    begin
      if Pos(LowerCase(AppExe), LowerCase(Existing)) > 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'LiveWall');
    end;
  end;
end;
