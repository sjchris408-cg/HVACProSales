# Automatic AR Room Scanner

## Overview

The **ARAutoScanner** system provides fully automatic room scanning with real-time detection of walls, windows, and doors, plus automatic dimension calculations.

## Features

### ✅ Implemented

1. **Automatic Wall Detection**
   - Uses AR Foundation's plane detection to identify vertical surfaces
   - Calculates length and height automatically in feet
   - Filters out non-wall planes (too small, wrong orientation)
   - Real-time confidence scoring based on tracking quality

2. **Real-Time Measurements**
   - Floor area (square feet)
   - Wall count and dimensions
   - Ceiling height (average of detected walls)
   - Room volume (cubic feet)
   - Live updates as you scan

3. **Visual Feedback**
   - Detected walls highlighted in AR
   - Measurement labels showing dimensions
   - Color-coded confidence indicators
   - Detection feed showing what was just found

4. **Data Export**
   - Converts to `FloorPlanData` format
   - Compatible with `ManualJCalculator`
   - Ready for heat load calculations

### ⚠️ Partially Implemented (Needs ML Integration)

**Window & Door Detection** - Framework is ready, but needs depth analysis:

The system currently has placeholders for window/door detection in these methods:
- `DetectOpeningsInWall()`
- `SampleWallForOpenings()`

**To complete this feature, you need ONE of these approaches:**

#### Option 1: Depth Map Analysis (Unity ARCore Depth API)
```csharp
// In SampleWallForOpenings():
var depthManager = GetComponent<AROcclusionManager>();
if (depthManager != null && depthManager.TryAcquireEnvironmentDepthCpuImage(out XRCpuImage depthImage))
{
    // Sample the depth texture along the wall plane
    // Look for sudden depth changes = holes/openings
    // Cluster nearby holes into window/door regions
}
```

#### Option 2: ML Kit Object Detection (Google ML Kit)
```csharp
// Use ML Kit's object detection API
// Train or use pre-trained model to detect:
// - Windows (rectangular openings 2-5ft from floor)
// - Doors (rectangular openings starting at floor level)
```

#### Option 3: Custom Unity ML Agents Model
- Train a model using Unity ML-Agents
- Feed it: camera frames + depth data
- Output: bounding boxes for windows/doors

## How It Works

### 1. AR Plane Detection

```
ARPlaneManager detects surfaces
         ↓
Is it vertical? (60-120° from horizontal)
         ↓
Is it wall-sized? (> 20 sq ft, 6-12ft height)
         ↓
Create DetectedWall object
         ↓
Calculate dimensions (meters → feet)
         ↓
Add to room data + visualize
```

### 2. Real-Time Updates

Every 0.5 seconds while scanning:
- Update room bounds from all detected walls
- Calculate floor area (polygon shoelace formula)
- Calculate average ceiling height
- Calculate volume (area × height)
- Trigger UI update events

### 3. Measurements

**Conversions:**
- 1 meter = 3.28084 feet
- All internal AR data in meters
- All output/UI data in feet

**Floor Area Calculation:**
Uses shoelace formula for polygon area:
```
Area = 0.5 × |Σ(x[i] × y[i+1] - x[i+1] × y[i])|
```

## Usage

### In Code

```csharp
// Get the scanner
ARAutoScanner scanner = GetComponent<ARAutoScanner>();

// Start scanning
scanner.StartScanning();

// Subscribe to events
scanner.OnWallDetected += (wall) => {
    Debug.Log($"Wall: {wall.length}ft × {wall.height}ft");
};

scanner.OnRoomUpdated += (room) => {
    Debug.Log($"Floor: {room.floorArea} sq ft");
};

// Stop and get data
scanner.StopScanning();
DetectedRoom room = scanner.GetCurrentRoom();
FloorPlanData floorPlan = scanner.ExportToFloorPlan();
```

### In Unity Editor

1. **Attach to GameObject:**
   - Create empty GameObject: "ARScanner"
   - Add component: `ARAutoScanner`
   - Add component: `ARPlaneManager`
   - Add component: `ARRaycastManager`
   - Add component: `AROcclusionManager`

2. **Configure:**
   - Set detection mode: `Everything` (horizontal + vertical)
   - Adjust thresholds if needed
   - Assign visual prefabs (optional)

3. **UI Integration:**
   - Add `ARScannerUI` component to Canvas
   - Link to `ARAutoScanner` instance
   - Assign UI text fields and buttons

## Configuration

### Detection Thresholds

```csharp
[SerializeField] private float minWallHeight = 6f;   // Reject walls < 6ft
[SerializeField] private float maxWallHeight = 12f;  // Reject walls > 12ft
[SerializeField] private float minWallArea = 20f;    // Reject walls < 20 sq ft
[SerializeField] private float scanUpdateInterval = 0.5f; // Update rate
```

### Visualization

