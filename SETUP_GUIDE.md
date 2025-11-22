# HVAC Sales AR App - Setup Guide

## ✅ What's Been Built

### 1. Core Systems
- ✅ **AppManager** - Scene navigation, AR detection, app state
- ✅ **UserSession** - Login persistence
- ✅ **CityConfig** - Salt Lake City, Denver, Boise climate data
- ✅ **EquipmentDatabase** - Furnaces, coils, humidifiers with dimensions
- ✅ **ManualJCalculator** - Full ACCA Manual J heat load calculations

### 2. AR Scanning (NEW!)
- ✅ **ARAutoScanner** - Automatic wall detection with real-time measurements
- ✅ **ARScannerUI** - Live measurements, detection feed, scan controls
- ✅ Automatic dimension calculation (length, height, area, volume)
- ⚠️ Window/Door detection (framework ready, needs ML/depth integration)

### 3. Scenes
- ✅ 01_Login.unity
- ✅ 02_CitySelect.unity
- ✅ 03_Dashboard.unity
- ✅ 04_ARRoomScan.unity (needs UI setup)
- ✅ 05_AREquipmentPlace.unity

### 4. AR Packages
- ✅ AR Foundation 6.2.1
- ✅ ARCore XR Plugin (Android)
- ✅ ARKit XR Plugin (iOS)
- ✅ ARCore enabled for Android platform

---

## 🎯 Next Steps - Setup the AR Room Scan Scene

### Step 1: Open the AR Room Scan Scene

1. In Unity, double-click `Assets/_Project/Scenes/04_ARRoomScan.unity`
2. This will load the scene (currently empty)

### Step 2: Setup AR Foundation Components

**Create AR Session Origin:**

1. Right-click in Hierarchy → **XR → AR Session Origin**
2. This creates the core AR system
3. The AR Session Origin should have:
   - AR Session component
   - AR Camera (replaces Main Camera)

**Add AR Plane Manager:**

1. Select "AR Session Origin" in Hierarchy
2. Inspector → **Add Component** → "AR Plane Manager"
3. Set **Detection Mode** to "Everything" (detects horizontal + vertical planes)

**Add AR Raycast Manager:**

1. Select "AR Session Origin"
2. Inspector → **Add Component** → "AR Raycast Manager"

**Add AR Occlusion Manager:**

1. Select "AR Session Origin"
2. Inspector → **Add Component** → "AR Occlusion Manager"
3. Enable **Environment Depth** (if device supports it)

### Step 3: Add the Auto Scanner

**Create Scanner GameObject:**

1. Right-click in Hierarchy → **Create Empty**
2. Rename to "ARAutoScanner"
3. Inspector → **Add Component** → "AR Auto Scanner" (our custom script)

**Configure the Scanner:**

1. Link the AR components:
   - Drag "AR Session Origin" → **Plane Manager** field
   - Drag "AR Session Origin" → **Raycast Manager** field
   - Drag "AR Session Origin" → **Occlusion Manager** field
   - Drag "AR Camera" → **Ar Camera** field

2. Adjust settings (optional):
   - **Min Wall Height:** 6 feet
   - **Max Wall Height:** 12 feet
   - **Min Wall Area:** 20 sq ft
   - **Scan Update Interval:** 0.5 seconds

### Step 4: Create the UI Canvas

**Create Canvas:**

1. Right-click in Hierarchy → **UI → Canvas**
2. Canvas should auto-create with:
   - Canvas component
   - Canvas Scaler
   - Graphic Raycaster

3. Set Canvas Scaler:
   - **UI Scale Mode:** "Scale With Screen Size"
   - **Reference Resolution:** 1080 x 1920 (portrait)

**Add UI Script:**

1. Select "Canvas"
2. Inspector → **Add Component** → "AR Scanner UI" (our custom script)
3. Drag "ARAutoScanner" GameObject → **Auto Scanner** field

**Create UI Elements:**

You need to create these UI text elements (Right-click Canvas → UI → Text - TextMeshPro):

**Status Panel (Top):**
- `StatusText` - "Ready to scan"
- `InstructionText` - Multi-line instructions
- `StatusIcon` - Small colored circle (Image)

**Measurements Panel (Middle-Right):**
- `FloorAreaText` - "0 sq ft"
- `WallCountText` - "0 walls"
- `WindowCountText` - "0 windows"
- `DoorCountText` - "0 doors"
- `CeilingHeightText` - "0 ft"
- `VolumeText` - "0 cu ft"

**Buttons (Bottom):**
- `StartButton` - "START SCAN"
- `PauseButton` - "PAUSE"
- `ResumeButton` - "RESUME"
- `ClearButton` - "CLEAR"
- `FinishButton` - "FINISH"
- `BackButton` - "← BACK"

**Link all these to the ARScannerUI component fields in the Inspector.**

### Step 5: Quick UI Layout (Simple Version)

If you want to test quickly without building full UI:

1. **Just add one Text element:**
   - Right-click Canvas → UI → Text - TextMeshPro
   - Rename to "StatusText"
   - Position at top center
   - Font size: 32

