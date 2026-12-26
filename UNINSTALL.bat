@echo off
title Granny Practice uninstall
powershell -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0setup.ps1" -Uninstall %*
echo.
pause
