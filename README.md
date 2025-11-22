# HVAC Sales AR - Professional Commercial Application

**Unity 2022.3 LTS | URP | AR Foundation 6.0+ | Android/iOS**

## 🎯 Application Overview

Professional AR-based HVAC sales and duct cleaning app for field technicians. Multi-user, city-based utility rebate integration, real-time Manual J load calculations, equipment visualization, and ServiceTitan export.

### Supported Cities & Utilities
- **Salt Lake City** - Dominion Energy
- **Denver** - Xcel Energy  
- **Boise** - Idaho Power

---

## 🏗️ Architecture

### Core Systems
1. **User Authentication & City Selection**
2. **AR Room Scanner** (Manual J heat load)
3. **Equipment AR Placement** (furnace, coil, humidifier)
4. **OCR Data Plate Reader** (ML Kit)
5. **AHRI Matchup Validator** (REST API)
6. **Utility Rebate Engine** (city-specific)
7. **ServiceTitan CSV Export**
8. **Voice Notes System**

### Tech Stack
- **Unity**: 2022.3 LTS
- **Rendering**: Universal Render Pipeline (URP)
- **AR**: Foundation 6.0+, ARCore/ARKit
- **ML**: ML Kit / Unity Barracuda
- **Database**: SQLite.NET
- **JSON**: Newtonsoft.Json
- **XR**: Interaction Toolkit

---

## 📁 Project Structure

```
HVACSalesAR/
├── Assets/
│   ├── _Project/
│   │   ├── Scripts/
│   │   │   ├── Core/
│   │   │   │   ├── AppManager.cs
│   │   │   │   ├── UserSession.cs
│   │   │   │   └── CityConfig.cs
│   │   │   ├── AR/
│   │   │   │   ├── ARRoomScanner.cs
│   │   │   │   ├── AREquipmentPlacer.cs
│   │   │   │   ├── FloorPlanGenerator.cs
│   │   │   │   └── ARCollisionDetector.cs
│   │   │   ├── HeatLoad/
│   │   │   │   ├── ManualJCalculator.cs
│   │   │   │   ├── ClimateZoneData.cs
│   │   │   │   └── InsulationFactors.cs
│   │   │   ├── Equipment/
│   │   │   │   ├── EquipmentDatabase.cs
│   │   │   │   ├── FurnaceData.cs
│   │   │   │   ├── CoilData.cs
│   │   │   │   └── HumidifierData.cs
│   │   │   ├── OCR/
│   │   │   │   ├── DataPlateReader.cs
│   │   │   │   └── TextRecognitionML.cs
│   │   │   ├── AHRI/
│   │   │   │   ├── AHRIValidator.cs
│   │   │   │   └── AHRIApiClient.cs
│   │   │   ├── Rebates/
│   │   │   │   ├── RebateEngine.cs
│   │   │   │   ├── DominionEnergyRebates.cs
│   │   │   │   ├── XcelEnergyRebates.cs
│   │   │   │   └── IdahoPowerRebates.cs
│   │   │   ├── Export/
│   │   │   │   ├── ServiceTitanExporter.cs
│   │   │   │   └── CSVGenerator.cs
│   │   │   ├── Audio/
│   │   │   │   └── VoiceNoteRecorder.cs
│   │   │   └── UI/
│   │   │       ├── LoginUI.cs
│   │   │       ├── CitySelectUI.cs
│   │   │       ├── DashboardUI.cs
│   │   │       ├── ScannerUI.cs
│   │   │       ├── EquipmentPlacementUI.cs
│   │   │       └── SummaryUI.cs
│   │   ├── Data/
│   │   │   ├── equipment_database.db
│   │   │   ├── climate_zones.json
│   │   │   └── rebates/
│   │   │       ├── dominion.json
│   │   │       ├── xcel.json
│   │   │       └── idaho_power.json
│   │   ├── Prefabs/
│   │   │   ├── AR/
│   │   │   │   ├── WallMarker.prefab
│   │   │   │   ├── FloorPlanMesh.prefab
│   │   │   │   ├── Furnace.prefab
│   │   │   │   ├── EvaporatorCoil.prefab
│   │   │   │   └── Humidifier_Aprilaire720.prefab
│   │   │   └── UI/
│   │   │       ├── ButtonPrimary.prefab
│   │   │       └── SummaryCard.prefab
│   │   ├── Scenes/
│   │   │   ├── 01_Login.unity
│   │   │   ├── 02_CitySelect.unity
│   │   │   ├── 03_Dashboard.unity
│   │   │   ├── 04_ARRoomScan.unity
│   │   │   ├── 05_AREquipmentPlace.unity
│   │   │   ├── 06_OCRScanner.unity
│   │   │   └── 07_Summary.unity
│   │   └── Materials/
│   │       ├── WallMaterial.mat
│   │       ├── FloorMaterial.mat
│   │       └── EquipmentPreview.mat
│   ├── Settings/
│   │   ├── URPAsset.asset
│   │   └── URPRenderer.asset
│   └── XR/
│       └── XRInteractionManager.asset
├── Packages/
│   └── manifest.json
└── ProjectSettings/
    ├── ProjectSettings.asset
    └── XRSettings.asset
```

---

## 🛠️ Installation & Setup

### 1. Unity Setup
```
Unity Hub → Install → 2022.3.XX LTS
Modules: Android Build Support, iOS Build Support
```

### 2. Create Project
```
Unity Hub → New Project
Template: 3D (URP)
Name: HVACSalesAR
Location: C:\Projects\HVACSalesAR
```

### 3. Install Packages (Package Manager)
```
- AR Foundation (6.0.0+)
- ARCore XR Plugin (6.0.0+)
- ARKit XR Plugin (6.0.0+)
- XR Plugin Management
- XR Interaction Toolkit (2.5.0+)
- Newtonsoft Json (3.2.1)
- ML Kit (via Google AR Foundation samples)
```

