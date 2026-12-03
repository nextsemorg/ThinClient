@echo off
setlocal
cd /d "%~dp0"

:: Check for administrative permissions
net session >nul 2>&1
if %errorLevel% == 0 (
    goto :run_script
) else (
    echo Requesting Administrator privileges...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process cmd.exe -Verb RunAs -ArgumentList '/k \"\"%~f0\"\" admin'"
    exit /b
)

:run_script
title NextSem ThinClient - Multi-User Termsrv Patcher
echo ==============================================================
echo   NextSem ThinClient: Running Multi-User Concurrent Patcher
echo ==============================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0TermsrvPatcher.ps1"

echo.
echo ==============================================================
echo [All Finished] You can close this window now.
echo ==============================================================
pause
exit /b
