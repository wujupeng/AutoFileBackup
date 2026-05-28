# Deploy-Full.ps1
# Comprehensive Deployment Script for AutoFileSystem Server
# Version 2.0.3 - Fixes file upload issues using strict path handling

$versionFile = ".\AutoFileSystem.Server\version.txt"
$version = "2.2.1"
if (Test-Path $versionFile) { $version = (Get-Content $versionFile -Raw).Trim() }
$RemoteServer = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_IP)) { "your-server-ip" } else { $env:DEPLOY_SERVER_IP }
$RemoteUser = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_USER)) { "debian" } else { $env:DEPLOY_SERVER_USER }
$RemoteBasePath = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_REMOTE_BASE_PATH)) { "/home/$RemoteUser" } else { $env:DEPLOY_REMOTE_BASE_PATH }
$RemoteAppDir = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_REMOTE_APP_DIR)) { "AutoFileBackup" } else { $env:DEPLOY_REMOTE_APP_DIR }
$RemoteFullPath = "${RemoteBasePath}/${RemoteAppDir}"
$ServiceFile = "/etc/systemd/system/ciisysbktool.service"
$ProjectFile = ".\AutoFileSystem.Server\AutoFileSystem.Server.csproj"
$LocalPublishPath = ".\AutoFileSystem.Server\publish"
$BackupPath = "${RemoteBasePath}/AutoFileBackup_Backup_$(Get-Date -Format 'yyyyMMdd_HHmmss')"

function Invoke-RemoteCommand {
    param(
        [string]$Command,
        [switch]$Sudo
    )
    if ($Sudo) {
        if ($env:SUDO_PASS) {
            ssh -t ${RemoteUser}@${RemoteServer} "echo $env:SUDO_PASS | sudo -S $Command"
        } else {
            ssh -t ${RemoteUser}@${RemoteServer} "sudo $Command"
        }
    } else {
        ssh ${RemoteUser}@${RemoteServer} "$Command"
    }
}

Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "   AutoFileSystem Deployment v$version (User Management)     " -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan

# 0. Clean Local Publish Directory
Write-Host "`n[0/7] Cleaning Local Publish Directory..." -ForegroundColor Yellow
if (Test-Path $LocalPublishPath) {
    Remove-Item -Path $LocalPublishPath -Recurse -Force
}
Write-Host "Cleaned." -ForegroundColor Green

# 1. Build and Publish (Self-Contained Linux-x64)
Write-Host "`n[1/7] Building Project for Linux-x64..." -ForegroundColor Yellow
dotnet publish $ProjectFile -c Release -r linux-x64 --self-contained true -o $LocalPublishPath
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed! Aborting deployment."
    exit 1
}
# Copy version.txt manually if not included
Copy-Item ".\AutoFileSystem.Server\version.txt" $LocalPublishPath -ErrorAction SilentlyContinue

# 1.1 Build Client Package and Inject into Server Download
Write-Host "`n[1.1/7] Building Client Package..." -ForegroundColor Yellow
& .\build_client.ps1
if ($LASTEXITCODE -ne 0) {
    Write-Error "Client build failed! Aborting deployment."
    exit 1
}
$clientZip = ".\Releases\client.zip"
if (-not (Test-Path $clientZip)) {
    Write-Error "client.zip not found after client build. Aborting deployment."
    exit 1
}
$downloadDir = Join-Path $LocalPublishPath "wwwroot\download"
New-Item -ItemType Directory -Path $downloadDir -Force | Out-Null
Copy-Item $clientZip (Join-Path $downloadDir "client.zip") -Force

Write-Host "Build Successful." -ForegroundColor Green

# 2. Stop Remote Service and Kill Zombies
Write-Host "`n[2/7] Stopping Remote Service & Killing Zombies..." -ForegroundColor Yellow
# Check port 35001/5000 before stopping
Write-Host "Checking port usage BEFORE stop:"
Invoke-RemoteCommand "lsof -i :35001 -i :5000 || echo 'Ports free'" -Sudo

Invoke-RemoteCommand "systemctl stop ciisysbktool" -Sudo
# Force kill any remaining processes
Invoke-RemoteCommand "pkill -9 -f AutoFileSystem.Server || true" -Sudo
Invoke-RemoteCommand "killall -9 AutoFileSystem.Server || true" -Sudo

# Check port after stopping
Write-Host "Checking port usage AFTER stop:"
Invoke-RemoteCommand "lsof -i :35001 -i :5000 || echo 'Ports free'" -Sudo

if ($LASTEXITCODE -ne 0) {
    Write-Warning "Service might not be running. Continuing..."
} else {
    Write-Host "Service Stopped & Zombies Killed." -ForegroundColor Green
}

