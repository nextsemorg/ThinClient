@echo off
setlocal enabledelayedexpansion
title NextSem ThinClient - RDP & Network Diagnostic Tool
color 0b

echo ===============================================================
echo     NextSem ThinClient: Windows 11 Host Diagnostic Test
echo ===============================================================
echo.

echo [1/4] Checking Local IP Configuration...
ipconfig | findstr /i "IPv4"
echo.

echo [2/4] Checking Remote Desktop Service (TermService) Status...
sc query TermService | findstr /i "STATE"
echo.

echo [3/4] Checking if Port 3389 (RDP) is Listening locally...
netstat -ano | findstr /r ":3389.*LISTENING"
if %errorlevel% equ 0 (
    echo   [OK] RDP Port 3389 is actively LISTENING on this PC!
) else (
    echo   [WARNING] Port 3389 is NOT currently listening!
    echo   Make sure Remote Desktop is turned ON in Settings ^> System ^> Remote Desktop.
)
echo.

echo [4/4] Checking Windows Firewall Rule for Port 3389...
netsh advfirewall firewall show rule name="NextSem ThinClient RDP (TCP 3389)" >nul 2>&1
if %errorlevel% equ 0 (
    echo   [OK] NextSem Inbound Firewall Rule found.
) else (
    echo   [INFO] Checking default Remote Desktop firewall group...
    netsh advfirewall firewall show rule name="Remote Desktop (TCP-In)" >nul 2>&1
    if %errorlevel% equ 0 (
        echo   [OK] Default Remote Desktop Firewall rule is present.
    ) else (
        echo   [NOTICE] Inbound firewall rule may need enabling. Run setup-windows11-host.ps1 as Admin.
    )
)
echo.
echo ===============================================================
echo Diagnosis Complete. If all tests above say [OK], Thin Clients
echo on the same LAN will be able to connect to this Windows 11 PC.
echo ===============================================================
echo.
pause

