$path = "D:\DEV\upfile\AutoFileBackup\MainWindow.xaml.cs"
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

$target = '_backupService.SetReporter(_reporter);'
$insertion = @"
            _backupService.SetReporter(_reporter);
            _reporter.OnLog += Log;
            _reporter.OnError += Error;
"@

if ($content.Contains($target)) {
    $content = $content.Replace($target, $insertion)
    [System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
    Write-Host "MainWindow.xaml.cs updated."
} else {
    Write-Warning "Target string not found in MainWindow.xaml.cs"
}
