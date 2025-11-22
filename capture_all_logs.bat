@echo off
echo ============================================
echo Android Log Capture (All Logs)
echo ============================================
echo.
echo This will save ALL logs to crash_logs.txt
echo Launch the app on your tablet, let it crash, then press Ctrl+C
echo.

"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -c

"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -v time > crash_logs.txt

echo.
echo Logs saved to crash_logs.txt
echo.

