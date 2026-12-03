@echo off
title NextSem ThinClient - One-Click Auto Setup
echo Launching NextSem ThinClient Full Auto-Setup as Administrator...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0auto-setup-all.ps1\"'"
