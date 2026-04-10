# 部署操作文档 (Deployment Guide)

## 1. 概述
本项目采用自动化脚本进行构建和部署。服务端部署包含客户端构建、服务端构建、打包、上传、服务重启及健康检查等完整流程。

## 2. 环境要求
- **本地环境**:
  - Windows OS (用于运行 PowerShell 脚本)
  - .NET 8.0 SDK
  - Python 3.x (安装 paramiko: `pip install paramiko`)
  - PowerShell 5.0+

- **远程服务器**:
  - IP: 192.168.2.128
  - OS: Debian/Linux
  - User: debian
  - Path: `/home/debian/AutoFileBackup`
  - Dependencies: systemd, unzip (可选), curl

## 3. 部署流程

### 3.1 一键部署
运行以下命令即可完成所有步骤：
```powershell
.\deploy_server.ps1
python deploy_remote.py
```

### 3.2 详细步骤说明
1. **初始化构建目录**: 清理 `Releases/vX.X.X` 和 `Deploy/Server` 目录。
2. **构建客户端**:
   - 编译 `AutoFileBackup` (Windows x86, Self-Contained)。
   - 生成 `AutoFileBackup_vX.X.X.zip`。
   - 计算 SHA256 校验码。
3. **构建服务端**:
   - 编译 `CiiSysBkTool.Server` (Linux x64)。
   - 将客户端 ZIP 和校验码复制到服务端 `wwwroot/download` 目录。
   - 生成 `latest.json` 供客户端自动更新使用。
   - 生成 `deploy.sh` 远程执行脚本。
4. **远程部署**:
   - `deploy_remote.py` 通过 SFTP 上传文件到 `/tmp/deployment`。
   - 执行 `deploy.sh`:
     - **备份**: 将当前运行版本备份到 `_bak_YYYYMMDD_HHMMSS` 目录。
     - **停止服务**: `systemctl stop autofilebackup`。
     - **更新文件**: 覆盖安装新版本。
     - **重启服务**: `systemctl start autofilebackup`。
     - **健康检查**: 访问 `http://localhost:35000/`，若非 200/302 则自动回滚。

## 4. 回滚机制 (Rollback)
部署脚本内置自动回滚功能。如果服务启动后健康检查失败：
1. 脚本会自动停止服务。
2. 删除当前安装目录。
3. 将备份目录重命名回原目录名。
4. 重新启动服务。

如需手动回滚：
1. SSH 登录服务器。
2. 停止服务: `sudo systemctl stop autofilebackup`
3. 恢复备份:
   ```bash
   cd /home/debian
   rm -rf AutoFileBackup
   mv AutoFileBackup_bak_YYYYMMDD_HHMMSS AutoFileBackup
   ```
4. 启动服务: `sudo systemctl start autofilebackup`

## 5. 故障排查
- **部署失败**: 检查 `deploy_remote.py` 输出日志。
- **服务无法启动**: 查看系统日志 `journalctl -u autofilebackup -f`。
- **客户端下载失败**: 检查服务端 `wwwroot/download` 目录权限及文件是否存在。
