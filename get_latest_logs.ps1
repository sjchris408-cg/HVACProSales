# Get latest Android logs filtered for Unity/AR/errors
$adb = "C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"

Write-Host "Getting latest logs..." -ForegroundColor Green
Write-Host ""

# Get last 200 lines filtered for important messages
$logs = & $adb logcat -d -v time | Select-String -Pattern "Unity|ARCore|ARSession|AndroidRuntime|FATAL|exception|error|HVAC|Camera|AR" -CaseSensitive:$false | Select-Object -Last 200

if ($logs) {
    Write-Host "=== Latest Logs ===" -ForegroundColor Cyan
    $logs | ForEach-Object { Write-Host $_ }
    Write-Host ""
    Write-Host "=== End of Logs ===" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Copy the text above and paste it to share with me." -ForegroundColor Yellow
} else {
    Write-Host "No matching logs found." -ForegroundColor Yellow
}

