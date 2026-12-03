@echo off
title Set ThinClient Passwords to 8090
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0set-password-8090.ps1\"'"
