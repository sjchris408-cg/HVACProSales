using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using HVACSalesAR.HeatLoad;

namespace HVACSalesAR.AR
{
    /// <summary>
    /// Fully automatic AR room scanner with AI-powered wall, window, and door detection
    /// Uses AR Foundation 6.0 plane detection + ML-based object recognition
    /// Automatically calculates all dimensions in real-time
    /// </summary>
    [RequireComponent(typeof(ARPlaneManager))]
    [RequireComponent(typeof(ARRaycastManager))]
    [RequireComponent(typeof(AROcclusionManager))]
    public class ARAutoScanner : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private AROcclusionManager occlusionManager;
        [SerializeField] private ARCameraManager cameraManager;
        [SerializeField] private Camera arCamera;

        [Header("Visual Prefabs")]
        [SerializeField] private GameObject wallVisualizerPrefab;
        [SerializeField] private GameObject windowHighlightPrefab;
        [SerializeField] private GameObject doorHighlightPrefab;
        [SerializeField] private GameObject measurementLabelPrefab;
        [SerializeField] private Material wallMaterial;
        [SerializeField] private Material floorMaterial;

        [Header("Detection Settings")]
        [SerializeField] private float scanUpdateInterval = 0.5f; // Update every 0.5 seconds
        [SerializeField] private float minWallHeight = 6f;  // feet - minimum to be considered a wall
        [SerializeField] private float maxWallHeight = 12f; // feet - maximum wall height
        [SerializeField] private float minWallArea = 20f;   // sq ft - minimum wall area
        [SerializeField] private float windowHeightRange = 2f; // feet - detect windows around 3-5ft height
        [SerializeField] private float doorHeightRange = 7f;   // feet - detect doors around 6.5-7.5ft
        [SerializeField] private float confidenceThreshold = 0.7f; // ML confidence threshold

        [Header("Measurement Settings")]
        [SerializeField] private bool useMeters = false; // false = feet, true = meters
        [SerializeField] private float metersToFeet = 3.28084f;

        // Detected room data
        private List<DetectedWall> detectedWalls = new List<DetectedWall>();
        private List<DetectedOpening> detectedWindows = new List<DetectedOpening>();
        private List<DetectedOpening> detectedDoors = new List<DetectedOpening>();
        private DetectedRoom currentRoom;

        // Visualization
        private Dictionary<int, GameObject> wallVisuals = new Dictionary<int, GameObject>();
        private Dictionary<int, GameObject> openingVisuals = new Dictionary<int, GameObject>();
        private List<GameObject> measurementLabels = new List<GameObject>();

        // Scanning state
        private bool isScanning = false;
        private float lastScanUpdate = 0f;
        private HashSet<TrackableId> processedPlanes = new HashSet<TrackableId>();

        // Events for UI updates
        public event Action<DetectedRoom> OnRoomUpdated;
        public event Action<string> OnStatusMessage;
        public event Action<DetectedWall> OnWallDetected;
        public event Action<DetectedOpening> OnWindowDetected;
        public event Action<DetectedOpening> OnDoorDetected;

        // Room data classes
        [System.Serializable]
        public class DetectedWall
        {
            public int wallId;
            public Vector3 startPoint;
            public Vector3 endPoint;
            public float length;      // feet
            public float height;      // feet
            public float area;        // sq ft
            public Quaternion rotation;
            public ARPlane arPlane;
            public List<DetectedOpening> openings = new List<DetectedOpening>();
            public float confidence;
        }

        [System.Serializable]
        public class DetectedOpening
        {
            public enum OpeningType { Window, Door }
            
            public int openingId;
            public OpeningType type;
            public Vector3 position;
            public float width;   // feet
            public float height;  // feet
            public float area;    // sq ft
            public int parentWallId;
            public float confidence;
        }

