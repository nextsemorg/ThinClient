@echo off
title NextSem ThinClient - Multi-Session Auto-Installer
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0install-multisession.ps1\"'"
exit

