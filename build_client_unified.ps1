# Unified Client Build Script
# Builds AutoFileBackup for Windows (x86/x64 compatible) and AutoFileSystem.Agent for Linux/macOS

$ErrorActionPreference = "Stop"

$workspace = "d:\DEV\ciisysbktool"
$outputDir = "$workspace\Releases"
$versionFile = "$workspace\AutoFileSystem.Server\version.txt"
$version = "2.3.1"
if (Test-Path $versionFile) { $version = (Get-Content $versionFile -Raw).Trim() }

# Clean
if (Test-Path $outputDir) { Remove-Item $outputDir -Recurse -Force }
New-Item -ItemType Directory -Path $outputDir | Out-Null

Write-Host "Building Windows Client (Unified x86/x64)..." -ForegroundColor Cyan

# 1. Build Windows Client (AutoFileBackup)
# Use win-x86 Self-Contained. This runs on x86 and x64 Windows (via WOW64).
# This satisfies the "Single Installer" requirement for Windows.
dotnet publish "$workspace\AutoFileBackup\AutoFileBackup.csproj" `
    -c Release `
    -r win-x86 `
    --self-contained true `
    -o "$outputDir\Windows_Client" `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:Version=$version

# Create Launcher for better compatibility (Optional, but good for setting env vars)
$launcherContent = @"
@echo off
SET DOTNET_System_Globalization_Invariant=1
start "" AutoFileBackup.exe
"@
Set-Content "$outputDir\Windows_Client\Launcher.bat" $launcherContent

# Create "Installer" (Mock - in reality, use Inno Setup)
# For now, we zip it.
Compress-Archive -Path "$outputDir\Windows_Client\*" -DestinationPath "$outputDir\AutoFileBackup_Windows_Setup_$version.zip"

Write-Host "Building Linux Agent..." -ForegroundColor Cyan

# 2. Build Linux Agent
dotnet publish "$workspace\AutoFileSystem.Agent\AutoFileSystem.Agent.csproj" `
    -c Release `
    -r linux-x64 `
    --self-contained true `
    -o "$outputDir\Linux_Agent" `
    -p:PublishSingleFile=true `
    -p:Version=$version

Compress-Archive -Path "$outputDir\Linux_Agent\*" -DestinationPath "$outputDir\AutoFileSystem_Agent_Linux_$version.zip"

Write-Host "Building macOS Agent..." -ForegroundColor Cyan

# 3. Build macOS Agent
dotnet publish "$workspace\AutoFileSystem.Agent\AutoFileSystem.Agent.csproj" `
    -c Release `
    -r osx-x64 `
    --self-contained true `
    -o "$outputDir\macOS_Agent" `
    -p:PublishSingleFile=true `
    -p:Version=$version

Compress-Archive -Path "$outputDir\macOS_Agent\*" -DestinationPath "$outputDir\AutoFileSystem_Agent_macOS_$version.zip"

# 4. Generate Metadata
$checksums = @()
Get-ChildItem "$outputDir\*.zip" | ForEach-Object {
    $hash = Get-FileHash $_.FullName -Algorithm SHA256
    $checksums += "$($hash.Hash)  $($_.Name)"
}
$checksums | Out-File "$outputDir\checksums.txt"

$notesFile = "$workspace\docs\RELEASE_NOTES.md"
$releaseNotes = ""
if (Test-Path $notesFile) { $releaseNotes = Get-Content $notesFile -Raw -Encoding UTF8 }
if ([string]::IsNullOrWhiteSpace($releaseNotes)) {
    $releaseNotes = @"
# Release Notes - v$version
## Windows Client
- Unified x86/x64 support (via win-x86 self-contained).
- Auto-update check enabled.
- Single file executable.

## Linux/macOS Agent
- Headless agent for server backups.
- Supports SignalR connection.

## Installation
- Windows: Extract zip and run Launcher.bat or AutoFileBackup.exe.
- Linux: Extract, chmod +x AutoFileSystem.Agent, run ./AutoFileSystem.Agent
"@
}
Set-Content "$outputDir\release_notes.md" $releaseNotes

Write-Host "Build Complete. Artifacts in $outputDir" -ForegroundColor Green
