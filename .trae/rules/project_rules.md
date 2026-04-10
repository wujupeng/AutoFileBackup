# 项目规则

## Lint/Typecheck

当前项目未发现固定的 lint 或 typecheck 命令入口（未找到 npm 脚本、dotnet format、ruleset、editorconfig 等）。

如需类型检查与编译验证，可使用以下构建命令：

- dotnet build "CiiSysBkTool.Server/CiiSysBkTool.Server.csproj" -c Release
- dotnet build "AutoFileBackup/AutoFileBackup.csproj" -c Release
- dotnet build "CiiSysBkTool.Admin/CiiSysBkTool.Admin.csproj" -c Release
- dotnet build "CiiSysBkTool.Agent/CiiSysBkTool.Agent.csproj" -c Release
