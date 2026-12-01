<#
  Character travel test: two copies of the packaged game's world (A on port 2601, B on 2602) and a headless
  stand-in for our ClassicUO build (uoclient.py, which mirrors Game/Managers/ShardTravel.cs). It makes a character
  in A, carries it to a fresh character in B, makes progress there and brings it home to A, checking everything
  that should travel (stats, skills, look, gear and backpack, the cat, the hero, story/class/virtue parts).

  Needs a packaged game first (client-package\build-game.ps1 -NoInstaller is enough). Runs in %TEMP%\traveltest;
  the live server and its saves are never touched. Takes about 4 minutes.

  Usage:  tools\traveltest\run.ps1 [-ContentDll <path to a freshly built UOContent.dll>]
#>
param([string]$ContentDll)

$ErrorActionPreference = "Stop"
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$game = Join-Path $repo "client-package\build\Shardwalker-Game"
$work = Join-Path $env:TEMP "traveltest"
if (-not (Test-Path "$game\Server")) { throw "No packaged game at ${game}: run client-package\build-game.ps1 first." }

if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $work | Out-Null
Copy-Item "$PSScriptRoot\uoclient.py", "$PSScriptRoot\run_test.py" $work

# A: account 'test' is promoted to owner; B: account 'friend' (owner there too, for the test's edits).
# Both save every 30 seconds and never shut themselves down.
# B is hosted for friends: join key TESTKEY1 (the test's friend logs in from 127.0.0.2, which counts as outside).
foreach ($w in @(@('A', 2601, 'test', ''), @('B', 2602, 'friend', 'TESTKEY1'))) {
    $d = Join-Path $work $w[0]
    New-Item -ItemType Directory -Force $d | Out-Null
    Copy-Item "$game\Server" "$d\Server" -Recurse
    $cfg = Get-Content "$d\Server\Configuration\modernuo.template.json" -Raw | ConvertFrom-Json
    $cfg.dataDirectories = @("$game\MapData", "C:\Program Files (x86)\Electronic Arts\Ultima Online Classic")
    $cfg.listeners = @("127.0.0.1:$($w[1])")
    $set = @{ "shard.singlePlayer.autoShutdownMinutes" = "0"; "autosave.saveDelay" = "00:00:30"; "shard.ownerAccounts" = $w[2]; "shard.host.joinKey" = $w[3] }
    foreach ($k in $set.Keys) { $cfg.settings | Add-Member -Force -NotePropertyName $k -NotePropertyValue $set[$k] }
    [IO.File]::WriteAllText("$d\Server\Configuration\modernuo.json", ($cfg | ConvertTo-Json -Depth 10), (New-Object System.Text.UTF8Encoding($false)))
    if ($ContentDll) {
        Get-ChildItem "$d\Server" -Recurse -Filter UOContent.dll | ForEach-Object { Copy-Item $ContentDll $_.FullName -Force }
    }
}

& (Join-Path $repo "tools\.venv\Scripts\python.exe") (Join-Path $work "run_test.py")
