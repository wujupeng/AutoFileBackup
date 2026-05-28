# Linux 部署指南 (AutoFileSystem Server)

本指南介绍如何在 Linux 系统（如 Debian, Ubuntu）上部署 AutoFileSystem 服务端。
**本次采用 Systemd 原生服务模式部署，无需安装 Docker。**

## 快速部署 (针对 192.168.2.63)

我们为您准备了自动化部署脚本 `deploy_to_remote.ps1`，它会自动完成编译、上传、服务配置和启动。

**在 Windows PowerShell 中运行:**
```powershell
PowerShell -ExecutionPolicy Bypass -File .\deploy_to_remote.ps1
```
*提示：脚本执行过程中，每次连接服务器都会提示输入密码，请输入: `9090`*

### 脚本执行流程
1. **本地编译**: 生成 Linux 独立运行包 (Self-contained)，不依赖服务器上的 .NET 环境。
2. **环境配置**: 自动安装 `libicu-dev` (Linux 下运行 .NET 的基础依赖) 并配置防火墙。
3. **文件上传**: 将程序文件部署到 `/opt/ciisysbktool/server`。
4. **服务启动**: 注册并启动 `ciisysbktool-server` 系统服务。

---

## 手动部署参考

如果您需要手动操作，请参考以下步骤。

### 1. 发布应用
在开发机上执行发布命令（生成 Linux 独立可执行文件）：
```bash
dotnet publish AutoFileSystem.Server/AutoFileSystem.Server.csproj -c Release -r linux-x64 --self-contained true -o ./publish-linux
```

### 2. 配置服务器环境
SSH 登录服务器后执行：
```bash
# 安装基础依赖
sudo apt-get update
sudo apt-get install -y libicu-dev

# 创建目录
sudo mkdir -p /opt/ciisysbktool/server
```

### 3. 上传与配置
1. 将 `publish-linux` 文件夹内容上传到 `/opt/ciisysbktool/server`。
2. 赋予可执行权限：
   ```bash
   sudo chmod +x /opt/ciisysbktool/server/AutoFileSystem.Server
   ```
3. 将 `ciisysbktool-server.service` 复制到 `/etc/systemd/system/`。
4. 启动服务：
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable ciisysbktool-server
   sudo systemctl start ciisysbktool-server
   ```

### 4. 验证
访问: `http://192.168.2.63:5000`
查看服务状态: `sudo systemctl status ciisysbktool-server`
