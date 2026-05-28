using System.IO.Compression;
using Renci.SshNet;

static void Require(string label, string value)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"{label} is required");
    }
}

static string GetArg(string[] args, string name, string fallback = "")
{
    var key = $"--{name}";
    for (var i = 0; i < args.Length; i++)
    {
        if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            return args[i + 1];
        }
    }
    return fallback;
}

var argsList = Environment.GetCommandLineArgs();
var host = GetArg(argsList, "host", "192.168.2.128");
var user = GetArg(argsList, "user", "debian");
var password = GetArg(argsList, "password");
var zipPath = GetArg(argsList, "zip");
var srcDir = GetArg(argsList, "src", Path.GetFullPath(Path.Combine("out", "server")));
var service = GetArg(argsList, "service", "ciisysbktool");
var remoteDir = GetArg(argsList, "dir", "/opt/ciisysbktool/server");
var tempZip = "";

Require("password", password);
if (string.IsNullOrWhiteSpace(zipPath))
{
    if (!Directory.Exists(srcDir)) throw new DirectoryNotFoundException($"Source dir not found: {srcDir}");
    var tempDir = Path.Combine(Path.GetTempPath(), "ciisysbktool_deploy", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tempDir);
    tempZip = Path.Combine(tempDir, "server.zip");
    ZipFile.CreateFromDirectory(srcDir, tempZip, CompressionLevel.Fastest, false);
    zipPath = tempZip;
}
else
{
    if (!File.Exists(zipPath)) throw new FileNotFoundException("Zip file not found", zipPath);
}