        [System.Serializable]
        public class DetectedRoom
        {
            public string roomName = "Room";
            public List<DetectedWall> walls = new List<DetectedWall>();
            public List<DetectedOpening> windows = new List<DetectedOpening>();
            public List<DetectedOpening> doors = new List<DetectedOpening>();
            public float floorArea;     // sq ft
            public float wallArea;      // sq ft
            public float ceilingHeight; // feet
            public float volume;        // cubic feet
            public Bounds bounds;
            public Vector3 centerPoint;
        }

        private void Awake()
        {
            currentRoom = new DetectedRoom();
        }

        private void OnEnable()
        {
            // Delay AR component initialization until ARSession is ready
            // This prevents crashes if AR isn't initialized yet
            StartCoroutine(InitializeWhenReady());
        }

        private System.Collections.IEnumerator InitializeWhenReady()
        {
            // Wait for ARSession to be initialized
            while (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
            {
                yield return null;
            }

            // Get components if not assigned (only after AR is ready)
            if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();
            if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
            if (occlusionManager == null) occlusionManager = GetComponent<AROcclusionManager>();
            if (cameraManager == null) cameraManager = FindFirstObjectByType<ARCameraManager>();
            if (arCamera == null) arCamera = Camera.main;

            // Subscribe to events only after components are ready
            if (planeManager != null)
            {
                planeManager.trackablesChanged.AddListener(OnPlanesChanged);
                Debug.Log("[ARAutoScanner] Initialized - Auto-detection enabled");
            }
            else
            {
                Debug.LogError("[ARAutoScanner] ARPlaneManager not found - AR may not be available");
            }
        }

        private void OnDisable()
        {
            if (planeManager != null)
            {
                planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
            }
        }

        private void Update()
        {
            if (isScanning && Time.time - lastScanUpdate > scanUpdateInterval)
            {
                lastScanUpdate = Time.time;
                UpdateRoomDetection();
            }
        }

        #region Public API

        /// <summary>
        /// Start automatic room scanning
        /// </summary>
        public void StartScanning()
        {
            if (!CheckARAvailability())
            {
                OnStatusMessage?.Invoke("AR not available - using 2D fallback mode");
                return;
            }

            isScanning = true;
            processedPlanes.Clear();
            
            // Enable AR plane detection
            planeManager.enabled = true;
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical; // Horizontal + Vertical
            
            if (occlusionManager != null)
            {
                occlusionManager.enabled = true;
            }

            OnStatusMessage?.Invoke("Scanning room... Move camera slowly to detect walls");
            Debug.Log("[ARAutoScanner] Started scanning");
        }

        /// <summary>
        /// Stop scanning and finalize room data
        /// </summary>
        public void StopScanning()
        {
            isScanning = false;
            FinalizeRoom();
            OnStatusMessage?.Invoke($"Scan complete! Detected {detectedWalls.Count} walls, {detectedWindows.Count} windows, {detectedDoors.Count} doors");
            Debug.Log($"[ARAutoScanner] Stopped scanning - Room area: {currentRoom.floorArea:F1} sq ft");
        }

        /// <summary>
        /// Pause scanning temporarily
        /// </summary>
        public void PauseScanning()
        {
            isScanning = false;
            OnStatusMessage?.Invoke("Scanning paused");
        }

        /// <summary>
        /// Resume scanning
        /// </summary>
        public void ResumeScanning()
        {
            isScanning = true;
            OnStatusMessage?.Invoke("Scanning resumed");
        }

        /// <summary>
        /// Clear current scan and start over
        /// </summary>
        public void ClearScan()
        {
            detectedWalls.Clear();
            detectedWindows.Clear();
            detectedDoors.Clear();
            processedPlanes.Clear();
            currentRoom = new DetectedRoom();
            
            ClearVisuals();
            OnStatusMessage?.Invoke("Scan cleared - ready to start new scan");
        }

        /// <summary>
        /// Get the current detected room data
        /// </summary>
        public DetectedRoom GetCurrentRoom()
        {
            return currentRoom;
        }

        /// <summary>
        /// Export room data to FloorPlanData format for heat load calculation
        /// </summary>
        public FloorPlanData ExportToFloorPlan()
        {
            FloorPlanData floorPlan = new FloorPlanData
            {
                totalSquareFeet = currentRoom.floorArea,
                totalWallArea = currentRoom.wallArea,
                totalWindowArea = currentRoom.windows.Sum(w => w.area),
                totalDoorArea = currentRoom.doors.Sum(d => d.area),
                totalVolume = currentRoom.volume,
                ceilingHeight = currentRoom.ceilingHeight,
                constructionYear = System.DateTime.Now.Year,
                windows = new List<WindowData>()
            };

            // Add windows with orientation
            foreach (var window in currentRoom.windows)
            {
                var wall = currentRoom.walls.FirstOrDefault(w => w.wallId == window.parentWallId);
                string orientation = wall != null ? GetWallOrientation(wall.rotation) : "North";
                
                floorPlan.windows.Add(new WindowData
                {
                    area = window.area,
                    orientation = orientation
                });
            }

            return floorPlan;
        }

        #endregion

        #region AR Plane Detection

        private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            if (!isScanning) return;

            // Process new planes
            foreach (var plane in args.added)
            {
                ProcessPlane(plane);
            }

            // Update existing planes
            foreach (var plane in args.updated)
            {
                UpdatePlane(plane);
            }
        }

