@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\verify_crystal_war.ps1"
if errorlevel 1 pause