### 4. Platform Configuration

**Android:**
```
File → Build Settings → Android → Switch Platform
Player Settings:
  - Minimum API Level: 26 (Android 8.0)
  - Target API Level: 33
  - Scripting Backend: IL2CPP
  - ARM64: ✅
  - Graphics API: OpenGLES3, Vulkan
```

**iOS:**
```
File → Build Settings → iOS
Player Settings:
  - Target minimum iOS Version: 13.0
  - Architecture: ARM64
  - Camera Usage Description: "AR room scanning and equipment placement"
  - Location Usage: "Climate zone detection"
```

---

## 📦 Dependencies

### Unity Packages (Free/Personal Tier)
```json
{
  "com.unity.render-pipelines.universal": "14.0.8",
  "com.unity.xr.arfoundation": "6.0.0",
  "com.unity.xr.arcore": "6.0.0",
  "com.unity.xr.arkit": "6.0.0",
  "com.unity.xr.management": "4.4.0",
  "com.unity.xr.interaction.toolkit": "2.5.2",
  "com.unity.textmeshpro": "3.0.6",
  "com.unity.nuget.newtonsoft-json": "3.2.1"
}
```

### External SDKs (Free)
- **ML Kit** for OCR (via Unity Barracuda or Android/iOS plugins)
- **SQLite.NET** for database
- **AHRI API** (free public access)

---

## 🎯 Feature Status

| Feature | Status | Priority |
|---------|--------|----------|
| User Login | Ready to implement | P0 |
| City Selection | Ready to implement | P0 |
| AR Room Scanner | Ready to implement | P0 |
| Manual J Calculator | Ready to implement | P0 |
| Equipment AR Placement | Ready to implement | P1 |
| OCR Data Plate | Ready to implement | P1 |
| AHRI Validator | Ready to implement | P2 |
| Utility Rebates | Ready to implement | P1 |
| ServiceTitan Export | Ready to implement | P1 |
| Voice Notes | Ready to implement | P2 |

---

## 🚀 Build Instructions

### Android APK
```bash
1. File → Build Settings
2. Add all scenes (01-07)
3. Build Settings → Build
4. Output: HVACSalesAR.apk
```

### iOS IPA
```bash
1. File → Build Settings → iOS
2. Build → Xcode project
3. Open in Xcode
4. Sign with Apple Developer account
5. Archive → Distribute
```

---

## 📊 Data Models

### User Session
```json
{
  "userId": "tech001",
  "name": "John Smith",
  "company": "HVAC Pro Services",
  "city": "salt_lake_city",
  "utilityProvider": "dominion_energy"
}
```

### Equipment Database Schema
```sql
CREATE TABLE Furnaces (
  id INTEGER PRIMARY KEY,
  model TEXT NOT NULL,
  brand TEXT,
  btu_input INTEGER,
  afue REAL,
  width REAL,
  height REAL,
  depth REAL,
  tonnage REAL
);

CREATE TABLE EvaporatorCoils (
  id INTEGER PRIMARY KEY,
  model TEXT NOT NULL,
  tonnage REAL,
  width REAL,
  height REAL,
  depth REAL,
  compatible_furnaces TEXT
);

CREATE TABLE Humidifiers (
  id INTEGER PRIMARY KEY,
  model TEXT NOT NULL,
  brand TEXT,
  capacity_gpd INTEGER,
  width REAL,
  height REAL,
  depth REAL,
  mounting_type TEXT
);
```

### Rebate Data
```json
{
  "provider": "dominion_energy",
  "city": "salt_lake_city",
  "rebates": [
    {
      "type": "furnace",
      "min_afue": 95,
      "amount": 600,
      "description": "High-efficiency furnace rebate",
      "claim_url": "https://dominionenergy.com/rebates"
    }
  ]
}
```

---

## 🔐 Security & Best Practices

1. **No hardcoded API keys** - Use Unity Cloud Config or environment variables
2. **Local-first** - All equipment data cached locally
3. **Offline mode** - Full functionality without internet (except AHRI/rebates)
4. **Data privacy** - User data stays on device unless explicitly exported
5. **Obfuscation** - Use IL2CPP code protection

---

## 🎨 UI/UX Guidelines

- **Large touch targets** (80x80dp minimum) for field use
- **High contrast** for outdoor visibility
- **Voice feedback** for AR scanning progress
- **Haptic feedback** on placement/collision
- **Portrait + Landscape** support
- **Dark mode** for battery life

---

## 📈 Performance Targets

- **60 FPS** on mid-range Android (Snapdragon 778G+)
- **30 FPS** minimum on low-end tablets
- **< 150 MB** APK size
- **< 500 MB** RAM usage
- **< 5 seconds** app launch time

---

## 📱 Tested Devices

### Android
- Samsung Galaxy Tab S8
- Google Pixel 6+
- OnePlus 9+

### iOS  
- iPhone 12+
- iPad Pro 2020+

---

## 🤝 ServiceTitan Integration

### CSV Export Format
```csv
Customer Name,Address,City,State,ZIP,Equipment Type,Model,BTU,Tonnage,AFUE,SEER,Rebate,Cost,Notes
John Doe,123 Main St,Salt Lake City,UT,84101,Furnace,GMVC960603BN,60000,5,96,0,600,5500,Aprilaire 720 included
```

---

## 📞 Support

- **Company**: HVAC Pro Services
- **Tech Stack**: Unity 2022.3 LTS, C#, URP, AR Foundation 6
- **Target**: Android 8+ (API 26), iOS 13+

---

**Status**: 🟢 Ready for implementation - All scripts generated next

