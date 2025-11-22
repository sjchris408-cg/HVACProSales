@echo off
echo ============================================
echo Full Android Logcat Capture
echo ============================================
echo.
echo This will save ALL Android logs to full_logcat.txt
echo.
echo Steps:
echo 1. Launch the app on your tablet
echo 2. Let it crash or run normally
echo 3. Press Ctrl+C to stop logging
echo.
echo Starting log capture...
echo.

REM Clear old logs first
"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -c

REM Capture all logs to file
"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -v time > full_logcat.txt

echo.
echo Logs saved to full_logcat.txt
echo.

