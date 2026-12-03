@echo off
title NextSem ThinClient - Fix Concurrent User Kickout
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0fix-concurrent-kickout.ps1\"'"
exit