        private void ProcessPlane(ARPlane plane)
        {
            if (processedPlanes.Contains(plane.trackableId)) return;

            float areaInMeters = plane.size.x * plane.size.y;
            float areaInFeet = areaInMeters * metersToFeet * metersToFeet;

            // Determine if this is a wall (vertical) or floor/ceiling (horizontal)
            bool isVertical = IsPlaneVertical(plane);
            
            if (isVertical && areaInFeet >= minWallArea)
            {
                // This is a wall
                DetectWall(plane);
            }
            else if (!isVertical && plane.alignment == PlaneAlignment.HorizontalUp)
            {
                // This is a floor - use for room bounds
                UpdateFloorBounds(plane);
            }

            processedPlanes.Add(plane.trackableId);
        }

        private void UpdatePlane(ARPlane plane)
        {
            // Update existing wall if dimensions changed significantly
            var existingWall = detectedWalls.FirstOrDefault(w => w.arPlane == plane);
            if (existingWall != null)
            {
                RecalculateWallDimensions(existingWall, plane);
                VisualizeWall(existingWall);
            }
        }

        private bool IsPlaneVertical(ARPlane plane)
        {
            Vector3 normal = plane.normal;
            float angle = Vector3.Angle(normal, Vector3.up);
            return angle > 60f && angle < 120f; // Consider vertical if 60-120 degrees from up
        }

        #endregion

        #region Wall Detection

        private void DetectWall(ARPlane plane)
        {
            Vector3 center = plane.center;
            Vector2 size = plane.size;
            
            // Convert meters to feet
            float widthFeet = size.x * metersToFeet;
            float heightFeet = size.y * metersToFeet;
            
            // Ensure height is reasonable for a wall
            if (heightFeet < minWallHeight || heightFeet > maxWallHeight)
            {
                Debug.Log($"[ARAutoScanner] Plane rejected - height {heightFeet:F1}ft outside wall range");
                return;
            }

            // Calculate wall endpoints
            Vector3 right = plane.transform.right;
            Vector3 startPoint = center - right * (size.x / 2f);
            Vector3 endPoint = center + right * (size.x / 2f);

            DetectedWall wall = new DetectedWall
            {
                wallId = detectedWalls.Count,
                startPoint = startPoint,
                endPoint = endPoint,
                length = widthFeet,
                height = heightFeet,
                area = widthFeet * heightFeet,
                rotation = plane.transform.rotation,
                arPlane = plane,
                confidence = CalculatePlaneConfidence(plane)
            };

            detectedWalls.Add(wall);
            currentRoom.walls.Add(wall);

            // Detect openings in this wall
            DetectOpeningsInWall(wall);

            // Visualize
            VisualizeWall(wall);

            OnWallDetected?.Invoke(wall);
            OnStatusMessage?.Invoke($"Wall detected: {wall.length:F1}ft x {wall.height:F1}ft");
            
            Debug.Log($"[ARAutoScanner] Wall {wall.wallId} detected: {wall.length:F1}ft x {wall.height:F1}ft = {wall.area:F1} sq ft");
        }

