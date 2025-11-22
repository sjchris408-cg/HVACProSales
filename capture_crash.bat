@echo off
echo ============================================
echo Android Crash Log Capture
echo ============================================
echo.
echo Clearing old logs...
"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -c

echo.
echo Waiting for crash logs...
echo Launch the app on your tablet NOW, then let it crash.
echo Press Ctrl+C to stop after the crash.
echo.
echo Filtering for Unity, Android Runtime, ARCore, and crash errors...
echo.

"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -v time *:E Unity:D AndroidRuntime:E ARCore:E HVAC:D

