using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.ARCore;
#endif

namespace HVACSalesAR.AR
{
    /// <summary>
    /// Manages AR initialization: permissions, ARCore availability, and ARSession state
    /// </summary>
    public class ARInitializationManager : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool requestPermissionsOnStart = true;
        [SerializeField] [Tooltip("Timeout in seconds to wait for ARSession to be ready")] private float arSessionReadyTimeout = 10f;
        [SerializeField] [Tooltip("Timeout in seconds to wait for the first valid camera frame")] private float firstFrameTimeout = 15f;
        
        [Header("Status")]
        [SerializeField] private bool cameraPermissionGranted = false;
        [SerializeField] private ARSessionState arSessionState = ARSessionState.None;
        [SerializeField] private bool isInitialized = false;
        
        private ARSession arSession;
        private Camera arCamera;
        private ARCameraManager arCameraManager;
        private ARCameraBackground arCameraBackground;
        private float initializationStartTime;
        private int framesReceived = 0;
        private int framesWithTextures = 0;
        private bool hasReceivedFirstFrame = false;
        
        public static ARInitializationManager Instance { get; private set; }
        
        public bool IsInitialized => isInitialized;
        public bool HasCameraPermission => cameraPermissionGranted;
        public ARSessionState ARSessionState => arSessionState;
        
