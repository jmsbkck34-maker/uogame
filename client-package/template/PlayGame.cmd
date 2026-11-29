@echo off
setlocal EnableExtensions
title __SHARD_NAME__
set "HERE=%~dp0"
set "UODIR="

rem ---- Find the player's Ultima Online install (official free client from uo.com) ----
if exist "%HERE%uo-path.txt" set /p UODIR=<"%HERE%uo-path.txt"
if not defined UODIR (
  for /f "tokens=2,*" %%A in ('reg query "HKLM\SOFTWARE\WOW6432Node\Electronic Arts\EA Games\Ultima Online Classic" /v InstallDir 2^>nul ^| find /i "InstallDir"') do set "UODIR=%%B"
)
if not defined UODIR if exist "%ProgramFiles(x86)%\Electronic Arts\Ultima Online Classic\tiledata.mul" set "UODIR=%ProgramFiles(x86)%\Electronic Arts\Ultima Online Classic"
if not defined UODIR goto :nouo
if not exist "%UODIR%\tiledata.mul" goto :nouo

rem ---- Start the world (the game's own server) unless it's already running ----
netstat -ano -p tcp | findstr "LISTENING" | findstr "127.0.0.1:__PORT__" >nul
if not errorlevel 1 goto :ready

echo Starting the world...
rem Server settings: the template with this computer's folders filled in.
powershell -NoProfile -Command "$t = [IO.File]::ReadAllText('%HERE%Server\Configuration\modernuo.template.json'); $t = $t.Replace('__MAPDATA__', ('%HERE%MapData').Replace('\', '\\')).Replace('__UODIR__', ('%UODIR%').Replace('\', '\\')); [IO.File]::WriteAllText('%HERE%Server\Configuration\modernuo.json', $t)"
powershell -NoProfile -Command "Start-Process -FilePath '%HERE%dotnet\dotnet.exe' -ArgumentList 'ModernUO.dll' -WorkingDirectory '%HERE%Server' -WindowStyle Hidden"

rem The first start builds path data and can take a few minutes.
set /a TRIES=0
:wait
netstat -ano -p tcp | findstr "LISTENING" | findstr "127.0.0.1:__PORT__" >nul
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

start "" /D "%HERE%ClassicUO" "%HERE%ClassicUO\ClassicUO.exe" -uofilesoverride "%OVR%" -uopath "%UODIR%" -ip 127.0.0.1 -port __PORT__ -clientversion __CLIENT_VERSION__ -plugins "" -last_server_name "__SHARD_NAME__"
rem The world saves and closes itself a couple of minutes after you leave the game.
exit /b 0

:noserver
echo.
echo  The world didn't start. Check %HERE%Server\Logs and try again.
echo.
pause
exit /b 1

:nouo
echo.
echo  __SHARD_NAME__ uses the free official Ultima Online game files.
echo.
echo  1. Install the free "Ultima Online Classic Client" from uo.com
echo     (the page will open now). You do not need a subscription.
echo  2. Run __SHARD_NAME__ again.
echo.
echo  Installed it somewhere else? Put the folder path on one line in
echo  uo-path.txt in this folder.
echo.
start "" "https://uo.com/client-download/"
pause
exit /b 1
