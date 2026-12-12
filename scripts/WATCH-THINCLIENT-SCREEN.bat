@echo off
title NextSem ThinClient - Watch & Control Live Screen
powershell -ExecutionPolicy Bypass -File "%~dp0watch-thinclient-screen.ps1" -Control
