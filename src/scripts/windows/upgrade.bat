@echo off
setlocal EnableExtensions
title Upgrade NewTrending
chcp 65001 >nul

fltmc >nul 2>&1
if errorlevel 1 (
    echo Requesting administrator privileges...
    set "SELF=%~f0"
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath $env:SELF -Verb RunAs"
    if errorlevel 1 (
        echo Failed to request administrator privileges.
        pause
        exit /b 1
    )
    exit /b 0
)

set "APP_DIR=%~dp0"
if "%APP_DIR:~-1%"=="\" set "APP_DIR=%APP_DIR:~0,-1%"
set "TEMP_SCRIPT=%TEMP%\NewTrending-upgrade.ps1"

if not exist "%APP_DIR%\upgrade.ps1" (
    echo ERROR: upgrade.ps1 not found next to upgrade.bat.
    pause
    exit /b 1
)

copy /y "%APP_DIR%\upgrade.ps1" "%TEMP_SCRIPT%" >nul
if errorlevel 1 (
    echo ERROR: failed to prepare the upgrade script.
    pause
    exit /b 1
)

set "NO_PAUSE_ARG="
if /i "%~1"=="--no-pause" set "NO_PAUSE_ARG=-NoPause"

:: The whole line is parsed before PowerShell runs: the update may replace this batch file while it executes.
powershell -NoProfile -ExecutionPolicy Bypass -File "%TEMP_SCRIPT%" -InstallDir "%APP_DIR%" %NO_PAUSE_ARG% & exit /b
