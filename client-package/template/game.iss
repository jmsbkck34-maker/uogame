; Single-player installer: game client + the game's own server (with a private .NET runtime) + the
; starting world + the shard's art. Built by build-game.ps1 (passes ShardName, AppKey, SourceDir,
; OutputDir, OutputName, AppVersion). The official UO game files are NOT included; the player installs
; the free client from uo.com and Play finds it.

#ifndef ShardName
  #error Run build-game.ps1 instead of compiling this file directly.
#endif

[Setup]
AppId={#AppKey}
AppName={#ShardName}
AppVersion={#AppVersion}
AppVerName={#ShardName} {#AppVersion}
AppPublisher={#ShardName}
DefaultDirName={autopf}\{#ShardName}
DefaultGroupName={#ShardName}
DisableProgramGroupPage=yes
; Per-user install (no admin rights): the world saves inside the install folder.
PrivilegesRequired=lowest
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\ClassicUO\ClassicUO.exe
UninstallDisplayName={#ShardName}
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
; Everything except the world save and the client's own settings.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "\Server\Saves,\ClassicUO\settings.json"; Flags: recursesubdirs createallsubdirs ignoreversion
; The starting world: only on a first install, and never removed (it's the player's progress).
Source: "{#SourceDir}\Server\Saves\*"; DestDir: "{app}\Server\Saves"; Flags: recursesubdirs createallsubdirs onlyifdoesntexist uninsneveruninstall
Source: "{#SourceDir}\ClassicUO\settings.json"; DestDir: "{app}\ClassicUO"; Flags: onlyifdoesntexist

[Icons]
Name: "{group}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Host a game for friends"; Filename: "{app}\Play.cmd"; Parameters: "host"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Join a friend's game"; Filename: "{app}\Play.cmd"; Parameters: "join"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Read me"; Filename: "{app}\README.txt"
Name: "{autodesktop}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Play.cmd"; Description: "Play {#ShardName} now"; Flags: postinstall nowait skipifsilent shellexec

[Code]
function UOInstalled: Boolean;
var
  Dir: String;
begin
  Result := False;
  if RegQueryStringValue(HKLM32, 'SOFTWARE\Electronic Arts\EA Games\Ultima Online Classic', 'InstallDir', Dir) then
    Result := FileExists(AddBackslash(Dir) + 'tiledata.mul');
  if not Result then
    Result := FileExists(ExpandConstant('{commonpf32}\Electronic Arts\Ultima Online Classic\tiledata.mul'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if (CurStep = ssPostInstall) and not UOInstalled then
  begin
    if MsgBox('{#ShardName} uses the free official Ultima Online game files, which are not on this computer yet.' + #13#10#13#10 +
              'Open the download page now? Install the free "Ultima Online Classic Client" (no subscription needed), then play.',
              mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', 'https://uo.com/client-download/', '', '', SW_SHOWNORMAL, ewNoWait, Code);
  end;
end;
