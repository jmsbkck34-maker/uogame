<#
  Finds the player's Ultima Online Classic files (the folder holding tiledata.mul) and remembers it in uo-path.txt.
  EA's installer doesn't always use the same folder or registry key, so this looks everywhere it reasonably can:
    1. uo-path.txt (a folder found or chosen before)
    2. EA / Origin / Broadsword registry keys, 32- and 64-bit, machine and user
    3. Windows' list of installed programs (anything named Ultima Online)
    4. the usual install folders, then a search of every drive and the user's own folders for an Ultima Online folder
    5. EA's setup only installs its launcher (UO.exe); the game files arrive the first time that launcher runs.
       If only the launcher is there: with -Patch, start EA's updater for the player, wait for it, look again
    6. with -Ask: a folder picker (always on top), so the player can show us
  Exit code 0 and the folder on stdout when found; 2 when only EA's launcher is installed (not updated yet);
  1 when nothing was found.

  Used by Setup (game.iss) and by Play.cmd.
    powershell -NoProfile -ExecutionPolicy Bypass -File find-uo.ps1 [-Out <uo-path.txt>] [-Ask] [-Patch] [-Quick]
#>
param([string]$Out = (Join-Path $PSScriptRoot "uo-path.txt"), [switch]$Ask, [switch]$Patch, [switch]$SearchOnly, [switch]$Quick,
      [string[]]$ExtraRoots = @())

$ErrorActionPreference = "SilentlyContinue"
$script:Launchers = New-Object System.Collections.Generic.List[string]

function Add-Launcher([string]$dir) {
    if ($dir -and (Test-Path -LiteralPath (Join-Path $dir "UO.exe")) -and -not $script:Launchers.Contains($dir)) { $script:Launchers.Add($dir) }
}

function Test-UO([string]$dir) {
    if (-not $dir) { return $null }
    $dir = $dir.Trim().Trim('"').TrimEnd('\')
    if ($dir -and (Test-Path -LiteralPath (Join-Path $dir "tiledata.mul"))) { return $dir }
    # A path to the game's exe or a parent folder: look one level down too.
    if (Test-Path -LiteralPath $dir -PathType Leaf) { return Test-UO (Split-Path $dir) }
    Add-Launcher $dir
    foreach ($sub in Get-ChildItem -LiteralPath $dir -Directory -ErrorAction SilentlyContinue) {
        if (Test-Path -LiteralPath (Join-Path $sub.FullName "tiledata.mul")) { return $sub.FullName }
        Add-Launcher $sub.FullName
    }
    return $null
}

# Message boxes and the folder picker go on top of everything (Setup's window would otherwise hide them).
function New-TopOwner {
    Add-Type -AssemblyName System.Windows.Forms
    $f = New-Object System.Windows.Forms.Form
    $f.TopMost = $true; $f.ShowInTaskbar = $false; $f.WindowState = 'Minimized'; $f.Opacity = 0
    $f.Show(); $f.Activate()
    return $f
}

function Save([string]$dir) {
    [IO.File]::WriteAllText($Out, $dir, (New-Object System.Text.UTF8Encoding($false)))
    Write-Output $dir
    exit 0
}

# 1. Remembered before.
if (-not $SearchOnly -and (Test-Path -LiteralPath $Out)) {
    $d = Test-UO (Get-Content -LiteralPath $Out -TotalCount 1)
    if ($d) { Write-Output $d; exit 0 }
}

# 2. Registry keys EA's installers have used over the years.
$keys = @(
    'SOFTWARE\Electronic Arts\EA Games\Ultima Online Classic',
    'SOFTWARE\Electronic Arts\EA Games\Ultima Online',
    'SOFTWARE\Origin Worldwide Inc.\Ultima Online Classic',
    'SOFTWARE\Origin Worldwide Inc.\Ultima Online\1.0',
    'SOFTWARE\Broadsword\Ultima Online Classic',
    'SOFTWARE\Ultima Online Classic'
)
$hives = @(
    @{ Hive = [Microsoft.Win32.RegistryHive]::LocalMachine; View = [Microsoft.Win32.RegistryView]::Registry32 },
    @{ Hive = [Microsoft.Win32.RegistryHive]::LocalMachine; View = [Microsoft.Win32.RegistryView]::Registry64 },
    @{ Hive = [Microsoft.Win32.RegistryHive]::CurrentUser;  View = [Microsoft.Win32.RegistryView]::Registry32 },
    @{ Hive = [Microsoft.Win32.RegistryHive]::CurrentUser;  View = [Microsoft.Win32.RegistryView]::Registry64 }
)
if ($SearchOnly) { $hives = @() }  # (testing: go straight to the folder search)
foreach ($h in $hives) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey($h.Hive, $h.View)
    foreach ($k in $keys) {
        $key = $base.OpenSubKey($k)
        if (-not $key) { continue }
        foreach ($v in 'InstallDir', 'Install Dir', 'InstallLocation', 'Path', 'ExePath', 'StartExePath') {
            $d = Test-UO ([string]$key.GetValue($v)); if ($d) { Save $d }
        }
    }
    # 3. Installed programs list.
    $un = $base.OpenSubKey('SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall')
    if ($un) {
        foreach ($name in $un.GetSubKeyNames()) {
            $e = $un.OpenSubKey($name)
            if ([string]$e.GetValue('DisplayName') -like '*Ultima Online*') {
                foreach ($v in 'InstallLocation', 'DisplayIcon', 'InstallSource') {
                    $d = Test-UO ([string]$e.GetValue($v) -replace ',\d+$', ''); if ($d) { Save $d }
                }
            }
        }
    }
}

