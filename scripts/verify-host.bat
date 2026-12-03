@echo off
title NextSem ThinClient - Instant Host Verifier
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0verify-host.ps1\"'"
exit