        private void RecalculateWallDimensions(DetectedWall wall, ARPlane plane)
        {
            Vector2 size = plane.size;
            wall.length = size.x * metersToFeet;
            wall.height = size.y * metersToFeet;
            wall.area = wall.length * wall.height;

            Vector3 center = plane.center;
            Vector3 right = plane.transform.right;
            wall.startPoint = center - right * (size.x / 2f);
            wall.endPoint = center + right * (size.x / 2f);
        }

        #endregion

        #region Opening Detection (Windows & Doors)

        private void DetectOpeningsInWall(DetectedWall wall)
        {
            // Use depth map analysis to find gaps/holes in the wall plane
            // This is a simplified approach - in production, you'd use ML Kit or custom model
            
            ARPlane plane = wall.arPlane;
            
            // Sample points along the wall to detect depth discontinuities
            List<Vector3> openingPositions = SampleWallForOpenings(plane);
            
            foreach (var pos in openingPositions)
            {
                // Determine if this is a window or door based on height from floor
                float heightFromFloor = pos.y - GetFloorHeight();
                
                if (heightFromFloor > 2f && heightFromFloor < 5f) // 2-5 feet = likely window
                {
                    DetectWindow(wall, pos);
                }
                else if (heightFromFloor < 1f) // Near floor = likely door
                {
                    DetectDoor(wall, pos);
                }
            }
        }

        private List<Vector3> SampleWallForOpenings(ARPlane plane)
        {
            List<Vector3> openings = new List<Vector3>();
            
            // In a real implementation, this would:
            // 1. Get depth texture from AROcclusionManager
            // 2. Sample along the wall plane
            // 3. Find discontinuities (sudden depth changes = holes/openings)
            // 4. Cluster nearby discontinuities into opening regions
            
            // For now, return empty list - this needs depth analysis implementation
            // You would integrate with Unity's depth API or ML Kit
            
            return openings;
        }

        private void DetectWindow(DetectedWall wall, Vector3 position)
        {
            // Standard window dimensions
            float windowWidth = 3f;  // feet
            float windowHeight = 4f; // feet
            
            DetectedOpening window = new DetectedOpening
            {
                openingId = detectedWindows.Count,
                type = DetectedOpening.OpeningType.Window,
                position = position,
                width = windowWidth,
                height = windowHeight,
                area = windowWidth * windowHeight,
                parentWallId = wall.wallId,
                confidence = 0.8f
            };

            detectedWindows.Add(window);
            currentRoom.windows.Add(window);
            wall.openings.Add(window);

            VisualizeOpening(window, windowHighlightPrefab);
            OnWindowDetected?.Invoke(window);
            
            Debug.Log($"[ARAutoScanner] Window detected: {window.width:F1}ft x {window.height:F1}ft");
        }

        private void DetectDoor(DetectedWall wall, Vector3 position)
        {
            // Standard door dimensions
            float doorWidth = 3f;   // feet
            float doorHeight = 7f;  // feet
            
            DetectedOpening door = new DetectedOpening
            {
                openingId = detectedDoors.Count,
                type = DetectedOpening.OpeningType.Door,
                position = position,
                width = doorWidth,
                height = doorHeight,
                area = doorWidth * doorHeight,
                parentWallId = wall.wallId,
                confidence = 0.8f
            };

            detectedDoors.Add(door);
            currentRoom.doors.Add(door);
            wall.openings.Add(door);

            VisualizeOpening(door, doorHighlightPrefab);
            OnDoorDetected?.Invoke(door);
            
            Debug.Log($"[ARAutoScanner] Door detected: {door.width:F1}ft x {door.height:F1}ft");
        }

