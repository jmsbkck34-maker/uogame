@echo off
setlocal EnableExtensions
title __SHARD_NAME__
set "HERE=%~dp0"
set "UODIR="
rem Modes: (none) play your own world | host = your world, open to friends | join = a friend's world
set "MODE=%~1"
set "IP=127.0.0.1"
set "GPORT=__PORT__"

rem ---- Find the player's Ultima Online install (official free client from uo.com) ----
rem uo-path.txt remembers the folder. Otherwise :finduo looks for it (registry, then a search for tiledata.mul in
rem the usual places) and remembers what it finds, so the search only happens once.
if exist "%HERE%uo-path.txt" set /p UODIR=<"%HERE%uo-path.txt"
if defined UODIR if not exist "%UODIR%\tiledata.mul" set "UODIR="
if not defined UODIR call :finduo
if not defined UODIR goto :nouo

rem ---- Joining a friend: ask for their join code; no world of our own to start ----
if /i "%MODE%"=="join" (
  set "JOINTO="
  rem invite.ps1 prints: address port [account password] (the password carries the host's join key)
  for /f "usebackq tokens=1,2,3,4" %%A in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%invite.ps1" -JoinGame -Port __PORT__ -Name "__SHARD_NAME__"`) do (
    set "IP=%%A"
    set "GPORT=%%B"
    set "JUSER=%%C"
    set "JPASS=%%D"
    set "JOINTO=1"
  )
  if not defined JOINTO exit /b 0
  goto :ready
)

rem ---- Start the world (the game's own server) unless it's already running ----
netstat -ano -p tcp | findstr "LISTENING" | findstr /c:"0.0.0.0:__PORT__ " >nul
if not errorlevel 1 goto :ready
netstat -ano -p tcp | findstr "LISTENING" | findstr /c:"127.0.0.1:__PORT__ " >nul
if errorlevel 1 goto :start
if /i not "%MODE%"=="host" goto :ready
echo.
echo  Your world is already running just for you. Leave the game, wait two minutes for the world
echo  to save and close, then choose "Host a game for friends" again.
echo.
pause
exit /b 1

:start

echo Starting the world...
rem Server settings: the template with this computer's folders filled in.
set "LISTEN=127.0.0.1"
set "JOINKEY="
if /i not "%MODE%"=="host" goto :config
set "LISTEN=0.0.0.0"
rem The world's join key: friends need it (it's in the join code). Made once, kept in host-key.txt.
if not exist "%HERE%host-key.txt" powershell -NoProfile -Command "$a = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'.ToCharArray(); $b = New-Object byte[] 8; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [IO.File]::WriteAllText('%HERE%host-key.txt', (-join ($b | ForEach-Object { $a[$_ %% 32] })))"
set /p JOINKEY=<"%HERE%host-key.txt"
:config
powershell -NoProfile -Command "$t = [IO.File]::ReadAllText('%HERE%Server\Configuration\modernuo.template.json'); $t = $t.Replace('__MAPDATA__', ('%HERE%MapData').Replace('\', '\\')).Replace('__UODIR__', ('%UODIR%').Replace('\', '\\')).Replace('127.0.0.1:__PORT__', '%LISTEN%:__PORT__').Replace('__JOINKEY__', '%JOINKEY%'); [IO.File]::WriteAllText('%HERE%Server\Configuration\modernuo.json', $t)"
powershell -NoProfile -Command "Start-Process -FilePath '%HERE%dotnet\dotnet.exe' -ArgumentList 'ModernUO.dll' -WorkingDirectory '%HERE%Server' -WindowStyle Hidden"

rem The first start builds path data and can take a few minutes.
set /a TRIES=0
:wait
netstat -ano -p tcp | findstr "LISTENING" | findstr /c:":__PORT__ " >nul
if not errorlevel 1 goto :ready
set /a TRIES+=1
if %TRIES% GEQ 300 goto :noserver
timeout /t 1 /nobreak >nul
goto :wait