var remoteZip = "/tmp/ciisysbktool_release.zip";
var deployScript = $@"
#!/usr/bin/env bash
set -euo pipefail
SUDO_PASS=""{password.Replace("\"", "\\\"")}""
sudo_run() {{ printf ""%s\n"" ""$SUDO_PASS"" | sudo -S -p """" ""$@""; }}
echo '== systemd services (filter: cii/bk/backup) =='
if command -v systemctl >/dev/null 2>&1; then
  systemctl list-units --type=service --state=running | grep -Ei 'cii|bk|backup' || true
fi
SERVICE_NAME=""{service}""
if [ ""$SERVICE_NAME"" = ""auto"" ] && command -v systemctl >/dev/null 2>&1; then
  if [ -f /etc/systemd/system/dpkg-db-backup.service ] && sudo_run grep -qi 'AutoFileSystem Server' /etc/systemd/system/dpkg-db-backup.service; then
    sudo_run systemctl disable dpkg-db-backup.service || true
    sudo_run rm -f /etc/systemd/system/dpkg-db-backup.service
    sudo_run systemctl daemon-reload
  fi
  SERVICE_NAME=$(systemctl list-unit-files | awk '/autofilebackup/ {{print $1; exit}}')
  if [ -z ""$SERVICE_NAME"" ]; then
    SERVICE_NAME=$(systemctl list-unit-files | awk '/ciisysbktool/ {{print $1; exit}}')
  fi
  SERVICE_NAME=${{SERVICE_NAME%.service}}
fi
if [ -z ""$SERVICE_NAME"" ]; then
  SERVICE_NAME=""ciisysbktool""
fi
ORIG_SERVICE=""$SERVICE_NAME""
if command -v systemctl >/dev/null 2>&1; then
  STATUS=$(systemctl is-enabled $SERVICE_NAME.service 2>/dev/null || true)
  if echo ""$STATUS"" | grep -qi masked; then
    SERVICE_NAME=""ciisysbktool""
  fi
fi
echo ""== target service: $SERVICE_NAME ==""
if ! command -v unzip >/dev/null 2>&1; then
  sudo_run apt-get update
  sudo_run apt-get install -y unzip
fi
DOTNET_PATH=$(command -v dotnet || true)
if [ -z ""$DOTNET_PATH"" ]; then
  for p in /usr/share/dotnet/dotnet /usr/local/bin/dotnet /home/{user}/.dotnet/dotnet /opt/dotnet/dotnet; do
    if [ -x ""$p"" ]; then
      DOTNET_PATH=$p
      break
    fi
  done
fi
if command -v systemctl >/dev/null 2>&1; then
  sudo_run systemctl stop ${{ORIG_SERVICE}}.service || true
  if [ ""$SERVICE_NAME"" != ""$ORIG_SERVICE"" ]; then
    sudo_run systemctl stop ${{SERVICE_NAME}}.service || true
  fi
fi
sudo_run mkdir -p {remoteDir}
if [ -f {remoteZip} ]; then
  sudo_run unzip -oq {remoteZip} -d {remoteDir} || true
fi
if [ ! -f {remoteDir}/AutoFileSystem.Server.dll ]; then
  echo 'server dll missing after unzip'
  if [ ! -f {remoteDir}/AutoFileSystem.Server ]; then
    exit 1
  fi
fi
sudo_run chown -R {user}:{user} {remoteDir}
EXEC_START=""""
if [ -n ""$DOTNET_PATH"" ] && [ -f {remoteDir}/AutoFileSystem.Server.dll ]; then
  EXEC_START=""$DOTNET_PATH {remoteDir}/AutoFileSystem.Server.dll""
fi
if [ -z ""$EXEC_START"" ] && [ -f {remoteDir}/AutoFileSystem.Server ]; then
  sudo_run chmod +x {remoteDir}/AutoFileSystem.Server
  EXEC_START=""{remoteDir}/AutoFileSystem.Server""
fi
if [ -z ""$EXEC_START"" ]; then
  echo 'runtime not available'
  exit 1
fi
EXEC_ARGS=""--urls http://0.0.0.0:35001""
if command -v systemctl >/dev/null 2>&1; then
  sudo_run systemctl unmask ${{SERVICE_NAME}}.service || true
  if [ -L /etc/systemd/system/${{SERVICE_NAME}}.service ]; then
    sudo_run rm -f /etc/systemd/system/${{SERVICE_NAME}}.service
  fi
  echo ""== exec start resolved: $EXEC_START $EXEC_ARGS =""
  cat <<UNIT > /tmp/${{SERVICE_NAME}}.service
[Unit]
Description=AutoFileSystem Server
After=network.target

[Service]
WorkingDirectory={remoteDir}
ExecStart=${{EXEC_START}} ${{EXEC_ARGS}}
Restart=always
RestartSec=5
User={user}
Environment=ASPNETCORE_URLS=http://0.0.0.0:35001
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
Environment=DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

[Install]
WantedBy=multi-user.target
UNIT
  cat /tmp/${{SERVICE_NAME}}.service
  sudo_run mv /tmp/${{SERVICE_NAME}}.service /etc/systemd/system/${{SERVICE_NAME}}.service
  sudo_run chown root:root /etc/systemd/system/${{SERVICE_NAME}}.service
  sudo_run systemctl daemon-reload
  if ! sudo_run systemctl enable ${{SERVICE_NAME}}.service; then
    sudo_run systemctl unmask ${{SERVICE_NAME}}.service || true
    sudo_run systemctl enable ${{SERVICE_NAME}}.service
  fi
  sudo_run systemctl restart ${{SERVICE_NAME}}.service
  echo '== systemd show =='
  sudo_run systemctl show ${{SERVICE_NAME}}.service -p FragmentPath -p ExecStart -p WorkingDirectory -p ActiveState -p SubState || true
  sudo_run systemctl is-enabled ${{SERVICE_NAME}}.service || true
  sudo_run ls -l /etc/systemd/system/${{SERVICE_NAME}}.service || true
  sudo_run systemctl status ${{SERVICE_NAME}}.service --no-pager || true
  sudo_run journalctl -u ${{SERVICE_NAME}}.service -n 50 --no-pager || true
fi
echo '== deployed version =='
sudo_run cat {remoteDir}/version.txt || true
sleep 2
echo '== port 35001 listeners =='
LISTENERS=$(sudo_run ss -ltnp | grep ':35001' || true)
if [ -z ""$LISTENERS"" ]; then
  echo 'no listeners on 35001'
else
  echo ""$LISTENERS""
fi
PID=$(sudo_run ss -ltnp | awk '/:35001/ && /pid=/ {{match($0,/pid=([0-9]+)/,a); print a[1]}}' | head -n 1)
if [ -n ""$PID"" ]; then
  echo ""found pid on 35001: $PID""
  sudo_run ps -p $PID -o pid,cmd || true
  sudo_run readlink -f /proc/$PID/cwd || true
  CMDLINE=$(sudo_run cat /proc/$PID/cmdline 2>/dev/null | tr '\0' ' ')
  if echo ""$CMDLINE"" | grep -qi 'AutoFileSystem.Server.dll'; then
    echo 'running AutoFileSystem.Server on 35001'
  fi
fi
echo '== home page title =='
curl -s http://127.0.0.1:35001/ | head -n 5 || true
curl -s http://127.0.0.1:35001/health || true
echo '== port 5000 listeners =='
LISTENERS_5000=$(sudo_run ss -ltnp | grep ':5000' || true)
if [ -z ""$LISTENERS_5000"" ]; then
  echo 'no listeners on 5000'
else
  echo ""$LISTENERS_5000""
fi
echo '== port 5000 health =='
curl -s http://127.0.0.1:5000/ | head -n 5 || true
curl -s http://127.0.0.1:5000/health || true
";

var connectionInfo = new ConnectionInfo(host, user, new PasswordAuthenticationMethod(user, password))
{
    Timeout = TimeSpan.FromSeconds(30)
};

using (var ssh = new SshClient(connectionInfo))
using (var sftp = new SftpClient(connectionInfo))
{
    ssh.Connect();
    sftp.Connect();

    if (!string.IsNullOrWhiteSpace(zipPath))
    {
        using (var fs = File.OpenRead(zipPath))
        {
            sftp.UploadFile(fs, remoteZip, true);
        }
    }

    var scriptPath = "/tmp/ciisysbk_deploy.sh";
    var scriptBytes = System.Text.Encoding.UTF8.GetBytes(deployScript.Replace("\r\n", "\n"));
    using (var ms = new MemoryStream(scriptBytes))
    {
        sftp.UploadFile(ms, scriptPath, true);
    }
    var chmod = ssh.CreateCommand($"chmod +x {scriptPath}");
    chmod.Execute();
    var cmd = ssh.CreateCommand($"/bin/bash -lc '{scriptPath}'");
    cmd.CommandTimeout = TimeSpan.FromMinutes(10);
    Console.WriteLine("running remote deploy script");
    try
    {
        var output = cmd.Execute();
        Console.WriteLine($"output-length: {output.Length}");
        if (output.Length > 0) Console.WriteLine(output);
        if (!string.IsNullOrWhiteSpace(cmd.Error))
        {
            Console.Error.WriteLine($"error-length: {cmd.Error.Length}");
            Console.Error.WriteLine(cmd.Error);
        }
        Console.WriteLine($"exit-status: {cmd.ExitStatus}");
        Console.WriteLine("remote deploy script finished");
        if (cmd.ExitStatus != 0)
        {
            Environment.Exit(cmd.ExitStatus);
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex);
        Environment.Exit(1);
    }

    sftp.Disconnect();
    ssh.Disconnect();
}