        private void Awake()
        {
            // Singleton pattern
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        
        private void Start()
        {
            Debug.Log("[ARInitManager] Starting AR initialization process...");
            
            // Check graphics API - Vulkan causes hardware buffer errors with ARCore
            GraphicsDeviceType graphicsAPI = SystemInfo.graphicsDeviceType;
            if (graphicsAPI == GraphicsDeviceType.Vulkan)
            {
                Debug.LogError("[ARInitManager] ⚠️ CRITICAL: Unity is using Vulkan graphics API!");
                Debug.LogError("[ARInitManager] Vulkan causes hardware buffer errors (-12) with ARCore, preventing camera feed from rendering.");
                Debug.LogError("[ARInitManager] To fix: Edit > Project Settings > Player > Android > Other Settings > Rendering");
                Debug.LogError("[ARInitManager] - Uncheck 'Auto Graphics API'");
                Debug.LogError("[ARInitManager] - Remove Vulkan from the list (click '-' next to Vulkan)");
                Debug.LogError("[ARInitManager] - Ensure only 'OpenGLES3' is in the list");
                Debug.LogError("[ARInitManager] - Then rebuild the app");
            }
            else
            {
                Debug.Log($"[ARInitManager] Graphics API: {graphicsAPI} (OK)");
            }
            
            initializationStartTime = Time.time;
            
            // Subscribe to ARSession state changes
            ARSession.stateChanged += OnARSessionStateChanged;
            arSessionState = ARSession.state;
            Debug.Log($"[ARInitManager] Initial ARSession state: {arSessionState}");
            
            // Find AR components
            arSession = FindFirstObjectByType<ARSession>();
            arCamera = Camera.main;
            if (arCamera != null)
            {
                arCameraManager = arCamera.GetComponent<ARCameraManager>();
                arCameraBackground = arCamera.GetComponent<ARCameraBackground>();
                
                // Subscribe to frame events to monitor texture availability
                if (arCameraManager != null)
                {
                    arCameraManager.frameReceived += OnCameraFrameReceived;
                    Debug.Log("[ARInitManager] Subscribed to ARCameraManager.frameReceived event");
                }
            }
            
            if (arSession == null)
            {
                Debug.LogError("[ARInitManager] ARSession not found in scene!");
                return;
            }
            
            if (arCamera == null)
            {
                Debug.LogError("[ARInitManager] Main camera not found!");
                return;
            }
            
            // Start initialization coroutine
            if (requestPermissionsOnStart)
            {
                StartCoroutine(InitializeARCoroutine());
            }
        }
        
        private IEnumerator InitializeARCoroutine()
        {
            Debug.Log("[ARInitManager] Starting initialization coroutine...");
            
            // Step 1: Check and request camera permission
            yield return StartCoroutine(RequestCameraPermission());
            
            if (!cameraPermissionGranted)
            {
                Debug.LogError("[ARInitManager] Camera permission denied! AR cannot function without camera access.");
                yield break;
            }
            
            Debug.Log("[ARInitManager] Camera permission granted.");
            
            // Step 2: Wait for ARSession to be ready (or timeout)
            yield return StartCoroutine(WaitForARSessionReady());
            
            if (arSessionState < ARSessionState.Ready)
            {
                Debug.LogError($"[ARInitManager] ARSession failed to initialize. Current state: {arSessionState}");
                Debug.LogError("[ARInitManager] Possible causes:");
                Debug.LogError("  - Device is not ARCore-compatible");
                Debug.LogError("  - Google Play Services for AR is not installed or outdated");
                Debug.LogError("  - ARCore initialization error (check logcat for details)");
                yield break;
            }
            
            Debug.Log($"[ARInitManager] ARSession is ready! State: {arSessionState}");
            
            // Step 3: Wait for ARSession to reach SessionTracking (camera feed will render properly in this state)
            yield return StartCoroutine(WaitForSessionTracking());
            
            if (arSessionState != ARSessionState.SessionTracking)
            {
                Debug.LogWarning($"[ARInitManager] ARSession not in SessionTracking state. Current state: {arSessionState}");
                Debug.LogWarning("[ARInitManager] Camera feed may not render properly until SessionTracking is reached.");
                // Don't fail here - frames might still be received
            }
            else
            {
                Debug.Log("[ARInitManager] ARSession is tracking! Camera feed should now render.");
            }
            
            // Step 4: Ensure camera manager is enabled and wait for subsystem to initialize
            yield return StartCoroutine(WaitForCameraSubsystemReady());
            
            if (arCameraManager == null || arCameraManager.subsystem == null || !arCameraManager.subsystem.running)
            {
                Debug.LogError("[ARInitManager] Camera subsystem failed to initialize!");
                Debug.LogError("[ARInitManager] Possible causes:");
                Debug.LogError("  - ARCameraManager component is missing or disabled");
                Debug.LogError("  - Camera subsystem initialization failed (check logcat)");
                Debug.LogError("  - Device compatibility issue");
                isInitialized = false;
                yield break;
            }
            
            Debug.Log("[ARInitManager] Camera subsystem is running!");
            Debug.Log($"[ARInitManager] ARCameraManager.subsystem: {arCameraManager.subsystem.GetType().Name}");
            Debug.Log($"[ARInitManager] ARCameraManager.currentRenderingMode: {arCameraManager.currentRenderingMode}");
            Debug.Log($"[ARInitManager] ARCameraManager.cameraMaterial: {(arCameraManager.cameraMaterial != null ? arCameraManager.cameraMaterial.name : "NULL")}");
            
            // Step 5: Wait for first camera frame with valid textures
            Debug.Log("[ARInitManager] Waiting for first camera frame with textures...");
            yield return StartCoroutine(WaitForFirstValidFrame(firstFrameTimeout));
            
            if (!hasReceivedFirstFrame)
            {
                Debug.LogError("[ARInitManager] No valid camera frames received within timeout!");
                Debug.LogError("[ARInitManager] Possible causes:");
                Debug.LogError("  - Texture buffer allocation failed (check logcat for hardware buffer errors)");
                Debug.LogError("  - Camera not properly initialized (camera_c_api.cc: camera was passed NULL)");
                Debug.LogError("  - Graphics API incompatibility (try forcing OpenGLES3)");
                Debug.LogError("  - Camera permissions not properly granted");
                isInitialized = false;
                yield break;
            }
            
            Debug.Log($"[ARInitManager] First valid frame received! Total frames: {framesReceived}, Frames with textures: {framesWithTextures}");
            
            if (arCameraBackground != null)
            {
                Debug.Log($"[ARInitManager] ARCameraBackground.backgroundRenderingEnabled: {arCameraBackground.backgroundRenderingEnabled}");
                Debug.Log($"[ARInitManager] ARCameraBackground.material: {(arCameraBackground.material != null ? arCameraBackground.material.name : "NULL")}");
                Debug.Log($"[ARInitManager] ARCameraBackground.currentRenderingMode: {arCameraBackground.currentRenderingMode}");
                
                // Force enable background rendering if it's not enabled yet
                if (!arCameraBackground.backgroundRenderingEnabled)
                {
                    Debug.LogWarning("[ARInitManager] ARCameraBackground.backgroundRenderingEnabled is False - this should be True after receiving frames!");
                    Debug.LogWarning($"[ARInitManager] Possible causes:");
                    Debug.LogWarning($"  - Frames received but textures.Count = 0");
                    Debug.LogWarning($"  - currentRenderingMode = {arCameraBackground.currentRenderingMode} (should not be None)");
                    Debug.LogWarning($"  - Material = {(arCameraBackground.material != null ? arCameraBackground.material.name : "NULL")}");
                    Debug.LogWarning($"  - ARBackgroundRendererFeature might not be configured in URP");
                }
            }
            
            isInitialized = true;
            float initTime = Time.time - initializationStartTime;
            Debug.Log($"[ARInitManager] ✓ AR initialization complete! Took {initTime:F2} seconds.");
        }
        
        private IEnumerator RequestCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            const string cameraPermission = "android.permission.CAMERA";
            
            Debug.Log("[ARInitManager] Checking camera permission...");
            
            // Check if permission is already granted
            bool isGranted = ARCorePermissionManager.IsPermissionGranted(cameraPermission);
            Debug.Log($"[ARInitManager] Camera permission already granted: {isGranted}");
            
            if (isGranted)
            {
                cameraPermissionGranted = true;
                yield break;
            }
            
            // Request permission
            Debug.Log("[ARInitManager] Requesting camera permission...");
            bool permissionGranted = false;
            
            ARCorePermissionManager.RequestPermission(cameraPermission, (permission, granted) =>
            {
                Debug.Log($"[ARInitManager] Camera permission callback: permission={permission}, granted={granted}");
                permissionGranted = granted;
                cameraPermissionGranted = granted;
            });
            
            // Wait for permission dialog to be handled (max 30 seconds)
            float timeout = 30f;
            float elapsed = 0f;
            while (!permissionGranted && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            if (elapsed >= timeout)
            {
                Debug.LogError("[ARInitManager] Permission request timed out!");
                cameraPermissionGranted = false;
            }
            else
            {
                Debug.Log($"[ARInitManager] Permission request completed. Granted: {cameraPermissionGranted}");
            }
#else
            // In editor or non-Android platform, assume permission is granted
            Debug.Log("[ARInitManager] Non-Android platform or Editor - skipping permission check");
            cameraPermissionGranted = true;
            yield break;
#endif
        }
        
        private IEnumerator WaitForARSessionReady()
        {
            Debug.Log($"[ARInitManager] Waiting for ARSession to be ready (timeout: {arSessionReadyTimeout}s)...");
            
            float elapsed = 0f;
            
            while (arSessionState < ARSessionState.Ready && elapsed < arSessionReadyTimeout)
            {
                elapsed += Time.deltaTime;
                
                // Log state every 2 seconds
                if (Mathf.FloorToInt(elapsed) % 2 == 0 && Mathf.FloorToInt(elapsed * 10) % 20 == 0)
                {
                    Debug.Log($"[ARInitManager] Waiting for ARSession... Current state: {arSessionState}, Elapsed: {elapsed:F1}s");
                }
                
                yield return null;
            }
            
            if (arSessionState >= ARSessionState.Ready)
            {
                Debug.Log($"[ARInitManager] ARSession is ready! State: {arSessionState}");
            }
            else
            {
                Debug.LogError($"[ARInitManager] ARSession timeout! State: {arSessionState} after {elapsed:F1}s");
                Debug.LogError("[ARInitManager] Possible issues:");
                Debug.LogError($"  - Device compatibility: Check if your device is ARCore-compatible");
                Debug.LogError($"  - ARCore services: Ensure Google Play Services for AR is installed and up to date");
                Debug.LogError($"  - Check logcat for ARCore initialization errors");
            }
        }
        
        private IEnumerator WaitForSessionTracking()
        {
            Debug.Log($"[ARInitManager] Waiting for ARSession to reach SessionTracking state...");
            
            float elapsed = 0f;
            float timeout = 15f; // Wait up to 15 seconds for tracking to start
            
            while (arSessionState != ARSessionState.SessionTracking && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                
                // Log state every 2 seconds
                if (Mathf.FloorToInt(elapsed) % 2 == 0 && Mathf.FloorToInt(elapsed * 10) % 20 == 0)
                {
                    Debug.Log($"[ARInitManager] Waiting for SessionTracking... Current state: {arSessionState}, Elapsed: {elapsed:F1}s");
                }
                
                yield return null;
            }
            
            if (arSessionState == ARSessionState.SessionTracking)
            {
                Debug.Log($"[ARInitManager] ARSession is now tracking! State: {arSessionState}");
            }
            else
            {
                Debug.LogWarning($"[ARInitManager] ARSession did not reach SessionTracking within {timeout}s. Current state: {arSessionState}");
            }
        }
        
        private void OnARSessionStateChanged(ARSessionStateChangedEventArgs eventArgs)
        {
            if (eventArgs.state != arSessionState)
            {
                Debug.Log($"[ARInitManager] ARSession state changed: {arSessionState} -> {eventArgs.state}");
                
                // Log detailed state information
                switch (eventArgs.state)
                {
                    case ARSessionState.None:
                        Debug.Log("[ARInitManager] ARSession state: None - Session not initialized");
                        break;
                    case ARSessionState.Unsupported:
                        Debug.LogError("[ARInitManager] ARSession state: Unsupported - Device does not support ARCore!");
                        break;
                    case ARSessionState.CheckingAvailability:
                        Debug.Log("[ARInitManager] ARSession state: CheckingAvailability - Checking if device supports ARCore");
                        break;
                    case ARSessionState.NeedsInstall:
                        Debug.Log("[ARInitManager] ARSession state: NeedsInstall - Google Play Services for AR needs to be installed");
                        break;
                    case ARSessionState.Installing:
                        Debug.Log("[ARInitManager] ARSession state: Installing - Installing Google Play Services for AR");
                        break;
                    case ARSessionState.Ready:
                        Debug.Log("[ARInitManager] ARSession state: Ready - ARCore is ready to track!");
                        break;
                    case ARSessionState.SessionInitializing:
                        Debug.Log("[ARInitManager] ARSession state: SessionInitializing - Initializing AR session");
                        break;
                    case ARSessionState.SessionTracking:
                        Debug.Log("[ARInitManager] ARSession state: SessionTracking - AR session is tracking!");
                        break;
                }
                
                arSessionState = eventArgs.state;
            }
        }
        
        private void Update()
        {
            // Log periodic status updates every 10 seconds
            if (Time.frameCount % 600 == 0) // 10 seconds at 60fps
            {
                Debug.Log($"[ARInitManager] Status update:");
                Debug.Log($"  - Camera Permission: {cameraPermissionGranted}");
                Debug.Log($"  - ARSession State: {arSessionState}");
                Debug.Log($"  - Initialized: {isInitialized}");
                
                if (arCameraManager != null)
                {
                    Debug.Log($"  - ARCameraManager Enabled: {arCameraManager.enabled}");
                    Debug.Log($"  - Subsystem: {(arCameraManager.subsystem != null ? arCameraManager.subsystem.GetType().Name : "NULL")}");
                    Debug.Log($"  - Current Rendering Mode: {arCameraManager.currentRenderingMode}");
                    Debug.Log($"  - Camera Material: {(arCameraManager.cameraMaterial != null ? arCameraManager.cameraMaterial.name : "NULL")}");
                }
                
                if (arCameraBackground != null)
                {
                    Debug.Log($"  - ARCameraBackground Enabled: {arCameraBackground.enabled}");
                    Debug.Log($"  - Background Rendering Enabled: {arCameraBackground.backgroundRenderingEnabled}");
                    Debug.Log($"  - Current Rendering Mode: {arCameraBackground.currentRenderingMode}");
                }
                
                Debug.Log($"  - Frames Received: {framesReceived}");
                Debug.Log($"  - Frames With Textures: {framesWithTextures}");
                Debug.Log($"  - Has Received First Frame: {hasReceivedFirstFrame}");
            }
        }
        
        private void OnCameraFrameReceived(ARCameraFrameEventArgs eventArgs)
        {
            framesReceived++;
            
            bool hasTextures = eventArgs.textures != null && eventArgs.textures.Count > 0;
            if (hasTextures)
            {
                framesWithTextures++;
            }
            
            // Log first 5 frames in detail, then every 30 frames
            if (framesReceived <= 5 || framesReceived % 30 == 0)
            {
                string textureInfo = $"textures={eventArgs.textures?.Count ?? 0}";
                if (hasTextures)
                {
                    for (int i = 0; i < eventArgs.textures.Count && i < 3; i++)
                    {
                        var tex = eventArgs.textures[i];
                        textureInfo += $", tex[{i}]={tex?.name ?? "NULL"}({tex?.width ?? 0}x{tex?.height ?? 0})";
                    }
                }
                
                string renderingMode = arCameraBackground != null ? arCameraBackground.currentRenderingMode.ToString() : "N/A";
                string bgEnabled = arCameraBackground != null ? arCameraBackground.backgroundRenderingEnabled.ToString() : "N/A";
                string materialName = arCameraBackground != null && arCameraBackground.material != null ? arCameraBackground.material.name : "NULL";
                
                Debug.Log($"[ARInitManager] Frame {framesReceived} received: {textureInfo}, hasProjectionMatrix={eventArgs.projectionMatrix.HasValue}, hasDisplayMatrix={eventArgs.displayMatrix.HasValue}, renderingMode={renderingMode}, backgroundEnabled={bgEnabled}, material={materialName}");
                
                // If we have textures but background rendering is still disabled, log warning
                if (hasTextures && arCameraBackground != null && !arCameraBackground.backgroundRenderingEnabled)
                {
                    Debug.LogWarning($"[ARInitManager] Frame {framesReceived} has textures but backgroundRenderingEnabled is False! Rendering mode: {renderingMode}");
                }
            }
            
            if (!hasReceivedFirstFrame && hasTextures)
            {
                hasReceivedFirstFrame = true;
                Debug.Log($"[ARInitManager] ✓ First valid camera frame received! Frame #{framesReceived}, texture count: {eventArgs.textures.Count}");
                
                if (arCameraBackground != null)
                {
                    // Check if background rendering is enabled after receiving frames
                    Debug.Log($"[ARInitManager] ARCameraBackground.backgroundRenderingEnabled: {arCameraBackground.backgroundRenderingEnabled}");
                    Debug.Log($"[ARInitManager] ARCameraBackground.material: {(arCameraBackground.material != null ? arCameraBackground.material.name : "NULL")}");
                    Debug.Log($"[ARInitManager] ARCameraBackground.currentRenderingMode: {arCameraBackground.currentRenderingMode}");
                }
            }
        }
        
        private IEnumerator WaitForCameraSubsystemReady()
        {
            Debug.Log("[ARInitManager] Waiting for camera subsystem to be ready...");
            
            // Ensure ARCameraManager is enabled
            if (arCameraManager != null && !arCameraManager.enabled)
            {
                Debug.Log("[ARInitManager] Enabling ARCameraManager...");
                arCameraManager.enabled = true;
            }
            
            // Wait up to 10 seconds for subsystem to be running
            float timeout = 10f;
            float elapsed = 0f;
            
            while ((arCameraManager == null || arCameraManager.subsystem == null || !arCameraManager.subsystem.running) && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                
                // Log every 1 second
                if (Mathf.FloorToInt(elapsed) % 1 == 0 && Mathf.FloorToInt(elapsed * 10) % 10 == 0)
                {
                    string status = "Waiting for camera subsystem...";
                    if (arCameraManager == null)
                    {
                        status += " ARCameraManager is NULL";
                    }
                    else if (arCameraManager.subsystem == null)
                    {
                        status += " Subsystem is NULL";
                    }
                    else if (!arCameraManager.subsystem.running)
                    {
                        status += " Subsystem is not running";
                    }
                    Debug.Log($"[ARInitManager] {status} (Elapsed: {elapsed:F1}s)");
                }
                
                yield return null;
            }
            
            if (arCameraManager != null && arCameraManager.subsystem != null && arCameraManager.subsystem.running)
            {
                Debug.Log($"[ARInitManager] Camera subsystem is ready after {elapsed:F2}s");
            }
            else
            {
                Debug.LogError($"[ARInitManager] Camera subsystem failed to initialize after {elapsed:F2}s");
            }
        }
        
        private IEnumerator WaitForFirstValidFrame(float timeout)
        {
            float elapsed = 0f;
            while (!hasReceivedFirstFrame && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                
                // Log status every 1 second
                if (Mathf.FloorToInt(elapsed) % 1 == 0 && Mathf.FloorToInt(elapsed * 10) % 10 == 0)
                {
                    Debug.Log($"[ARInitManager] Waiting for valid frame... Frames received: {framesReceived}, Frames with textures: {framesWithTextures}, Elapsed: {elapsed:F1}s");
                }
                
                yield return null;
            }
            
            if (hasReceivedFirstFrame)
            {
                Debug.Log($"[ARInitManager] First valid frame received after {elapsed:F2}s");
            }
            else
            {
                Debug.LogError($"[ARInitManager] Timeout waiting for valid frame. Total frames received: {framesReceived}, Frames with textures: {framesWithTextures}");
            }
        }
        
        private void OnDestroy()
        {
            ARSession.stateChanged -= OnARSessionStateChanged;
            
            if (arCameraManager != null)
            {
                arCameraManager.frameReceived -= OnCameraFrameReceived;
            }
        }
        
        /// <summary>
        /// Manually trigger AR initialization (useful if auto-initialization is disabled)
        /// </summary>
        public void InitializeAR()
        {
            if (!isInitialized)
            {
                StartCoroutine(InitializeARCoroutine());
            }
            else
            {
                Debug.LogWarning("[ARInitManager] AR is already initialized!");
            }
        }
    }
}

