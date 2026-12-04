; Single-player installer: game client + the game's own server (with a private .NET runtime) + the
; starting world + the shard's art. Built by build-game.ps1 (passes ShardName, AppKey, SourceDir,
; OutputDir, OutputName, AppVersion). The official UO game files are NOT included: if they're missing,
; Setup downloads EA's free installer from EA's server, runs it and its updater, then finds where it put them.

#ifndef ShardName
  #error Run build-game.ps1 instead of compiling this file directly.
#endif

; Kept by an update (installed by their own [Files] lines below, only when missing).
#define KeepConfig "\Server\Configuration\bans.json,\Server\Configuration\ip-allowlist.json,\Server\Configuration\login-allowlist.json,\Server\Configuration\blocklist.json,\Server\Configuration\auto-denylist.json"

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
UninstallDisplayIcon={app}\shardwalker.ico
; The Shardwalker crest (template\icon, cut from the logo) for Setup itself, the shortcuts and the uninstall entry.
SetupIconFile=icon\shardwalker.ico
UninstallDisplayName={#ShardName}
CloseApplications=yes
; Install or update, decided by Setup (see [Code]): an install it finds is updated in place (no folder question;
; only changed files are replaced; the world, characters, client settings, the saved Ultima Online folder and the
; host's lists stay as they are). If it finds none, the player picks a folder; Setup checks it for an install.
UsePreviousAppDir=yes
DisableDirPage=no
; Our own check replaces Inno's "folder already exists" question.
DirExistsWarning=no
#ifdef GameBytes
; Inno leaves files with a Check out of its space estimate: the game's real size (from build-game.ps1).
ExtraDiskSpaceRequired={#GameBytes}
#endif

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
; Everything except the world save, the client's own settings and anything personal from the build machine
; (its UO folder, logs, host key, client profiles).
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "\Server\Saves,\ClassicUO\settings.json,\uo-path.txt,\setup-uo.log,\host-key.txt,\Server\Logs,\ClassicUO\Data\Profiles,\ClassicUO\Logs,{#KeepConfig}"; Flags: recursesubdirs createallsubdirs ignoreversion; Check: FileNeeded
; The manifest again, for Setup itself: which files an update has to replace.
Source: "{#SourceDir}\install-manifest.txt"; Flags: dontcopy
; The host's own lists (bans, allow and deny lists): only on a first install, an update keeps the player's.
Source: "{#SourceDir}\Server\Configuration\bans.json"; DestDir: "{app}\Server\Configuration"; Flags: onlyifdoesntexist skipifsourcedoesntexist
Source: "{#SourceDir}\Server\Configuration\ip-allowlist.json"; DestDir: "{app}\Server\Configuration"; Flags: onlyifdoesntexist skipifsourcedoesntexist
Source: "{#SourceDir}\Server\Configuration\login-allowlist.json"; DestDir: "{app}\Server\Configuration"; Flags: onlyifdoesntexist skipifsourcedoesntexist
Source: "{#SourceDir}\Server\Configuration\blocklist.json"; DestDir: "{app}\Server\Configuration"; Flags: onlyifdoesntexist skipifsourcedoesntexist
Source: "{#SourceDir}\Server\Configuration\auto-denylist.json"; DestDir: "{app}\Server\Configuration"; Flags: onlyifdoesntexist skipifsourcedoesntexist
; The starting world: only on a first install, and never removed (it's the player's progress).
Source: "{#SourceDir}\Server\Saves\*"; DestDir: "{app}\Server\Saves"; Flags: recursesubdirs createallsubdirs onlyifdoesntexist uninsneveruninstall
Source: "{#SourceDir}\ClassicUO\settings.json"; DestDir: "{app}\ClassicUO"; Flags: onlyifdoesntexist

[Icons]
Name: "{group}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\shardwalker.ico"
Name: "{group}\Host a game for friends"; Filename: "{app}\Play.cmd"; Parameters: "host"; WorkingDir: "{app}"; IconFilename: "{app}\shardwalker.ico"
Name: "{group}\Join a friend's game"; Filename: "{app}\Play.cmd"; Parameters: "join"; WorkingDir: "{app}"; IconFilename: "{app}\shardwalker.ico"
Name: "{group}\Read me"; Filename: "{app}\README.txt"
Name: "{autodesktop}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\shardwalker.ico"; Tasks: desktopicon

[UninstallDelete]
Type: files; Name: "{app}\uo-path.txt"
Type: files; Name: "{app}\setup-uo.log"
Type: files; Name: "{app}\shard-version.txt"

[Run]
Filename: "{app}\Play.cmd"; Description: "Play {#ShardName} now"; Flags: postinstall nowait skipifsilent shellexec; Check: UOInstalled

[Code]
// The game needs EA's free Ultima Online Classic files. Setup finds them itself (no PowerShell needed):
//  - EA's registry keys, Windows' installed-programs list, the usual folders and a short folder search;
//  - EA's setup is a starter that launches the real installer and exits, so we wait for the player to say it's done;
//  - EA's setup only installs its launcher (UO.exe); the game files download when that launcher's updater runs, so
//    Setup starts it and waits for the player to say it has finished;
//  - as a last resort Setup's own folder picker lets the player show us.
// The folder is saved in uo-path.txt for Play.cmd, and every step is written to setup-uo.log in the game folder.
const
  UOPage = 'https://uo.com/client-download/';
  UOFallback = 'https://downloads.eamythic.com/uo/installers/UOClassicSetup_7_0_24_0.exe';

var
  DownloadPage: TDownloadWizardPage;
  HaveEASetup: Boolean;
  UOFound: Boolean;
  UODir, LauncherDir, LogFile: String;

procedure Note(S: String);
begin
  Log(S);
  if LogFile <> '' then
    SaveStringToFile(LogFile, GetDateTimeString('yyyy-mm-dd hh:nn:ss', '-', ':') + '  ' + S + #13#10, True);
end;

// 2 = the game files are here, 1 = only EA's launcher is here, 0 = neither.
function CheckOne(Dir: String): Integer;
begin
  Result := 0;
  if (Dir = '') or not DirExists(Dir) then Exit;
  if FileExists(AddBackslash(Dir) + 'tiledata.mul') then
  begin
    UODir := Dir; Result := 2;
  end
  else if FileExists(AddBackslash(Dir) + 'UO.exe') then
  begin
    if LauncherDir = '' then LauncherDir := Dir;
    Result := 1;
  end;
end;

// The folder itself, a file inside it, or one level down.
function CheckDir(Dir: String): Integer;
var
  FR: TFindRec;
  R: Integer;
begin
  Result := 0;
  Dir := Trim(RemoveQuotes(Trim(Dir)));
  if Dir = '' then Exit;
  if (Pos(',', Dir) > 0) and not DirExists(Dir) then Dir := Copy(Dir, 1, Pos(',', Dir) - 1);  // "file.exe,0" icons
  if FileExists(Dir) and not DirExists(Dir) then Dir := ExtractFileDir(Dir);
  if (Length(Dir) > 3) and (Dir[Length(Dir)] = '\') then Dir := Copy(Dir, 1, Length(Dir) - 1);
  Result := CheckOne(Dir);
  if (Result = 2) or not DirExists(Dir) then Exit;
  if FindFirst(AddBackslash(Dir) + '*', FR) then
  try
    repeat
      if ((FR.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (FR.Name <> '.') and (FR.Name <> '..') then
      begin
        R := CheckOne(AddBackslash(Dir) + FR.Name);
        if R > Result then Result := R;
        if Result = 2 then Exit;
      end;
    until not FindNext(FR);
  finally
    FindClose(FR);
  end;
end;

function Better(A, B: Integer): Integer;
begin
  if A > B then Result := A else Result := B;
end;

function CheckRegKey(Root: Integer; Key: String): Integer;
var
  V: String;
begin
  Result := 0;
  if RegQueryStringValue(Root, Key, 'InstallDir', V) then Result := Better(Result, CheckDir(V));
  if (Result < 2) and RegQueryStringValue(Root, Key, 'Install Dir', V) then Result := Better(Result, CheckDir(V));
  if (Result < 2) and RegQueryStringValue(Root, Key, 'InstallLocation', V) then Result := Better(Result, CheckDir(V));
  if (Result < 2) and RegQueryStringValue(Root, Key, 'ExePath', V) then Result := Better(Result, CheckDir(V));
  if (Result < 2) and RegQueryStringValue(Root, Key, 'Path', V) then Result := Better(Result, CheckDir(V));
end;

function CheckUninstall(Root: Integer): Integer;
var
  Names: TArrayOfString;
  I: Integer;
  Key, DN, V: String;
begin
  Result := 0;
  Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall';
  if not RegGetSubkeyNames(Root, Key, Names) then Exit;
  for I := 0 to GetArrayLength(Names) - 1 do
    if RegQueryStringValue(Root, Key + '\' + Names[I], 'DisplayName', DN) and (Pos('ULTIMA ONLINE', Uppercase(DN)) > 0) then
    begin
      Note('Installed programs: ' + DN);
      if RegQueryStringValue(Root, Key + '\' + Names[I], 'InstallLocation', V) then Result := Better(Result, CheckDir(V));
      if (Result < 2) and RegQueryStringValue(Root, Key + '\' + Names[I], 'DisplayIcon', V) then Result := Better(Result, CheckDir(V));
      if Result = 2 then Exit;
    end;
end;

// Folders named like Ultima Online, a few levels under Root.
function SearchUnder(Root: String; Depth: Integer): Integer;
var
  FR: TFindRec;
  Sub, U: String;
begin
  Result := 0;
  if (Depth < 0) or not DirExists(Root) then Exit;
  if FindFirst(AddBackslash(Root) + '*', FR) then
  try
    repeat
      if ((FR.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (FR.Name <> '.') and (FR.Name <> '..') then
      begin
        Sub := AddBackslash(Root) + FR.Name;
        U := Uppercase(FR.Name);
        if (U <> 'WINDOWS') and (U <> '$RECYCLE.BIN') and (U <> 'SYSTEM VOLUME INFORMATION') then
        begin
          if (Pos('ULTIMA', U) > 0) or (Pos('UO', U) = 1) then Result := Better(Result, CheckDir(Sub));
          if Result = 2 then Exit;
          Result := Better(Result, SearchUnder(Sub, Depth - 1));
          if Result = 2 then Exit;
        end;
      end;
    until not FindNext(FR);
  finally
    FindClose(FR);
  end;
end;

function ScanAll(Deep: Boolean): Integer;
var
  Keys: array[0..4] of String;
  I: Integer;
  Saved: AnsiString;
begin
  UODir := ''; LauncherDir := '';
  Result := 0;
  // An update: the folder found last time (uo-path.txt in the game folder).
  if LoadStringFromFile(AddBackslash(WizardDirValue) + 'uo-path.txt', Saved) then
  begin
    Result := CheckDir(Trim(String(Saved)));
    if Result = 2 then
    begin
      Note('Found the game files where they were last time: ' + UODir);
      Exit;
    end;
  end;
  Keys[0] := 'SOFTWARE\Electronic Arts\EA Games\Ultima Online Classic';
  Keys[1] := 'SOFTWARE\Electronic Arts\EA Games\Ultima Online';
  Keys[2] := 'SOFTWARE\Origin Worldwide Inc.\Ultima Online Classic';
  Keys[3] := 'SOFTWARE\Broadsword\Ultima Online Classic';
  Keys[4] := 'SOFTWARE\Ultima Online Classic';
  for I := 0 to 4 do
  begin
    Result := Better(Result, CheckRegKey(HKLM32, Keys[I]));
    if IsWin64 then Result := Better(Result, CheckRegKey(HKLM64, Keys[I]));
    Result := Better(Result, CheckRegKey(HKCU, Keys[I]));
    if Result = 2 then Break;
  end;
  if Result < 2 then Result := Better(Result, CheckUninstall(HKLM32));
  if (Result < 2) and IsWin64 then Result := Better(Result, CheckUninstall(HKLM64));
  if Result < 2 then Result := Better(Result, CheckUninstall(HKCU));
  if Result < 2 then Result := Better(Result, CheckDir(ExpandConstant('{commonpf32}\Electronic Arts\Ultima Online Classic')));
  if Result < 2 then Result := Better(Result, CheckDir(ExpandConstant('{commonpf32}\Ultima Online Classic')));
  if (Result < 2) and IsWin64 then Result := Better(Result, CheckDir(ExpandConstant('{commonpf64}\Electronic Arts\Ultima Online Classic')));
  if (Result < 2) and IsWin64 then Result := Better(Result, CheckDir(ExpandConstant('{commonpf64}\Ultima Online Classic')));
  if Deep then
  begin
    if Result < 2 then Result := Better(Result, SearchUnder(ExpandConstant('{commonpf32}'), 2));
    if (Result < 2) and IsWin64 then Result := Better(Result, SearchUnder(ExpandConstant('{commonpf64}'), 2));
    if Result < 2 then Result := Better(Result, SearchUnder(ExpandConstant('{localappdata}'), 2));
    if Result < 2 then Result := Better(Result, SearchUnder(ExpandConstant('{userdocs}'), 2));
    if Result < 2 then Result := Better(Result, SearchUnder(ExpandConstant('{userdesktop}'), 2));
    if Result < 2 then Result := Better(Result, SearchUnder(ExpandConstant('{sd}'), 2));
  end;
  if Result = 2 then Note('Found the game files in: ' + UODir)
  else if Result = 1 then Note('Found only EA''s launcher (game files not downloaded yet) in: ' + LauncherDir)
  else Note('No Ultima Online found yet.');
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

// ---------------------------------------------------------------- install or update
// Setup decides by itself: it looks for an installed copy (Windows' installed-programs entry, then the default
// folder). Found and older: Update mode, straight to the Ready page. Found and current: "up to date", nothing
// changes. Not found: the player picks a folder; an install there is updated, otherwise Setup asks before a full
// install (Cancel goes back to the folder page). A folder only counts as an install if the game's own files are
// in it. An update replaces only files whose contents differ from this version (install-manifest.txt, SHA-256)
// and never deletes anything.
const
  NewVersion = '{#AppVersion}';
  UninstKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AppKey}_is1';

var
  PatchMode, AutoFound, Leaving: Boolean;
  FoundDir, FoundVersion: String;
  ManPaths, ManHashes, NeedList, SameList: TStringList;
  Replaced, Unchanged: Integer;

// Versions like 2026.11.30.1958, part by part (a missing part counts as 0): <0 older, 0 same, >0 newer.
function CompareVersions(A, B: String): Integer;
var
  PA, PB, NA, NB: Integer;
begin
  Result := 0;
  while (Result = 0) and ((A <> '') or (B <> '')) do
  begin
    PA := Pos('.', A); if PA = 0 then PA := Length(A) + 1;
    PB := Pos('.', B); if PB = 0 then PB := Length(B) + 1;
    NA := StrToIntDef(Trim(Copy(A, 1, PA - 1)), 0);
    NB := StrToIntDef(Trim(Copy(B, 1, PB - 1)), 0);
    A := Copy(A, PA + 1, Length(A));
    B := Copy(B, PB + 1, Length(B));
    if NA < NB then Result := -1
    else if NA > NB then Result := 1;
  end;
end;

function SameDir(A, B: String): Boolean;
begin
  Result := CompareText(RemoveBackslashUnlessRoot(Trim(A)), RemoveBackslashUnlessRoot(Trim(B))) = 0;
end;

// A real install has the game's own files (an empty or unrelated folder doesn't count).
function IsGameFolder(Dir: String): Boolean;
begin
  Result := False;
  if Trim(Dir) = '' then Exit;
  Dir := AddBackslash(Trim(Dir));
  Result := FileExists(Dir + 'Play.cmd') and FileExists(Dir + 'ClassicUO\ClassicUO.exe') and
    FileExists(Dir + 'Server\ModernUO.dll');
end;

// shard-version.txt (written by this Setup), or for older installs the version Windows' installed-programs list
// recorded for that folder; '' when unknown (treated as older than any version).
function InstalledVersion(Dir: String): String;
var
  S: AnsiString;
  P: String;
begin
  Result := '';
  if LoadStringFromFile(AddBackslash(Dir) + 'shard-version.txt', S) then
  begin
    Result := Trim(String(S));
    if Result <> '' then Exit;
  end;
  if RegQueryStringValue(HKCU, UninstKey, 'Inno Setup: App Path', P) and SameDir(P, Dir) and
    RegQueryStringValue(HKCU, UninstKey, 'DisplayVersion', Result) then Exit;
  if RegQueryStringValue(HKLM, UninstKey, 'Inno Setup: App Path', P) and SameDir(P, Dir) and
    RegQueryStringValue(HKLM, UninstKey, 'DisplayVersion', Result) then Exit;
  Result := '';
end;

function Plural(N: Integer; Word: String): String;
begin
  Result := IntToStr(N) + ' ' + Word;
  if N <> 1 then Result := Result + 's';
end;

function VersionText(V: String): String;
begin
  if V = '' then Result := 'an earlier version' else Result := 'version ' + V;
end;

function FindInstall: String;
var
  P: String;
begin
  Result := '';
  if RegQueryStringValue(HKCU, UninstKey, 'Inno Setup: App Path', P) and IsGameFolder(P) then Result := P
  else if RegQueryStringValue(HKLM, UninstKey, 'Inno Setup: App Path', P) and IsGameFolder(P) then Result := P
  else if IsGameFolder(ExpandConstant('{userpf}\{#ShardName}')) then Result := ExpandConstant('{userpf}\{#ShardName}')
  // The first release was called My Shard.
  else if IsGameFolder(ExpandConstant('{userpf}\My Shard')) then Result := ExpandConstant('{userpf}\My Shard');
end;

procedure SayUpToDate(Dir: String);
begin
  Log('Already up to date: ' + Dir);
  SuppressibleTaskDialogMsgBox('{#ShardName} is up to date',
    '{#ShardName} version ' + NewVersion + ' is already installed in:' + #13#10 + Dir + #13#10#13#10 +
    'No update is needed. Nothing was changed.', mbInformation, MB_OK, [], 0, IDOK);
end;

procedure SayNewer(Dir: String);
begin
  Log('A newer version (' + FoundVersion + ') is installed: ' + Dir);
  SuppressibleTaskDialogMsgBox('A newer {#ShardName} is already installed',
    'The copy in ' + Dir + ' is version ' + FoundVersion + '; this Setup has the older version ' + NewVersion + '.' + #13#10#13#10 +
    'Nothing was changed. Get the newest Setup from the release page to update.',
    mbInformation, MB_OK, [], 0, IDOK);
end;

function InitializeSetup: Boolean;
var
  C: Integer;
begin
  Result := True;
  Log('Searching for an existing installation');
  FoundDir := FindInstall;
  if FoundDir = '' then
  begin
    Log('No installed copy found: the player chooses the folder');
    Exit;
  end;
  FoundVersion := InstalledVersion(FoundDir);
  Log('Found ' + VersionText(FoundVersion) + ' in ' + FoundDir + ' (this Setup: ' + NewVersion + ')');
  C := CompareVersions(FoundVersion, NewVersion);
  if FoundVersion = '' then C := -1;
  if C = 0 then
  begin
    SayUpToDate(FoundDir);
    Result := False;
  end
  else if C > 0 then
  begin
    SayNewer(FoundDir);
    Result := False;
  end
  else
  begin
    AutoFound := True;
    PatchMode := True;
  end;
end;

// The folder picked on the folder page. True = carry on (Update or Install mode), False = stay on the page.
function CheckChosenFolder(Dir: String): Boolean;
var
  C: Integer;
begin
  Result := False;
  PatchMode := False;
  Log('Checking the chosen folder for an installed copy: ' + Dir);
  if IsGameFolder(Dir) then
  begin
    FoundDir := Dir;
    FoundVersion := InstalledVersion(Dir);
    C := CompareVersions(FoundVersion, NewVersion);
    if FoundVersion = '' then C := -1;
    if C = 0 then
    begin
      SayUpToDate(Dir);
      Leaving := True;
      WizardForm.Close;
    end
    else if C > 0 then
      SayNewer(Dir)
    else
    begin
      Log('Update mode: ' + VersionText(FoundVersion) + ' -> ' + NewVersion);
      PatchMode := True;
      Result := True;
    end;
    Exit;
  end;
  // Nothing is installed, changed or downloaded unless the player says Yes.
  if SuppressibleTaskDialogMsgBox('An installed version of {#ShardName} was not detected. Do you want to install to this location?',
    Dir, mbConfirmation, MB_OKCANCEL, ['Yes', 'Cancel'], 0, IDOK) = IDOK then
  begin
    Log('Install mode: ' + Dir);
    Result := True;
  end
  else
    Log('Player cancelled: back to the folder page');
end;

procedure LoadManifest;
var
  Lines: TArrayOfString;
  I, T: Integer;
begin
  if ManPaths <> nil then Exit;
  ManPaths := TStringList.Create;
  ManHashes := TStringList.Create;
  ExtractTemporaryFile('install-manifest.txt');
  if LoadStringsFromFile(ExpandConstant('{tmp}\install-manifest.txt'), Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      T := Pos(#9, Lines[I]);
      if T > 0 then
      begin
        ManPaths.Add(Copy(Lines[I], 1, T - 1));
        ManHashes.Add(Lowercase(Trim(Copy(Lines[I], T + 1, Length(Lines[I])))));
      end;
    end;
  Log(Format('Install manifest: %d files', [ManPaths.Count]));
end;

// [Files] check: a full install copies everything; an update skips files already identical to this version's.
// Inno asks more than once per file: each file is hashed and counted once (NeedList/SameList hold the answers).
function FileNeeded: Boolean;
var
  Dest, Rel: String;
  I: Integer;
begin
  Result := True;
  if not PatchMode then Exit;
  Dest := ExpandConstant(CurrentFileName);
  if NeedList = nil then
  begin
    NeedList := TStringList.Create; NeedList.Sorted := True;
    SameList := TStringList.Create; SameList.Sorted := True;
  end;
  if NeedList.IndexOf(Dest) >= 0 then Exit;
  if SameList.IndexOf(Dest) >= 0 then
  begin
    Result := False;
    Exit;
  end;
  if FileExists(Dest) then
  begin
    LoadManifest;
    Rel := Copy(Dest, Length(AddBackslash(ExpandConstant('{app}'))) + 1, Length(Dest));
    I := ManPaths.IndexOf(Rel);
    if I >= 0 then
      try
        Result := Lowercase(GetSHA256OfFile(Dest)) <> ManHashes[I];
      except
        Result := True;
      end;
  end;
  if Result then
  begin
    NeedList.Add(Dest);
    Replaced := Replaced + 1;
  end
  else
  begin
    SameList.Add(Dest);
    Unchanged := Unchanged + 1;
  end;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (AutoFound and (PageID = wpSelectDir)) or (PatchMode and (PageID = wpSelectTasks));
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if Leaving then Confirm := False;
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo,
  MemoGroupInfo, MemoTasksInfo: String): String;
begin
  if PatchMode then
    Result := 'Updating {#ShardName}' + NewLine + Space + 'from ' + VersionText(FoundVersion) + ' to version ' +
      NewVersion + NewLine + NewLine + MemoDirInfo + NewLine + NewLine +
      'Only files that changed are replaced.' + NewLine +
      'Your world, characters, settings and hosting lists stay as they are.'
  else
  begin
    Result := 'Installing {#ShardName} version ' + NewVersion + NewLine + NewLine + MemoDirInfo;
    if MemoTasksInfo <> '' then Result := Result + NewLine + NewLine + MemoTasksInfo;
  end;
end;

// The page headings say which mode Setup is in.
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectDir then
  begin
    WizardForm.PageNameLabel.Caption := 'Selecting Installation Directory';
    WizardForm.PageDescriptionLabel.Caption := 'Setup searched for an existing installation and didn''t find one. ' +
      'Choose the folder {#ShardName} is installed in to update it, or a folder to install it in.';
  end
  else if (CurPageID = wpReady) or (CurPageID = wpPreparing) or (CurPageID = wpInstalling) then
  begin
    if PatchMode then
    begin
      WizardForm.PageNameLabel.Caption := 'Updating {#ShardName}';
      WizardForm.PageDescriptionLabel.Caption := 'Found ' + VersionText(FoundVersion) + ' in ' + WizardDirValue +
        '. Setup brings it to version ' + NewVersion + '.';
    end
    else
    begin
      WizardForm.PageNameLabel.Caption := 'Installing {#ShardName}';
      WizardForm.PageDescriptionLabel.Caption := 'Setup installs {#ShardName} version ' + NewVersion + ' in ' + WizardDirValue + '.';
    end;
  end
  else if CurPageID = wpFinished then
  begin
    if PatchMode then
    begin
      WizardForm.FinishedHeadingLabel.Caption := 'Update Complete';
      WizardForm.FinishedLabel.Caption := '{#ShardName} is now version ' + NewVersion + '. ' + Plural(Replaced, 'file') +
        ' updated, ' + IntToStr(Unchanged) + ' already current. Your world and settings are as you left them.';
    end
    else
    begin
      WizardForm.FinishedHeadingLabel.Caption := 'Installation Complete';
      WizardForm.FinishedLabel.Caption := '{#ShardName} version ' + NewVersion + ' is installed.';
    end;
  end;
end;

procedure InitializeWizard;
begin
  // Found outside the installed-programs entry (the default folder): point the wizard there.
  if AutoFound then WizardForm.DirEdit.Text := FoundDir;
  DownloadPage :=CreateDownloadPage('Getting the Ultima Online game files',
    '{#ShardName} uses the free Ultima Online Classic files from EA. Setup is downloading EA''s installer for them (free, no account needed).', nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  R: Integer;
  Url: String;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    Result := CheckChosenFolder(WizardDirValue);
    Exit;
  end;
  if CurPageID <> wpReady then Exit;
  R := ScanAll(False);
  UOFound := R = 2;
  if R > 0 then Exit;  // found, or EA's launcher is already installed: nothing to download
  Url := ClassicSetupUrl;
  Note('Downloading EA''s installer: ' + Url);
  DownloadPage.Clear;
  DownloadPage.Add(Url, 'UOClassicSetup.exe', '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
      HaveEASetup := True;
    except
      HaveEASetup := False;
      Note('Download failed: ' + GetExceptionMessage);
      SuppressibleMsgBox('Setup couldn''t download the Ultima Online game files right now (' + GetExceptionMessage + ').' + #13#10#13#10 +
        '{#ShardName} will still install. Before playing, get the free "Ultima Online Classic Client" from ' + UOPage,
        mbInformation, MB_OK, IDOK);
    end;
  finally
    DownloadPage.Hide;
  end;
end;

// True while a process matching the WMI condition runs. Checking fails quietly (then: False, and logged).
function ProcessRunning(Where: String; var Failed: Boolean): Boolean;
var
  Locator, Service, Found: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Found := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE ' + Where);
    Result := Found.Count > 0;
  except
    Failed := True;
    Note('Process check failed: ' + GetExceptionMessage);
  end;
end;

// Shows a waiting page (nothing to click) while the matching program runs and returns once it has finished
// (5 quiet seconds after it was seen). Returns False if it was never seen within StartSeconds, or the check
// can't run: the caller then asks the player instead.
function WaitWhileRunning(Title, Text, Where: String; StartSeconds: Integer): Boolean;
var
  Page: TOutputMarqueeProgressWizardPage;
  Ticks, Quiet: Integer;
  Seen, Failed: Boolean;
begin
  Result := False;
  Seen := False;
  Failed := False;
  Quiet := 0;
  Ticks := 0;
  Page := CreateOutputMarqueeProgressPage(Title, Text);
  Page.Show;
  try
    while Ticks < 10 * 60 * 90 do // 90 minutes at most
    begin
      Page.Animate;
      Sleep(100);
      Ticks := Ticks + 1;
      if Ticks mod 10 <> 0 then Continue;
      if ProcessRunning(Where, Failed) then
      begin
        Seen := True;
        Quiet := 0;
      end
      else
        Quiet := Quiet + 1;
      if Failed then Exit;
      if Seen and (Quiet >= 5) then
      begin
        Result := True;
        Exit;
      end;
      if (not Seen) and (Ticks >= StartSeconds * 10) then Exit;
    end;
  finally
    Page.Hide;
  end;
end;

// WQL wants backslashes doubled.
function Wql(S: String): String;
begin
  Result := S;
  StringChangeEx(Result, '\', '\\', True);
end;

// Starts EA's updater (UO.exe in its folder) and waits until it has been closed.
procedure RunEAUpdater;
var
  Code: Integer;
begin
  Note('Starting EA''s updater in: ' + LauncherDir);
  // 'runas': EA's updater writes into Program Files, so it needs Windows' permission prompt.
  if not ShellExec('runas', AddBackslash(LauncherDir) + 'UO.exe', '', LauncherDir, SW_SHOWNORMAL, ewNoWait, Code) then
  begin
    Note('EA''s updater didn''t start: ' + SysErrorMessage(Code));
    Exit;
  end;
  if WaitWhileRunning('Downloading the Ultima Online game files',
    'EA''s updater is open in its own window (it may be behind this one). Let it download; when it shows a ' +
    'Play button, close it (no need to log in). Setup carries on by itself.',
    'ExecutablePath LIKE ''' + Wql(AddBackslash(LauncherDir)) + '%''', 60) then
    Note('EA''s updater has closed')
  else
    SuppressibleMsgBox('Click OK once EA''s updater has finished downloading and you''ve closed it.', mbInformation, MB_OK, IDOK);
end;

// An update while the game runs: ask the player to close it, then wait for the world to save and stop
// (the world closes itself shortly after the game window). Nothing is replaced while either still runs.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Dir, Client, World: String;
  Failed: Boolean;
begin
  Result := '';
  Failed := False;
  Dir := Wql(AddBackslash(WizardDirValue));
  Client := 'ExecutablePath LIKE ''' + Dir + 'ClassicUO\\%''';
  World := 'ExecutablePath LIKE ''' + Dir + 'dotnet\\%''';
  while ProcessRunning(Client, Failed) do
    // A silent update can't ask: it stops instead of waiting forever.
    if WizardSilent or (SuppressibleMsgBox('{#ShardName} is running. Close the game (your world saves itself), then click OK to update.',
      mbInformation, MB_OKCANCEL, IDOK) <> IDOK) then
    begin
      Result := 'Close {#ShardName} and run Setup again to update it.';
      Exit;
    end;
  if ProcessRunning(World, Failed) then
  begin
    Note('Waiting for the world to save and stop');
    WaitWhileRunning('Saving your world', 'Your world is saving and closing. Setup carries on by itself in a moment.', World, 5);
    if ProcessRunning(World, Failed) then
      Result := 'Your world is still running. Wait a minute for it to finish saving, then run Setup again.';
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code, R, Tries: Integer;
  Dir: String;
begin
  if (CurStep = ssInstall) and PatchMode then LoadManifest;
  if CurStep <> ssPostInstall then Exit;
  // The version marker: the next Setup reads it to decide between update and "up to date".
  SaveStringToFile(ExpandConstant('{app}\shard-version.txt'), NewVersion, False);
  LogFile := ExpandConstant('{app}\setup-uo.log');
  if PatchMode then
    Note(Format('--- {#ShardName} updated to version %s (%d files replaced, %d unchanged)', [NewVersion, Replaced, Unchanged]))
  else
    Note('--- {#ShardName} installed: version ' + NewVersion);
  Note('--- {#ShardName} Setup: looking for Ultima Online');
  R := ScanAll(True);
  if (R = 0) and HaveEASetup then
  begin
    Note('Running EA''s installer');
    if not ShellExec('open', ExpandConstant('{tmp}\UOClassicSetup.exe'), '', '', SW_SHOWNORMAL, ewNoWait, Code) then
      Note('EA''s installer didn''t start: ' + SysErrorMessage(Code))
    // EA's setup hands over to another program and exits: wait for any EA setup program (its starter, or what it
    // unpacked into Temp), never our own Setup.
    else if WaitWhileRunning('Installing the free Ultima Online files',
      'EA''s installer is open in its own window (it may be behind this one). Keep its suggested choices and ' +
      'click through to the end; if it offers to start Ultima Online, say no. Setup carries on by itself when ' +
      'EA''s installer has finished.',
      '(Name LIKE ''%UOClassic%'' OR CommandLine LIKE ''%UOClassic%'' OR (ExecutablePath LIKE ''%\\Temp\\%'' ' +
      'AND (Name LIKE ''%setup%'' OR Name LIKE ''%install%'') AND NOT Name LIKE ''%{#ShardName}%''))', 60) then
      Note('EA''s installer has finished')
    else
      SuppressibleMsgBox('Click OK once EA''s installer has completely finished.', mbInformation, MB_OK, IDOK);
    R := ScanAll(True);
  end;
  if R = 1 then
  begin
    RunEAUpdater;
    R := ScanAll(True);
  end;
  Tries := 0;
  while (R < 2) and (Tries < 5) do
  begin
    Tries := Tries + 1;
    if SuppressibleMsgBox('Setup can''t find the Ultima Online game files yet.' + #13#10#13#10 +
      'Click Yes to show Setup the folder where Ultima Online installed (it holds UO.exe). Click No to skip; ' +
      '{#ShardName} will look again when you start it.', mbConfirmation, MB_YESNO, IDNO) <> IDYES then Break;
    Dir := ExpandConstant('{commonpf32}');
    if not BrowseForFolder('Choose the folder where Ultima Online installed (it holds UO.exe):', Dir, False) then Break;
    Note('Player chose: ' + Dir);
    UODir := ''; LauncherDir := '';
    R := CheckDir(Dir);
    if R = 1 then
    begin
      RunEAUpdater;
      R := CheckDir(Dir);
    end;
  end;
  UOFound := R = 2;
  if UOFound then
  begin
    SaveStringToFile(ExpandConstant('{app}\uo-path.txt'), UODir, False);
    Note('Saved for the game: ' + UODir);
  end
  else
    Note('Gave up for now; Play will look again.');
end;
