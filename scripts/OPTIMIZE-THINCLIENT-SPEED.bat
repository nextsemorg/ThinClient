@echo off
title NextSem ThinClient - Windows 11 Speed Optimizer
echo Launching Windows 11 Thin Client Speed Optimizer as Administrator...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0optimize-thinclient-speed.ps1\"'"
