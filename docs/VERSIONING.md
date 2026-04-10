# 版本管理规范 (Versioning Strategy)

## 1. 版本命名规则
本项目遵循语义化版本控制 (Semantic Versioning) 规范：
**主版本号.次版本号.修订号** (X.Y.Z)
- **主版本号 (Major)**: 2 - 包含重大架构变更或不兼容的 API 修改。
- **次版本号 (Minor)**: 2 - 新增功能，向下兼容。
- **修订号 (Patch)**: 1 - 修复 Bug，向下兼容。

## 2. 版本标识
- **源代码**:
  - `CiiSysBkTool.Server.csproj`
  - `AutoFileBackup.csproj`
  - `CiiSysBkTool.Shared.csproj`
- **发布包**:
  - 服务端发布目录: `Releases/vX.Y.Z/Server`
  - 客户端发布目录: `Releases/vX.Y.Z/Client`
  - 客户端 ZIP 文件: `Releases/vX.Y.Z/AutoFileBackup_vX.Y.Z.zip`
- **运行时**:
  - 服务端: 启动日志输出版本号。
  - 客户端: 标题栏或关于窗口显示版本号。

## 3. 兼容性矩阵 (Compatibility Matrix)

| 服务端版本 | 客户端版本 | 兼容性状态 | 说明 |
|------------|------------|------------|------|
| v2.2.1     | v2.2.1     | ✅ 完全兼容 | 推荐组合 |
| v2.2.1     | v2.2.0     | ✅ 完全兼容 | 功能一致 |
| v2.2.0     | v2.1.0     | ⚠️ 部分兼容 | 旧客户端无法使用硬盘监控功能 |
| v2.2.0     | v2.0.0     | ❌ 不兼容   | API 接口不一致 |

## 4. 发布流程
1. 更新 `.csproj` 及 `MainLayout.razor` 版本号。
2. 运行 `deploy_server.ps1` 进行构建和打包。
3. 验证 `Releases/vX.Y.Z` 目录结构。
4. 部署至服务端。
5. 验证客户端自动更新功能 (通过 `latest.json`)。
