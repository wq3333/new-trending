@echo off
setlocal EnableExtensions
title Publish NewTrending

set "SCRIPT_DIR=%~dp0"
for %%I in ("%SCRIPT_DIR%..\..\..") do set "ROOT_DIR=%%~fI"
set "FRONTEND_DIR=%ROOT_DIR%\src\frontend"
set "BACKEND_DIR=%ROOT_DIR%\src\backend"
set "BACKEND_PROJECT=%BACKEND_DIR%\NewTrending.csproj"
set "PUBLISH_DIR=%ROOT_DIR%\publish\windows"

set "NO_PAUSE=0"
if /i "%~1"=="--no-pause" set "NO_PAUSE=1"
if defined CI set "NO_PAUSE=1"

echo [1/5] Building frontend...
pushd "%FRONTEND_DIR%" || goto :fail
call npm ci
if errorlevel 1 goto :fail_frontend
call npm run build
if errorlevel 1 goto :fail_frontend
popd

echo [2/5] Publishing backend...
if not exist "%PUBLISH_DIR%" mkdir "%PUBLISH_DIR%"
if exist "%PUBLISH_DIR%\wwwroot" rmdir /s /q "%PUBLISH_DIR%\wwwroot"
if exist "%PUBLISH_DIR%\wwwroot" (
    echo ERROR: could not clear old wwwroot. Stop the NewTrending service first.
    goto :fail
)
pushd "%BACKEND_DIR%" || goto :fail
dotnet publish "%BACKEND_PROJECT%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%PUBLISH_DIR%"
if errorlevel 1 goto :fail_backend
popd

echo [3/5] Copying service and upgrade scripts...
copy /y "%SCRIPT_DIR%install.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%uninstall.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%start.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%stop.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%restart.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%upgrade.bat" "%PUBLISH_DIR%\" >nul || goto :fail
copy /y "%SCRIPT_DIR%upgrade.ps1" "%PUBLISH_DIR%\" >nul || goto :fail

echo [4/5] Generating release.txt...
copy /y "%ROOT_DIR%\version.txt" "%PUBLISH_DIR%\release.txt" >nul || goto :fail

echo [5/5] Done.
echo.
echo Publish folder: %PUBLISH_DIR%
echo Run install.bat there to install the Windows service.
echo.
if "%NO_PAUSE%"=="0" pause
exit /b 0

:fail_frontend
popd
goto :fail

:fail_backend
popd
goto :fail

:fail
echo.
echo Publish FAILED. Stop the NewTrending service if it is running and check the messages above.
echo.
if "%NO_PAUSE%"=="0" pause
exit /b 1
