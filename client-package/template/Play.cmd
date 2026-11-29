@echo off
setlocal EnableExtensions
title __SHARD_NAME__
set "HERE=%~dp0"
set "UODIR="

rem 1) A custom location written in uo-path.txt always wins.
if exist "%HERE%uo-path.txt" set /p UODIR=<"%HERE%uo-path.txt"

rem 2) The official Classic Client installer records its folder in the registry.
if not defined UODIR (
  for /f "tokens=2,*" %%A in ('reg query "HKLM\SOFTWARE\WOW6432Node\Electronic Arts\EA Games\Ultima Online Classic" /v InstallDir 2^>nul ^| find /i "InstallDir"') do set "UODIR=%%B"
)

rem 3) Default install folder.
if not defined UODIR if exist "%ProgramFiles(x86)%\Electronic Arts\Ultima Online Classic\tiledata.mul" set "UODIR=%ProgramFiles(x86)%\Electronic Arts\Ultima Online Classic"

if not defined UODIR goto :nouo
if not exist "%UODIR%\tiledata.mul" goto :nouo

rem Shard map files (custom dungeons) replace the matching official files.
set "OVR=%HERE%ClassicUO\shard-files.txt"
(
  echo map0LegacyMUL.uop=%HERE%MapData\map0LegacyMUL.uop
  echo staidx0.mul=%HERE%MapData\staidx0.mul
  echo statics0.mul=%HERE%MapData\statics0.mul
) > "%OVR%"

rem Shard models (custom creature art): our own anim7 files, and the player's own
rem Bodyconv.def with the shard's body lines added. No game file is changed.
if exist "%HERE%ClientArt\anim7.mul" (
  copy /b "%UODIR%\Bodyconv.def"+"%HERE%ClientArt\bodyconv-shard.def" "%HERE%ClassicUO\shard-bodyconv.def" >nul
  (
    echo anim7.idx=%HERE%ClientArt\anim7.idx
    echo anim7.mul=%HERE%ClientArt\anim7.mul
    echo bodyconv.def=%HERE%ClassicUO\shard-bodyconv.def
  ) >> "%OVR%"
)

rem Shard content pack: our own art (and later UI, sounds) used in place of the official pieces.
rem Anything not in the pack still comes from the player's UO install.
if exist "%HERE%ClientArt\ShardPack\art.mul" echo shardpack=%HERE%ClientArt\ShardPack>> "%OVR%"

rem Assistant: none (default: the game has its own, [assist in game), razorenhanced or razor (assistant.txt).
set "ASSIST=none"
if exist "%HERE%assistant.txt" set /p ASSIST=<"%HERE%assistant.txt"
rem Full paths: ClassicUO resolves relative plugin paths against its Data\Plugins folder.
set "PLUGIN=%HERE%ClassicUO\RazorEnhanced\RazorEnhanced.exe"
if /i "%ASSIST%"=="razor" set "PLUGIN=%HERE%ClassicUO\Razor\Razor.exe"
if /i "%ASSIST%"=="none" set "PLUGIN="

start "" /D "%HERE%ClassicUO" "%HERE%ClassicUO\ClassicUO.exe" -uofilesoverride "%OVR%" -uopath "%UODIR%" -ip __SERVER_HOST__ -port __SERVER_PORT__ -clientversion __CLIENT_VERSION__ -plugins "%PLUGIN%" -last_server_name "__SHARD_NAME__"
exit /b 0

:nouo
echo.
echo  Ultima Online game files were not found.
echo.
echo  1. Install the free "Ultima Online Classic Client" from uo.com
echo     (the page will open now). You do not need an EA subscription.
echo  2. Run Play.cmd again.
echo.
echo  Installed it somewhere else? Put the folder path on one line in
echo  uo-path.txt next to Play.cmd, for example:
echo     D:\Games\Ultima Online Classic
echo.
start "" "https://uo.com/client-download/"
pause
exit /b 1