2. **Add Start button:**
   - Right-click Canvas → UI → Button - TextMeshPro
   - Rename to "StartButton"
   - Change text to "START SCAN"
   - Position at bottom center

3. **Link to ARScannerUI:**
   - Select Canvas
   - Drag "StatusText" → Status Text field
   - Drag "StartButton" → Start Button field

4. **Leave other fields empty for now** - they'll just be disabled

### Step 6: Test in Unity Editor

1. **Press Play**
2. You should see:
   - "AR not supported - using 2D fallback mode" (expected in editor)
   - "Ready to scan" status message
   - START SCAN button

3. **Click START SCAN**
   - Should see "Scanning room... Move camera slowly"
   - In editor, nothing will detect (AR needs real device)

---

## 📱 Building to Android Device

### Step 1: Configure Build Settings

1. **File → Build Profiles**
2. Select **Android** platform
3. Click **Switch Platform** (if not already Android)

### Step 2: Player Settings

1. In Build Profiles window, click **Player Settings**
2. **Company Name:** Your company
3. **Product Name:** HVAC Sales AR
4. **Package Name:** com.yourcompany.hvacsalesar
5. **Minimum API Level:** 24 (Android 7.0)
6. **Target API Level:** 33+ (Android 13+)
7. **Scripting Backend:** IL2CPP
8. **Target Architectures:** ARM64 (uncheck ARMv7)

### Step 3: XR Settings

1. **Edit → Project Settings → XR Plug-in Management**
2. **Android tab** → Check "ARCore"

### Step 4: Build and Run

1. Connect Android device via USB
2. Enable **Developer Mode** on device:
   - Settings → About Phone → Tap "Build Number" 7 times
   - Settings → Developer Options → Enable "USB Debugging"
3. In Unity: **File → Build Profiles → Build And Run**
4. Unity will build APK and install on device

### Step 5: Test on Device

1. **Grant camera permission** when app launches
2. Point camera at walls
3. Move slowly and steadily
4. Detected walls will show up with measurements!

---

## ⚠️ Known Limitations

### Window/Door Detection Not Yet Functional

The framework is built, but window/door detection needs one of these implementations:

**Option A: ARCore Depth API** (Easiest)
- Requires device with depth sensor
- Sample depth texture to find holes in walls
- ~50-100 lines of code to implement

**Option B: ML Kit Object Detection** (Most Accurate)
- Use Google ML Kit
- Requires training or pre-trained model
- ~200-300 lines of code + model training

**Option C: Computer Vision** (Medium difficulty)
- Edge detection on camera frames
- Look for rectangular shapes at specific heights
- ~150-200 lines of code

**For now:** Windows/doors can be added manually after scanning, or you can accept default window/door counts in the heat load calculation.

---

## 🔧 Troubleshooting

### "AR not supported" on real device

**Fix:**
1. Check device is ARCore-compatible: https://developers.google.com/ar/devices
2. Install Google Play Services for AR from Play Store
3. Grant camera permissions
4. Ensure Minimum API Level is 24+

### Walls not detecting

**Fix:**
1. Ensure good lighting
2. Move slowly (1-2 ft per second)
3. Hold camera at chest height
4. Point directly at walls (perpendicular, not angled)
5. Scan one wall at a time

### Build errors

**"IL2CPP build failed":**
- Install Android NDK via Unity Hub → Installs → Android Build Support → NDK

**"No Android device found":**
- Enable USB Debugging on device
- Try different USB cable/port
- Install device drivers (for Samsung, etc.)

### Performance issues

**Fix:**
1. Build as Release (not Development Build)
2. Disable unnecessary AR features
3. Lower UI update rate
4. Test on newer device

---

## 📚 Documentation

See these files for more details:

- `README_AutoScanner.md` - Complete AR scanner documentation
- `README.md` - Overall project architecture
- `ManualJCalculator.cs` - Heat load calculation details
- `EquipmentDatabase.cs` - Equipment data structure

---

## 🎯 Recommended Development Order

1. **Test AR scanning on device** (current step)
2. **Build full UI for AR scanner** (measurements, buttons, detection feed)
3. **Implement window/door detection** (choose Option A, B, or C above)
4. **Build other scenes:**
   - Login screen
   - City selection
   - Equipment placement AR
   - Summary/export screen
5. **Add database** (SQLite for storing floor plans)
6. **Implement OCR** (ML Kit for data plate scanning)
7. **Connect AHRI API** (equipment validation)
8. **Add utility rebates** (Dominion/Xcel/Idaho Power data)
9. **ServiceTitan export** (CSV formatting)
10. **Polish UI/UX** (animations, haptics, audio cues)

---

## 🚀 Quick Start Summary

**To test AR scanning RIGHT NOW:**

1. Open `04_ARRoomScan.unity`
2. Add AR Session Origin (XR → AR Session Origin)
3. Create empty GameObject → Add "AR Auto Scanner" component
4. Link AR components in Inspector
5. Create Canvas → Add "AR Scanner UI" component
6. Add one StatusText and one StartButton
7. Link to ARScannerUI
8. Build to Android device
9. Point at walls and watch them detect!

**You're ready to go!** 🎉

