@echo off
setlocal EnableExtensions
title Start NewTrending Service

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

set "SERVICE_NAME=NewTrending"
set "APP_DIR=%~dp0"

sc query "%SERVICE_NAME%" >nul 2>&1
if errorlevel 1 (
    echo ERROR: service "%SERVICE_NAME%" is not installed. Run install.bat first.
    goto :fail
)

sc query "%SERVICE_NAME%" | findstr /i /c:"RUNNING" >nul
if not errorlevel 1 (
    echo Service "%SERVICE_NAME%" is already running.
    goto :done
)

echo Starting service "%SERVICE_NAME%"...
sc start "%SERVICE_NAME%" >nul 2>&1
call :wait_state RUNNING 30
if errorlevel 1 (
    echo ERROR: the service failed to start. Check "%APP_DIR%data\logs" and the Windows Event Log.
    goto :fail
)

echo Service "%SERVICE_NAME%" started.
:done
if /i not "%~1"=="--no-pause" pause
exit /b 0

:wait_state
set "TARGET_STATE=%~1"
set /a "WAIT_SECONDS=%~2"
:wait_loop
sc query "%SERVICE_NAME%" 2>nul | findstr /i /c:"%TARGET_STATE%" >nul && exit /b 0
if %WAIT_SECONDS% LEQ 0 exit /b 1
ping -n 2 127.0.0.1 >nul
set /a WAIT_SECONDS-=1
goto :wait_loop

:fail
echo.
if /i not "%~1"=="--no-pause" pause
exit /b 1
