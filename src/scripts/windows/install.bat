@echo off
setlocal EnableExtensions
title Install NewTrending Service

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

set "APP_NAME=NewTrending"
set "SERVICE_NAME=NewTrending"
set "APP_DIR=%~dp0"
set "APP_EXE=%APP_DIR%%APP_NAME%.exe"

if not exist "%APP_EXE%" (
    echo ERROR: %APP_NAME%.exe not found in this folder.
    echo Run publish.bat first and copy the whole publish\windows folder to the target machine.
    goto :fail
)

sc query "%SERVICE_NAME%" >nul 2>&1
if errorlevel 1 (
    echo Creating service "%SERVICE_NAME%"...
    sc create "%SERVICE_NAME%" binPath= "\"%APP_EXE%\"" start= auto DisplayName= "NewTrending GitHub Trending Service" >nul
    if errorlevel 1 (
        echo ERROR: failed to create the service.
        goto :fail
    )
) else (
    echo Service "%SERVICE_NAME%" already exists, updating configuration...
    sc stop "%SERVICE_NAME%" >nul 2>&1
    call :wait_state STOPPED 30
    if errorlevel 1 (
        echo ERROR: the existing service did not stop in time.
        goto :fail
    )
    sc config "%SERVICE_NAME%" binPath= "\"%APP_EXE%\"" start= auto DisplayName= "NewTrending GitHub Trending Service" >nul
    if errorlevel 1 (
        echo ERROR: failed to update the service configuration.
        goto :fail
    )
)

sc description "%SERVICE_NAME%" "Crawls the GitHub daily trending page every hour and stores repositories in SQLite." >nul 2>&1

echo Starting service...
sc start "%SERVICE_NAME%" >nul 2>&1
call :wait_state RUNNING 30
if errorlevel 1 (
    echo ERROR: the service failed to start. Check "%APP_DIR%data\logs" and the Windows Event Log.
    goto :fail
)

echo.
echo Service "%SERVICE_NAME%" installed and started.
echo Web UI: http://localhost:5000
echo Data:   %APP_DIR%data
echo Logs:   %APP_DIR%data\logs
echo.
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
echo Service installation failed.
if /i not "%~1"=="--no-pause" pause
exit /b 1
