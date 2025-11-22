using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HVACSalesAR.Core;

namespace HVACSalesAR.UI
{
    /// <summary>
    /// Simplified Dashboard UI for testing
    /// </summary>
    public class DashboardUI_Simple : MonoBehaviour
    {
        [Header("Primary Action Buttons")]
        [SerializeField] private Button scanRoomsButton;

        [Header("Status Display")]
        [SerializeField] private TextMeshProUGUI statusText;

        private void Start()
        {
            SetupButtonListeners();
            ShowStatus();
        }

        private void SetupButtonListeners()
        {
            if (scanRoomsButton != null)
            {
                scanRoomsButton.onClick.AddListener(OnScanRoomsClicked);
                Debug.Log("[DashboardUI] Scan Rooms button linked!");
            }
            else
            {
                Debug.LogWarning("[DashboardUI] Scan Rooms button not assigned!");
            }
        }

        private void ShowStatus()
        {
            if (statusText != null)
            {
                if (AppManager.Instance.IsARSupported)
                {
                    statusText.text = "✓ AR Ready - Tap SCAN ROOMS to start";
                }
                else
                {
                    statusText.text = "⚠ AR not available on PC - use Android device";
                }
            }
        }

        private void OnScanRoomsClicked()
        {
            Debug.Log("[Dashboard] ✓ SCAN ROOMS button clicked!");
            
            if (AppManager.Instance != null)
            {
                Debug.Log("[Dashboard] Starting AR Room Scan...");
                AppManager.Instance.StartARRoomScan();
            }
            else
            {
                Debug.LogError("[Dashboard] AppManager not found!");
            }
        }
    }
}

