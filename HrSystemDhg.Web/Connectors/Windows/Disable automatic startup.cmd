@echo off
cd /d "%~dp0"
py -3 --version >nul 2>&1
if not errorlevel 1 (
  py -3 windows_autostart.py --remove
) else (
  python windows_autostart.py --remove
)
pause
