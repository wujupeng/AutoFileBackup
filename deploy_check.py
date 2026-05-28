import paramiko, sys, os, io

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', line_buffering=True)
sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', line_buffering=True)

try:
    ssh = paramiko.SSHClient()
    ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    ssh.connect('192.168.2.80', username='debian', password='9090', timeout=15, look_for_keys=False, allow_agent=False, banner_timeout=30)
    sys.stderr.write("CONNECTED\n")
    sys.stderr.flush()
    
    chan = ssh.get_transport().open_session()
    chan.exec_command('ls -la /home/debian/autofilesystem/')
    chan.settimeout(10)
    out = b''
    while True:
        try:
            chunk = chan.recv(4096)
            if not chunk:
                break
            out += chunk
        except:
            break
    rc = chan.recv_exit_status()
    sys.stderr.write(f"RC={rc}\n")
    sys.stderr.write(out.decode('utf-8', errors='replace'))
    sys.stderr.flush()
    
    ssh.close()
except Exception as e:
    sys.stderr.write(f"ERROR: {type(e).__name__}: {e}\n")
    sys.stderr.flush()
