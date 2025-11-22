using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using HVACSalesAR.AR;
using HVACSalesAR.Core;

namespace HVACSalesAR.UI
{
    /// <summary>
    /// UI controller for automatic AR room scanning screen
    /// Shows real-time measurements, detected features, and scan controls
    /// </summary>
    public class ARScannerUI : MonoBehaviour
    {
        [Header("AR Scanner")]
        [SerializeField] private ARAutoScanner autoScanner;

        [Header("Status Display")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI instructionText;
        [SerializeField] private Image statusIcon;
        [SerializeField] private Color scanningColor = Color.green;
        [SerializeField] private Color pausedColor = Color.yellow;
        [SerializeField] private Color completedColor = Color.blue;

        [Header("Real-Time Measurements")]
        [SerializeField] private TextMeshProUGUI floorAreaText;
        [SerializeField] private TextMeshProUGUI wallCountText;
        [SerializeField] private TextMeshProUGUI windowCountText;
        [SerializeField] private TextMeshProUGUI doorCountText;
        [SerializeField] private TextMeshProUGUI ceilingHeightText;
        [SerializeField] private TextMeshProUGUI volumeText;

        [Header("Detection Feed")]
        [SerializeField] private Transform detectionFeedContainer;
        [SerializeField] private GameObject detectionItemPrefab;
        [SerializeField] private int maxFeedItems = 5;

        [Header("Control Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private Button finishButton;
        [SerializeField] private Button backButton;

        [Header("Progress Indicator")]
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TextMeshProUGUI progressText;

        [Header("Confidence Indicators")]
        [SerializeField] private Image wallConfidenceBar;
        [SerializeField] private Image windowConfidenceBar;
        [SerializeField] private Image doorConfidenceBar;

        private bool isScanning = false;
        private System.Collections.Generic.Queue<GameObject> detectionFeedItems = new System.Collections.Generic.Queue<GameObject>();

        private void Start()
        {
            try
            {
                SetupUI();
                // Delay autoScanner setup until AR is initialized
                StartCoroutine(SetupAutoScannerWhenReady());
                ShowInstructions();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ARScannerUI] Start failed: {e.Message}");
                if (statusText != null)
                    statusText.text = $"Error: {e.Message}";
            }
        }

        private void SetupUI()
        {
            // Setup button listeners
            if (startButton != null)
                startButton.onClick.AddListener(OnStartScanClicked);
            
            if (pauseButton != null)
                pauseButton.onClick.AddListener(OnPauseScanClicked);
            
            if (resumeButton != null)
                resumeButton.onClick.AddListener(OnResumeScanClicked);
            
            if (clearButton != null)
                clearButton.onClick.AddListener(OnClearScanClicked);
            
            if (finishButton != null)
                finishButton.onClick.AddListener(OnFinishScanClicked);
            
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);

            // Initial button states
            UpdateButtonStates(false);

            Debug.Log("[ARScannerUI] UI initialized");
        }

        private System.Collections.IEnumerator SetupAutoScannerWhenReady()
        {
            // Wait for ARSession to be initialized
            yield return new WaitForSeconds(0.5f); // Give AR time to initialize
            
            // Wait until ARSession is ready (not None or CheckingAvailability)
            while (ARSession.state == ARSessionState.None || 
                   ARSession.state == ARSessionState.CheckingAvailability)
            {
                yield return null;
            }

            if (autoScanner == null)
            {
                autoScanner = FindFirstObjectByType<ARAutoScanner>();
            }

            if (autoScanner != null)
            {
                // Subscribe to scanner events
                autoScanner.OnRoomUpdated += OnRoomUpdated;
                autoScanner.OnStatusMessage += OnStatusMessage;
                autoScanner.OnWallDetected += OnWallDetected;
                autoScanner.OnWindowDetected += OnWindowDetected;
                autoScanner.OnDoorDetected += OnDoorDetected;
                
                Debug.Log("[ARScannerUI] Connected to ARAutoScanner");
            }
            else
            {
                Debug.LogWarning("[ARScannerUI] ARAutoScanner not found - AR may not be available");
                if (statusText != null)
                    statusText.text = "AR not available on this device";
            }
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            if (autoScanner != null)
            {
                autoScanner.OnRoomUpdated -= OnRoomUpdated;
                autoScanner.OnStatusMessage -= OnStatusMessage;
                autoScanner.OnWallDetected -= OnWallDetected;
                autoScanner.OnWindowDetected -= OnWindowDetected;
                autoScanner.OnDoorDetected -= OnDoorDetected;
            }
        }

        #region Button Handlers

        private void OnStartScanClicked()
        {
            if (autoScanner != null)
            {
                autoScanner.StartScanning();
                isScanning = true;
                UpdateButtonStates(true);
                
                if (statusIcon != null)
                    statusIcon.color = scanningColor;

                Debug.Log("[ARScannerUI] Scan started");
            }
        }

        private void OnPauseScanClicked()
        {
            if (autoScanner != null)
            {
                autoScanner.PauseScanning();
                isScanning = false;
                UpdateButtonStates(false);
                
                if (statusIcon != null)
                    statusIcon.color = pausedColor;
            }
        }

        private void OnResumeScanClicked()
        {
            if (autoScanner != null)
            {
                autoScanner.ResumeScanning();
                isScanning = true;
                UpdateButtonStates(true);
                
                if (statusIcon != null)
                    statusIcon.color = scanningColor;
            }
        }

        private void OnClearScanClicked()
        {
            if (autoScanner != null)
            {
                autoScanner.ClearScan();
                ClearMeasurements();
                ClearDetectionFeed();
                isScanning = false;
                UpdateButtonStates(false);
                ShowInstructions();
            }
        }

        private void OnFinishScanClicked()
        {
            if (autoScanner != null)
            {
                autoScanner.StopScanning();
                isScanning = false;
                
                if (statusIcon != null)
                    statusIcon.color = completedColor;

                // Get final room data
                var roomData = autoScanner.GetCurrentRoom();
                var floorPlan = autoScanner.ExportToFloorPlan();

                // Show completion summary
                ShowCompletionSummary(roomData);

                Debug.Log($"[ARScannerUI] Scan finished - Room: {roomData.floorArea:F1} sq ft");
            }
        }

        private void OnBackClicked()
        {
            // Return to dashboard
            AppManager.Instance?.LoadScene("03_Dashboard");
        }

        #endregion

        #region Event Handlers

        private void OnRoomUpdated(ARAutoScanner.DetectedRoom room)
        {
            UpdateMeasurements(room);
            UpdateProgress(room);
        }

        private void OnStatusMessage(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }

            Debug.Log($"[ARScannerUI] Status: {message}");
        }

