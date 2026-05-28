$S = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_IP)) { "your-server-ip" } else { $env:DEPLOY_SERVER_IP }
$U = if ([string]::IsNullOrWhiteSpace($env:DEPLOY_SERVER_USER)) { "debian" } else { $env:DEPLOY_SERVER_USER }
$R = "$U@$S"
# 修改部署路径为用户目录
$DeployDir="/home/$U/autofilebackupsystem"

Write-Host "Deploying to $S ($DeployDir)..."
Write-Host "NOTE: Installing to user directory. You still need ROOT password for firewall/service."

Write-Host "1. Building..."
dotnet publish AutoFileSystem.Server/AutoFileSystem.Server.csproj -c Release -r linux-x64 --self-contained true -o ./publish-linux
if (-not $?) { Write-Error "Build failed"; exit }

Write-Host "2. Configuring Remote (Deps only)..."
# 即使安装了 libicu-dev 有时也会有问题，我们已在 service 文件中添加了 Invariant 模式作为双重保障
$RemoteCmds = "apt-get update && apt-get install -y libicu-dev ufw && " +
              "ufw allow 22/tcp && ufw allow 5000/tcp && ufw --force enable && " +
              "systemctl stop ciisysbktool-server || true"
ssh -t $R "su -c '$RemoteCmds'"

Write-Host "3. Uploading..."
# 使用普通用户权限操作，不需要 root 密码
# 清理旧文件
ssh $R "rm -rf $DeployDir; mkdir -p $DeployDir"

# 直接上传到目标目录
scp -r publish-linux/* "${R}:$DeployDir/"

# 上传服务文件到部署目录
scp ciisysbktool-server.service "${R}:$DeployDir/ciisysbktool-server.service"

# 修改服务文件中的路径 (远程 sed)
# 将默认的 /opt/ciisysbktool/server 替换为新路径
$SedCmd = "sed -i 's|/opt/ciisysbktool/server|$DeployDir|g' $DeployDir/ciisysbktool-server.service"
ssh $R $SedCmd

# 移动服务文件到系统目录 (需要 root)
ssh -t $R "su -c 'mv $DeployDir/ciisysbktool-server.service /etc/systemd/system/'"

Write-Host "4. Starting Service..."
# 给可执行文件权限 (普通用户即可)
ssh $R "chmod +x $DeployDir/AutoFileSystem.Server"

# 启动服务 (需要 root)
$StartCmds = "systemctl daemon-reload && " +
             "systemctl enable ciisysbktool-server && " +
             "systemctl restart ciisysbktool-server && " +
             "systemctl status ciisysbktool-server --no-pager"
ssh -t $R "su -c '$StartCmds'"

Write-Host "Done! Admin: http://$S:35001"
