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
rem uo-path.txt remembers the folder; find-uo.ps1 looks everywhere EA may have put it (registry, installed
rem programs, usual folders, a drive search) and, if it still can't, asks the player to point at it.
if exist "%HERE%uo-path.txt" set /p UODIR=<"%HERE%uo-path.txt"
if defined UODIR if not exist "%UODIR%\tiledata.mul" set "UODIR="
if not defined UODIR (
  echo Looking for the Ultima Online game files...
  for /f "usebackq delims=" %%D in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-uo.ps1" -Patch -Ask`) do set "UODIR=%%D"
)
if not defined UODIR goto :nouo
echo.
echo  __SHARD_NAME__ uses the free official Ultima Online game files, and they
echo  aren't on this computer yet (or you closed the "where is it" window).
echo.
echo  1. On the page that opens now, click the picture "Ultima Online Classic
echo     Client" to download EA's free installer, and run it. No account needed.
echo  2. Start __SHARD_NAME__ again. If Ultima Online went somewhere unusual,
echo     you'll be asked to show where.
echo.
start "" "https://uo.com/client-download/"
pause
exit /b 1
