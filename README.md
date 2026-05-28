# AutoFileBackupSystem

A lightweight backup and remote operations platform for LAN environments, built with .NET 8.

## Positioning

AutoFileBackupSystem targets enterprise intranet scenarios where teams need centralized backup scheduling and remote maintenance from a single control plane.

## Core Highlights

- Incremental backup engine (time + size + hash strategy)
- Real-time multi-client management via SignalR
- Remote desktop control without locking the target screen
- One-click deployment and built-in client update channel

## Architecture

- `AutoFileSystem.Server` (ASP.NET Core + Blazor + SignalR)
- `AutoFileBackup` (WPF client)
- `AutoFileSystem.Admin` (WPF admin tool)
- `AutoFileSystem.Agent` (Worker service)
- `AutoFileSystem.Shared` (shared models/contracts)

## Quick Start

### 1) Prerequisites

- .NET 8 SDK
- Windows (for WPF client/admin)
- Linux or Windows server host for `AutoFileSystem.Server`

### 2) Start server locally

```powershell
dotnet run --project .\AutoFileSystem.Server\AutoFileSystem.Server.csproj
```

Default endpoint:

- `http://localhost:35001` (if `ASPNETCORE_URLS` is not set)

### 3) Open dashboard

- `http://<server-ip>:35001/admin`

### 4) Start client

```powershell
dotnet run --project .\AutoFileBackup\AutoFileBackup.csproj
```

## Remote Control

- Screen streaming via WebSocket (`/remotestream`)
- Input injection with `SendInput` on client side
- Supports click, double-click, drag, keyboard input, and command channel
- Recommended to run client with administrator privileges for full system-control compatibility

## Update System

- Server exposes:
  - `/download/client.zip`
  - `/download/latest.json`
- Client checks `latest.json` and compares semantic version
- Release notes can be delivered via `release-notes.md`

## Deployment

### Scripted release (recommended)

```powershell
.\deploy_server.ps1
python .\deploy_remote.py
```

### Required environment variables

- `DEPLOY_SERVER_IP`
- `DEPLOY_PASSWORD`

Optional:

- `DEPLOY_SERVER_USER`
- `DEPLOY_REMOTE_PATH`
- `DEPLOY_MYSQL_ROOT_PASSWORD`
- `DEPLOY_MYSQL_ALLOWED_HOST`
- `DEPLOY_MYSQL_ALLOWED_CIDR`

## Screenshots

Place screenshots under `docs/images/` and keep these names:

- `dashboard.png`
- `remote-desktop.png`
- `client-ui.png`

Then README will render:

![Dashboard](docs/images/dashboard.png)
![Remote Desktop](docs/images/remote-desktop.png)
![Client UI](docs/images/client-ui.png)

## Security Notes

- Do not commit real server IPs, passwords, or internal network topology
- Use environment variables for deployment secrets
- Rotate credentials before publishing public builds

## Roadmap

- Better RBAC and audit trail
- More robust backup retention policies
- Improved remote control UX
- Cross-platform client expansion
