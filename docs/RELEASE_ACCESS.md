# 客户端发布目录管理 (Release Directory Access)

## 1. 目录结构
发布目录位于服务端 `wwwroot/download`，通过 HTTP 服务对外提供访问。

```
wwwroot/
  download/
    client.zip          - 最新版客户端安装包
    checksums.txt       - 校验码 (SHA256)
    latest.json         - 版本信息 (Version, URL, Hash)
```

## 2. 访问方式
- **客户端下载地址**:
  `http://192.168.2.128:35000/download/client.zip`

- **版本检查接口**:
  `http://192.168.2.128:35000/download/latest.json`

## 3. 安全与权限
- **访问控制**: `wwwroot` 目录权限为 `755`，即拥有者可读写执行，组和其他用户可读取执行。
- **校验**: 客户端下载后会自动比对 SHA256 校验码 (`latest.json` 中的 `hash` 字段)。
- **旧版本归档**: 
  - 本地 `Releases/` 目录按版本号保存所有发布包。
  - 远程服务器建议定期清理旧备份 (`AutoFileBackup_bak_...`) 以释放空间。

## 4. 自动更新机制
1. 客户端启动时请求 `latest.json`。
2. 比对本地版本与远程版本。
3. 若远程版本更新，提示用户下载更新或自动下载。
4. 下载 `client.zip` 并校验 SHA256。
5. 解压并覆盖安装。

## 5. 手动更新
用户可访问上述 URL 下载 ZIP 包，解压后覆盖安装目录即可。
**注意**: 更新前请确保关闭正在运行的 `AutoFileBackup.exe`。
