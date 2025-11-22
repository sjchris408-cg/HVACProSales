using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HVACSalesAR.Core;

namespace HVACSalesAR.UI
{
    /// <summary>
    /// Login screen UI
    /// Simple user ID + company name entry for technicians
    /// </summary>
    public class LoginUI : MonoBehaviour
    {
        [Header("Input Fields")]
        [SerializeField] private TMP_InputField userIdField;
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private TMP_InputField companyField;
        [SerializeField] private TMP_InputField emailField;

        [Header("Buttons")]
        [SerializeField] private Button loginButton;
        [SerializeField] private Button quickLoginButton; // For testing

        [Header("Status")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private GameObject loadingPanel;

        [Header("Branding")]
        [SerializeField] private Image companyLogo;
        [SerializeField] private TextMeshProUGUI appTitleText;
        [SerializeField] private TextMeshProUGUI versionText;

        private void Start()
        {
            SetupUI();
            SetupButtonListeners();
            
            // Auto-fill for testing
#if UNITY_EDITOR
            userIdField.text = "TECH001";
            nameField.text = "John Smith";
            companyField.text = "HVAC Pro Services";
            emailField.text = "john@hvacpro.com";
#endif
        }

        private void SetupUI()
        {
            if (appTitleText != null)
                appTitleText.text = "HVAC Pro Sales";

            if (versionText != null)
                versionText.text = $"v{Application.version}";

            if (loadingPanel != null)
                loadingPanel.SetActive(false);

            // Focus on first field
            userIdField?.Select();
        }

        private void SetupButtonListeners()
        {
            loginButton?.onClick.AddListener(OnLoginClicked);
            quickLoginButton?.onClick.AddListener(OnQuickLoginClicked);

            // Enter key submits
            userIdField?.onSubmit.AddListener((_) => nameField?.Select());
            nameField?.onSubmit.AddListener((_) => companyField?.Select());
            companyField?.onSubmit.AddListener((_) => emailField?.Select());
            emailField?.onSubmit.AddListener((_) => OnLoginClicked());
        }

        private void OnLoginClicked()
        {
            string userId = userIdField.text.Trim();
            string name = nameField.text.Trim();
            string company = companyField.text.Trim();
            string email = emailField.text.Trim();

            // Validation
            if (string.IsNullOrEmpty(userId))
            {
                ShowError("Please enter User ID");
                userIdField.Select();
                return;
            }

            if (string.IsNullOrEmpty(name))
            {
                ShowError("Please enter your name");
                nameField.Select();
                return;
            }

            if (string.IsNullOrEmpty(company))
            {
                ShowError("Please enter company name");
                companyField.Select();
                return;
            }

            // Create user session
            var user = UserSession.Create(userId, name, company, email);

            if (!user.IsValid())
            {
                ShowError("Invalid user information");
                return;
            }

            // Set in AppManager
            AppManager.Instance.SetUser(user);

            // Show success
            ShowStatus($"Welcome, {name}!", Color.green);

            // Navigate to city selection
            Invoke(nameof(GoToCitySelect), 1f);
        }

        private void OnQuickLoginClicked()
        {
            // Quick login for testing
            var user = UserSession.Create(
                "TEST001",
                "Test Technician",
                "HVAC Pro Services",
                "test@hvacpro.com"
            );

            AppManager.Instance.SetUser(user);
            GoToCitySelect();
        }

        private void GoToCitySelect()
        {
            if (loadingPanel != null)
                loadingPanel.SetActive(true);

            AppManager.Instance.GoToCitySelect();
        }

        private void ShowError(string message)
        {
            if (statusText != null)
            {
                statusText.text = "⚠ " + message;
                statusText.color = Color.red;
            }

            // Haptic feedback
            Handheld.Vibrate();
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