        private void OnWallDetected(ARAutoScanner.DetectedWall wall)
        {
            AddDetectionFeedItem($"Wall: {wall.length:F1}ft x {wall.height:F1}ft", Color.cyan);
            
            if (wallConfidenceBar != null)
            {
                wallConfidenceBar.fillAmount = wall.confidence;
            }
        }

        private void OnWindowDetected(ARAutoScanner.DetectedOpening window)
        {
            AddDetectionFeedItem($"Window: {window.width:F1}ft x {window.height:F1}ft", Color.blue);
            
            if (windowConfidenceBar != null)
            {
                windowConfidenceBar.fillAmount = window.confidence;
            }
        }

        private void OnDoorDetected(ARAutoScanner.DetectedOpening door)
        {
            AddDetectionFeedItem($"Door: {door.width:F1}ft x {door.height:F1}ft", Color.green);
            
            if (doorConfidenceBar != null)
            {
                doorConfidenceBar.fillAmount = door.confidence;
            }
        }

        #endregion

        #region UI Updates

        private void UpdateMeasurements(ARAutoScanner.DetectedRoom room)
        {
            if (floorAreaText != null)
                floorAreaText.text = $"{room.floorArea:F1} sq ft";

            if (wallCountText != null)
                wallCountText.text = $"{room.walls.Count} walls";

            if (windowCountText != null)
                windowCountText.text = $"{room.windows.Count} windows";

            if (doorCountText != null)
                doorCountText.text = $"{room.doors.Count} doors";

            if (ceilingHeightText != null)
                ceilingHeightText.text = $"{room.ceilingHeight:F1} ft";

            if (volumeText != null)
                volumeText.text = $"{room.volume:F0} cu ft";
        }

