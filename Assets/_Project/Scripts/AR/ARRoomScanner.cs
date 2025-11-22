using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using HVACSalesAR.HeatLoad;

namespace HVACSalesAR.AR
{
    /// <summary>
    /// AR-based room scanner using AR Foundation 6.0
    /// Detects planes, allows wall marking, generates 3D floor plan
    /// Calculates room dimensions for Manual J heat load
    /// </summary>
    [RequireComponent(typeof(ARPlaneManager))]
    [RequireComponent(typeof(ARRaycastManager))]
    public class ARRoomScanner : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private Camera arCamera;

        [Header("Visual Prefabs")]
        [SerializeField] private GameObject wallMarkerPrefab;
        [SerializeField] private GameObject wallLinePrefab;
        [SerializeField] private GameObject windowMarkerPrefab;
        [SerializeField] private GameObject doorMarkerPrefab;

        [Header("Scan Settings")]
        [SerializeField] private float minWallLength = 3f;    // feet
        [SerializeField] private float maxWallLength = 100f;  // feet
        [SerializeField] private float defaultCeilingHeight = 8f; // feet
        [SerializeField] private float snapThreshold = 0.5f;  // feet - for closing floor plan

        // Current scan state
        private List<Vector3> wallPoints = new List<Vector3>();  // In feet
        private List<GameObject> visualMarkers = new List<GameObject>();
        private List<RoomData> scannedRooms = new List<RoomData>();
        private RoomData currentRoom;

        // Scanning mode
        private ScanMode scanMode = ScanMode.MarkingWalls;
        private int currentWallIndex = -1;

        // Events
        public event Action<RoomData> OnRoomCompleted;
        public event Action<string> OnStatusChanged;
        public event Action<float> OnAreaCalculated;

        private enum ScanMode
        {
            MarkingWalls,
            AddingWindows,
            AddingDoors,
            Complete
        }

        private void Awake()
        {
            if (planeManager == null)
                planeManager = GetComponent<ARPlaneManager>();
            
            if (raycastManager == null)
                raycastManager = GetComponent<ARRaycastManager>();
            
            if (arCamera == null)
                arCamera = Camera.main;
        }

        private void Start()
        {
            StartNewRoom("Room 1");
        }

        /// <summary>
        /// Start scanning a new room
        /// </summary>
        public void StartNewRoom(string roomName)
        {
            currentRoom = new RoomData
            {
                name = roomName,
                ceilingHeight = defaultCeilingHeight,
                walls = new List<WallData>()
            };

            wallPoints.Clear();
            ClearVisualMarkers();
            scanMode = ScanMode.MarkingWalls;

            OnStatusChanged?.Invoke($"Point camera at floor, then tap corners to mark walls for {roomName}");
        }

        /// <summary>
        /// Handle screen tap for wall marking
        /// </summary>
        public void OnScreenTap(Vector2 screenPosition)
        {
            if (scanMode == ScanMode.MarkingWalls)
            {
                TryPlaceWallPoint(screenPosition);
            }
        }

