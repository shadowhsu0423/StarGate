@echo off
cd /d "%~dp0"
chcp 65001 >nul
"%ProgramFiles%\nodejs\node.exe" tools\crew.cjs
if errorlevel 1 pause
