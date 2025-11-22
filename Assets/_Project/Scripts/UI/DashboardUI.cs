using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HVACSalesAR.Core;

namespace HVACSalesAR.UI
{
    /// <summary>
    /// Main dashboard UI - big buttons for field technicians
    /// Clean, salesman-friendly interface
    /// </summary>
    public class DashboardUI : MonoBehaviour
    {
        [Header("User Info Display")]
        [SerializeField] private TextMeshProUGUI userNameText;
        [SerializeField] private TextMeshProUGUI companyText;
        [SerializeField] private TextMeshProUGUI cityText;
        [SerializeField] private TextMeshProUGUI utilityProviderText;

        [Header("Primary Action Buttons")]
        [SerializeField] private Button scanRoomsButton;
        [SerializeField] private Button fitCheckButton;
        [SerializeField] private Button calcLoadButton;
        [SerializeField] private Button summaryButton;

        [Header("Secondary Buttons")]
        [SerializeField] private Button ocrScannerButton;
        [SerializeField] private Button equipmentDatabaseButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button logoutButton;

        [Header("Status Display")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Image arStatusIndicator;
        [SerializeField] private Color arSupportedColor = Color.green;
        [SerializeField] private Color arUnsupportedColor = Color.red;

        private void Start()
        {
            SetupUI();
            SetupButtonListeners();
            UpdateUserInfo();
        }

        private void SetupUI()
        {
            // Update AR status indicator
            if (arStatusIndicator != null)
            {
                arStatusIndicator.color = AppManager.Instance.IsARSupported 
                    ? arSupportedColor 
                    : arUnsupportedColor;
            }

            // Show AR status message
            if (!AppManager.Instance.IsARSupported)
            {
                statusText.text = "⚠ AR not available - using manual entry mode";
                statusText.color = Color.yellow;
            }
            else
            {
                statusText.text = "✓ AR Ready";
                statusText.color = Color.green;
            }
        }

        private void SetupButtonListeners()
        {
            // Primary workflow buttons
            scanRoomsButton?.onClick.AddListener(OnScanRoomsClicked);
            fitCheckButton?.onClick.AddListener(OnFitCheckClicked);
            calcLoadButton?.onClick.AddListener(OnCalcLoadClicked);
            summaryButton?.onClick.AddListener(OnSummaryClicked);

            // Secondary buttons
            ocrScannerButton?.onClick.AddListener(OnOCRScannerClicked);
            equipmentDatabaseButton?.onClick.AddListener(OnEquipmentDatabaseClicked);
            settingsButton?.onClick.AddListener(OnSettingsClicked);
            logoutButton?.onClick.AddListener(OnLogoutClicked);
        }

        private void UpdateUserInfo()
        {
            var user = AppManager.Instance.CurrentUser;
            var city = AppManager.Instance.CurrentCity;

            if (user != null)
            {
                userNameText.text = user.Name;
                companyText.text = user.Company;
            }

            if (city != null)
            {
                cityText.text = $"{city.CityName}, {city.State}";
                utilityProviderText.text = $"Utility: {city.UtilityProvider}";
            }
        }

        // ==================== PRIMARY BUTTONS ====================

        private void OnScanRoomsClicked()
        {
            Debug.Log("[Dashboard] Scan Rooms clicked");
            AppManager.Instance.StartARRoomScan();
        }

        private void OnFitCheckClicked()
        {
            Debug.Log("[Dashboard] Fit Check clicked");
            AppManager.Instance.StartAREquipmentPlacement();
        }

        private void OnCalcLoadClicked()
        {
            Debug.Log("[Dashboard] Calc Load clicked");
            // Direct to load calculator (uses scanned room data if available)
            AppManager.Instance.ShowSummary();
        }

        private void OnSummaryClicked()
        {
            Debug.Log("[Dashboard] Summary clicked");
            AppManager.Instance.ShowSummary();
        }

        // ==================== SECONDARY BUTTONS ====================

        private void OnOCRScannerClicked()
        {
            Debug.Log("[Dashboard] OCR Scanner clicked");
            AppManager.Instance.StartOCRScanner();
        }

        private void OnEquipmentDatabaseClicked()
        {
            Debug.Log("[Dashboard] Equipment Database clicked");
            // TODO: Open equipment browser scene
        }

        private void OnSettingsClicked()
        {
            Debug.Log("[Dashboard] Settings clicked");
            // TODO: Open settings panel
        }

        private void OnLogoutClicked()
        {
            Debug.Log("[Dashboard] Logout clicked");
            
            // Confirm logout
            if (ShowConfirmDialog("Logout", "Are you sure you want to logout?"))
            {
                AppManager.Instance.Logout();
            }
        }

        /// <summary>
        /// Simple confirmation dialog (replace with proper UI dialog)
        /// </summary>
        private bool ShowConfirmDialog(string title, string message)
        {
            // For now, just logout directly
            // In production, show a proper UI dialog
            return true;
        }
    }
}

