@echo off
echo Starting CiiSys Backup System...

where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo Error: .NET SDK is not found in your PATH.
    echo Please install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0
    echo After installation, restart this script.
    pause
    exit /b
)

echo Starting Server...
start "CiiSys Server" dotnet run --project AutoFileSystem.Server\AutoFileSystem.Server.csproj
timeout /t 5

echo Starting AutoFileBackup Client...
start "AutoFileBackup" dotnet run --project D:\DEV\upfile\AutoFileBackup\AutoFileBackup.csproj
timeout /t 2

echo Starting Admin UI...
start "CiiSys Admin" dotnet run --project AutoFileSystem.Admin\AutoFileSystem.Admin.csproj
