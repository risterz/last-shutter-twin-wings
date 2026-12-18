@echo off
setlocal
title Twin Wings - Private Phone Wi-Fi
cd /d "%~dp0"
where node.exe >nul 2>&1
if errorlevel 1 (
  echo Node.js 22.19 or newer is required on the host PC.
  pause
  exit /b 1
)
node.exe wifi.mjs
if errorlevel 1 pause
