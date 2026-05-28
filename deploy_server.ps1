# Server Deployment Script
$versionFile = ".\AutoFileSystem.Server\version.txt"
$version = "2.2.4"
if (Test-Path $versionFile) { $version = (Get-Content $versionFile -Raw).Trim() }
$serverIp = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_IP)) { "your-server-ip" } else { $env:DEPLOY_SERVER_IP }
$user = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_USER)) { "debian" } else { $env:DEPLOY_SERVER_USER }
$remotePath = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_REMOTE_PATH)) { "/home/$user/autofilesystem" } else { $env:DEPLOY_REMOTE_PATH }
$mysqlRootPassword = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_MYSQL_ROOT_PASSWORD)) { "ChangeMe_Strong_Password_123!" } else { $env:DEPLOY_MYSQL_ROOT_PASSWORD }
$mysqlAllowedHost = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_MYSQL_ALLOWED_HOST)) { "10.0.0.%" } else { $env:DEPLOY_MYSQL_ALLOWED_HOST }
$mysqlAllowedCidr = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_MYSQL_ALLOWED_CIDR)) { "10.0.0.0/24" } else { $env:DEPLOY_MYSQL_ALLOWED_CIDR }
$releasesDir = ".\Releases"
$releaseVerDir = "$releasesDir\v$version"
$deployDir = ".\Deploy\Server" # Staging area for deploy_remote.py

Write-Host ">> Initializing Release v$version..."
if (Test-Path $releaseVerDir) { Remove-Item $releaseVerDir -Recurse -Force }
New-Item -ItemType Directory -Path "$releaseVerDir\Server" | Out-Null
New-Item -ItemType Directory -Path "$releaseVerDir\Client" | Out-Null

# 1. Build Client (Windows x86)
Write-Host ">> Building Client (win-x86)..."
dotnet publish ".\AutoFileBackup\AutoFileBackup.csproj" -c Release -r win-x86 --self-contained true -o "$releaseVerDir\Client"
if ($LASTEXITCODE -ne 0) { Write-Error "Client Build Failed"; exit 1 }

# 2. Package Client
Write-Host ">> Packaging Client..."
$clientZip = "$releaseVerDir\AutoFileBackup_v$version.zip"
Compress-Archive -Path "$releaseVerDir\Client\*" -DestinationPath $clientZip -Force

# 3. Calculate Checksum
$hash = Get-FileHash $clientZip -Algorithm SHA256
$hashStr = $hash.Hash
$hashStr | Out-File "$releaseVerDir\checksums.txt"
Write-Host ">> Client SHA256: $hashStr"

# 4. Prepare Server Download Area
# We need to build server first, or just create the dir structure now and copy later.
# But dotnet publish will wipe the output dir usually.
# So we build server first, THEN copy client files into it.

# 5. Build Server (Linux x64)
Write-Host ">> Building Server (linux-x64)..."
dotnet publish ".\AutoFileSystem.Server\AutoFileSystem.Server.csproj" -c Release -r linux-x64 --self-contained true -o "$releaseVerDir\Server"
if ($LASTEXITCODE -ne 0) { Write-Error "Server Build Failed"; exit 1 }

# 6. Copy Client Artifacts to Server wwwroot
$wwwrootDir = "$releaseVerDir\Server\wwwroot\download"
if (!(Test-Path $wwwrootDir)) { New-Item -ItemType Directory -Path $wwwrootDir -Force | Out-Null }
Copy-Item $clientZip "$wwwrootDir\client.zip"
Copy-Item "$releaseVerDir\checksums.txt" "$wwwrootDir\"

$notesFile = ".\docs\RELEASE_NOTES.md"
$releaseNotes = ""
if (Test-Path $notesFile) { $releaseNotes = Get-Content $notesFile -Raw -Encoding UTF8 }
if (Test-Path $notesFile) { Copy-Item $notesFile "$wwwrootDir\release-notes.md" -Force }
$latest = [ordered]@{
    version = $version
    url = "http://${serverIp}:35000/download/client.zip"
    hash = $hashStr
    mandatory = $false
    notes = $releaseNotes
}
$latest | ConvertTo-Json -Depth 5 | Out-File "$wwwrootDir\latest.json" -Encoding UTF8

# 7. Generate Remote Script (deploy.sh)
$remoteScript = @'
#!/bin/bash
set -e
SUDO=""
if [ "$(id -u)" -ne 0 ]; then
  SUDO="sudo"
