; Player installer for the shard client (ClassicUO + Razor Enhanced + shard files).
; Built by build-client.ps1, which passes ShardName, AppKey, SourceDir, OutputDir,
; OutputName and AppVersion. The official UO game files are NOT included; players
; install them free from uo.com and Play.cmd finds them.

#ifndef ShardName
  #error Run build-client.ps1 instead of compiling this file directly.
#endif

[Setup]
AppId={#AppKey}
AppName={#ShardName}
AppVersion={#AppVersion}
AppVerName={#ShardName} client {#AppVersion}
AppPublisher={#ShardName}
DefaultDirName={autopf}\{#ShardName}
DefaultGroupName={#ShardName}
DisableProgramGroupPage=yes
; Per-user install: no admin rights needed, and ClassicUO can write its settings in its own folder.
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
; Everything except the client's settings file, which keeps a player's saved account on upgrades.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "\ClassicUO\settings.json,\assistant.txt"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "{#SourceDir}\ClassicUO\settings.json"; DestDir: "{app}\ClassicUO"; Flags: onlyifdoesntexist

[Icons]
Name: "{group}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"
Name: "{group}\Read me"; Filename: "{app}\README.txt"
Name: "{group}\Uninstall {#ShardName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Play {#ShardName}"; Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\ClassicUO\ClassicUO.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Play.cmd"; WorkingDir: "{app}"; Description: "Play {#ShardName} now"; Flags: postinstall nowait skipifsilent shellexec; Check: UOInstalled
Filename: "https://uo.com/client-download/"; Description: "Download the free Ultima Online game files (needed to play)"; Flags: postinstall nowait skipifsilent shellexec; Check: not UOInstalled

[UninstallDelete]
; Files Play.cmd writes at launch.
Type: files; Name: "{app}\ClassicUO\shard-files.txt"
Type: files; Name: "{app}\ClassicUO\shard-bodyconv.def"
Type: files; Name: "{app}\assistant.txt"

[Messages]
FinishedLabel=Setup has installed [name] on your computer. Start it with the "Play [name]" shortcut.

[Code]
const
#if FileExists(SourceDir + "\ClassicUO\RazorEnhanced\RazorEnhanced.exe")
  RazorBundled = True;
#else
  RazorBundled = False;
#endif

var
  AssistantPage: TInputOptionWizardPage;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = AssistantPage.ID) and not RazorBundled;
end;

procedure InitializeWizard;
var
  Current: AnsiString;
begin
  // Shard: the built-in assistant replaces Razor; the page only shows when Razor is bundled.
  AssistantPage := CreateInputOptionPage(wpSelectTasks,
    'Choose your assistant', 'Which helper program should start with the game?',
    'An assistant adds macros, hotkeys, counters and other helpers. Both are free and allowed on this shard. ' +
    'You can change your choice later by running this installer again.',
    True, False);
  AssistantPage.Add('Razor Enhanced: everything Razor does, plus Python scripting');
  AssistantPage.Add('Razor: the classic assistant, simple and familiar');
  AssistantPage.Add('None (recommended): the game has its own assistant, type [assist');
  AssistantPage.SelectedValueIndex := 2;
  // On an upgrade, keep what the player picked before.
  if LoadStringFromFile(ExpandConstant('{autopf}\{#ShardName}\assistant.txt'), Current) then
  begin
    if Pos('none', Lowercase(Current)) = 1 then
      AssistantPage.SelectedValueIndex := 2
    else if Pos('razorenhanced', Lowercase(Current)) = 0 then
      if Pos('razor', Lowercase(Current)) = 1 then
        AssistantPage.SelectedValueIndex := 1;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Choice: String;
begin
  if CurStep = ssPostInstall then
  begin
    case AssistantPage.SelectedValueIndex of
      0: Choice := 'razorenhanced';
      1: Choice := 'razor';
    else
      Choice := 'none';
    end;
    if not RazorBundled then
      Choice := 'none';
    SaveStringToFile(ExpandConstant('{app}\assistant.txt'), Choice, False);
  end;
end;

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

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and not UOInstalled then
    WizardForm.FinishedLabel.Caption :=
      'Setup has installed {#ShardName}.' + #13#10 + #13#10 +
      'One more step: this computer does not have the Ultima Online game files yet. ' +
      'Install the free "Ultima Online Classic Client" from uo.com (you do not need a subscription), ' +
      'then start the game with the "Play {#ShardName}" shortcut.';
end;