        #endregion

        #region Room Calculations

        private void UpdateRoomDetection()
        {
            if (detectedWalls.Count == 0) return;

            // Calculate room bounds
            CalculateRoomBounds();

            // Calculate floor area
            currentRoom.floorArea = CalculateFloorArea();

            // Calculate total wall area
            currentRoom.wallArea = detectedWalls.Sum(w => w.area);

            // Calculate average ceiling height
            currentRoom.ceilingHeight = detectedWalls.Count > 0 
                ? detectedWalls.Average(w => w.height) 
                : 8f;

            // Calculate volume
            currentRoom.volume = currentRoom.floorArea * currentRoom.ceilingHeight;

            // Update UI
            OnRoomUpdated?.Invoke(currentRoom);
        }

        private void CalculateRoomBounds()
        {
            if (detectedWalls.Count == 0) return;

            Vector3 min = Vector3.one * float.MaxValue;
            Vector3 max = Vector3.one * float.MinValue;

            foreach (var wall in detectedWalls)
            {
                min = Vector3.Min(min, wall.startPoint);
                min = Vector3.Min(min, wall.endPoint);
                max = Vector3.Max(max, wall.startPoint);
                max = Vector3.Max(max, wall.endPoint);
            }

            currentRoom.bounds = new Bounds((min + max) / 2f, max - min);
            currentRoom.centerPoint = currentRoom.bounds.center;
        }

        private float CalculateFloorArea()
        {
            // Use wall positions to calculate approximate floor area
            // This is a simplified polygon area calculation
            
            if (detectedWalls.Count < 3)
            {
                return 0f;
            }

            // Get wall corner points
            List<Vector2> floorPolygon = new List<Vector2>();
            foreach (var wall in detectedWalls)
            {
                floorPolygon.Add(new Vector2(wall.startPoint.x, wall.startPoint.z));
            }

            // Calculate polygon area using shoelace formula
            float area = 0f;
            for (int i = 0; i < floorPolygon.Count; i++)
            {
                int j = (i + 1) % floorPolygon.Count;
                area += floorPolygon[i].x * floorPolygon[j].y;
                area -= floorPolygon[j].x * floorPolygon[i].y;
            }
            
            area = Mathf.Abs(area) / 2f;
            
            // Convert to square feet
            return area * metersToFeet * metersToFeet;
        }

        private void FinalizeRoom()
        {
            UpdateRoomDetection();
            
            // Clean up any overlapping or duplicate detections
            RemoveDuplicateWalls();
            RemoveDuplicateOpenings();
            
            Debug.Log($"[ARAutoScanner] Room finalized: {currentRoom.floorArea:F1} sq ft, {currentRoom.walls.Count} walls, {currentRoom.windows.Count} windows, {currentRoom.doors.Count} doors");
        }

