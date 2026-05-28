# Config
$ServerIP = "192.168.2.63"
$User = "debian"
$Password = "9090"
$RemoteHost = "$User@$ServerIP"
$LocalOutputDir = ".\AutoFileSystem_Linux_Installer"

Write-Host "=== Building Linux Installer Package ==="
Write-Host "Output Directory: $LocalOutputDir"

# 1. Clean and Create Directory
if (Test-Path $LocalOutputDir) { Remove-Item $LocalOutputDir -Recurse -Force }
New-Item -Path "$LocalOutputDir/server" -ItemType Directory -Force | Out-Null
New-Item -Path "$LocalOutputDir/debs" -ItemType Directory -Force | Out-Null

# 2. Build Server
Write-Host "`n[1/4] Compiling Server (Linux-x64)..."
dotnet publish AutoFileSystem.Server/AutoFileSystem.Server.csproj -c Release -r linux-x64 --self-contained true -o "$LocalOutputDir/server"
if (-not $?) { Write-Error "Build Failed"; exit }

# 3. Download Dependencies from Remote
Write-Host "`n[2/4] Downloading Dependencies from $ServerIP..."
Write-Host "Hint: Enter SSH Password ($Password) when prompted."

# Remote script to download debs
$RemoteScript = "mkdir -p ~/tmp_debs && cd ~/tmp_debs && rm -f *.deb && " +
                "echo 'Downloading debs...' && " +
                "apt-get download libicu-dev ufw sudo libicu72 2>/dev/null || apt-get download libicu-dev ufw sudo" 

ssh -t $RemoteHost $RemoteScript

# Pull debs to local
Write-Host "Transferring .deb files..."
scp "${RemoteHost}:~/tmp_debs/*.deb" "$LocalOutputDir/debs/"

# 4. Generate install.sh
Write-Host "`n[3/4] Generating install.sh..."

# Use simple string concatenation to avoid encoding issues
$InstallScript = "#!/bin/bash`n" +
"# AutoFileSystem Installer`n" +
"`n" +
"# Check Root`n" +
"if [ `"`$EUID`" -ne 0 ]; then`n" +
"  echo `"Please run as root (e.g. sudo ./install.sh)`"`n" +
"  exit 1`n" +
"fi`n" +
"`n" +
"echo `"=== Installing AutoFileSystem Server ===`"`n" +
"`n" +
"# 1. Install Dependencies`n" +
"echo `"[1/4] Installing Dependencies...`"`n" +
"if [ -d `"debs`" ] && [ `"`$(ls -A debs/*.deb 2>/dev/null)`" ]; then`n" +
"    echo `"Found local debs, attempting offline install...`"`n" +
"    dpkg -i debs/*.deb`n" +
"    if [ `$? -ne 0 ]; then`n" +
"        echo `"Offline install issues detected, fixing...`"`n" +
"        apt-get update && apt-get install -f -y`n" +
"    fi`n" +
"else`n" +
"    echo `"No local debs found, installing online...`"`n" +
"    apt-get update && apt-get install -y libicu-dev ufw sudo`n" +
"fi`n" +
"`n" +
"# 2. Deploy Files`n" +
"echo `"[2/4] Deploying Files...`"`n" +
"TARGET_DIR=`"/home/`$SUDO_USER/autofilebackupsystem`"`n" +
"if [ -z `"`$SUDO_USER`" ]; then`n" +
"    TARGET_DIR=`"/opt/ciisysbktool/server`"`n" +
"fi`n" +
"echo `"Target: `$TARGET_DIR`"`n" +
"`n" +
"mkdir -p `$TARGET_DIR`n" +
"cp -r server/* `$TARGET_DIR/`n" +
"chmod +x `$TARGET_DIR/AutoFileSystem.Server`n" +
"`n" +
"# 3. Configure Service`n" +
"echo `"[3/4] Configuring Service...`"`n" +
"SERVICE_FILE=`"ciisysbktool-server.service`"`n" +
"`n" +
"cat > /etc/systemd/system/`$SERVICE_FILE <<EOF`n" +
"[Unit]`n" +
"Description=AutoFileSystem Server`n" +
"After=network.target`n" +
"`n" +
"[Service]`n" +
"WorkingDirectory=`$TARGET_DIR`n" +
"ExecStart=`$TARGET_DIR/AutoFileSystem.Server`n" +
"Restart=always`n" +
"RestartSec=10`n" +
"KillSignal=SIGINT`n" +
"SyslogIdentifier=ciisysbktool`n" +
"User=root`n" +
"Environment=ASPNETCORE_ENVIRONMENT=Production`n" +
"Environment=ASPNETCORE_URLS=http://0.0.0.0:5000`n" +
"Environment=DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`n" +
"`n" +
"[Install]`n" +
"WantedBy=multi-user.target`n" +
"EOF`n" +
"`n" +
"systemctl daemon-reload`n" +
"systemctl enable `$SERVICE_FILE`n" +
"systemctl restart `$SERVICE_FILE`n" +
"`n" +
"# 4. Firewall`n" +
"echo `"[4/4] Configuring Firewall...`"`n" +
"if command -v ufw >/dev/null; then`n" +
"    ufw allow 22/tcp`n" +
"    ufw allow 5000/tcp`n" +
"    echo `"y`" | ufw enable`n" +
"else`n" +
"    echo `"Warning: ufw not found.`"`n" +
"fi`n" +
"`n" +
"echo `"`"`n" +
"echo `"=== Installation Complete! ===`"`n" +
"echo `"Admin URL: http://(ServerIP):5000`"`n" +
"systemctl status `$SERVICE_FILE --no-pager`n"

$InstallScript | Out-File -FilePath "$LocalOutputDir/install.sh" -Encoding UTF8

# Fix line endings (simple replace for compatibility)
(Get-Content "$LocalOutputDir/install.sh") -join "`n" | Set-Content -NoNewline "$LocalOutputDir/install.sh"

# 5. Generate README
Write-Host "`n[4/4] Generating README..."
$Readme = "=== AutoFileSystem Linux Installer ===`n`n" +
"Contents:`n" +
"1. server/       - Server Application (Linux-x64 Standalone)`n" +
"2. debs/         - Offline Dependencies`n" +
"3. install.sh    - Installer Script`n`n" +
"Usage:`n" +
"1. Upload this folder to your Linux server.`n" +
"2. Run: chmod +x install.sh`n" +
"3. Run: sudo ./install.sh`n"

$Readme | Out-File -FilePath "$LocalOutputDir/README.txt" -Encoding UTF8

Write-Host "`n=== Done! ==="
Write-Host "Installer Package: $(Resolve-Path $LocalOutputDir)"
