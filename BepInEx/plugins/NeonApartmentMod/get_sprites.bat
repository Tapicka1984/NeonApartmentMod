@echo off
cd /d "%~dp0"
set PY=py
where py >nul 2>nul || set PY=python
%PY% --version >nul 2>nul
if errorlevel 1 (
    echo Python was not found. Install it from https://www.python.org/downloads/ and run this file again.
    pause
    exit /b 1
)
%PY% -m pip install --quiet --disable-pip-version-check UnityPy==1.25.4
%PY% get_sprites.py %1
pause
