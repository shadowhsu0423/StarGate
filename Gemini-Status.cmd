@echo off
cd /d "%~dp0"
"C:\Program Files\nodejs\node.exe" tools\quota.cjs
if errorlevel 1 (
  echo Quota unavailable. Showing the last successful reading.
)
"C:\Program Files\nodejs\node.exe" tools\board.cjs --once
start "" "local\wave1\index.html"
