<#
  Builds the single-player game: one folder (and Setup.exe) with
    ClassicUO\   our client build, settings for the local world
    ClientArt\   creature models and the shard content pack
    MapData\     the shard map (custom dungeons)
    Server\      the game's own server, freshly compiled, with the starting world (Saves\)
    dotnet\      a private .NET runtime (players install nothing extra)
    Play.cmd     starts the world hidden, then the game; the world saves and closes itself after you leave

  The starting world is made from a COPY of the live world in template mode (no accounts, characters,
  pets or player houses). The live server and its files are only read, never changed.
  The official UO game files are NOT included; players install the free client from uo.com.

  Usage (from this folder):  .\build-game.ps1 [-ShardName "Shardwalker"]
#>
param(
    [string]$ShardName = "Shardwalker",
    # Setup's identity: kept from the first release ("My Shard") so earlier installs are found and updated in place.
    [string]$AppKey = "My Shard-Game",
    [string]$ClientVersion = "7.0.108.0",
    [string]$Runtime = "11.0.0",
    [int]$Port = 2595,   # its own port, so it never clashes with a dev/test server on 2593
    [switch]$NoInstaller
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root      = $PSScriptRoot
$repo      = Split-Path $root -Parent
$dist      = Join-Path $repo "Distribution"
$downloads = Join-Path $root "downloads"
$template  = Join-Path $root "template"
$folder    = ($ShardName -replace '[^A-Za-z0-9 _-]', '').Trim()
$staging   = Join-Path $root "build\$folder-Game"
$out       = Join-Path $root "dist"
$work      = Join-Path $env:TEMP "shard-game-build"

foreach ($d in $staging, $work) { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }
New-Item -ItemType Directory -Force $staging, $out, $work | Out-Null

function Step($text) { Write-Host "== $text" -ForegroundColor Cyan }

# ---------------------------------------------------------------- server (fresh compile, never into Distribution)
Step "Compiling the server"
$server = Join-Path $staging "Server"
$assemblies = Join-Path $server "Assemblies"
& dotnet build (Join-Path $repo "Projects\Application\Application.csproj") -c Release "-p:OutDir=$server/" -v quiet -nologo
if ($LASTEXITCODE -ne 0) { throw "Server build failed" }
& dotnet build (Join-Path $repo "Projects\UOContent\UOContent.csproj") -c Release "-p:OutDir=$assemblies/" -v quiet -nologo
if ($LASTEXITCODE -ne 0) { throw "Game content build failed" }
foreach ($f in "UOContent.dll", "UOContent.pdb", "UOContent.deps.json") {
    $p = Join-Path $server $f
    if (Test-Path $p) { Remove-Item $p -Force }
}

Copy-Item (Join-Path $dist "Data") $server -Recurse
Copy-Item (Join-Path $dist "Configuration") $server -Recurse

# Server settings template: local only, single-player hosting; Play.cmd fills in this computer's folders.
$cfgPath = Join-Path $server "Configuration\modernuo.json"
$cfg = Get-Content $cfgPath -Raw | ConvertFrom-Json
$cfg.dataDirectories = @("__MAPDATA__", "__UODIR__")
$cfg.listeners = @("127.0.0.1:$Port")
$cfg.settings | Add-Member -Force -NotePropertyName "shard.singlePlayer.autoShutdownMinutes" -NotePropertyValue "2"
$cfg.settings | Add-Member -Force -NotePropertyName "shard.ownerAccountPrompt" -NotePropertyValue "False"
$cfg.settings | Add-Member -Force -NotePropertyName "accountHandler.enableAutoAccountCreation" -NotePropertyValue "True"
# The live server's owner list is for testing; in a shipped world (or one hosted for friends) nobody is promoted.
$cfg.settings | Add-Member -Force -NotePropertyName "shard.ownerAccounts" -NotePropertyValue ""
# The world's name in the world list is the game's name.
$cfg.settings | Add-Member -Force -NotePropertyName "serverListing.serverName" -NotePropertyValue $ShardName
# Hosting: Play.cmd fills in the world's join key (host-key.txt) in host mode, nothing otherwise.
$cfg.settings | Add-Member -Force -NotePropertyName "shard.host.joinKey" -NotePropertyValue "__JOINKEY__"
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $server "Configuration\modernuo.template.json"), ($cfg | ConvertTo-Json -Depth 10), $utf8)
Remove-Item $cfgPath -Force
# shard-shop.json: the live server's prices are test prices; the game writes its default prices on first start.
foreach ($f in "server-access.json", "login-allowlist.txt", "shard-shop.json") {
    $p = Join-Path $server "Configuration\$f"
    if (Test-Path $p) { Remove-Item $p -Force }
}

