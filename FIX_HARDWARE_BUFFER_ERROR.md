# Fix Hardware Buffer Error (-12)

## Problem
The app shows a blue screen because ARCore is failing to get the hardware buffer with error code `-12`:
```
Unity-ARCore Failed to get the hardware buffer. ArFrame_getHardwareBuffer returned an error: '-12'. The texture buffer handle is null.
```

## Root Cause
ARCore uses different texture update modes based on the graphics API:
- **Vulkan**: Uses `HardwareBufferVulkan` mode (hardware buffers)
- **OpenGLES3**: Uses `DefaultOpenGLES` mode (standard textures, created before session resume)

The error `-12` indicates hardware buffer allocation is failing, likely due to:
1. Device incompatibility with Vulkan hardware buffers
2. Graphics API configuration issues
3. Graphics multi-threading conflicts

## Solution: Force OpenGLES3 Only

Since Vulkan with hardware buffers is failing, we need to force Unity to use OpenGLES3 only:

### Steps in Unity Editor:

1. **Open Player Settings:**
   - Go to `Edit > Project Settings`
   - Select `Player` in the left panel
   - Click the `Android` tab

2. **Configure Graphics APIs:**
   - Under `Other Settings > Rendering`, find the **Graphics APIs** section
   - **UNCHECK** `Auto Graphics API`
   - In the list, ensure **ONLY** `OpenGLES3` is present
   - **REMOVE** `Vulkan` if it's in the list (click the `-` button next to it)
   - The list should show only:
     ```
     - OpenGLES3
     ```
   - If OpenGLES3 is not in the list, click the `+` button and add it

3. **Save and Rebuild:**
   - Save the project (`Ctrl+S` or `File > Save`)
   - Build the APK again (`File > Build Settings > Build`)

### Why This Should Work

ARCore's OpenGLES3 implementation:
- Creates textures **before** the AR session resumes
- Uses standard texture operations instead of hardware buffers
- Is more compatible across different Android devices
- Works better with URP (Universal Render Pipeline)

### Enhanced Debug Logging

The `ARDebugLogger` script has been updated to provide more detailed diagnostics:

1. **Graphics Device Info**: Logs which graphics API is actually being used
2. **ARSession State**: Monitors AR session state changes (None, Ready, SessionInitializing, SessionTracking, etc.)
3. **Texture Details**: Logs texture count, names, and sizes from ARCore frames
4. **Frame-by-Frame Tracking**: Detailed logging for first 10 frames, then periodic updates

### What to Look For in Logs

After rebuilding with OpenGLES3 only, check the logcat output for:

1. **Graphics Device**: Should show `OpenGLES3` (not Vulkan)
   ```
   [ARDebugLogger] Graphics Device: OpenGLES3, MultiThreaded: True/False, Device Name: ...
   ```

2. **ARSession State Progression**: Should transition through states:
   ```
   [ARDebugLogger] Initial ARSession state: None
   [ARDebugLogger] ARSession state changed: None -> Ready
   [ARDebugLogger] ARSession state changed: Ready -> SessionInitializing
   [ARDebugLogger] ARSession state changed: SessionInitializing -> SessionTracking
   ```

3. **Texture Reception**: Should show textures being received:
   ```
   [ARDebugLogger] Frame 1 received: textures=1, firstTextureName=..., firstTextureSize=1920x1080
   ```

4. **No More Hardware Buffer Errors**: The `-12` error should disappear

### Alternative: If OpenGLES3 Also Fails

If OpenGLES3 doesn't work either, try:

1. **Disable Graphics Multi-Threading:**
   - In `Edit > Project Settings > Player > Android > Other Settings > Rendering`
   - Set `Multithreaded Rendering` to `Disabled`
   - Rebuild and test

2. **Check Device ARCore Compatibility:**
   - Verify your tablet is on the [ARCore supported devices list](https://developers.google.com/ar/devices)
   - Update "Google Play Services for AR" on your device via Play Store

3. **Test Camera Permissions:**
   - Ensure camera permission is granted in Android Settings
   - Try uninstalling and reinstalling the app to trigger permission dialog

## Next Steps

1. ✅ Enhanced debug logger with ARSession monitoring
2. ⏳ Force OpenGLES3 only in Player Settings
3. ⏳ Rebuild APK
4. ⏳ Test on device and capture new logcat output
5. ⏳ Verify ARSession reaches `SessionTracking` state
6. ⏳ Confirm camera feed renders (no more blue screen)

