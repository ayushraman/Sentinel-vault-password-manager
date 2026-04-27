using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Views.Dialogs
{
    public partial class RecoverVaultDialog : Window
    {
        private readonly IVaultService _vaultService;
        private readonly IRecoveryService _recoveryService;
        private RecoveryData? _recoveryData;

        public RecoverVaultDialog(IVaultService vaultService, IRecoveryService recoveryService)
        {
            InitializeComponent();

            _vaultService = vaultService;
            _recoveryService = recoveryService;

            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _recoveryData = _recoveryService.LoadRecoveryData();

            bool hasKey = _recoveryData?.HasRecoveryKey == true;
            bool hasQns = _recoveryData?.HasSecurityQuestions == true;

            // Neither method configured — disable recovery entirely
            if (!hasKey && !hasQns)
            {
                ShowError("No recovery options have been configured for this vault.");
                RecoverBtn.IsEnabled = false;
                return;
            }

            // Only one method available — hide the selector (no choice to make)
            if (hasKey != hasQns)
                MethodSelectorStack.Visibility = Visibility.Collapsed;

            if (!hasKey && hasQns)
                UseQuestionsRadio.IsChecked = true;
            else
                UseRecoveryKeyRadio.IsChecked = true;

            if (hasQns && _recoveryData!.SecurityQuestions != null)
            {
                Q1Label.Text = _recoveryData.SecurityQuestions.ElementAtOrDefault(0) ?? "Question 1";
                Q2Label.Text = _recoveryData.SecurityQuestions.ElementAtOrDefault(1) ?? "Question 2";
                Q3Label.Text = _recoveryData.SecurityQuestions.ElementAtOrDefault(2) ?? "Question 3";
            }

            UpdateMethodPanels();
        }

        private void Method_Changed(object sender, RoutedEventArgs e) => UpdateMethodPanels();

        private void UpdateMethodPanels()
        {
            // Guard: panels may not yet exist during InitializeComponent
            if (RecoveryKeyPanel == null || QuestionsPanel == null) return;

            bool useKey = UseRecoveryKeyRadio.IsChecked == true;
            RecoveryKeyPanel.Visibility = useKey ? Visibility.Visible : Visibility.Collapsed;
            QuestionsPanel.Visibility = useKey ? Visibility.Collapsed : Visibility.Visible;
        }

        private void NewPassword_Changed(object sender, RoutedEventArgs e)
        {
            // clear error on typing
            HideError();
        }

        private static readonly Regex PasswordPolicy = new Regex(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?]).{12,}$");

        private async void Recover_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (_recoveryData == null)
            {
                ShowError("No recovery data found.");
                return;
            }

            bool useKey = UseRecoveryKeyRadio.IsChecked == true;
            string newPassword = NewPasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            if (string.IsNullOrEmpty(newPassword))
            {
                ShowError("Please enter a new master password.");
                return;
            }
            if (!PasswordPolicy.IsMatch(newPassword))
            {
                ShowError("Password must be at least 12 characters with uppercase, lowercase, digit, and symbol.");
                return;
            }
            if (newPassword != confirmPassword)
            {
                ShowError("Passwords do not match.");
                return;
            }

            SetBusy(true);

            try
            {
                byte[] vaultKey;

                if (useKey)
                {
                    string formatted = RecoveryKeyInput.Text.Trim();
                    if (string.IsNullOrEmpty(formatted))
                    {
                        ShowError("Please enter your recovery key.");
                        SetBusy(false);
                        return;
                    }
                    vaultKey = await Task.Run(() => _recoveryService.DecryptWithRecoveryKey(formatted, _recoveryData));
                }
                else
                {
                    string ans1 = Ans1Box.Text.Trim();
                    string ans2 = Ans2Box.Text.Trim();
                    string ans3 = Ans3Box.Text.Trim();

                    if (string.IsNullOrEmpty(ans1) || string.IsNullOrEmpty(ans2) || string.IsNullOrEmpty(ans3))
                    {
                        ShowError("Please fill in all three security answers.");
                        SetBusy(false);
                        return;
                    }
                    vaultKey = await Task.Run(() =>
                        _recoveryService.DecryptWithAnswers(new System.Collections.Generic.List<string> { ans1, ans2, ans3 }, _recoveryData));
                }

                await Task.Run(() => _vaultService.RecoverVault(vaultKey, newPassword));
                Array.Clear(vaultKey, 0, vaultKey.Length);

                DialogResult = true;
            }
            catch (CryptographicException)
            {
                ShowError(useKey
                    ? "Invalid recovery key. Please check and try again."
                    : "Incorrect answers. Please try again.");
            }
            catch (Exception ex)
            {
                ShowError("Recovery failed: " + ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
            ErrorBorder.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
        }

        private void SetBusy(bool busy)
        {
            RecoverBtn.IsEnabled = !busy;
            CancelBtn.IsEnabled = !busy;
            BusyText.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