# 4. Usual folders, then a search for any Ultima Online folder on every drive and in the player's own folders.
$roots = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, "$env:LOCALAPPDATA\Programs", $env:ProgramData) | Where-Object { $_ }
if ($SearchOnly) { $roots = @() }
foreach ($r in $roots) {
    foreach ($rel in 'Electronic Arts\Ultima Online Classic', 'Ultima Online Classic', 'Broadsword\Ultima Online Classic',
                     'EA Games\Ultima Online Classic', 'Origin\Ultima Online Classic', 'Ultima Online') {
        $d = Test-UO (Join-Path $r $rel); if ($d) { Save $d }
    }
}
$searchRoots = @($ExtraRoots) + @(Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Free -ne $null } | ForEach-Object { $_.Root }) +
               @("$env:USERPROFILE\Downloads", "$env:USERPROFILE\Documents", "$env:USERPROFILE\Desktop", "$env:USERPROFILE\Games", $env:USERPROFILE)
if ($Quick) { $searchRoots = @() }  # quick check: registry and usual folders only
if ($SearchOnly -and $ExtraRoots.Count -gt 0) { $searchRoots = $ExtraRoots }  # (testing: only the given folders)
foreach ($r in $searchRoots) {
    if (-not (Test-Path -LiteralPath $r)) { continue }
    $hits = Get-ChildItem -LiteralPath $r -Directory -Recurse -Depth 3 -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match 'Ultima|^UO' -and $_.FullName -notmatch '\\Windows\\|\\\$Recycle' }
    foreach ($hit in $hits) { $d = Test-UO $hit.FullName; if ($d) { Save $d } }
}

# 5. Only EA's launcher is installed: its updater downloads the game files on first run.
if ($script:Launchers.Count -gt 0) {
    if (-not $Patch) { exit 2 }
    $dir = $script:Launchers[0]
    $owner = New-TopOwner
    [System.Windows.Forms.MessageBox]::Show($owner,
        "EA's launcher is installed, but the Ultima Online game files still need to download." + [Environment]::NewLine + [Environment]::NewLine +
        "EA's updater opens next and downloads them. This can take a while. When it has finished (it shows a Play button), just close it. You don't need to log in or play there.",
        "Downloading the Ultima Online files", 'OK', 'Information') | Out-Null
    $owner.Close()
    Start-Process -FilePath (Join-Path $dir "UO.exe") -WorkingDirectory $dir -Verb RunAs | Out-Null  # needs permission to write into Program Files
    # Wait for the updater (and anything it starts from that folder) to finish, up to 3 hours.
    $deadline = (Get-Date).AddHours(3)
    Start-Sleep -Seconds 5
    while ((Get-Date) -lt $deadline) {
        $running = Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith($dir, [StringComparison]::OrdinalIgnoreCase) }
        if (-not $running) { break }
        Start-Sleep -Seconds 3
    }
    $d = Test-UO $dir; if ($d) { Save $d }
}

# 6. Ask the player (the picker stays on top of Setup and the game's window).
if ($Ask) {
    while ($true) {
        $owner = New-TopOwner
        $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
        $dlg.Description = "Where did Ultima Online install? Choose its folder (the one EA's installer used)."
        $dlg.ShowNewFolderButton = $false
        $ok = $dlg.ShowDialog($owner) -eq [System.Windows.Forms.DialogResult]::OK
        if (-not $ok) { $owner.Close(); break }
        $d = Test-UO $dlg.SelectedPath
        if ($d) { $owner.Close(); Save $d }
        if (Test-Path -LiteralPath (Join-Path $dlg.SelectedPath "UO.exe")) {
            $msg = "That's EA's launcher, but the game files haven't downloaded yet. Run its updater (UO.exe in that folder) until it shows Play, then try again."
        } else {
            $msg = "That folder doesn't hold the Ultima Online game files (tiledata.mul). Try again, or Cancel."
        }
        [System.Windows.Forms.MessageBox]::Show($owner, $msg, "Ultima Online not found") | Out-Null
        $owner.Close()
    }
}
exit 1
