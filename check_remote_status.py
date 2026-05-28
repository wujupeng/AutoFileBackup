import paramiko
import os
import sys

HOST = os.environ.get("DEPLOY_HOST", "")
PORT = 22
USERNAME = os.environ.get("DEPLOY_USER", "debian")
PASSWORD = os.environ.get("DEPLOY_PASSWORD", "")
MYSQL_PASSWORD = os.environ.get("DEPLOY_MYSQL_ROOT_PASSWORD", "")
MYSQL_ALLOWED_CIDR = os.environ.get("DEPLOY_MYSQL_ALLOWED_CIDR", "10.0.0.0/24")

def main():
    if not HOST:
        print("Error: DEPLOY_HOST is required.")
        sys.exit(1)
    if not PASSWORD:
        print("Error: DEPLOY_PASSWORD is required.")
        sys.exit(1)
    if not MYSQL_PASSWORD:
        print("Error: DEPLOY_MYSQL_ROOT_PASSWORD is required.")
        sys.exit(1)

    print(f"Checking status on {HOST}...")
    try:
        ssh = paramiko.SSHClient()
        ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
        ssh.connect(HOST, PORT, USERNAME, PASSWORD)
        
        cmds = [
            "systemctl status autofilebackup --no-pager",
            "curl -v http://localhost:35001/health",
            "ss -ltnp | grep 35001 || true",
            "curl -s -o /dev/null -w \"%{http_code}\\n\" http://127.0.0.1:35001/ || true",
            "ls -la /tmp/deployment/AutoFileSystem.Server 2>/dev/null || true",
            "ls -la /tmp/deployment/AutoFileSystem.Server.dll 2>/dev/null || true",
            "ls -la /home/debian/autofilesystem/AutoFileSystem.Server",
            "ls -la /home/debian/autofilesystem/AutoFileSystem.Server.dll",
            "curl -s http://localhost:35001/history | grep -i \"Backup History\" -m 1 || true",
            "grep -a -i -m 1 \"Backup History\" /home/debian/autofilesystem/AutoFileSystem.Server.dll || true",
            "curl -s http://localhost:35001/ | grep -i History -m 1 || true",
            f"bash -lc \"command -v ufw >/dev/null 2>&1 && ufw status verbose || (apt-get update && apt-get install -y ufw && ufw allow 22/tcp && ufw allow 35001/tcp && ufw allow from {MYSQL_ALLOWED_CIDR} to any port 3306 proto tcp && ufw --force enable && ufw status verbose)\"",
            "/usr/local/mysql/bin/mysql --version",
            f"/usr/local/mysql/bin/mysql -uroot -p\"{MYSQL_PASSWORD}\" --socket=/var/lib/mysql/mysql.sock -e \"SELECT USER(), CURRENT_USER(), @@hostname;\"",
            f"/usr/local/mysql/bin/mysql -uroot -p\"{MYSQL_PASSWORD}\" --socket=/var/lib/mysql/mysql.sock -e \"SELECT User, Host FROM mysql.user WHERE User=CHAR(114,111,111,116);\"",
            "ls -la /usr/local | head -n 20",
            "ls -la /usr/local/mysql/bin 2>/dev/null | head -n 20",
            "ls -la /tmp/mysql-8.4.8-linux-glibc2.28-x86_64.tar.xz 2>/dev/null",
            "ls -la /usr/lib/x86_64-linux-gnu/libaio* 2>/dev/null",
            "ls -la /var/lib/mysql | head -n 50",
            "ls -la /var/lib/mysql/.mysql84_initialized 2>/dev/null",
            "ls -la /var/lib/mysql_bak_* 2>/dev/null | head -n 5",
            "ls -la /var/lib | grep mysql_bak | tail -n 5",
            "systemctl status mysql --no-pager"
        ]
        
        for cmd in cmds:
            print(f"--- Executing: {cmd} ---")
            remote_cmd = (
                f"if command -v sudo >/dev/null 2>&1; then "
                f"echo '{PASSWORD}' | sudo -S {cmd}; "
                f"else echo '{PASSWORD}' | su -c '{cmd}'; fi"
            )
            stdin, stdout, stderr = ssh.exec_command(remote_cmd)
            print(stdout.read().decode())
            print(stderr.read().decode())
            
        ssh.close()
    except Exception as e:
        print(f"Error: {e}")

if __name__ == "__main__":
    main()
