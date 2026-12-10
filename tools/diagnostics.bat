@echo off
cd /d "%~dp0.."
py -0p
if exist .venv\Scripts\python.exe (
 .venv\Scripts\python.exe --version
 .venv\Scripts\python.exe -m pip show mlagents mlagents-envs torch numpy protobuf setuptools
 .venv\Scripts\python.exe -m pip check
)
pause
