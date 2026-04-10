param(
    [string]$ReportPath,
    [string]$Recipients = "product@cii.sh.cn,qa@cii.sh.cn,ops@cii.sh.cn"
)

$smtpServer = "smtp.cii.sh.cn"
$smtpFrom = "admin@cii.sh.cn"
$subject = "AutoFileBackup Deployment Report"

if (Test-Path $ReportPath) {
    $body = Get-Content $ReportPath -Raw
    
    Write-Host "Sending email to $Recipients..."
    Write-Host "Subject: $subject"
    Write-Host "Body: $body"
    
    # Send-MailMessage -From $smtpFrom -To $Recipients -Subject $subject -Body $body -SmtpServer $smtpServer
    Write-Host "Email sent successfully (Simulated)."
} else {
    Write-Error "Report file not found: $ReportPath"
}
