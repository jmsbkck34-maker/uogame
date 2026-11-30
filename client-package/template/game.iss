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
Filename: "{app}\Play.cmd"; Description: "Play {#ShardName} now"; Flags: postinstall nowait skipifsilent shellexec; Check: UOInstalled

[Code]
// The game needs EA's free Ultima Online Classic files. If they aren't on this computer, Setup downloads EA's own
// installer from EA's server and runs it, so players don't have to find it themselves. We never host EA files.
const
  UOPage = 'https://uo.com/client-download/';
  UOFallback = 'https://downloads.eamythic.com/uo/installers/UOClassicSetup_7_0_24_0.exe';

var
  DownloadPage: TDownloadWizardPage;
  HaveEASetup: Boolean;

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
begin
  Result := True;
  if (CurPageID = wpReady) and not UOInstalled then
  begin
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
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if (CurStep = ssPostInstall) and HaveEASetup and not UOInstalled then
  begin
    SuppressibleMsgBox('Last step: EA''s installer for the free Ultima Online files opens next.' + #13#10#13#10 +
      'Keep its suggested choices and click through to the end. It takes a few minutes. If it offers to start ' +
      'Ultima Online when it''s done, let it finish updating, then close it.', mbInformation, MB_OK, IDOK);
    if not Exec(ExpandConstant('{tmp}\UOClassicSetup.exe'), '', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then
      SuppressibleMsgBox('EA''s installer didn''t start (' + SysErrorMessage(Code) + '). Get the free "Ultima Online Classic Client" from ' + UOPage + ', then play.',
        mbError, MB_OK, IDOK)
    else if not UOInstalled then
      if SuppressibleMsgBox('The Ultima Online files still aren''t on this computer. Open EA''s download page to try again?',
        mbConfirmation, MB_YESNO, IDNO) = IDYES then
        ShellExec('open', UOPage, '', '', SW_SHOWNORMAL, ewNoWait, Code);
  end;
end;
