# Full Android Logcat Capture Script
$adb = "C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"

Write-Host "================================================" -ForegroundColor Cyan
Write-Host "Full Android Logcat Capture" -ForegroundColor Green
Write-Host "================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "This will save ALL Android logs to full_logcat.txt" -ForegroundColor Yellow
Write-Host ""
Write-Host "Steps:" -ForegroundColor White
Write-Host "1. Launch the app on your tablet" -ForegroundColor Cyan
Write-Host "2. Let it crash or run normally" -ForegroundColor Cyan
Write-Host "3. Press Ctrl+C to stop logging" -ForegroundColor Cyan
Write-Host ""

Write-Host "Clearing old logs..." -ForegroundColor Yellow
& $adb logcat -c

Write-Host "Starting log capture to full_logcat.txt..." -ForegroundColor Green
Write-Host "Launch your app now!" -ForegroundColor Yellow
Write-Host ""

# Capture all logs with timestamps to file
& $adb logcat -v time | Tee-Object -FilePath "full_logcat.txt"

Write-Host ""
Write-Host "Logs saved to full_logcat.txt" -ForegroundColor Green

