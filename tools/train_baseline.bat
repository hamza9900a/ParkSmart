@echo off
setlocal
cd /d "%~dp0.."
if not exist .venv\Scripts\mlagents-learn.exe (echo Run tools\setup_windows.bat first. & pause & exit /b 1)
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=config/parking_baseline.yaml"
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd_HHmmss_fff"') do set "STAMP=%%i"
echo Stop Unity Play mode. Start Play when the trainer says Listening.
echo Config: %CONFIG%
.venv\Scripts\mlagents-learn.exe "%CONFIG%" --run-id=parksmart_%STAMP% --seed=1 
pause
