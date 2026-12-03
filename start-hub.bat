@echo off
title NextSem ThinClient Hub
cd /d "%~dp0"
echo Starting NextSem ThinClient Hub Web Platform...
start http://localhost:3005
node server.js
pause

