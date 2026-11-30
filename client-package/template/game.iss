; Single-player installer: game client + the game's own server (with a private .NET runtime) + the
; starting world + the shard's art. Built by build-game.ps1 (passes ShardName, AppKey, SourceDir,
; OutputDir, OutputName, AppVersion). The official UO game files are NOT included: if they're missing,
; Setup downloads EA's own free installer from EA's server and runs it, then finds where it put them.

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
; The finder, for Setup itself to look for Ultima Online before and after EA's installer runs.
Source: "{#SourceDir}\find-uo.ps1"; Flags: dontcopy

[Icons]
Name: "{group}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Host a game for friends"; Filename: "{app}\Play.cmd"; Parameters: "host"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Join a friend's game"; Filename: "{app}\Play.cmd"; Parameters: "join"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Read me"; Filename: "{app}\README.txt"
Name: "{autodesktop}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"; Tasks: desktopicon

[UninstallDelete]
Type: files; Name: "{app}\uo-path.txt"

[Run]
Filename: "{app}\Play.cmd"; Description: "Play {#ShardName} now"; Flags: postinstall nowait skipifsilent shellexec; Check: UOInstalled

[Code]
// The game needs EA's free Ultima Online Classic files. If they aren't on this computer, Setup downloads EA's own
// installer from EA's server and runs it, so players don't have to find it themselves. We never host EA files.
// EA's installer doesn't always use the same folder, so find-uo.ps1 looks everywhere and remembers what it finds
// in uo-path.txt (Play.cmd reads it); if it still can't find it, it asks the player to point at the folder.
const
  UOPage = 'https://uo.com/client-download/';
  UOFallback = 'https://downloads.eamythic.com/uo/installers/UOClassicSetup_7_0_24_0.exe';

var
  DownloadPage: TDownloadWizardPage;
  HaveEASetup: Boolean;
  UOFound: Boolean;

// Runs find-uo.ps1 and returns its exit code: 0 found, 2 only EA's launcher is installed (files not downloaded
// yet), 1 nothing. Quick: registry and usual folders only. Patch: start EA's updater if only the launcher is
// there and wait for it. Ask: a folder picker (on top of Setup) as the last resort.
function RunFind(OutFile: String; Quick, Patch, Ask: Boolean): Integer;
var
  Args: String;
begin
  ExtractTemporaryFile('find-uo.ps1');
  Args := '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "' + ExpandConstant('{tmp}\find-uo.ps1') + '" -Out "' + OutFile + '"';
  if Quick then Args := Args + ' -Quick';
  if Patch then Args := Args + ' -Patch';
  if Ask then Args := Args + ' -Ask';
  if not Exec('powershell.exe', Args, '', SW_HIDE, ewWaitUntilTerminated, Result) then Result := 1;
end;

function FindUO(OutFile: String; Quick, Ask: Boolean): Boolean;
begin
  Result := RunFind(OutFile, Quick, Ask, Ask) = 0;
end;

// Used by [Run]: only offer "Play now" once the files have been found.
function UOInstalled: Boolean;
begin
  Result := UOFound;
end;

// EA's page names the newest Classic installer; use it, or the last known one if the page can't be read.
function ClassicSetupUrl: String;
var
  Page: AnsiString;
  P, A, B: Integer;
begin
  Result := UOFallback;
  try
    DownloadTemporaryFile(UOPage, 'uo-download-page.html', '', nil);
    if LoadStringFromFile(ExpandConstant('{tmp}\uo-download-page.html'), Page) then
    begin
      P := Pos('UOClassicSetup_', Page);
      if P > 0 then
      begin
        A := P;
        while (A > 1) and (Copy(Page, A, 8) <> 'https://') do A := A - 1;
        B := P;
        while (B < Length(Page)) and (Copy(Page, B, 4) <> '.exe') do B := B + 1;
        if (Copy(Page, A, 8) = 'https://') and (Copy(Page, B, 4) = '.exe') and (B - A < 200) then
          Result := Copy(Page, A, B + 4 - A);
      end;
    end;
  except
  end;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage('Getting the Ultima Online game files',
    '{#ShardName} uses the free Ultima Online Classic files from EA. Setup is downloading EA''s installer for them (free, no account needed).', nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Code: Integer;
begin
  Result := True;
  if CurPageID <> wpReady then Exit;
  Code := RunFind(ExpandConstant('{tmp}\uo-path-check.txt'), True, False, False);
  UOFound := Code = 0;
  // Found, or EA's launcher is already installed (its updater runs after our files are in): nothing to download.
  if Code <> 1 then Exit;
  DownloadPage.Clear;
  DownloadPage.Add(ClassicSetupUrl, 'UOClassicSetup.exe', '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
      HaveEASetup := True;
    except
      HaveEASetup := False;
      SuppressibleMsgBox('Setup couldn''t download the Ultima Online game files right now (' + GetExceptionMessage + ').' + #13#10#13#10 +
        '{#ShardName} will still install. Before playing, get the free "Ultima Online Classic Client" from ' + UOPage,
        mbInformation, MB_OK, IDOK);
    end;
  finally
    DownloadPage.Hide;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
  PathFile: String;
begin
  if CurStep <> ssPostInstall then Exit;
  PathFile := ExpandConstant('{app}\uo-path.txt');
  UOFound := FindUO(PathFile, False, False);
  if UOFound then Exit;
  if HaveEASetup then
  begin
    SuppressibleMsgBox('Next: EA''s installer for the free Ultima Online files opens.' + #13#10#13#10 +
      'Keep its suggested choices and click through to the end. If it offers to start Ultima Online at the end, ' +
      'say no; Setup starts EA''s updater for you right after, to download the game files.', mbInformation, MB_OK, IDOK);
    if not Exec(ExpandConstant('{tmp}\UOClassicSetup.exe'), '', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then
      SuppressibleMsgBox('EA''s installer didn''t start (' + SysErrorMessage(Code) + ').', mbError, MB_OK, IDOK);
  end;
  // Look everywhere (EA's installer may have used any folder). EA's setup only installs its launcher, so if that's
  // all there is, start EA's updater to download the game files and wait; if it's still hiding, ask the player.
  UOFound := RunFind(PathFile, False, True, True) = 0;
  if not UOFound then
    if SuppressibleMsgBox('The Ultima Online files still weren''t found. Open EA''s download page? Once it''s installed, ' +
      'start {#ShardName} and it will look again (or ask you where it went).', mbConfirmation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', UOPage, '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;