fi

export PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin

echo ">> Starting Deployment on $(hostname)..."

# Variables
APP_DIR="__REMOTE_PATH__"
BACKUP_DIR="${APP_DIR}_bak_$(date +%Y%m%d_%H%M%S)"
MYSQL_LIST="/etc/apt/sources.list.d/mysql.list"

wait_for_apt() {
    local retries=120
    while fuser /var/lib/dpkg/lock-frontend >/dev/null 2>&1 || fuser /var/lib/apt/lists/lock >/dev/null 2>&1; do
        echo ">> Waiting for apt lock..."
        sleep 2
        retries=$((retries-1))
        if [ "$retries" -le 0 ]; then
            $SUDO pkill -9 apt-get || true
            $SUDO pkill -9 apt || true
            $SUDO pkill -9 dpkg || true
            break
        fi
    done
}

stop_apt_services() {
    $SUDO systemctl stop apt-daily.service apt-daily.timer apt-daily-upgrade.service apt-daily-upgrade.timer || true
}

recover_apt() {
    $SUDO dpkg --configure -a || true
    $SUDO apt-get -f install -y || true
}

# 1. Backup
if [ -d "$APP_DIR" ]; then
    echo ">> Backing up current version to $BACKUP_DIR..."
    cp -r "$APP_DIR" "$BACKUP_DIR"
else
    echo ">> First time deployment (no existing directory)."
    mkdir -p "$APP_DIR"
fi

# 1.5 System Dependencies, Database, Firewall
echo ">> Installing system dependencies..."
if [ -f "$MYSQL_LIST" ]; then
    $SUDO mv "$MYSQL_LIST" "${MYSQL_LIST}.disabled"
fi
stop_apt_services
wait_for_apt
recover_apt
$SUDO apt-get update -y
stop_apt_services
wait_for_apt
recover_apt
$SUDO apt-get install -y ufw curl gnupg lsb-release wget debconf-utils

$SUDO apt-get install -y libaio1t64 || $SUDO apt-get install -y libaio1
if [ ! -f /usr/lib/x86_64-linux-gnu/libaio.so.1 ]; then
    if [ -f /usr/lib/x86_64-linux-gnu/libaio.so.1t64 ]; then
        $SUDO ln -s /usr/lib/x86_64-linux-gnu/libaio.so.1t64 /usr/lib/x86_64-linux-gnu/libaio.so.1 || true
    elif [ -f /usr/lib/x86_64-linux-gnu/libaio.so.1.0.2 ]; then
        $SUDO ln -s /usr/lib/x86_64-linux-gnu/libaio.so.1.0.2 /usr/lib/x86_64-linux-gnu/libaio.so.1 || true
    fi
fi

MYSQL_VERSION="$(/usr/local/mysql/bin/mysql --version 2>/dev/null || mysql --version 2>/dev/null || true)"
NEED_MYSQL="0"
if echo "$MYSQL_VERSION" | grep -qi "MariaDB"; then
    NEED_MYSQL="1"
elif ! echo "$MYSQL_VERSION" | grep -qi "MySQL"; then
    NEED_MYSQL="1"
elif ! echo "$MYSQL_VERSION" | grep -qi "8.4"; then
    NEED_MYSQL="1"
fi
if [ "$NEED_MYSQL" = "1" ]; then
    echo ">> Installing MySQL 8.4..."
    if echo "$MYSQL_VERSION" | grep -qi "MariaDB"; then
        $SUDO systemctl stop mariadb || true
        $SUDO apt-get remove -y mariadb-server mariadb-client || true
        $SUDO apt-get purge -y mariadb-server mariadb-client || true
    fi
    stop_apt_services
    wait_for_apt
    recover_apt
    MYSQL_TARBALL="/tmp/mysql-8.4.8-linux-glibc2.28-x86_64.tar.xz"
    MYSQL_DIR="/usr/local/mysql-8.4.8"
    if [ ! -d "$MYSQL_DIR" ]; then
        curl -fsSL https://dev.mysql.com/get/Downloads/MySQL-8.4/mysql-8.4.8-linux-glibc2.28-x86_64.tar.xz -o "$MYSQL_TARBALL"
        $SUDO tar -xf "$MYSQL_TARBALL" -C /usr/local
        $SUDO mv /usr/local/mysql-8.4.8-linux-glibc2.28-x86_64 "$MYSQL_DIR"
        $SUDO ln -sfn "$MYSQL_DIR" /usr/local/mysql
    fi
    if ! id mysql >/dev/null 2>&1; then
        $SUDO useradd -r -s /usr/sbin/nologin mysql
    fi
    $SUDO mkdir -p /var/lib/mysql /etc/mysql
    $SUDO chown -R mysql:mysql /var/lib/mysql "$MYSQL_DIR"
    MYSQL_CONF="/etc/mysql/my.cnf"
    $SUDO tee "$MYSQL_CONF" > /dev/null <<EOF
