using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace HVACSalesAR.AR
{
    /// <summary>
    /// Debug script to log AR Background rendering status
    /// </summary>
    public class ARDebugLogger : MonoBehaviour
    {
        private ARCameraBackground arCameraBackground;
        private ARCameraManager arCameraManager;
        private ARSession arSession;
        private Camera arCamera;
        private ARSessionState lastSessionState = ARSessionState.None;
        private int frameCount = 0;
        
        private void Start()
        {
            // Force immediate log to verify script is running
            Debug.Log("[ARDebugLogger] Script starting! Unity Console logging works.");
            
            // Log graphics device info
            Debug.Log($"[ARDebugLogger] Graphics Device: {SystemInfo.graphicsDeviceType}, MultiThreaded: {SystemInfo.graphicsMultiThreaded}, Device Name: {SystemInfo.graphicsDeviceName}");
            
            arCamera = Camera.main;
            Debug.Log($"[ARDebugLogger] Main camera: {(arCamera != null ? arCamera.name : "NULL")}");
            
            // Find ARSession component (just for reference, but stateChanged is STATIC)
            arSession = FindFirstObjectByType<ARSession>();
            if (arSession != null)
            {
                Debug.Log($"[ARDebugLogger] ARSession component found: enabled={arSession.enabled}");
            }
            
            // IMPORTANT: ARSession.stateChanged and ARSession.state are STATIC members
            // Must use the class name directly, not an instance
            ARSession.stateChanged += OnSessionStateChanged;
            Debug.Log($"[ARDebugLogger] Initial ARSession state: {ARSession.state}");
            
            if (arCamera != null)
            {
                arCameraBackground = arCamera.GetComponent<ARCameraBackground>();
                arCameraManager = arCamera.GetComponent<ARCameraManager>();
                
                if (arCameraBackground != null)
                {
                    Debug.Log($"[ARDebugLogger] ARCameraBackground found: enabled={arCameraBackground.enabled}, backgroundRenderingEnabled={arCameraBackground.backgroundRenderingEnabled}, material={arCameraBackground.material != null}, renderingMode={arCameraBackground.currentRenderingMode}");
                }
                else
                {
                    Debug.LogError("[ARDebugLogger] ARCameraBackground component NOT FOUND on main camera!");
                }
                
                if (arCameraManager != null)
                {
                    Debug.Log($"[ARDebugLogger] ARCameraManager found: enabled={arCameraManager.enabled}, material={arCameraManager.cameraMaterial != null}, requestedMode={arCameraManager.requestedBackgroundRenderingMode}, currentMode={arCameraManager.currentRenderingMode}");
                }
                else
                {
                    Debug.LogError("[ARDebugLogger] ARCameraManager component NOT FOUND on main camera!");
                }
            }
            else
            {
                Debug.LogError("[ARDebugLogger] Main camera is NULL!");
            }
            
            // Subscribe to frame events
            if (arCameraManager != null)
            {
                arCameraManager.frameReceived += OnFrameReceived;
                Debug.Log("[ARDebugLogger] Subscribed to frameReceived event");
            }
        }
        
        private void OnSessionStateChanged(ARSessionStateChangedEventArgs eventArgs)
        {
            if (eventArgs.state != lastSessionState)
            {
                Debug.Log($"[ARDebugLogger] ARSession state changed: {lastSessionState} -> {eventArgs.state}");
                lastSessionState = eventArgs.state;
            }
        }
        
        private void OnFrameReceived(ARCameraFrameEventArgs eventArgs)
        {
            frameCount++;
            if (arCameraBackground != null)
            {
                // Log first 10 frames in detail, then every 60 frames
                if (frameCount <= 10 || frameCount % 60 == 0)
                {
                    string textureInfo = $"textures={eventArgs.textures.Count}";
                    if (eventArgs.textures.Count > 0)
                    {
                        textureInfo += $", firstTextureName={eventArgs.textures[0].name}, firstTextureSize={eventArgs.textures[0].width}x{eventArgs.textures[0].height}";
                    }
                    // Use ARSession.state (static) not arSession.state (instance)
                    Debug.Log($"[ARDebugLogger] Frame {frameCount} received: {textureInfo}, backgroundEnabled={arCameraBackground.backgroundRenderingEnabled}, material={arCameraBackground.material != null}, renderingMode={arCameraBackground.currentRenderingMode}, materialName={arCameraBackground.material?.name ?? "NULL"}, sessionState={ARSession.state}");
                }
            }
            else
            {
                Debug.LogError($"[ARDebugLogger] Frame {frameCount} received but ARCameraBackground is NULL!");
            }
        }
        
        private void Update()
        {
            // Log status every 5 seconds (300 frames at 60fps)
            if (Time.frameCount % 300 == 0)
            {
                // Use ARSession.state (static) not arSession.state (instance)
                Debug.Log($"[ARDebugLogger] Status (frame {Time.frameCount}): ARSession state={ARSession.state}");
                
                if (arCameraBackground != null)
                {
                    Debug.Log($"[ARDebugLogger] ARCameraBackground status: backgroundEnabled={arCameraBackground.backgroundRenderingEnabled}, material={arCameraBackground.material != null}, renderingMode={arCameraBackground.currentRenderingMode}, materialName={arCameraBackground.material?.name ?? "NULL"}");
                    if (arCameraManager != null)
                    {
                        Debug.Log($"[ARDebugLogger] ARCameraManager status: material={arCameraManager.cameraMaterial != null}, requestedMode={arCameraManager.requestedBackgroundRenderingMode}, currentMode={arCameraManager.currentRenderingMode}, materialName={arCameraManager.cameraMaterial?.name ?? "NULL"}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[ARDebugLogger] Update: ARCameraBackground is NULL at frame {Time.frameCount}");
                }
            }
        }
        
        private void OnDestroy()
        {
            if (arCameraManager != null)
            {
                arCameraManager.frameReceived -= OnFrameReceived;
            }
            
            // IMPORTANT: ARSession.stateChanged is STATIC, must use class name
            ARSession.stateChanged -= OnSessionStateChanged;
        }
    }
}
