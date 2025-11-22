using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HVACSalesAR.Core;

namespace HVACSalesAR.UI
{
    /// <summary>
    /// City selection UI - Salt Lake City, Denver, or Boise
    /// Auto-detects location if GPS available
    /// </summary>
    public class CitySelectUI : MonoBehaviour
    {
        [Header("City Buttons")]
        [SerializeField] private Button saltLakeCityButton;
        [SerializeField] private Button denverButton;
        [SerializeField] private Button boiseButton;
        [SerializeField] private Button autoDetectButton;

        [Header("City Info Display")]
        [SerializeField] private TextMeshProUGUI selectedCityText;
        [SerializeField] private TextMeshProUGUI utilityProviderText;
        [SerializeField] private TextMeshProUGUI climateZoneText;
        [SerializeField] private Image cityImage;

        [Header("Confirmation")]
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        [Header("Status")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private GameObject loadingPanel;

        private CityConfig selectedCity;
        private bool isAutoDetecting = false;

        private void Start()
        {
            SetupButtonListeners();
            AttemptAutoDetect();
        }

        private void SetupButtonListeners()
        {
            saltLakeCityButton?.onClick.AddListener(() => SelectCity("salt_lake_city"));
            denverButton?.onClick.AddListener(() => SelectCity("denver"));
            boiseButton?.onClick.AddListener(() => SelectCity("boise"));
            autoDetectButton?.onClick.AddListener(OnAutoDetectClicked);

            confirmButton?.onClick.AddListener(OnConfirmClicked);
            backButton?.onClick.AddListener(OnBackClicked);

            // Initially disable confirm until city selected
            if (confirmButton != null)
                confirmButton.interactable = false;
        }

        /// <summary>
        /// Attempt auto-detection on start
        /// </summary>
        private void AttemptAutoDetect()
        {
            if (Input.location.isEnabledByUser)
            {
                ShowStatus("Detecting location...", Color.yellow);
                StartCoroutine(AutoDetectLocationCoroutine());
            }
            else
            {
                ShowStatus("Select your city", Color.white);
            }
        }

        /// <summary>
        /// Manual auto-detect button click
        /// </summary>
        private void OnAutoDetectClicked()
        {
            if (isAutoDetecting)
                return;

            if (!Input.location.isEnabledByUser)
            {
                ShowStatus("⚠ Location permission required", Color.red);
                return;
            }

            StartCoroutine(AutoDetectLocationCoroutine());
        }

        /// <summary>
        /// Auto-detect location using GPS
        /// </summary>
        private System.Collections.IEnumerator AutoDetectLocationCoroutine()
        {
            isAutoDetecting = true;
            ShowStatus("Starting GPS...", Color.yellow);

            if (loadingPanel != null)
                loadingPanel.SetActive(true);

            // Start location service
            Input.location.Start(100f, 1f); // 100m accuracy, 1m distance filter

            // Wait for initialization (max 20 seconds)
            int maxWait = 20;
            while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
            {
                yield return new WaitForSeconds(1);
                maxWait--;
            }

            if (maxWait < 1)
            {
                ShowStatus("⚠ GPS timeout - select city manually", Color.red);
                isAutoDetecting = false;
                if (loadingPanel != null)
                    loadingPanel.SetActive(false);
                yield break;
            }

            if (Input.location.status == LocationServiceStatus.Failed)
            {
                ShowStatus("⚠ GPS failed - select city manually", Color.red);
                isAutoDetecting = false;
                if (loadingPanel != null)
                    loadingPanel.SetActive(false);
                yield break;
            }

            // Get location
            var location = Input.location.lastData;
            float latitude = location.latitude;
            float longitude = location.longitude;

            Debug.Log($"[CitySelect] GPS: {latitude:F4}, {longitude:F4}");

            // Detect nearest city
            var detectedCity = CityConfig.DetectCity(latitude, longitude);

            if (detectedCity != null)
            {
                SelectCity(detectedCity.CityId);
                ShowStatus($"✓ Detected: {detectedCity.CityName}", Color.green);
            }
            else
            {
                ShowStatus("⚠ Location outside service area", Color.yellow);
            }

            Input.location.Stop();
            isAutoDetecting = false;

            if (loadingPanel != null)
                loadingPanel.SetActive(false);
        }

        /// <summary>
        /// Select a city by ID
        /// </summary>
        private void SelectCity(string cityId)
        {
            selectedCity = CityConfig.GetCityById(cityId);

            if (selectedCity == null)
            {
                Debug.LogError($"City not found: {cityId}");
                return;
            }

            // Update UI
            UpdateCityInfo();

            // Enable confirm button
            if (confirmButton != null)
                confirmButton.interactable = true;

            // Highlight selected button
            HighlightSelectedButton(cityId);

            // Haptic feedback
            Handheld.Vibrate();
        }

        /// <summary>
        /// Update city information display
        /// </summary>
        private void UpdateCityInfo()
        {
            if (selectedCityText != null)
                selectedCityText.text = $"{selectedCity.CityName}, {selectedCity.State}";

            if (utilityProviderText != null)
                utilityProviderText.text = $"Utility Provider: {selectedCity.UtilityProvider}";

            if (climateZoneText != null)
            {
                climateZoneText.text = $"Climate Zone: {selectedCity.ClimateZone}\n" +
                                      $"Winter Design: {selectedCity.WinterDesignTemp}°F\n" +
                                      $"Summer Design: {selectedCity.SummerDesignTemp}°F\n" +
                                      $"Elevation: {selectedCity.ElevationFeet:N0} ft";
            }
        }

        /// <summary>
        /// Highlight the selected city button
        /// </summary>
        private void HighlightSelectedButton(string cityId)
        {
            // Reset all buttons
            ResetButtonColor(saltLakeCityButton);
            ResetButtonColor(denverButton);
            ResetButtonColor(boiseButton);

            // Highlight selected
            Button selectedButton = cityId switch
            {
                "salt_lake_city" => saltLakeCityButton,
                "denver" => denverButton,
                "boise" => boiseButton,
                _ => null
            };

            if (selectedButton != null)
            {
                var colors = selectedButton.colors;
                colors.normalColor = new Color(0.2f, 0.6f, 1f); // Highlight blue
                selectedButton.colors = colors;
            }
        }

        private void ResetButtonColor(Button button)
        {
            if (button == null) return;
            
            var colors = button.colors;
            colors.normalColor = Color.white;
            button.colors = colors;
        }

        /// <summary>
        /// Confirm city selection and proceed
        /// </summary>
        private void OnConfirmClicked()
        {
            if (selectedCity == null)
            {
                ShowStatus("⚠ Please select a city", Color.red);
                return;
            }

            // Set in AppManager
            AppManager.Instance.SetCity(selectedCity);

            ShowStatus($"✓ {selectedCity.CityName} selected", Color.green);

            // Navigate to dashboard
            Invoke(nameof(GoToDashboard), 0.5f);
        }

        private void GoToDashboard()
        {
            AppManager.Instance.GoToDashboard();
        }

        private void OnBackClicked()
        {
            AppManager.Instance.GoToLogin();
        }

        private void ShowStatus(string message, Color color)
        {
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = color;
            }
        }
    }
}