[mysqld]
user=mysql
datadir=/var/lib/mysql
socket=/var/lib/mysql/mysql.sock
pid-file=/var/lib/mysql/mysqld.pid
bind-address=0.0.0.0
port=3306
EOF
    MYSQL_SERVICE="/etc/systemd/system/mysql.service"
    $SUDO tee "$MYSQL_SERVICE" > /dev/null <<EOF
[Unit]
Description=MySQL Server
After=network.target

[Service]
User=mysql
Group=mysql
ExecStart=/usr/local/mysql/bin/mysqld --defaults-file=/etc/mysql/my.cnf
LimitNOFILE=65535
Restart=always

[Install]
WantedBy=multi-user.target
EOF
    $SUDO systemctl daemon-reload
    $SUDO systemctl enable mysql
    $SUDO systemctl restart mysql
fi

if [ -f /etc/systemd/system/mysql.service ]; then
    $SUDO systemctl daemon-reload
    $SUDO systemctl restart mysql || true
    for i in {1..10}; do
        if [ -S /var/lib/mysql/mysql.sock ]; then
            break
        fi
        sleep 2
    done
fi

if [ -d /usr/local/mysql ]; then
    CLEAN_MYSQL_DATA="0"
    if [ ! -f /var/lib/mysql/.mysql84_initialized ]; then
        CLEAN_MYSQL_DATA="1"
    fi
    if [ -f /var/lib/mysql/mariadb_upgrade_info ] || [ -f /var/lib/mysql/aria_log.00000001 ]; then
        CLEAN_MYSQL_DATA="1"
    fi
    if [ "$CLEAN_MYSQL_DATA" = "1" ]; then
        $SUDO systemctl stop mysql || true
        if [ -d /var/lib/mysql ]; then
            $SUDO mv /var/lib/mysql "/var/lib/mysql_bak_$(date +%Y%m%d_%H%M%S)" || true
        fi
        $SUDO mkdir -p /var/lib/mysql
        $SUDO chown -R mysql:mysql /var/lib/mysql
        $SUDO /usr/local/mysql/bin/mysqld --initialize-insecure --user=mysql --datadir=/var/lib/mysql
        $SUDO touch /var/lib/mysql/.mysql84_initialized
        $SUDO chown -R mysql:mysql /var/lib/mysql
    fi
    $SUDO systemctl restart mysql || true
    for i in {1..10}; do
        if [ -S /var/lib/mysql/mysql.sock ]; then
            break
        fi
        sleep 2
    done
fi

echo ">> Configuring MySQL..."
$SUDO /usr/local/mysql/bin/mysql -uroot --socket=/var/lib/mysql/mysql.sock -e "ALTER USER 'root'@'localhost' IDENTIFIED BY '__MYSQL_ROOT_PASSWORD__';"
$SUDO /usr/local/mysql/bin/mysql -uroot -p'__MYSQL_ROOT_PASSWORD__' --socket=/var/lib/mysql/mysql.sock -e "CREATE USER IF NOT EXISTS 'root'@'__MYSQL_ALLOWED_HOST__' IDENTIFIED BY '__MYSQL_ROOT_PASSWORD__'; GRANT ALL PRIVILEGES ON *.* TO 'root'@'__MYSQL_ALLOWED_HOST__' WITH GRANT OPTION; FLUSH PRIVILEGES;"

echo ">> Configuring UFW..."
$SUDO ufw allow 22/tcp
$SUDO ufw allow 35000/tcp
$SUDO ufw allow from __MYSQL_ALLOWED_CIDR__ to any port 3306 proto tcp
$SUDO ufw --force enable

