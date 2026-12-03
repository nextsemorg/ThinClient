@echo off
title NextSem ThinClient - RDP Wrapper 26100.9549 Auto-Patcher
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0fix-rdpwrap-26100.ps1\"'"
exit

