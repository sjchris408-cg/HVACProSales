# Capture Unity console logs from Android device
# Run this WHILE your app is running on the tablet

$adbPath = "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe"

Write-Host "Capturing Unity console logs..." -ForegroundColor Green
Write-Host "Make sure your app is running on the tablet, then press any key to start..." -ForegroundColor Yellow
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# Clear old logs
& $adbPath logcat -c

Write-Host ""
Write-Host "Starting log capture. Look for Unity and AR messages..." -ForegroundColor Cyan
Write-Host "Press Ctrl+C to stop" -ForegroundColor Yellow
Write-Host ""

# Capture Unity logs (Unity:V for verbose, Unity:E for errors)
& $adbPath logcat -s Unity:V Unity:E "Unity:*" | Select-String -Pattern "ARDebugLogger|AR|Camera|Background|rendering|texture|Error|Exception|Warning" -Context 1,1

