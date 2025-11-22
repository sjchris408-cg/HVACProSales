# Script to capture ARDebugLogger Unity console logs from Android device
# Run this while your app is running on the tablet

Write-Host "Capturing Unity/AR logs from Android device..." -ForegroundColor Green
Write-Host "Press Ctrl+C to stop" -ForegroundColor Yellow
Write-Host ""

# Try to find ADB in common locations
$adbPaths = @(
    "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe",
    "$env:ProgramFiles\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe",
    "C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe"
)

$adbPath = $null
foreach ($path in $adbPaths) {
    if (Test-Path $path) {
        $adbPath = $path
        break
    }
}

if ($null -eq $adbPath) {
    # Try to find ADB in PATH
    try {
        $adbPath = (Get-Command adb -ErrorAction Stop).Source
    } catch {
        Write-Host "ERROR: Could not find ADB. Please install Android SDK Platform Tools." -ForegroundColor Red
        Write-Host "Download from: https://developer.android.com/studio/releases/platform-tools" -ForegroundColor Yellow
        exit 1
    }
}

Write-Host "Using ADB: $adbPath" -ForegroundColor Cyan
Write-Host ""

# Clear old logs
& $adbPath logcat -c

Write-Host "Starting log capture. Look for [ARDebugLogger] messages..." -ForegroundColor Green
Write-Host ""

# Capture logs and filter for Unity and AR-related messages
& $adbPath logcat -s Unity:* ARCore:* "Unity:ARDebugLogger" | Select-String -Pattern "ARDebugLogger|AR|Camera|Background|rendering|texture" -Context 0,2

