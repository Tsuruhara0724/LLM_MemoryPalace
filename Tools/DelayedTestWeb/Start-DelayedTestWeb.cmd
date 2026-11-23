@echo off
setlocal

where py >nul 2>nul
if %errorlevel% equ 0 (
    py -3 -u "%~dp0server.py" --open-browser %*
    if errorlevel 1 goto failed
    exit /b 0
)

where python >nul 2>nul
if %errorlevel% equ 0 (
    python -u "%~dp0server.py" --open-browser %*
    if errorlevel 1 goto failed
    exit /b 0
)

echo Python 3 was not found. Install Python 3, then run this script again.
:failed
echo Delayed-test server could not start. See the error above.
pause
exit /b 1
