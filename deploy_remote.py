print("Script loaded.")
import paramiko
import os
import sys
print("Imports done.")

# Configuration
HOST = os.environ.get("DEPLOY_HOST", "")
PORT = 22
USERNAME = os.environ.get("DEPLOY_USER", "debian")
PASSWORD = os.environ.get("DEPLOY_PASSWORD", "")
# LOCAL_DIR = r"Deploy\Server"
LOCAL_DIR = os.path.join(os.getcwd(), "Deploy", "Server")
REMOTE_TEMP_DIR = "/tmp/deployment"
APP_DIR = "/home/debian/autofilesystem"
SKIP_DEPLOY_SCRIPT = os.environ.get("SKIP_DEPLOY_SCRIPT", "0") == "1"

def create_remote_dir(sftp, remote_path):
    dirs = remote_path.split('/')
    path = ""
    for directory in dirs:
        if not directory: continue
        path += "/" + directory
        try:
            sftp.stat(path)
        except IOError:
            sftp.mkdir(path)

def upload_dir(sftp, local_dir, remote_dir):
    if not os.path.exists(local_dir):
        print(f"Error: Local directory '{local_dir}' does not exist.")
        return

    # Create remote root if needed
    create_remote_dir(sftp, remote_dir)

    for root, dirs, files in os.walk(local_dir):
        rel_path = os.path.relpath(root, local_dir).replace("\\", "/")
        if rel_path == ".": rel_path = ""
        
        remote_path = remote_dir
        if rel_path:
            remote_path = f"{remote_dir}/{rel_path}"
        
        # Create directories
        for d in dirs:
            create_remote_dir(sftp, f"{remote_path}/{d}")

        # Upload files
        for f in files:
            local_file = os.path.join(root, f)
            remote_file = f"{remote_path}/{f}"
            print(f"Uploading {f}...")
            sftp.put(local_file, remote_file)

def main():
    if not HOST:
        print("Error: DEPLOY_HOST is required.")
        sys.exit(1)
    if not PASSWORD:
        print("Error: DEPLOY_PASSWORD is required.")
        sys.exit(1)

    print(f"Connecting to {HOST}...")
    try:
        ssh = paramiko.SSHClient()
        ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
        ssh.connect(HOST, PORT, USERNAME, PASSWORD)
        
        sftp = ssh.open_sftp()
        
        # 1. Clean Remote Temp
        print("Cleaning remote temp directory...")
        ssh.exec_command(f"rm -rf {REMOTE_TEMP_DIR}")
        
        # 2. Upload Files
        print("Uploading deployment files...")
        upload_dir(sftp, LOCAL_DIR, REMOTE_TEMP_DIR)
        
        sftp.close()

        stdin, stdout, stderr = ssh.exec_command(f"ls -la {REMOTE_TEMP_DIR} | head -n 20")
        for line in stdout:
            print(line.strip())
        for line in stderr:
            print(line.strip())
        
        if not SKIP_DEPLOY_SCRIPT:
            print("Executing deployment script (with sudo)...")
            cmd = (
                f"sed -i 's/\\r$//' {REMOTE_TEMP_DIR}/deploy.sh && "
                f"if command -v sudo >/dev/null 2>&1; then "
                f"sudo -S -p '' bash {REMOTE_TEMP_DIR}/deploy.sh; "
                f"else echo '{PASSWORD}' | su -c 'bash {REMOTE_TEMP_DIR}/deploy.sh'; fi"
            )
            stdin, stdout, stderr = ssh.exec_command(cmd, get_pty=True)
            stdin.write(PASSWORD + "\n")
            stdin.flush()
            for line in stdout:
                print(line.strip())
            for line in stderr:
                print(line.strip())
            exit_status = stdout.channel.recv_exit_status()
            if exit_status == 0:
                print("Deployment completed successfully.")
            else:
                print(f"Deployment failed with exit code {exit_status}.")
        else:
            print("Skipping deploy.sh execution (SKIP_DEPLOY_SCRIPT=1).")

        print("Syncing files and restarting service...")
        post_cmd = (
            f"if command -v sudo >/dev/null 2>&1; then "
            f"echo '{PASSWORD}' | sudo -S /usr/sbin/ufw allow 35000/tcp; "
            f"echo '{PASSWORD}' | sudo -S rsync -a --delete {REMOTE_TEMP_DIR}/ {APP_DIR}/; "
            f"echo '{PASSWORD}' | sudo -S chmod +x {APP_DIR}/AutoFileSystem.Server; "
            f"echo '{PASSWORD}' | sudo -S systemctl restart autofilebackup; "
            f"else echo '{PASSWORD}' | su -c '/usr/sbin/ufw allow 35000/tcp && rsync -a --delete {REMOTE_TEMP_DIR}/ {APP_DIR}/ && chmod +x {APP_DIR}/AutoFileSystem.Server && systemctl restart autofilebackup'; fi"
        )
        stdin, stdout, stderr = ssh.exec_command(post_cmd, get_pty=True)
        stdin.write(PASSWORD + "\n")
        stdin.flush()
        for line in stdout:
            print(line.strip())
        for line in stderr:
            print(line.strip())
            
        ssh.close()
        
    except Exception as e:
        print(f"Deployment failed: {e}")
        sys.exit(1)

if __name__ == "__main__":
    main()
