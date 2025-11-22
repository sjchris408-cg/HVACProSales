using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace HVACSalesAR.Editor
{
    /// <summary>
    /// Build processor that forces OpenGLES3 graphics API and prevents Vulkan from being added.
    /// This runs before every build to ensure Vulkan doesn't get auto-added by Unity.
    /// </summary>
    public class ForceOpenGLES3BuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0; // Run early

        public void OnPreprocessBuild(BuildReport report)
        {
            // Only process Android builds
            if (report.summary.platform != BuildTarget.Android)
                return;

            Debug.Log("[ForceOpenGLES3] Enforcing OpenGLES3 graphics API for Android build...");

            // Get current graphics APIs for Android
            var graphicsAPIs = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            
            // Check if Vulkan is present or if auto is enabled
            bool hasVulkan = false;
            bool hasOpenGLES3 = false;
            
            if (graphicsAPIs != null && graphicsAPIs.Length > 0)
            {
                foreach (var api in graphicsAPIs)
                {
                    if (api == UnityEngine.Rendering.GraphicsDeviceType.Vulkan)
                    {
                        hasVulkan = true;
                        Debug.LogWarning("[ForceOpenGLES3] Vulkan detected in graphics APIs list! Removing it...");
                    }
                    if (api == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3)
                    {
                        hasOpenGLES3 = true;
                    }
                }
            }
            else
            {
                Debug.LogWarning("[ForceOpenGLES3] No graphics APIs set! This will cause issues. Setting OpenGLES3...");
            }

            // Force OpenGLES3 only
            if (graphicsAPIs == null || graphicsAPIs.Length == 0 || hasVulkan || !hasOpenGLES3 || graphicsAPIs.Length != 1)
            {
                Debug.Log("[ForceOpenGLES3] Setting graphics API to OpenGLES3 only...");
                
                // Disable automatic graphics API selection
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                
                // Set only OpenGLES3
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new UnityEngine.Rendering.GraphicsDeviceType[] 
                { 
                    UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 
                });
                
                // Note: Unity doesn't provide a direct API to set Vulkan deny/allow lists
                // But by removing Vulkan from the graphics APIs list, it won't be used
                
                Debug.Log("[ForceOpenGLES3] ✓ Graphics API locked to OpenGLES3 only.");
                Debug.Log("[ForceOpenGLES3] ✓ Vulkan denied for all Android devices.");
            }
            else
            {
                Debug.Log("[ForceOpenGLES3] ✓ Graphics API already correctly set to OpenGLES3.");
            }
        }
    }

    /// <summary>
    /// Editor script that runs whenever the project settings are modified to ensure OpenGLES3 stays locked.
    /// This aggressively monitors and prevents Vulkan from being added.
    /// </summary>
    [InitializeOnLoad]
    public class ForceOpenGLES3OnLoad
    {
        private static double lastCheckTime = 0;
        private const double CHECK_INTERVAL = 2.0; // Check every 2 seconds

        static ForceOpenGLES3OnLoad()
        {
            // Check immediately on load
            EditorApplication.delayCall += () => CheckAndFixGraphicsAPI(true);
            
            // Monitor various events
            EditorApplication.projectChanged += OnProjectChanged;
            EditorApplication.quitting += OnEditorQuitting;
            EditorApplication.update += OnEditorUpdate;
            
            // Also check when build target changes
            EditorUserBuildSettings.activeBuildTargetChanged += OnBuildTargetChanged;
        }

        static void OnEditorUpdate()
        {
            // Periodic check every few seconds (only when not compiling/playing)
            if (!EditorApplication.isCompiling && !EditorApplication.isPlaying)
            {
                double currentTime = EditorApplication.timeSinceStartup;
                if (currentTime - lastCheckTime > CHECK_INTERVAL)
                {
                    lastCheckTime = currentTime;
                    CheckAndFixGraphicsAPI(false);
                }
            }
        }

        static void OnProjectChanged()
        {
            // Check and fix graphics API settings
            if (!EditorApplication.isCompiling && !EditorApplication.isPlaying)
            {
                CheckAndFixGraphicsAPI(true);
            }
        }

        static void OnBuildTargetChanged()
        {
            // Check when build target changes
            CheckAndFixGraphicsAPI(true);
        }

        static void OnEditorQuitting()
        {
            // Final check before Unity closes
            CheckAndFixGraphicsAPI(true);
        }

        static void CheckAndFixGraphicsAPI(bool logAlways = false)
        {
            // Only check for Android platform
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                return;

            var graphicsAPIs = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            bool hasVulkan = graphicsAPIs != null && System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.Vulkan);
            bool hasOpenGLES3 = graphicsAPIs != null && System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3);
            bool isAuto = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            // Fix needed if: no APIs set, has Vulkan, missing OpenGLES3, auto enabled, or wrong count
            bool needsFix = graphicsAPIs == null || graphicsAPIs.Length == 0 || hasVulkan || !hasOpenGLES3 || isAuto || graphicsAPIs.Length != 1;

            if (needsFix)
            {
                if (graphicsAPIs == null || graphicsAPIs.Length == 0)
                {
                    Debug.LogError("[ForceOpenGLES3] ⚠️ NO GRAPHICS API SET! This will cause issues. Setting OpenGLES3...");
                }
                else if (hasVulkan)
                {
                    Debug.LogError("[ForceOpenGLES3] ⚠️ VULKAN DETECTED! Removing immediately...");
                }
                else if (logAlways)
                {
                    Debug.LogWarning("[ForceOpenGLES3] Graphics API settings need fixing. Locking to OpenGLES3...");
                }
                
                // Force OpenGLES3
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new UnityEngine.Rendering.GraphicsDeviceType[] 
                { 
                    UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 
                });
                
                Debug.Log("[ForceOpenGLES3] ✓ Graphics API locked to OpenGLES3 ONLY. Vulkan is BANNED.");
                
                // Force save project settings
                AssetDatabase.SaveAssets();
                EditorUtility.SetDirty(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/ProjectSettings.asset"));
            }
            else if (logAlways)
            {
                Debug.Log("[ForceOpenGLES3] ✓ Graphics API correctly set to OpenGLES3 only. No Vulkan detected.");
            }
        }
    }

    /// <summary>
    /// Menu item to manually force OpenGLES3 and verify settings
    /// </summary>
    public static class ForceOpenGLES3Menu
    {
        [MenuItem("Tools/AR/Force OpenGLES3 (Remove Vulkan)")]
        public static void ForceOpenGLES3()
        {
            Debug.Log("[ForceOpenGLES3] Manually forcing OpenGLES3...");
            
            // Force OpenGLES3
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new UnityEngine.Rendering.GraphicsDeviceType[] 
            { 
                UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 
            });
            
            // Verify
            var graphicsAPIs = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            bool hasVulkan = System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.Vulkan);
            bool hasOpenGLES3 = System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3);
            
            if (hasVulkan)
            {
                Debug.LogError("[ForceOpenGLES3] ❌ FAILED: Vulkan is still present!");
                EditorUtility.DisplayDialog("Force OpenGLES3", 
                    "ERROR: Vulkan is still in the graphics APIs list!\n\n" +
                    "Please manually remove it:\n" +
                    "Edit > Project Settings > Player > Android > Other Settings > Rendering\n" +
                    "Remove Vulkan from Graphics APIs list", 
                    "OK");
            }
            else if (hasOpenGLES3 && graphicsAPIs.Length == 1)
            {
                Debug.Log("[ForceOpenGLES3] ✓ SUCCESS: OpenGLES3 is the only graphics API.");
                EditorUtility.DisplayDialog("Force OpenGLES3", 
                    "SUCCESS!\n\n" +
                    "Graphics API is now locked to OpenGLES3 only.\n" +
                    "Vulkan has been removed.\n\n" +
                    "Settings will be automatically enforced on every build.", 
                    "OK");
            }
            else
            {
                Debug.LogWarning("[ForceOpenGLES3] ⚠️ Unexpected state. Check Project Settings manually.");
            }
            
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/AR/Verify Graphics API Settings")]
        public static void VerifyGraphicsAPI()
        {
            var graphicsAPIs = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            bool hasVulkan = System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.Vulkan);
            bool hasOpenGLES3 = System.Array.Exists(graphicsAPIs, api => api == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3);
            bool isAuto = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            
            string message = "Current Graphics API Settings:\n\n";
            message += $"Auto Graphics API: {(isAuto ? "ENABLED (BAD!)" : "Disabled (Good)")}\n";
            message += $"APIs in list: {graphicsAPIs.Length}\n";
            
            foreach (var api in graphicsAPIs)
            {
                message += $"  - {api}\n";
            }
            
            if (hasVulkan)
            {
                message += "\n❌ VULKAN DETECTED! This will cause ARCore hardware buffer errors!";
            }
            else if (hasOpenGLES3 && graphicsAPIs.Length == 1 && !isAuto)
            {
                message += "\n✓ Settings are correct! OpenGLES3 only, no Vulkan.";
            }
            else
            {
                message += "\n⚠️ Settings need adjustment.";
            }
            
            Debug.Log($"[ForceOpenGLES3] {message}");
            EditorUtility.DisplayDialog("Graphics API Verification", message, "OK");
        }
    }
}

