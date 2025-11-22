using UnityEngine;
using UnityEngine.SceneManagement;

namespace HVACSalesAR.Core
{
    /// <summary>
    /// Central application manager - persistent singleton across scenes
    /// Handles app lifecycle, scene transitions, and global state
    /// </summary>
    public class AppManager : MonoBehaviour
    {
        private static AppManager instance;
        public static AppManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[AppManager]");
                    instance = go.AddComponent<AppManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Scene Names")]
        public string loginScene = "01_Login";
        public string citySelectScene = "02_CitySelect";
        public string dashboardScene = "03_Dashboard";
        public string arRoomScanScene = "04_ARRoomScan";
        public string arEquipmentScene = "05_AREquipmentPlace";
        public string ocrScene = "06_OCRScanner";
        public string summaryScene = "07_Summary";

        [Header("Debug Settings")]
        [SerializeField] private bool skipLogin = false;
        [SerializeField] private bool verboseLogging = true;

        // Global state
        public UserSession CurrentUser { get; private set; }
        public CityConfig CurrentCity { get; private set; }
        public bool IsARSupported { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            Initialize();
        }

        private void Initialize()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            CheckARSupport();

            if (verboseLogging)
            {
                Debug.Log($"[AppManager] Initialized - Platform: {Application.platform}");
                Debug.Log($"[AppManager] AR Support: {IsARSupported}");
            }
        }

        private void CheckARSupport()
        {
#if UNITY_ANDROID || UNITY_IOS
            try
            {
                // Simple check - AR is supported if we're on Android/iOS
                IsARSupported = true;
            }
            catch
            {
                IsARSupported = false;
            }
#else
            IsARSupported = false;
#endif
        }

        /// <summary>
        /// Set current user session after login
        /// </summary>
        public void SetUser(UserSession user)
        {
            CurrentUser = user;
            if (verboseLogging)
                Debug.Log($"[AppManager] User set: {user.Name} ({user.UserId})");
        }

        /// <summary>
        /// Set current city configuration
        /// </summary>
        public void SetCity(CityConfig city)
        {
            CurrentCity = city;
            if (verboseLogging)
                Debug.Log($"[AppManager] City set: {city.CityName} - {city.UtilityProvider}");
        }

        /// <summary>
        /// Navigate to login scene
        /// </summary>
        public void GoToLogin()
        {
            LoadScene(loginScene);
        }

        /// <summary>
        /// Navigate to city selection
        /// </summary>
        public void GoToCitySelect()
        {
            if (skipLogin && CurrentUser == null)
            {
                // Create test user
                CurrentUser = new UserSession
                {
                    UserId = "test001",
                    Name = "Test Technician",
                    Company = "HVAC Pro Services"
                };
            }

            LoadScene(citySelectScene);
        }

        /// <summary>
        /// Navigate to main dashboard
        /// </summary>
        public void GoToDashboard()
        {
            if (CurrentUser == null || CurrentCity == null)
            {
                Debug.LogError("[AppManager] Cannot go to dashboard - user or city not set");
                GoToLogin();
                return;
            }

            LoadScene(dashboardScene);
        }

        /// <summary>
        /// Start AR room scanning session
        /// </summary>
        public void StartARRoomScan()
        {
            if (!IsARSupported)
            {
                Debug.LogWarning("[AppManager] AR not supported - using 2D fallback mode");
                // TODO: Load 2D floor plan drawing scene
            }

            LoadScene(arRoomScanScene);
        }

        /// <summary>
        /// Start AR equipment placement
        /// </summary>
        public void StartAREquipmentPlacement()
        {
            if (!IsARSupported)
            {
                Debug.LogWarning("[AppManager] AR not supported - using manual entry mode");
            }

            LoadScene(arEquipmentScene);
        }

        /// <summary>
        /// Start OCR data plate scanner
        /// </summary>
        public void StartOCRScanner()
        {
            LoadScene(ocrScene);
        }

        /// <summary>
        /// Show final summary and export
        /// </summary>
        public void ShowSummary()
        {
            LoadScene(summaryScene);
        }

        /// <summary>
        /// Load scene with transition
        /// </summary>
        public void LoadScene(string sceneName)
        {
            if (verboseLogging)
                Debug.Log($"[AppManager] Loading scene: {sceneName}");

            SceneManager.LoadScene(sceneName);
        }

        /// <summary>
        /// Logout and return to login screen
        /// </summary>
        public void Logout()
        {
            CurrentUser = null;
            CurrentCity = null;
            GoToLogin();
        }

        /// <summary>
        /// Quit application
        /// </summary>
        public void QuitApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