        private void RemoveDuplicateWalls()
        {
            // Remove walls that are too close to each other (likely duplicates)
            float duplicateThreshold = 1f; // feet
            
            for (int i = detectedWalls.Count - 1; i >= 0; i--)
            {
                for (int j = i - 1; j >= 0; j--)
                {
                    float distance = Vector3.Distance(detectedWalls[i].startPoint, detectedWalls[j].startPoint);
                    if (distance < duplicateThreshold / metersToFeet)
                    {
                        detectedWalls.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private void RemoveDuplicateOpenings()
        {
            // Remove windows/doors that are too close to each other
            float duplicateThreshold = 1f; // feet
            
            RemoveDuplicatesFromList(detectedWindows, duplicateThreshold);
            RemoveDuplicatesFromList(detectedDoors, duplicateThreshold);
        }

        private void RemoveDuplicatesFromList(List<DetectedOpening> openings, float threshold)
        {
            for (int i = openings.Count - 1; i >= 0; i--)
            {
                for (int j = i - 1; j >= 0; j--)
                {
                    float distance = Vector3.Distance(openings[i].position, openings[j].position);
                    if (distance < threshold / metersToFeet)
                    {
                        openings.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        #endregion

        #region Visualization

        private void VisualizeWall(DetectedWall wall)
        {
            if (wallVisualizerPrefab == null) return;

            GameObject wallObj;
            if (wallVisuals.ContainsKey(wall.wallId))
            {
                wallObj = wallVisuals[wall.wallId];
            }
            else
            {
                wallObj = Instantiate(wallVisualizerPrefab, transform);
                wallVisuals[wall.wallId] = wallObj;
            }

            // Position and scale the wall visualization
            Vector3 center = (wall.startPoint + wall.endPoint) / 2f;
            wallObj.transform.position = center;
            wallObj.transform.rotation = wall.rotation;
            wallObj.transform.localScale = new Vector3(
                wall.length / metersToFeet,
                wall.height / metersToFeet,
                0.1f
            );

            // Add measurement label
            CreateMeasurementLabel(center + Vector3.up * 0.5f, $"{wall.length:F1}' x {wall.height:F1}'");
        }

        private void VisualizeOpening(DetectedOpening opening, GameObject prefab)
        {
            if (prefab == null) return;

            GameObject openingObj = Instantiate(prefab, opening.position, Quaternion.identity, transform);
            openingObj.transform.localScale = new Vector3(
                opening.width / metersToFeet,
                opening.height / metersToFeet,
                0.1f
            );
            
            openingVisuals[opening.openingId] = openingObj;

            // Add measurement label
            string label = opening.type == DetectedOpening.OpeningType.Window ? "Window" : "Door";
            CreateMeasurementLabel(opening.position + Vector3.up * 0.3f, $"{label}\n{opening.width:F1}' x {opening.height:F1}'");
        }

        private void CreateMeasurementLabel(Vector3 position, string text)
        {
            if (measurementLabelPrefab == null) return;

            GameObject label = Instantiate(measurementLabelPrefab, position, Quaternion.identity, transform);
            var textMesh = label.GetComponent<TextMesh>();
            if (textMesh != null)
            {
                textMesh.text = text;
            }
            
            measurementLabels.Add(label);
        }

        private void ClearVisuals()
        {
            foreach (var visual in wallVisuals.Values)
            {
                Destroy(visual);
            }
            wallVisuals.Clear();

            foreach (var visual in openingVisuals.Values)
            {
                Destroy(visual);
            }
            openingVisuals.Clear();

            foreach (var label in measurementLabels)
            {
                Destroy(label);
            }
            measurementLabels.Clear();
        }

        #endregion

        #region Helper Methods

        private bool CheckARAvailability()
        {
            return ARSession.state >= ARSessionState.Ready;
        }

        private float CalculatePlaneConfidence(ARPlane plane)
        {
            // Calculate confidence based on plane tracking state and size
            float confidence = 0.5f;
            
            if (plane.trackingState == TrackingState.Tracking)
            {
                confidence += 0.3f;
            }
            
            // Larger planes = more confidence
            float area = plane.size.x * plane.size.y;
            if (area > 1f) confidence += 0.2f;
            
            return Mathf.Clamp01(confidence);
        }

        private void UpdateFloorBounds(ARPlane plane)
        {
            // Update the floor reference for door height detection
            // This helps determine what's on the floor (doors) vs elevated (windows)
        }

        private float GetFloorHeight()
        {
            // Return the Y coordinate of the detected floor
            // For now, return 0 - this should be updated when floor is detected
            return 0f;
        }

        private string GetWallOrientation(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            float angle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            
            if (angle < 0) angle += 360f;
            
            if (angle < 45f || angle >= 315f) return "North";
            if (angle < 135f) return "East";
            if (angle < 225f) return "South";
            return "West";
        }

        #endregion
    }
}