# ---------------------------------------------------------------- starting world (template mode on a copy)
Step "Making the starting world from a copy of the live world"
$tw = Join-Path $work "template-world"
Copy-Item $server $tw -Recurse
Copy-Item (Join-Path $dist "Saves") $tw -Recurse
$uoDir = "C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"
$t = [IO.File]::ReadAllText((Join-Path $tw "Configuration\modernuo.template.json"))
$t = $t.Replace("__MAPDATA__", (Join-Path $dist "MapData").Replace("\", "\\")).Replace("__UODIR__", $uoDir.Replace("\", "\\")).Replace("127.0.0.1:$Port", "127.0.0.1:2599")
[IO.File]::WriteAllText((Join-Path $tw "Configuration\modernuo.json"), $t, $utf8)
New-Item -ItemType File (Join-Path $tw "make-template-world") | Out-Null
$psi = New-Object System.Diagnostics.ProcessStartInfo "dotnet", "ModernUO.dll"
$psi.WorkingDirectory = $tw
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true   # no console: the server treats it as headless (no prompts)
$psi.RedirectStandardOutput = $true
$psi.CreateNoWindow = $true
$p = [System.Diagnostics.Process]::Start($psi)
$log = $p.StandardOutput.ReadToEndAsync()
if (-not $p.WaitForExit(600000)) { $p.Kill(); throw "Template world timed out" }
($log.Result -split "`n") | Where-Object { $_ -match "template world made" } | ForEach-Object { Write-Host "   $_" }
if (Test-Path (Join-Path $tw "make-template-world")) { throw "Template mode didn't run (see $tw\Logs)" }
Copy-Item (Join-Path $tw "Saves") $server -Recurse

# ---------------------------------------------------------------- private .NET runtime
Step "Adding the .NET $Runtime runtime"
$dotnetRoot = "C:\Program Files\dotnet"
$rt = Join-Path $staging "dotnet"
New-Item -ItemType Directory -Force (Join-Path $rt "host\fxr"), (Join-Path $rt "shared\Microsoft.NETCore.App") | Out-Null
Copy-Item (Join-Path $dotnetRoot "dotnet.exe") $rt
foreach ($f in "LICENSE.txt", "ThirdPartyNotices.txt") {
    $p = Join-Path $dotnetRoot $f
    if (Test-Path $p) { Copy-Item $p $rt }
}
Copy-Item (Join-Path $dotnetRoot "host\fxr\$Runtime") (Join-Path $rt "host\fxr") -Recurse
Copy-Item (Join-Path $dotnetRoot "shared\Microsoft.NETCore.App\$Runtime") (Join-Path $rt "shared\Microsoft.NETCore.App") -Recurse

# ---------------------------------------------------------------- client
Step "Adding the game client and art"
$cuoZip = Get-ChildItem $downloads -Filter "ClassicUO-win-x64*.zip" | Select-Object -First 1
if (-not $cuoZip) { throw "Put ClassicUO-win-x64-release.zip in $downloads" }
$cuoDir = Join-Path $staging "ClassicUO"
[IO.Compression.ZipFile]::ExtractToDirectory($cuoZip.FullName, $cuoDir)
# Our client: the newest build (classicuo-build, next to this repo) if it's newer than the packaged copy.
$packaged = Join-Path $root "classicuo\cuo.dll"
$built = Join-Path (Split-Path $repo -Parent) "uo-shard-client\classicuo-build\cuo.dll"
if ((Test-Path $built) -and (-not (Test-Path $packaged) -or (Get-Item $built).LastWriteTime -gt (Get-Item $packaged).LastWriteTime)) {
    Copy-Item $built $packaged -Force
    Write-Host "   client: newest build ($((Get-Item $built).LastWriteTime))"
}
Copy-Item $packaged (Join-Path $cuoDir "cuo.dll") -Force
Copy-Item (Join-Path $root "classicuo\ClassicUO-LICENSE.md") $cuoDir -Force
# The Shardwalker crest: shortcut/uninstall icon in the game folder, and the window icon the client loads.
Copy-Item (Join-Path $template "icon\shardwalker.ico") $staging -Force
Copy-Item (Join-Path $template "icon\shardwalker-icon.bmp") $cuoDir -Force

$settings = [ordered]@{
    username = ""; password = ""; ip = "127.0.0.1"; port = $Port; ultimaonlinedirectory = ""
    clientversion = $ClientVersion; last_server_name = $ShardName; saveaccount = $true; login_music = $true; plugins = @()
}
[IO.File]::WriteAllText((Join-Path $cuoDir "settings.json"), ($settings | ConvertTo-Json), $utf8)

Copy-Item (Join-Path $dist "MapData") $staging -Recurse
$art = Join-Path $staging "ClientArt"
New-Item -ItemType Directory -Force $art | Out-Null
foreach ($f in "anim7.idx", "anim7.mul", "bodyconv-shard.def") { Copy-Item (Join-Path $dist "ClientArt\$f") $art }
Copy-Item (Join-Path $dist "ClientArt\ShardPack") $art -Recurse
$markers = Join-Path $dist "ClientData\shard-markers.csv"
if (Test-Path $markers) {
    New-Item -ItemType Directory -Force (Join-Path $cuoDir "Data\Client") | Out-Null
    Copy-Item $markers (Join-Path $cuoDir "Data\Client")
}
# Character-creation pictures (tools\predoll): the pre-class figure in place of the paperdoll body.
$doll = Join-Path $root "client-data\creation-doll"
if (Test-Path $doll) {
    New-Item -ItemType Directory -Force (Join-Path $cuoDir "Data\Client") | Out-Null
    Copy-Item $doll (Join-Path $cuoDir "Data\Client") -Recurse -Force
}
# Equipment drawn on player bodies while standing (ShardHeldEquipment): the helper's Bulwark pilot (held weapon and
# shield sprites) and the pre-class armour layers, plus each pre-class body's plain standing frame as the base.
$requests = Join-Path $root "classicuo-patches\requests"
foreach ($pack in "bulwark-equipment", "player-armor") {
    $from = Join-Path $requests $pack
    if (Test-Path $from) {
        New-Item -ItemType Directory -Force (Join-Path $cuoDir "Data\Client") | Out-Null
        Copy-Item $from (Join-Path $cuoDir "Data\Client") -Recurse -Force
    }
}
foreach ($pair in @(@("1072", "preclass-human"), @("1007", "preclass-human-female"))) {
    $models = Join-Path $repo "tools\animforge\models\$($pair[1])\stand"
    $base = Join-Path $cuoDir "Data\Client\player-armor\$($pair[0])\base"
    if (Test-Path $models) {
        New-Item -ItemType Directory -Force $base | Out-Null
        foreach ($d in "down", "downleft", "left", "upleft", "up") {
            Copy-Item (Join-Path $models "$d\01.png") (Join-Path $base "$d.png") -Force
        }
    }
}
# Our front-end screens (tools\loginui): paintings, panels, buttons, fonts; name.txt is the title on the sign-in panel.
$ui = Join-Path $root "client-data\shard-ui"
if (Test-Path $ui) {
    New-Item -ItemType Directory -Force (Join-Path $cuoDir "Data\Client") | Out-Null
    Copy-Item $ui (Join-Path $cuoDir "Data\Client") -Recurse -Force
    [IO.File]::WriteAllText((Join-Path $cuoDir "Data\Client\shard-ui\name.txt"), $ShardName, $utf8)
}

# ---------------------------------------------------------------- launcher and read-me
$play = [IO.File]::ReadAllText((Join-Path $template "PlayGame.cmd"))
$play = $play.Replace("__SHARD_NAME__", $ShardName).Replace("__CLIENT_VERSION__", $ClientVersion).Replace("__PORT__", "$Port") -replace "`r?`n", "`r`n"
[IO.File]::WriteAllText((Join-Path $staging "Play.cmd"), $play, (New-Object System.Text.ASCIIEncoding))
Copy-Item (Join-Path $template "invite.ps1") $staging   # hosting and joining friends
Copy-Item (Join-Path $template "find-uo.ps1") $staging  # finds the Ultima Online files wherever EA put them
$readme = @"
$ShardName

Play: double-click "Play $ShardName" (or Play.cmd here). The world starts by itself, then the game opens.
The first start takes a few minutes; after that it's quick.

First login: type any account name and password you like. The account is made for you.

Play with friends:
  Host: "Host a game for friends" starts your world open to friends and shows a join code (also copied to
        your clipboard). Send it to them. It tries to open your router by itself; if friends can't get in,
        forward port 2595 (TCP) to your computer, or all use a free VPN such as Tailscale.
  Join: install $ShardName, then "Join a friend's game" and paste their code. You make a character in
        their world.

The world saves itself and closes a couple of minutes after you leave the game. Your world lives in
Server\Saves; back that folder up if you want to keep a copy.

Needs the free official Ultima Online Classic Client from uo.com (no subscription).

Includes ClassicUO (BSD 2-Clause, see ClassicUO\ClassicUO-LICENSE.md), ModernUO (GPL v3) and the
.NET runtime (MIT, see dotnet\LICENSE.txt).
"@
[IO.File]::WriteAllText((Join-Path $staging "README.txt"), ($readme -replace "`r?`n", "`r`n"), $utf8)

$size = (Get-ChildItem $staging -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Step ("Game folder ready: {0} ({1:N0} MB)" -f $staging, $size)

# ---------------------------------------------------------------- installer
if (-not $NoInstaller) {
    $iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($iscc) {
        Step "Building Setup.exe"
        # Year.month.day.hourminute: every build has its own version, so Setup can tell an older install from this one.
        $version = Get-Date -Format "yyyy.M.d.HHmm"
        # Install manifest: every game file with its SHA-256. Setup uses it to replace only the files an update
        # changed; installed, it marks the folder as a real install.
        $manifest = Join-Path $staging "install-manifest.txt"
        if (Test-Path $manifest) { Remove-Item $manifest -Force }
        $lines = New-Object System.Collections.Generic.List[string]
        foreach ($f in Get-ChildItem $staging -Recurse -File) {
            $rel = $f.FullName.Substring($staging.Length + 1)
            $lines.Add("$rel`t$((Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant())")
        }
        [IO.File]::WriteAllLines($manifest, $lines, (New-Object System.Text.UTF8Encoding($false)))
        $bytes = [long](Get-ChildItem $staging -Recurse -File | Measure-Object Length -Sum).Sum
        & $iscc /Q "/DShardName=$ShardName" "/DAppKey=$AppKey" "/DSourceDir=$staging" "/DOutputDir=$out" `
            "/DOutputName=$folder-Setup" "/DAppVersion=$version" "/DGameBytes=$bytes" (Join-Path $template "game.iss")
        if ($LASTEXITCODE -ne 0) { throw "Installer build failed" }
        Step "Installer: $(Join-Path $out "$folder-Setup.exe")"
    } else {
        Write-Warning "Inno Setup not found: no Setup.exe (winget install JRSoftware.InnoSetup)."
    }
}
