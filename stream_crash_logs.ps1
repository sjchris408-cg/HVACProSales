# Stream crash logs in real-time
$adb = "C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"

Write-Host "Clearing old logs..." -ForegroundColor Yellow
& $adb logcat -c

Write-Host ""
Write-Host "===============================================" -ForegroundColor Cyan
Write-Host "STREAMING LOGS - Launch app on tablet NOW" -ForegroundColor Green
Write-Host "===============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Watching for Unity, ARCore, and crash messages..." -ForegroundColor Yellow
Write-Host "After app crashes, press Ctrl+C to stop" -ForegroundColor Yellow
Write-Host ""

# Stream logs and filter for important messages
& $adb logcat -v time | Where-Object { 
    $_ -match "Unity|ARCore|FATAL|AndroidRuntime|HVAC|crash|exception|error" -CaseSensitive:$false 
}