# 3. Backup Existing Files
Write-Host "`n[3/7] Backing up remote files..." -ForegroundColor Yellow
Invoke-RemoteCommand "mkdir -p ${BackupPath} && [ -d ${RemoteFullPath} ] && cp -r ${RemoteFullPath}/* ${BackupPath}/"
Write-Host "Backup created at ${BackupPath}" -ForegroundColor Green

# 4. Clean Remote Directory (Force Clean)
Write-Host "`n[4/7] Cleaning Remote Directory..." -ForegroundColor Yellow
# Use -t to allow sudo password prompt. Ensure directory is empty before extracting.
Invoke-RemoteCommand "rm -rf ${RemoteFullPath}/*" -Sudo
if ($LASTEXITCODE -ne 0) {
    Write-Warning "Failed to clean directory. Attempting to change ownership and retry..."
    Invoke-RemoteCommand "chown -R ${RemoteUser}:${RemoteUser} ${RemoteFullPath}" -Sudo
    Invoke-RemoteCommand "rm -rf ${RemoteFullPath}/*"
}
Write-Host "Remote directory cleaned." -ForegroundColor Green

# 5. Upload New Files (via Tarball)
Write-Host "`n[5/7] Uploading Files (via Tarball)..." -ForegroundColor Yellow

# Create local tarball
$TarFile = "deploy_package.tar"
if (Test-Path $TarFile) { Remove-Item $TarFile }

# Change to publish dir to tar relative paths
Push-Location $LocalPublishPath
tar -cf "..\..\$TarFile" .
Pop-Location

# Upload tarball
scp "$TarFile" "${RemoteUser}@${RemoteServer}:${RemoteBasePath}/${TarFile}"
if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to upload package!"
    exit 1
}

# Extract remote tarball
Write-Host "Extracting files on server..."
Invoke-RemoteCommand "mkdir -p ${RemoteFullPath} && tar -xf ${RemoteBasePath}/${TarFile} -C ${RemoteFullPath} && rm ${RemoteBasePath}/${TarFile}"

# Restore users.json from backup if it exists
Write-Host "Restoring users.json from backup..."
Invoke-RemoteCommand "[ -f ${BackupPath}/users.json ] && cp ${BackupPath}/users.json ${RemoteFullPath}/ || echo 'No users.json backup found, using default.'"

# FORCE WRITE SERVICE FILE DIRECTLY (Bypass SCP/MV issues)
Write-Host "Overwriting systemd service file directly..."
$ServiceContent = @"
[Unit]
Description=AutoFileSystem Server
After=network.target

[Service]
WorkingDirectory=${RemoteFullPath}
ExecStart=${RemoteFullPath}/AutoFileSystem.Server
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=ciisysbktool-server
User=${RemoteUser}
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
Environment=DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

[Install]
WantedBy=multi-user.target
"@
$GuardScriptContent = @'
#!/usr/bin/env bash
set -euo pipefail

SERVICE_NAME="ciisysbktool"
TARGET_USER="__TARGET_USER__"
TARGET_EXEC="__TARGET_EXEC__"
PORT="35001"

if ! systemctl is-active --quiet "${SERVICE_NAME}"; then
  systemctl restart "${SERVICE_NAME}"
fi

pids="$(lsof -t -iTCP:${PORT} -sTCP:LISTEN 2>/dev/null | sort -u || true)"
for pid in ${pids}; do
  exe_path="$(readlink -f "/proc/${pid}/exe" 2>/dev/null || true)"
  run_user="$(ps -o user= -p "${pid}" 2>/dev/null | xargs || true)"
  if [[ "${exe_path}" != "${TARGET_EXEC}" || "${run_user}" != "${TARGET_USER}" ]]; then
    kill -9 "${pid}" 2>/dev/null || true
  fi
done

expected_ok="false"
check_pids="$(lsof -t -iTCP:${PORT} -sTCP:LISTEN 2>/dev/null | sort -u || true)"
for pid in ${check_pids}; do
  exe_path="$(readlink -f "/proc/${pid}/exe" 2>/dev/null || true)"
  run_user="$(ps -o user= -p "${pid}" 2>/dev/null | xargs || true)"
  if [[ "${exe_path}" == "${TARGET_EXEC}" && "${run_user}" == "${TARGET_USER}" ]]; then
    expected_ok="true"
  fi
done

if [[ "${expected_ok}" != "true" ]]; then
  systemctl restart "${SERVICE_NAME}"
