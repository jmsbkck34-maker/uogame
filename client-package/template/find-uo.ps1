<#
  Finds the player's Ultima Online Classic files (the folder holding tiledata.mul) and remembers it in uo-path.txt.
  EA's installer doesn't always use the same folder or registry key, so this looks everywhere it reasonably can:
    1. uo-path.txt (a folder found or chosen before)
    2. EA / Origin / Broadsword registry keys, 32- and 64-bit, machine and user
    3. Windows' list of installed programs (anything named Ultima Online)
    4. the usual install folders, then a search of every drive and the user's own folders for an Ultima Online folder
    5. with -Ask: a folder picker, so the player can show us
  Exit code 0 and the folder on stdout when found; 1 when not.

  Used by Setup (game.iss) and by Play.cmd.
    powershell -NoProfile -ExecutionPolicy Bypass -File find-uo.ps1 [-Out <uo-path.txt>] [-Ask]
#>
param([string]$Out = (Join-Path $PSScriptRoot "uo-path.txt"), [switch]$Ask, [switch]$SearchOnly, [switch]$Quick, [string[]]$ExtraRoots = @())

$ErrorActionPreference = "SilentlyContinue"

function Test-UO([string]$dir) {
    if (-not $dir) { return $null }
    $dir = $dir.Trim().Trim('"').TrimEnd('\')
    if ($dir -and (Test-Path -LiteralPath (Join-Path $dir "tiledata.mul"))) { return $dir }
    # A path to the game's exe or a parent folder: look one level down too.
    if (Test-Path -LiteralPath $dir -PathType Leaf) { return Test-UO (Split-Path $dir) }
    foreach ($sub in Get-ChildItem -LiteralPath $dir -Directory -ErrorAction SilentlyContinue) {
        if (Test-Path -LiteralPath (Join-Path $sub.FullName "tiledata.mul")) { return $sub.FullName }
    }
    return $null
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
foreach ($r in $searchRoots) {
    if (-not (Test-Path -LiteralPath $r)) { continue }
    $hits = Get-ChildItem -LiteralPath $r -Directory -Recurse -Depth 3 -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match 'Ultima|^UO' -and $_.FullName -notmatch '\\Windows\\|\\\$Recycle' }
    foreach ($hit in $hits) { $d = Test-UO $hit.FullName; if ($d) { Save $d } }
}

# 5. Ask the player.
if ($Ask) {
    Add-Type -AssemblyName System.Windows.Forms
    while ($true) {
        $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
        $dlg.Description = "Where did Ultima Online install? Choose its folder (the one EA's installer used)."
        $dlg.ShowNewFolderButton = $false
        if ($dlg.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { break }
        $d = Test-UO $dlg.SelectedPath
        if ($d) { Save $d }
        [System.Windows.Forms.MessageBox]::Show("That folder doesn't hold the Ultima Online game files (tiledata.mul). Try again, or Cancel.",
            "Ultima Online not found") | Out-Null
    }
}
exit 1
