@echo off
setlocal
title Last Shutter - Twin Wings
cd /d "%~dp0"
where node.exe >nul 2>&1
if errorlevel 1 (
  echo Pratonton ini memerlukan Node.js 22.19 atau versi yang lebih baharu.
  echo Node.js 22.19 or newer is required for the local preview.
  pause
  exit /b 1
)
if not exist "node_modules\ws\package.json" (
  echo Modul ws tiada. Rujuk START-HERE.md.
  echo Missing the local relay dependency. See START-HERE.md.
  pause
  exit /b 1
)
node.exe preview.mjs
if errorlevel 1 pause