Assign these prefabs for AR visualization:
- `wallVisualizerPrefab` - Quad with semi-transparent material
- `measurementLabelPrefab` - TextMeshPro 3D text
- `windowHighlightPrefab` - Blue frame outline
- `doorHighlightPrefab` - Green frame outline

## API Reference

### Public Methods

| Method | Description |
|--------|-------------|
| `StartScanning()` | Begin automatic room scanning |
| `StopScanning()` | Finalize and save room data |
| `PauseScanning()` | Temporarily pause detection |
| `ResumeScanning()` | Resume after pause |
| `ClearScan()` | Delete all detected data and start over |
| `GetCurrentRoom()` | Get current `DetectedRoom` object |
| `ExportToFloorPlan()` | Convert to `FloorPlanData` for heat calc |

### Events

| Event | Data | Description |
|-------|------|-------------|
| `OnRoomUpdated` | `DetectedRoom` | Fired every scan update |
| `OnStatusMessage` | `string` | Status text for UI |
| `OnWallDetected` | `DetectedWall` | New wall found |
| `OnWindowDetected` | `DetectedOpening` | New window found |
| `OnDoorDetected` | `DetectedOpening` | New door found |

### Data Classes

**DetectedWall:**
```csharp
int wallId;
Vector3 startPoint, endPoint;
float length, height, area;
Quaternion rotation;
List<DetectedOpening> openings;
```

**DetectedOpening:**
```csharp
OpeningType type;  // Window or Door
Vector3 position;
float width, height, area;
int parentWallId;
```

**DetectedRoom:**
```csharp
List<DetectedWall> walls;
List<DetectedOpening> windows, doors;
float floorArea, wallArea, ceilingHeight, volume;
```

## Integration with Heat Load Calculator

```csharp
// 1. Scan room
scanner.StartScanning();
// ... user scans room ...
scanner.StopScanning();

// 2. Export to floor plan
FloorPlanData floorPlan = scanner.ExportToFloorPlan();

// 3. Calculate heat load
ManualJCalculator calculator = new ManualJCalculator();
HeatLoadResult result = calculator.CalculateHeatLoad(
    floorPlan,
    climateZone: "5B",  // Salt Lake City
    insulationLevel: InsulationLevel.Average
);

// 4. Show results
Debug.Log($"Heating BTU needed: {result.heatingBTU}");
Debug.Log($"Cooling Tonnage needed: {result.coolingTonnage}");
```

## Next Steps (TODO)

### Priority 1: Window/Door Detection
- [ ] Implement depth map sampling
- [ ] Add opening detection algorithm
- [ ] Test with real-world rooms
- [ ] Tune confidence thresholds

### Priority 2: Enhanced Accuracy
- [ ] Multi-frame averaging for stable measurements
- [ ] Corner detection for better wall alignment
- [ ] Automatic wall closing (connect first/last wall)
- [ ] Compass integration for true north orientation

### Priority 3: Advanced Features
- [ ] Multiple room support (scan living room, then bedroom, etc.)
- [ ] Ceiling height variation detection (vaulted ceilings)
- [ ] Exterior wall detection (using GPS + compass)
- [ ] Room type classification (ML-based: kitchen, bedroom, etc.)

### Priority 4: User Experience
- [ ] Haptic feedback when feature detected
- [ ] Audio cues for wall completion
- [ ] AR arrows guiding user where to scan next
- [ ] Scan quality score (0-100%)

## Testing on Device

**This system requires a real Android device with ARCore support.**

1. **Build Settings:**
   - Platform: Android
   - Minimum API Level: 24 (Android 7.0)
   - Target API Level: 33+ (Android 13+)
   - IL2CPP scripting backend

2. **AndroidManifest.xml permissions:**
   ```xml
   <uses-permission android:name="android.permission.CAMERA" />
   <uses-feature android:name="android.hardware.camera.ar" android:required="true" />
   ```

3. **Test on ARCore-compatible device:**
   - Google Pixel 3+
   - Samsung Galaxy S9+
   - Most 2019+ Android flagships
   - [Full list](https://developers.google.com/ar/devices)

## Troubleshooting

**"AR not supported" in Unity Editor:**
- Normal! AR only works on real devices
- Editor shows 2D fallback mode for testing

**Walls not detecting:**
- Ensure good lighting
- Move slowly and steadily
- Hold camera at chest height
- Point directly at walls (perpendicular)

**Measurements seem off:**
- Check `metersToFeet` conversion factor
- Verify ARCore session is tracking (not Limited)
- Confirm device has depth sensor (for accuracy)

**Performance issues:**
- Reduce `scanUpdateInterval` (slower updates)
- Lower plane detection resolution in ARPlaneManager
- Disable occlusion if device struggles

## Credits

Built with:
- Unity 6.2
- AR Foundation 6.2.1
- ARCore XR Plugin 6.2.1
- Manual J heat load methodology (ACCA)

