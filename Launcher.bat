@echo off
setlocal EnableDelayedExpansion

:: ---------------------------------------------------------
:: AutoFileBackup Launcher (v2.3.5)
:: ---------------------------------------------------------
title AutoFileBackup Launcher

:: Switch to current directory
pushd "%~dp0"

echo [INFO] Checking System Environment...

:: 0. Check for Windows 7 SP1
systeminfo | find "Service Pack 1" >nul
if %ERRORLEVEL% NEQ 0 (
    ver | find "6.1." >nul
    if !ERRORLEVEL! EQU 0 (
        echo.
        echo [CRITICAL] Windows 7 Service Pack 1 (SP1) not detected.
        echo            This application requires SP1.
        echo.
        echo            Please install Windows 7 SP1.
        echo.
        pause
        exit /b 1
    )
)

:: 1. Check for Critical Patch (KB2533623 or KB3063858)
set "MISSING_PATCH=1"
reg query "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages" /f "KB2533623" >nul 2>&1
if %ERRORLEVEL% EQU 0 set "MISSING_PATCH=0"

if "!MISSING_PATCH!"=="1" (
    reg query "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages" /f "KB3063858" >nul 2>&1
    if !ERRORLEVEL! EQU 0 set "MISSING_PATCH=0"
)

if "!MISSING_PATCH!"=="1" (
    reg query "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages" /f "KB4457144" >nul 2>&1
    if !ERRORLEVEL! EQU 0 set "MISSING_PATCH=0"
)

if "!MISSING_PATCH!"=="1" (
    ver | find "6.1." >nul
    if !ERRORLEVEL! EQU 0 (
        echo.
        echo [CRITICAL] Missing Windows Security Update (KB2533623/KB3063858).
        echo            This update is REQUIRED for .NET applications.
        echo.
        
        :: ---------------------------------------------------------
        :: Offline Installation Logic
        :: ---------------------------------------------------------
        echo [INFO] Searching for offline installer in 'Redist' folder...
        
        set "ARCH=x86"
        if "%PROCESSOR_ARCHITECTURE%"=="AMD64" set "ARCH=x64"
        if "%PROCESSOR_ARCHITEW6432%"=="AMD64" set "ARCH=x64"
        set "PATCH_FILE_1=Redist\Windows6.1-KB2533623-!ARCH!.msu"
        set "PATCH_FILE_2=Redist\Windows6.1-KB3063858-!ARCH!.msu"
        set "PATCH_INSTALLED=0"
        set "LAST_PATCH_ERROR=-1"
        
        if exist "!PATCH_FILE_1!" (
            for %%F in ("!PATCH_FILE_1!") do set "FILE_SIZE=%%~zF"
            if !FILE_SIZE! GEQ 1048576 (
                echo [INFO] Found offline installer: !PATCH_FILE_1!
                start /wait wusa.exe "!PATCH_FILE_1!" /quiet /norestart
                set "LAST_PATCH_ERROR=!ERRORLEVEL!"
                if !LAST_PATCH_ERROR! EQU 0 set "PATCH_INSTALLED=1"
                if !LAST_PATCH_ERROR! EQU 3010 set "PATCH_INSTALLED=1"
                if !LAST_PATCH_ERROR! EQU 2359302 set "PATCH_INSTALLED=1"
            )
        )
        
        if "!PATCH_INSTALLED!"=="0" if exist "!PATCH_FILE_2!" (
            for %%F in ("!PATCH_FILE_2!") do set "FILE_SIZE=%%~zF"
            if !FILE_SIZE! GEQ 1048576 (
                echo [INFO] Found offline installer: !PATCH_FILE_2!
                start /wait wusa.exe "!PATCH_FILE_2!" /quiet /norestart
                set "LAST_PATCH_ERROR=!ERRORLEVEL!"
                if !LAST_PATCH_ERROR! EQU 0 set "PATCH_INSTALLED=1"
                if !LAST_PATCH_ERROR! EQU 3010 set "PATCH_INSTALLED=1"
                if !LAST_PATCH_ERROR! EQU 2359302 set "PATCH_INSTALLED=1"
            )
        )

        if "!PATCH_INSTALLED!"=="1" (
            echo [SUCCESS] Update installed successfully.
            echo [INFO] You MUST restart your computer before running this app.
            echo.
            set /p "RESTART=Restart now? (Y/N): "
            if /i "!RESTART!"=="Y" (
                shutdown /r /t 0
            )
            exit /b 0
        ) else (
            if not exist "!PATCH_FILE_1!" if not exist "!PATCH_FILE_2!" (
                echo [WARNING] Offline installer not found in 'Redist' folder.
            ) else (
                echo [ERROR] Installation failed with code !LAST_PATCH_ERROR!.
            )
            goto :ManualDownload
        )
    )
)

:: 2. Detect Architecture
if "%PROCESSOR_ARCHITECTURE%"=="AMD64" goto :x64
if "%PROCESSOR_ARCHITEW6432%"=="AMD64" goto :x64

:x86
echo [INFO] Detected Architecture: x86 (32-bit)
set "APP_PATH=bin\x86\AutoFileBackup.exe"
goto :Launch

:x64
echo [INFO] Detected Architecture: x64 (64-bit)
set "APP_PATH=bin\x64\AutoFileBackup.exe"
goto :Launch

:Launch
if not exist "%APP_PATH%" (
    echo [ERROR] Application not found at:
    echo %CD%\%APP_PATH%
    echo.
    echo Please check installation.
    pause
    exit /b 1
)

echo [INFO] Launching AutoFileBackup...
echo [NOTE] Keep this window open to view errors.
echo.

"%APP_PATH%"

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Application exited with code %ERRORLEVEL%.
    pause
)

popd
exit /b 0

:ManualDownload
echo.
echo [ACTION] Please download and install KB2533623 or KB3063858 manually.
set /p "CHOICE=Open download page now? (Y/N): "
if /i "!CHOICE!"=="Y" (
    start https://www.catalog.update.microsoft.com/Search.aspx?q=KB2533623
    start https://www.catalog.update.microsoft.com/Search.aspx?q=KB3063858
)
exit /b 1
