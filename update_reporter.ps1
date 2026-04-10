$path = "D:\DEV\upfile\AutoFileBackup\BkSystemReporter.cs"
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# 1. Add Events
$patternEvents = 'public event Action<BackupJob>\? OnStartRequested;'
$replacementEvents = @"
public event Action<BackupJob>? OnStartRequested;
        public event Action<string>? OnLog;
        public event Action<string>? OnError;
"@
$content = [System.Text.RegularExpressions.Regex]::Replace($content, $patternEvents, $replacementEvents)

# 2. Replace Debug.WriteLine with OnLog/OnError
# Success Logs
$content = $content.Replace('System.Diagnostics.Debug.WriteLine("Connected to BKSystem Server.");', 'OnLog?.Invoke("Connected to BKSystem Server.");')
$content = $content.Replace('System.Diagnostics.Debug.WriteLine($"Connected to BKSystem Server.");', 'OnLog?.Invoke("Connected to BKSystem Server.");')

# Error Logs
$content = $content.Replace('System.Diagnostics.Debug.WriteLine($"SignalR Connection Error: {ex.Message}");', 'OnError?.Invoke($"SignalR Connection Error: {ex.Message}");')
$content = $content.Replace('System.Diagnostics.Debug.WriteLine($"RegisterAgent failed: {ex.Message}");', 'OnError?.Invoke($"RegisterAgent failed: {ex.Message}");')
$content = $content.Replace('System.Diagnostics.Debug.WriteLine($"SignalR Report Error: {ex.Message}");', 'OnError?.Invoke($"SignalR Report Error: {ex.Message}");')

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "BkSystemReporter.cs updated."
