@echo off
cd /d "%~dp0.."
if not exist .venv\Scripts\tensorboard.exe (echo Run setup first. & pause & exit /b 1)
echo Open http://localhost:6006 in your browser.
.venv\Scripts\tensorboard.exe --logdir results --port 6006
pause