fi
'@
$GuardScriptContent = $GuardScriptContent.Replace("__TARGET_USER__", $RemoteUser)
$GuardScriptContent = $GuardScriptContent.Replace("__TARGET_EXEC__", "${RemoteFullPath}/AutoFileSystem.Server")
$GuardServiceContent = @"
[Unit]
Description=AutoFileSystem Guard Check
After=network-online.target
Wants=network-online.target

[Service]
Type=oneshot
ExecStart=/usr/local/bin/ciisysbktool-guard.sh
"@
$GuardTimerContent = @"
[Unit]
Description=Run AutoFileSystem guard every minute

[Timer]
OnBootSec=45s
OnUnitActiveSec=1min
AccuracySec=5s
Persistent=true
Unit=ciisysbktool-guard.service

[Install]
WantedBy=timers.target
"@

# Write content to a temp file first, then sudo move it
$TempServiceFile = "${RemoteBasePath}/ciisysbktool.service.tmp"
$TempGuardScriptFile = "${RemoteBasePath}/ciisysbktool-guard.sh.tmp"
$TempGuardServiceFile = "${RemoteBasePath}/ciisysbktool-guard.service.tmp"
$TempGuardTimerFile = "${RemoteBasePath}/ciisysbktool-guard.timer.tmp"
# Use specific encoding handling for PowerShell string to remote file
ssh ${RemoteUser}@${RemoteServer} "cat > ${TempServiceFile} <<'EOF'
$ServiceContent
EOF"
ssh ${RemoteUser}@${RemoteServer} "cat > ${TempGuardScriptFile} <<'EOF'
$GuardScriptContent
EOF"
ssh ${RemoteUser}@${RemoteServer} "cat > ${TempGuardServiceFile} <<'EOF'
$GuardServiceContent
EOF"
ssh ${RemoteUser}@${RemoteServer} "cat > ${TempGuardTimerFile} <<'EOF'
$GuardTimerContent
EOF"
Invoke-RemoteCommand "mv ${TempServiceFile} /etc/systemd/system/ciisysbktool.service" -Sudo
Invoke-RemoteCommand "install -m 755 ${TempGuardScriptFile} /usr/local/bin/ciisysbktool-guard.sh" -Sudo
Invoke-RemoteCommand "install -m 644 ${TempGuardServiceFile} /etc/systemd/system/ciisysbktool-guard.service" -Sudo
Invoke-RemoteCommand "install -m 644 ${TempGuardTimerFile} /etc/systemd/system/ciisysbktool-guard.timer" -Sudo
Invoke-RemoteCommand "sed -i 's/\r$//' /usr/local/bin/ciisysbktool-guard.sh" -Sudo
Invoke-RemoteCommand "rm -f ${TempGuardScriptFile} ${TempGuardServiceFile} ${TempGuardTimerFile}" -Sudo

# Clean local tarball
Remove-Item $TarFile

Write-Host "Upload & Extraction Successful." -ForegroundColor Green

# 6. Configure Remote Server
Write-Host "`n[6/7] Configuring Permissions & Service..." -ForegroundColor Yellow

Invoke-RemoteCommand "chmod +x ${RemoteFullPath}/AutoFileSystem.Server" -Sudo
# Service file is already handled via cat in step 5, no need to move from RemoteFullPath
Invoke-RemoteCommand "systemctl daemon-reload" -Sudo
Invoke-RemoteCommand "systemctl enable ciisysbktool" -Sudo
Invoke-RemoteCommand "systemctl enable --now ciisysbktool-guard.timer" -Sudo
Invoke-RemoteCommand "systemctl start ciisysbktool-guard.service" -Sudo

# 7. Start Service
Write-Host "`n[7/7] Starting Service..." -ForegroundColor Yellow
Invoke-RemoteCommand "systemctl start ciisysbktool" -Sudo
Start-Sleep -Seconds 5

# DIAGNOSTICS
Write-Host "`n--- SERVER DIAGNOSTICS ---" -ForegroundColor Cyan
Write-Host "1. Service Status:"
Invoke-RemoteCommand "systemctl status ciisysbktool --no-pager" -Sudo
Write-Host "`n2. Port 35001 Listening?"
Invoke-RemoteCommand "lsof -i :35001 || echo 'PORT 35001 NOT LISTENING'" -Sudo
Write-Host "`n3. Guard Timer:"
Invoke-RemoteCommand "systemctl status ciisysbktool-guard.timer --no-pager | head -n 12" -Sudo
Write-Host "`n4. Local Connectivity Test:"
Invoke-RemoteCommand "curl -v http://localhost:35001/health 2>&1 | head -n 10"

Write-Host "`n========================================================" -ForegroundColor Cyan
Write-Host "   Deployment v$version Completed!   " -ForegroundColor Cyan
Write-Host "   Access at: http://${RemoteServer}:35001    " -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan
