Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Android Device Connection Check" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "1. Restarting ADB server..." -ForegroundColor Yellow
& "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" kill-server
Start-Sleep -Seconds 1
& "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" start-server
Start-Sleep -Seconds 2

Write-Host ""
Write-Host "2. Checking for connected devices..." -ForegroundColor Yellow
$devices = & "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" devices
Write-Host $devices

Write-Host ""
Write-Host "3. Getting device details (if connected)..." -ForegroundColor Yellow
$deviceList = & "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" devices | Select-Object -Skip 1
if ($deviceList -match "device$") {
    Write-Host "Device found! Getting info..." -ForegroundColor Green
    & "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" shell getprop ro.product.model
    & "C:\Users\Sjchr\AppData\Local\Android\Sdk\platform-tools\adb.exe" shell getprop ro.build.version.release
} else {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "NO DEVICE DETECTED" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please check:" -ForegroundColor Yellow
    Write-Host "  1. Device is connected via USB" -ForegroundColor White
    Write-Host "  2. USB mode is set to 'File Transfer' or 'MTP' (not PTP)" -ForegroundColor White
    Write-Host "  3. USB Debugging is ENABLED (Settings > Developer Options)" -ForegroundColor White
    Write-Host "  4. You've allowed USB debugging authorization on your device" -ForegroundColor White
    Write-Host "  5. Try a different USB port or cable" -ForegroundColor White
}

Write-Host ""

