@echo off
setlocal
cd /d "%~dp0.."
py -3.9 -c "import struct; assert struct.calcsize('P')*8==64" || goto :pythonerror
if not exist .venv\Scripts\python.exe py -3.9 -m venv .venv
if errorlevel 1 goto :fail
.venv\Scripts\python.exe -m pip install "pip==23.3.2" "setuptools==65.5.0" "wheel==0.38.4"
if errorlevel 1 goto :fail
.venv\Scripts\python.exe -m pip install torch==1.13.1+cpu --index-url https://download.pytorch.org/whl/cpu
if errorlevel 1 goto :fail
.venv\Scripts\python.exe -m pip install -r requirements.txt
if errorlevel 1 goto :fail
.venv\Scripts\python.exe -m pip check
if errorlevel 1 goto :fail
echo Setup complete. Open Unity and wait for scripts to compile.
pause
exit /b 0
:pythonerror
echo Install 64-bit Python 3.9 first. This project does NOT use the latest Python.
pause
exit /b 1
:fail
echo Setup failed. Copy the FIRST error above, not only the last line.
pause
exit /b 1