        private void UpdateProgress(ARAutoScanner.DetectedRoom room)
        {
            // Calculate progress based on detected features
            // Consider a room "complete" when it has at least 4 walls
            int wallsNeeded = 4;
            float progress = Mathf.Clamp01((float)room.walls.Count / wallsNeeded);

            if (progressSlider != null)
            {
                progressSlider.value = progress;
            }

            if (progressText != null)
            {
                int percentage = Mathf.RoundToInt(progress * 100f);
                progressText.text = $"{percentage}%";
            }

            // Enable finish button when we have enough walls
            if (finishButton != null)
            {
                finishButton.interactable = room.walls.Count >= 3;
            }
        }

        private void UpdateButtonStates(bool scanning)
        {
            if (startButton != null)
                startButton.gameObject.SetActive(!scanning);

            if (pauseButton != null)
                pauseButton.gameObject.SetActive(scanning);

            if (resumeButton != null)
                resumeButton.gameObject.SetActive(!scanning);

            if (clearButton != null)
                clearButton.interactable = !scanning;

            if (finishButton != null)
                finishButton.interactable = !scanning;
        }

        private void AddDetectionFeedItem(string text, Color color)
        {
            if (detectionFeedContainer == null || detectionItemPrefab == null) return;

            // Create new feed item
            GameObject item = Instantiate(detectionItemPrefab, detectionFeedContainer);
            var textComp = item.GetComponentInChildren<TextMeshProUGUI>();
            if (textComp != null)
            {
                textComp.text = $"✓ {text}";
                textComp.color = color;
            }

            detectionFeedItems.Enqueue(item);

            // Remove oldest item if we exceed max
            while (detectionFeedItems.Count > maxFeedItems)
            {
                GameObject oldItem = detectionFeedItems.Dequeue();
                Destroy(oldItem);
            }
        }

        private void ClearDetectionFeed()
        {
            while (detectionFeedItems.Count > 0)
            {
                GameObject item = detectionFeedItems.Dequeue();
                Destroy(item);
            }
        }

        private void ClearMeasurements()
        {
            if (floorAreaText != null) floorAreaText.text = "0 sq ft";
            if (wallCountText != null) wallCountText.text = "0 walls";
            if (windowCountText != null) windowCountText.text = "0 windows";
            if (doorCountText != null) doorCountText.text = "0 doors";
            if (ceilingHeightText != null) ceilingHeightText.text = "0 ft";
            if (volumeText != null) volumeText.text = "0 cu ft";
            
            if (progressSlider != null) progressSlider.value = 0f;
            if (progressText != null) progressText.text = "0%";
        }

        private void ShowInstructions()
        {
            if (instructionText != null)
            {
                instructionText.text = "Point your camera at walls and slowly pan around the room.\n\n" +
                                     "The app will automatically detect:\n" +
                                     "• Walls and their dimensions\n" +
                                     "• Windows and doors\n" +
                                     "• Room measurements\n\n" +
                                     "Tap START to begin scanning.";
            }

            if (statusText != null)
            {
                statusText.text = "Ready to scan";
            }
        }

        private void ShowCompletionSummary(ARAutoScanner.DetectedRoom room)
        {
            if (instructionText != null)
            {
                instructionText.text = $"<b>Scan Complete!</b>\n\n" +
                                     $"Floor Area: {room.floorArea:F1} sq ft\n" +
                                     $"Walls: {room.walls.Count}\n" +
                                     $"Windows: {room.windows.Count}\n" +
                                     $"Doors: {room.doors.Count}\n" +
                                     $"Ceiling Height: {room.ceilingHeight:F1} ft\n" +
                                     $"Volume: {room.volume:F0} cu ft\n\n" +
                                     "This data has been saved for heat load calculation.";
            }

            if (statusText != null)
            {
                statusText.text = "✓ Room scan completed";
            }
        }

        #endregion

        #region 2D Fallback Mode (Non-AR Devices)

        /// <summary>
        /// Show 2D fallback UI for devices without AR support
        /// </summary>
        private void Enable2DFallbackMode()
        {
            if (instructionText != null)
            {
                instructionText.text = "AR not available on this device.\n\n" +
                                     "Using manual measurement mode.\n" +
                                     "Please enter room dimensions manually.";
            }

            // Hide AR-specific UI elements
            if (statusIcon != null)
                statusIcon.gameObject.SetActive(false);

            // Show manual input fields instead
            // This would be implemented with input fields for manual entry
        }

        #endregion
    }
}