:ready
rem ---- The game client: shard map, creature models and content pack over the official files ----
set "OVR=%HERE%ClassicUO\shard-files.txt"
(
  echo map0LegacyMUL.uop=%HERE%MapData\map0LegacyMUL.uop
  echo staidx0.mul=%HERE%MapData\staidx0.mul
  echo statics0.mul=%HERE%MapData\statics0.mul
) > "%OVR%"
if exist "%HERE%ClientArt\anim7.mul" (
  copy /b "%UODIR%\Bodyconv.def"+"%HERE%ClientArt\bodyconv-shard.def" "%HERE%ClassicUO\shard-bodyconv.def" >nul
  (
    echo anim7.idx=%HERE%ClientArt\anim7.idx
    echo anim7.mul=%HERE%ClientArt\anim7.mul
    echo bodyconv.def=%HERE%ClassicUO\shard-bodyconv.def
  ) >> "%OVR%"
)
if exist "%HERE%ClientArt\ShardPack\art.mul" echo shardpack=%HERE%ClientArt\ShardPack>> "%OVR%"
rem Our own fonts (tools/fonts) in place of the official ones.
if exist "%HERE%ClientArt\ShardPack\fonts.mul" echo fonts.mul=%HERE%ClientArt\ShardPack\fonts.mul>> "%OVR%"
for %%F in ("%HERE%ClientArt\ShardPack\unifont*.mul") do echo %%~nxF=%%~fF>> "%OVR%"
rem Game text in our own words (read after the official text, so ours wins).
if exist "%HERE%ClientArt\ShardPack\Clilocs.txt" echo clilocs.txt=%HERE%ClientArt\ShardPack\Clilocs.txt>> "%OVR%"

rem Hosting: show the join codes for friends (and open the router, if it allows it).
if /i "%MODE%"=="host" start "" powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%HERE%invite.ps1" -HostGame -Port __PORT__ -Name "__SHARD_NAME__"

rem Joining with a join code: a login of its own for friends' worlds (its own settings file, so your own
rem world's login stays as it is), with the host's key in the password.
set "LOGIN="
if not defined JUSER goto :launch
if not exist "%HERE%ClassicUO\settings-join.json" if exist "%HERE%ClassicUO\settings.json" copy /y "%HERE%ClassicUO\settings.json" "%HERE%ClassicUO\settings-join.json" >nul
set LOGIN=-settings settings-join.json -username "%JUSER%" -password "%JPASS%" -saveaccount true
:launch
start "" /D "%HERE%ClassicUO" "%HERE%ClassicUO\ClassicUO.exe" -uofilesoverride "%OVR%" -uopath "%UODIR%" -ip %IP% -port %GPORT% -clientversion __CLIENT_VERSION__ -plugins "" -last_server_name "__SHARD_NAME__" %LOGIN%
rem The world saves and closes itself a couple of minutes after you leave the game.
exit /b 0

rem ---- Find Ultima Online (no PowerShell needed; EA's installer doesn't always use the same folder) ----
:finduo
echo Looking for the Ultima Online game files (the first time can take a minute)...
for %%K in ("HKLM\SOFTWARE\WOW6432Node\Electronic Arts\EA Games\Ultima Online Classic" "HKLM\SOFTWARE\Electronic Arts\EA Games\Ultima Online Classic" "HKCU\SOFTWARE\Electronic Arts\EA Games\Ultima Online Classic") do (
  for /f "tokens=2,*" %%A in ('reg query %%K /v InstallDir 2^>nul ^| find /i "InstallDir"') do if exist "%%B\tiledata.mul" set "UODIR=%%B"
)
if defined UODIR goto :founduo
for %%R in ("%ProgramFiles(x86)%" "%ProgramFiles%" "%LOCALAPPDATA%" "%USERPROFILE%\Desktop" "%USERPROFILE%\Documents" "%USERPROFILE%\Downloads" "%SystemDrive%\") do (
  if not defined UODIR for /f "delims=" %%F in ('where /r %%R tiledata.mul 2^>nul') do if not defined UODIR set "UODIR=%%~dpF"
)
rem Last try where PowerShell works: the full finder (it can also start EA's updater, or ask where it is).
if not defined UODIR for /f "usebackq delims=" %%D in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-uo.ps1" -Patch -Ask 2^>nul`) do set "UODIR=%%D"
:founduo
if not defined UODIR exit /b 0
if "%UODIR:~-1%"=="\" set "UODIR=%UODIR:~0,-1%"
>"%HERE%uo-path.txt" echo %UODIR%
exit /b 0

:noserver
echo.
echo  The world didn't start. Check %HERE%Server\Logs and try again.
echo.
pause
exit /b 1

:nouo
echo.
echo  __SHARD_NAME__ uses the free official Ultima Online game files, and they
echo  weren't found on this computer.
echo.
echo  1. If you haven't yet: on the page that opens now, click the picture
echo     "Ultima Online Classic Client" and run EA's free installer.
echo  2. Start "Ultima Online" from the Start menu once and let it finish
echo     updating (it downloads the game files), then close it.
echo  3. Start __SHARD_NAME__ again.
echo.
echo  Still not found? Put the folder that holds tiledata.mul on one line in
echo  uo-path.txt in this folder.
echo.
start "" "https://uo.com/client-download/"
pause
exit /b 1
