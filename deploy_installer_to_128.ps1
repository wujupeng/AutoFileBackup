# Config
$S = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_IP)) { "your-server-ip" } else { $env:DEPLOY_SERVER_IP }
$U = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_USER)) { "debian" } else { $env:DEPLOY_SERVER_USER }
$P = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_PASSWORD)) { "<set-DEPLOY_PASSWORD>" } else { $env:DEPLOY_PASSWORD }
$R = "$U@$S"
$RemoteDir = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_REMOTE_PATH)) { "/home/$U/AutoFileBackup" } else { $env:DEPLOY_REMOTE_PATH }
$LocalDir = ".\AutoFileSystem_Linux_Installer"

Write-Host "=== Deploying Installer to $S ==="
Write-Host "Target: $RemoteDir"

# 1. Check Local Installer
if (-not (Test-Path $LocalDir)) {
    Write-Error "Installer not found at: $LocalDir. Please run create_linux_installer.ps1 first."
    exit
}

# 2. Create Remote Directory
Write-Host "`n[1/3] Creating remote directory..."
ssh $R "mkdir -p $RemoteDir"

# 3. Upload Installer
Write-Host "`n[2/3] Uploading installer files..."
scp -r $LocalDir/* "${R}:$RemoteDir/"

# 4. Run Install Script
Write-Host "`n[3/3] Running install script..."
Write-Host "NOTE: You will be prompted for the ROOT password ($P) for 'su'."

$RemoteCmd = "cd $RemoteDir && chmod +x install.sh && su -c './install.sh'"
ssh -t $R $RemoteCmd

Write-Host "`n=== Deployment Complete! ==="
