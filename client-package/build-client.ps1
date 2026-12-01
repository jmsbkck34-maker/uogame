<#
  Builds the player download: our ClassicUO build, preconfigured for this shard.
  The built-in assistant ([assist in game) replaces Razor; -WithRazor still bundles Razor Enhanced/Razor CE.
  The official Ultima Online game files are NOT included (they can't be redistributed);
  players install them free from uo.com and Play.cmd finds them.

  Usage (from this folder):
    .\build-client.ps1                                   # placeholder address
    .\build-client.ps1 -ServerHost play.myshard.com      # real address
    .\build-client.ps1 -ServerHost 127.0.0.1 -ShardName "Shardwalker (local test)"
#>
param(
    [string]$ServerHost = "SERVER.ADDRESS.HERE",
    [int]$ServerPort = 2593,
    [string]$ShardName = "Shardwalker",
    [string]$ClientVersion = "7.0.108.0",
    [switch]$WithRazor
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root      = $PSScriptRoot
$downloads = Join-Path $root "downloads"
$template  = Join-Path $root "template"
$folder    = ($ShardName -replace '[^A-Za-z0-9 _-]', '').Trim()
$staging   = Join-Path $root "build\$folder"
$dist      = Join-Path $root "dist"

$cuoZip = Get-ChildItem $downloads -Filter "ClassicUO-win-x64*.zip" | Select-Object -First 1
$reZip  = Get-ChildItem $downloads -Filter "RazorEnhanced-*.zip" | Sort-Object Name -Descending | Select-Object -First 1
if (-not $cuoZip) { throw "Put ClassicUO-win-x64-release.zip in $downloads" }
if ($WithRazor -and -not $reZip) { throw "-WithRazor: put RazorEnhanced-*.zip in $downloads" }

if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Force $staging, $dist | Out-Null

$cuoDir = Join-Path $staging "ClassicUO"
[IO.Compression.ZipFile]::ExtractToDirectory($cuoZip.FullName, $cuoDir)

# The shard's own ClassicUO build (classicuo-patches: held weapons on the pre-class body, mounts under
# shard player bodies). ClassicUO is BSD 2-Clause: ship its license with our build.
$shardCuo = Join-Path $root "classicuo\cuo.dll"
if (Test-Path $shardCuo) {
    Copy-Item $shardCuo (Join-Path $cuoDir "cuo.dll") -Force
    Copy-Item (Join-Path $root "classicuo\ClassicUO-LICENSE.md") (Join-Path $cuoDir "ClassicUO-LICENSE.md") -Force
} else {
    Write-Warning "No client-package\classicuo\cuo.dll: packaging the stock ClassicUO (riders in class looks will float)."
}
if ($WithRazor) {
[IO.Compression.ZipFile]::ExtractToDirectory($reZip.FullName, (Join-Path $cuoDir "RazorEnhanced"))

# The shard's own Razor Enhanced script pack (written for this shard, ours to share).
$shardScripts = Join-Path $root "razor-scripts\Shard"
if (Test-Path $shardScripts) {
    Copy-Item $shardScripts (Join-Path $cuoDir "RazorEnhanced\Scripts\Shard") -Recurse
}

# Classic Razor (Razor Community Edition) as the alternative assistant.
$razorZip = Get-ChildItem $downloads -Filter "RazorCE-x64-*.zip" | Sort-Object Name -Descending | Select-Object -First 1
if ($razorZip) {
    [IO.Compression.ZipFile]::ExtractToDirectory($razorZip.FullName, (Join-Path $cuoDir "Razor"))
} else {
    Write-Warning "No RazorCE-x64-*.zip in downloads: only Razor Enhanced will be included."
}
}
# Which assistant Play.cmd loads: razorenhanced, razor or none (the installer asks the player).
[IO.File]::WriteAllText((Join-Path $staging "assistant.txt"), $(if ($WithRazor) { "razorenhanced" } else { "none" }), (New-Object System.Text.ASCIIEncoding))

# Default settings so ClassicUO is also correct when started directly.
# Play.cmd passes the same values (plus the player's UO folder) on every launch.
$settings = [ordered]@{
    username              = ""
    password              = ""
    ip                    = $ServerHost
    port                  = $ServerPort
    ultimaonlinedirectory = ""
    clientversion         = $ClientVersion
    last_server_name      = $ShardName
    saveaccount           = $true
    login_music           = $true
    plugins               = $(if ($WithRazor) { @("./RazorEnhanced/RazorEnhanced.exe") } else { @() })
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $cuoDir "settings.json"), ($settings | ConvertTo-Json), $utf8)

function Expand-Template($name) {
    $text = [IO.File]::ReadAllText((Join-Path $template $name))
    $text = $text.Replace("__SERVER_HOST__", $ServerHost).Replace("__SERVER_PORT__", "$ServerPort")
    $text = $text.Replace("__CLIENT_VERSION__", $ClientVersion).Replace("__SHARD_NAME__", $ShardName)
    # Windows batch files need CRLF line endings.
    $text = ($text -replace "`r?`n", "`r`n")
    [IO.File]::WriteAllText((Join-Path $staging $name), $text, (New-Object System.Text.ASCIIEncoding))
}
# Shard map files (custom dungeons), if they have been generated.
$mapData = Join-Path (Split-Path $root -Parent) "Distribution\MapData"
if (Test-Path $mapData) {
    Copy-Item $mapData (Join-Path $staging "MapData") -Recurse
} else {
    Write-Warning "No Distribution\MapData folder: the client will not see custom dungeons."
}

# World map pins for quest NPCs (written by the server on start: Distribution\ClientData).
$markers = Join-Path (Split-Path $root -Parent) "Distribution\ClientData\shard-markers.csv"
if (Test-Path $markers) {
    $markerDir = Join-Path $cuoDir "Data\Client"
    New-Item -ItemType Directory -Force $markerDir | Out-Null
    Copy-Item $markers $markerDir
} else {
    Write-Warning "No Distribution\ClientData\shard-markers.csv yet: start the server once to write the map pins."
}

# Shard models (custom creature art), if any have been built.
$clientArt = Join-Path (Split-Path $root -Parent) "Distribution\ClientArt"
if (Test-Path (Join-Path $clientArt "anim7.mul")) {
    New-Item -ItemType Directory (Join-Path $staging "ClientArt") | Out-Null
    foreach ($f in "anim7.idx", "anim7.mul", "bodyconv-shard.def") {
        Copy-Item (Join-Path $clientArt $f) (Join-Path $staging "ClientArt")
    }
}

# Shard content pack (our own art replacing official pieces), if built.
$pack = Join-Path $clientArt "ShardPack"
if (Test-Path (Join-Path $pack "art.mul")) {
    New-Item -ItemType Directory -Force (Join-Path $staging "ClientArt") | Out-Null
    Copy-Item $pack (Join-Path $staging "ClientArt") -Recurse
}

Expand-Template "Play.cmd"
Expand-Template "README.txt"

$zipPath = Join-Path $dist "$folder-Client.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
[IO.Compression.ZipFile]::CreateFromDirectory($staging, $zipPath, [IO.Compression.CompressionLevel]::Optimal, $true)

"Built $zipPath ($([math]::Round((Get-Item $zipPath).Length / 1MB, 1)) MB) for $ServerHost`:$ServerPort"

# Player installer (Setup.exe), if Inno Setup is installed (winget install JRSoftware.InnoSetup).
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    $setupName = "$folder-Setup"
    $isccArgs = @(
        "/Q",
        "/DShardName=$ShardName",
        "/DAppKey=Shard-$($folder -replace ' ', '')",
        "/DSourceDir=$staging",
        "/DOutputDir=$dist",
        "/DOutputName=$setupName",
        "/DAppVersion=$(Get-Date -Format 'yyyy.M.d.Hmm')",
        (Join-Path $template "installer.iss")
    )
    & $iscc @isccArgs
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed (exit $LASTEXITCODE)" }
    $setupPath = Join-Path $dist "$setupName.exe"
    "Built $setupPath ($([math]::Round((Get-Item $setupPath).Length / 1MB, 1)) MB)"
} else {
    Write-Warning "Inno Setup not found: skipped the Setup.exe installer."
}
