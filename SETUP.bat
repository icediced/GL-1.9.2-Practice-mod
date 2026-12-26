@echo off
title Granny Practice setup
powershell -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0setup.ps1" %*
echo.
pause
