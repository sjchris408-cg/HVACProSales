# Android Logcat Crash Log Checker
# Run this while the app crashes to see the error logs

$adb = "C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"

Write-Host "Clearing old logs..." -ForegroundColor Yellow
& $adb logcat -c

Write-Host ""
Write-Host "Starting log capture..." -ForegroundColor Green
Write-Host "Launch the app now, then press Ctrl+C to stop after it crashes" -ForegroundColor Cyan
Write-Host ""

# Filter for Unity, Android, ARCore, and crash logs
& $adb logcat -v time | Select-String -Pattern "Unity|AndroidRuntime|FATAL|ARCore|HVAC|HVACproSales|crash|exception|error" -CaseSensitive:$false