# 2. Stop Service
echo ">> Stopping Service..."
$SUDO systemctl stop autofilebackup || echo "Service not running or not found."
$SUDO systemctl stop ciisysbktool || true
$SUDO systemctl stop ciisysbktool-server || true
$SUDO systemctl disable --now autofilebackup || true
sleep 2
$SUDO systemctl kill --signal=SIGKILL autofilebackup || true
$SUDO systemctl kill --signal=SIGKILL ciisysbktool || true
$SUDO systemctl kill --signal=SIGKILL ciisysbktool-server || true
$SUDO pkill -f AutoFileSystem.Server || true
for i in {1..10}; do
    if pgrep -f AutoFileSystem.Server >/dev/null; then
        sleep 1
    else
        break
    fi
done
if pgrep -f AutoFileSystem.Server >/dev/null; then
    $SUDO pkill -9 -f AutoFileSystem.Server || true
fi
sleep 1

# 2.1 Install/Update Service File
echo ">> Configuring Systemd Service..."
SERVICE_FILE="/etc/systemd/system/autofilebackup.service"
$SUDO systemctl unmask autofilebackup || true
$SUDO rm -f "$SERVICE_FILE" || true
$SUDO tee "$SERVICE_FILE" > /dev/null <<EOF
[Unit]
Description=AutoFileBackup Server
After=network.target

[Service]
WorkingDirectory=$APP_DIR
ExecStart=$APP_DIR/AutoFileSystem.Server
Restart=always
RestartSec=10
SyslogIdentifier=autofilebackup
User=__REMOTE_USER__
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://0.0.0.0:35000

[Install]
WantedBy=multi-user.target
EOF

$SUDO systemctl daemon-reload
$SUDO systemctl enable autofilebackup

# 3. Update Files
echo ">> Updating files..."
# Files should be uploaded to /tmp/deployment by the caller
$SUDO rm -f "$APP_DIR/AutoFileSystem.Server" || true
cp -r /tmp/deployment/. "$APP_DIR/"
chmod +x "$APP_DIR/AutoFileSystem.Server"
# Ensure wwwroot permissions
chmod -R 755 "$APP_DIR/wwwroot"

# 4. Start Service
echo ">> Starting Service..."
$SUDO systemctl start autofilebackup

# 5. Health Check
echo ">> Performing Health Check..."
sleep 5
HTTP_STATUS=$(curl -o /dev/null -s -w "%{http_code}\n" http://localhost:35000/health || true)
if [ "$HTTP_STATUS" == "200" ] || [ "$HTTP_STATUS" == "302" ]; then
    echo ">> Health Check Passed (Status: $HTTP_STATUS)."
else
    echo ">> Health Check Failed (Status: $HTTP_STATUS). Initiating Rollback..."
    # Rollback
    $SUDO systemctl stop autofilebackup
    rm -rf "$APP_DIR"
    mv "$BACKUP_DIR" "$APP_DIR"
    $SUDO systemctl start autofilebackup
    echo ">> Rollback Completed."
    exit 1
fi

echo ">> Deployment Successful."
'@
$remoteScript = $remoteScript.Replace("__REMOTE_PATH__", $remotePath).Replace("__REMOTE_USER__", $user)
$remoteScript = $remoteScript.Replace("__MYSQL_ROOT_PASSWORD__", $mysqlRootPassword).Replace("__MYSQL_ALLOWED_HOST__", $mysqlAllowedHost).Replace("__MYSQL_ALLOWED_CIDR__", $mysqlAllowedCidr)

# Save deploy.sh to the Server build dir (so it gets copied to staging)
$remoteScript | Out-File "$releaseVerDir\Server\deploy.sh" -Encoding UTF8
# Convert line endings to LF for Linux
(Get-Content "$releaseVerDir\Server\deploy.sh") -join "`n" | Set-Content "$releaseVerDir\Server\deploy.sh" -NoNewline

# 8. Stage for Deployment (Copy to Deploy/Server for python script)
Write-Host ">> Staging for deployment..."
if (Test-Path $deployDir) { Remove-Item $deployDir -Recurse -Force }
New-Item -ItemType Directory -Path $deployDir | Out-Null
Copy-Item "$releaseVerDir\Server\*" $deployDir -Recurse -Force
# Ensure deploy.sh is present even if wildcard misses it
if (Test-Path "$releaseVerDir\Server\deploy.sh") {
    Copy-Item "$releaseVerDir\Server\deploy.sh" "$deployDir\" -Force
}

Write-Host ">> Build and Packaging Complete."
Write-Host "   Release Artifacts: $releaseVerDir"
Write-Host "   Staging Area: $deployDir"
Write-Host ">> Ready to deploy. Run 'python deploy_remote.py' to proceed."