        /// <summary>
        /// Try to place a wall corner point using AR raycast
        /// </summary>
        private void TryPlaceWallPoint(Vector2 screenPosition)
        {
            List<ARRaycastHit> hits = new List<ARRaycastHit>();

            // Raycast against detected planes
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = hits[0].pose;
                Vector3 worldPosMeters = hitPose.position;

                // Convert to feet for HVAC calculations
                Vector3 worldPosFeet = MetersToFeet(worldPosMeters);

                // Check if we should auto-close the floor plan
                if (wallPoints.Count >= 3)
                {
                    float distanceToFirst = Vector3.Distance(
                        new Vector3(worldPosFeet.x, 0, worldPosFeet.z),
                        new Vector3(wallPoints[0].x, 0, wallPoints[0].z)
                    );

                    if (distanceToFirst < snapThreshold)
                    {
                        // Auto-close the room
                        CompleteRoom();
                        return;
                    }
                }

                // Add wall point
                wallPoints.Add(worldPosFeet);

                // Create visual marker
                GameObject marker = Instantiate(wallMarkerPrefab, worldPosMeters, Quaternion.identity);
                visualMarkers.Add(marker);

                // Draw line to previous point
                if (wallPoints.Count > 1)
                {
                    DrawWallLine(wallPoints[wallPoints.Count - 2], worldPosFeet);
                }

                // Update status
                string status = $"Wall point {wallPoints.Count} marked.";
                if (wallPoints.Count >= 3)
                {
                    status += " Tap near first point to close, or tap 'Complete Room' button.";
                }
                OnStatusChanged?.Invoke(status);

                // Provide haptic feedback
                Handheld.Vibrate();
            }
            else
            {
                OnStatusChanged?.Invoke("No surface detected - point camera at floor");
            }
        }

        /// <summary>
        /// Complete current room and create walls
        /// </summary>
        public void CompleteRoom()
        {
            if (wallPoints.Count < 3)
            {
                OnStatusChanged?.Invoke("Need at least 3 wall points to complete room");
                return;
            }

            // Create walls from points
            for (int i = 0; i < wallPoints.Count; i++)
            {
                Vector3 startPoint = wallPoints[i];
                Vector3 endPoint = wallPoints[(i + 1) % wallPoints.Count];

                float length = Vector3.Distance(
                    new Vector3(startPoint.x, 0, startPoint.z),
                    new Vector3(endPoint.x, 0, endPoint.z)
                );

                if (length < minWallLength || length > maxWallLength)
                {
                    Debug.LogWarning($"Wall {i} length {length:F1}ft is outside valid range");
                    continue;
                }

                // Calculate wall orientation
                Vector3 direction = endPoint - startPoint;
                float angle = Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg;
                string orientation = GetCardinalDirection(angle);

                WallData wall = new WallData
                {
                    startPoint = startPoint,
                    endPoint = endPoint,
                    height = currentRoom.ceilingHeight,
                    length = length,
                    orientation = orientation,
                    windows = new List<OpeningData>(),
                    doors = new List<OpeningData>()
                };

                currentRoom.walls.Add(wall);
            }

            // Close the polygon visually
            if (wallPoints.Count > 0)
            {
                DrawWallLine(wallPoints[wallPoints.Count - 1], wallPoints[0]);
            }

            // Calculate room area
            currentRoom.area = CalculatePolygonArea(wallPoints);
            currentRoom.volume = currentRoom.area * currentRoom.ceilingHeight;

            OnAreaCalculated?.Invoke(currentRoom.area);

            // Switch to adding openings mode
            scanMode = ScanMode.AddingWindows;
            OnStatusChanged?.Invoke($"Room area: {currentRoom.area:F1} sq ft. Add windows/doors or finish.");
        }

        /// <summary>
        /// Add window to specific wall
        /// </summary>
        public void AddWindow(int wallIndex, float width, float height, string glassType = "Double-pane")
        {
            if (wallIndex < 0 || wallIndex >= currentRoom.walls.Count)
            {
                Debug.LogError($"Invalid wall index: {wallIndex}");
                return;
            }

            var wall = currentRoom.walls[wallIndex];
            
            OpeningData window = new OpeningData
            {
                type = OpeningType.Window,
                width = width,
                height = height,
                area = width * height,
                orientation = wall.orientation,
                glassType = glassType
            };

            wall.windows.Add(window);
            currentRoom.totalWindowArea += window.area;

            OnStatusChanged?.Invoke($"{window.area:F1} sq ft window added to {wall.orientation} wall");

            // Visual feedback
            Handheld.Vibrate();
        }

        /// <summary>
        /// Add door to specific wall
        /// </summary>
        public void AddDoor(int wallIndex, float width, float height)
        {
            if (wallIndex < 0 || wallIndex >= currentRoom.walls.Count)
            {
                Debug.LogError($"Invalid wall index: {wallIndex}");
                return;
            }

            var wall = currentRoom.walls[wallIndex];
            
            OpeningData door = new OpeningData
            {
                type = OpeningType.Door,
                width = width,
                height = height,
                area = width * height,
                orientation = wall.orientation
            };

            wall.doors.Add(door);
            currentRoom.totalDoorArea += door.area;

            OnStatusChanged?.Invoke($"{door.area:F1} sq ft door added to {wall.orientation} wall");
        }

        /// <summary>
        /// Finish current room
        /// </summary>
        public void FinishRoom()
        {
            if (currentRoom.walls.Count < 3)
            {
                OnStatusChanged?.Invoke("Cannot finish room with less than 3 walls");
                return;
            }

            // Calculate total wall area
            currentRoom.totalWallArea = 0f;
            foreach (var wall in currentRoom.walls)
            {
                float wallArea = wall.length * wall.height;
                
                // Subtract window/door areas
                foreach (var window in wall.windows)
                    wallArea -= window.area;
                foreach (var door in wall.doors)
                    wallArea -= door.area;

                currentRoom.totalWallArea += Mathf.Max(0, wallArea);
            }

            scannedRooms.Add(currentRoom);
            scanMode = ScanMode.Complete;

            OnRoomCompleted?.Invoke(currentRoom);
            OnStatusChanged?.Invoke($"Room '{currentRoom.name}' completed! {currentRoom.area:F0} sq ft");
        }

        /// <summary>
        /// Get complete floor plan data for all scanned rooms
        /// </summary>
        public FloorPlanData GetFloorPlanData()
        {
            var floorPlan = new FloorPlanData
            {
                totalSquareFeet = 0f,
                totalWallArea = 0f,
                totalWindowArea = 0f,
                totalDoorArea = 0f,
                totalVolume = 0f,
                ceilingHeight = defaultCeilingHeight,
                constructionYear = DateTime.Now.Year,
                windows = new List<WindowData>()
            };

            foreach (var room in scannedRooms)
            {
                floorPlan.totalSquareFeet += room.area;
                floorPlan.totalWallArea += room.totalWallArea;
                floorPlan.totalWindowArea += room.totalWindowArea;
                floorPlan.totalDoorArea += room.totalDoorArea;
                floorPlan.totalVolume += room.volume;

                // Collect all windows for solar gain calculations
                foreach (var wall in room.walls)
                {
                    foreach (var window in wall.windows)
                    {
                        floorPlan.windows.Add(new WindowData
                        {
                            area = window.area,
                            orientation = wall.orientation
                        });
                    }
                }
            }

            return floorPlan;
        }

        /// <summary>
        /// Draw line between two wall points
        /// </summary>
        private void DrawWallLine(Vector3 startFeet, Vector3 endFeet)
        {
            if (wallLinePrefab == null) return;

            // Convert back to meters for Unity visualization
            Vector3 startMeters = FeetToMeters(startFeet);
            Vector3 endMeters = FeetToMeters(endFeet);
            Vector3 midpoint = (startMeters + endMeters) / 2f;

            GameObject line = Instantiate(wallLinePrefab, midpoint, Quaternion.identity);

            // Orient and scale the line
            Vector3 direction = endMeters - startMeters;
            line.transform.rotation = Quaternion.LookRotation(direction);
            line.transform.localScale = new Vector3(0.05f, 0.05f, direction.magnitude);

            visualMarkers.Add(line);
        }

        /// <summary>
        /// Calculate area of polygon using shoelace formula
        /// </summary>
        private float CalculatePolygonArea(List<Vector3> points)
        {
            if (points.Count < 3) return 0f;

            float sum = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 current = points[i];
                Vector3 next = points[(i + 1) % points.Count];
                sum += current.x * next.z - next.x * current.z;
            }

            return Mathf.Abs(sum / 2f);
        }

        /// <summary>
        /// Get cardinal direction from angle
        /// </summary>
        private string GetCardinalDirection(float angleDegrees)
        {
            angleDegrees = (angleDegrees + 360f) % 360f;

            if (angleDegrees >= 337.5f || angleDegrees < 22.5f) return "North";
            if (angleDegrees >= 22.5f && angleDegrees < 67.5f) return "Northeast";
            if (angleDegrees >= 67.5f && angleDegrees < 112.5f) return "East";
            if (angleDegrees >= 112.5f && angleDegrees < 157.5f) return "Southeast";
            if (angleDegrees >= 157.5f && angleDegrees < 202.5f) return "South";
            if (angleDegrees >= 202.5f && angleDegrees < 247.5f) return "Southwest";
            if (angleDegrees >= 247.5f && angleDegrees < 292.5f) return "West";
            return "Northwest";
        }

        /// <summary>
        /// Convert meters to feet
        /// </summary>
        private Vector3 MetersToFeet(Vector3 meters)
        {
            return meters * 3.28084f;
        }

        /// <summary>
        /// Convert feet to meters
        /// </summary>
        private Vector3 FeetToMeters(Vector3 feet)
        {
            return feet / 3.28084f;
        }

        /// <summary>
        /// Clear all visual markers
        /// </summary>
        private void ClearVisualMarkers()
        {
            foreach (var marker in visualMarkers)
            {
                if (marker != null)
                    Destroy(marker);
            }
            visualMarkers.Clear();
        }

        /// <summary>
        /// Reset scanner to start fresh
        /// </summary>
        public void Reset()
        {
            wallPoints.Clear();
            ClearVisualMarkers();
            scannedRooms.Clear();
            currentRoom = null;
            scanMode = ScanMode.MarkingWalls;
        }

        /// <summary>
        /// Set ceiling height for current room
        /// </summary>
        public void SetCeilingHeight(float heightFeet)
        {
            defaultCeilingHeight = heightFeet;
            if (currentRoom != null)
            {
                currentRoom.ceilingHeight = heightFeet;
                currentRoom.volume = currentRoom.area * heightFeet;

                // Update all walls
                foreach (var wall in currentRoom.walls)
                {
                    wall.height = heightFeet;
                }
            }
        }

        /// <summary>
        /// Get all scanned rooms
        /// </summary>
        public List<RoomData> GetScannedRooms() => scannedRooms;

        /// <summary>
        /// Get current room being scanned
        /// </summary>
        public RoomData GetCurrentRoom() => currentRoom;

        private void OnDestroy()
        {
            ClearVisualMarkers();
        }
    }

    /// <summary>
    /// Room data structure
    /// </summary>
    [Serializable]
    public class RoomData
    {
        public string name;
        public float area;              // square feet
        public float volume;            // cubic feet
        public float ceilingHeight;     // feet
        public float totalWallArea;     // square feet
        public float totalWindowArea;   // square feet
        public float totalDoorArea;     // square feet
        public List<WallData> walls;
    }

    /// <summary>
    /// Wall data structure
    /// </summary>
    [Serializable]
    public class WallData
    {
        public Vector3 startPoint;      // feet
        public Vector3 endPoint;        // feet
        public float length;            // feet
        public float height;            // feet
        public string orientation;      // North, South, East, West, etc.
        public List<OpeningData> windows;
        public List<OpeningData> doors;
    }

    /// <summary>
    /// Opening (window/door) data
    /// </summary>
    [Serializable]
    public class OpeningData
    {
        public OpeningType type;
        public float width;             // feet
        public float height;            // feet
        public float area;              // square feet
        public string orientation;      // For solar gain
        public string glassType;        // Single-pane, Double-pane, Low-E
    }

    public enum OpeningType
    {
        Window,
        Door,
        SlidingDoor,
        FrenchDoor
    }
}

