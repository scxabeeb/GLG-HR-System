@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -Command "Start-Process powershell.exe -Verb RunAs -ArgumentList @('-NoProfile','-File',([char]34 + (Join-Path (Get-Location) 'install_boot_startup.ps1') + [char]34))"
if errorlevel 1 echo Administrator approval is needed to install computer boot startup.
pause
