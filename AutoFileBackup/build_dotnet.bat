@echo off
setlocal
cd /d "%~dp0"
echo ========================================================
echo Auto File Backup System - C# Build Script
echo ========================================================
echo.

REM Check for dotnet
where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo Error: dotnet SDK not found.
    pause
    exit /b 1
)

echo Publishing application (Self-Contained)...
REM Publishing as single file for cleaner distribution
REM targeting win-x64. Adjust if needed.
dotnet publish "AutoFileBackup.csproj" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist

if %errorlevel% neq 0 (
    echo Build failed.
    pause
    exit /b 1
)

echo.
echo ========================================================
echo Build Complete!
echo Your application is located in: %~dp0dist\AutoFileBackup.exe
echo This executable includes all dependencies and .NET runtime.
echo ========================================================
pause
