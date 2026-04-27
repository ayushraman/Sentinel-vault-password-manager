using System.Windows;
using System.Windows.Controls;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Views.Dialogs;

public partial class SetupRecoveryDialog : Window
{
    private readonly IVaultService _vaultService;
    private readonly IRecoveryService _recoveryService;

    private string? _generatedRecoveryKey;

    private static readonly IReadOnlyList<string> Questions = new[]
    {
        "What was the name of your first pet?",
        "What is your mother's maiden name?",
        "What city were you born in?",
        "What was the name of your elementary school?",
        "What is the make and model of your first car?",
        "What was your childhood nickname?",
        "What is the name of the street you grew up on?",
        "What was the name of your first best friend?",
        "What is your oldest sibling's middle name?",
        "What was the name of your first employer?",
        "What is the name of your favourite childhood movie?",
        "In what city did your parents meet?"
    };

    public SetupRecoveryDialog(IVaultService vaultService, IRecoveryService recoveryService)
    {
        InitializeComponent();
        _vaultService = vaultService;
        _recoveryService = recoveryService;

        // Populate question combo boxes with different selections pre-chosen
        var q1 = Questions.ToList();
        var q2 = Questions.ToList();
        var q3 = Questions.ToList();

        Question1Box.ItemsSource = q1;
        Question2Box.ItemsSource = q2;
        Question3Box.ItemsSource = q3;

        Question1Box.SelectedIndex = 0;
        Question2Box.SelectedIndex = 1;
        Question3Box.SelectedIndex = 2;

        // Track when user actually writes down the key
        KeyWrittenCheck.Checked += (_, _) => { /* allow save */ };

        // Enable/disable recovery key section when checkbox changes
        EnableRecoveryKeyCheck.Checked += (_, _) => SetRecoveryKeyEnabled(true);
        EnableRecoveryKeyCheck.Unchecked += (_, _) => SetRecoveryKeyEnabled(false);

        // Enable/disable questions section when checkbox changes
        EnableQuestionsCheck.Checked += (_, _) => SetQuestionsEnabled(true);
        EnableQuestionsCheck.Unchecked += (_, _) => SetQuestionsEnabled(false);
        SetQuestionsEnabled(false);

        // Show existing recovery configuration if present
        var existing = _recoveryService.LoadRecoveryData();
        if (existing != null)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (existing.HasRecoveryKey) parts.Add("recovery key");
            if (existing.HasSecurityQuestions) parts.Add("security questions");
            ExistingSetupBanner.Visibility = Visibility.Visible;
            ExistingSetupText.Text = $"Already configured: {string.Join(" and ", parts)}. Saving will overwrite the current configuration.";
            RemoveBtn.Visibility = Visibility.Visible;
        }
    }

    private void SetQuestionsEnabled(bool enabled)
    {
        Question1Box.IsEnabled = enabled;
        Answer1Box.IsEnabled = enabled;
        Question2Box.IsEnabled = enabled;
        Answer2Box.IsEnabled = enabled;
        Question3Box.IsEnabled = enabled;
        Answer3Box.IsEnabled = enabled;
    }

    private void GenerateRecoveryKey_Click(object sender, RoutedEventArgs e)
    {
        // Generate a fresh recovery key display (actual encryption happens on Save)
        byte[] keyBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        _generatedRecoveryKey = Services.RecoveryService.FormatRecoveryKey(keyBytes);
        System.Security.Cryptography.CryptographicOperations.ZeroMemory(keyBytes);

        RecoveryKeyText.Text = _generatedRecoveryKey;
        KeyWrittenCheck.IsEnabled = true;
        ShowError(null);
    }

    private void CopyRecoveryKey_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_generatedRecoveryKey))
        {
            ShowError("Generate a recovery key first.");
            return;
        }
        Clipboard.SetText(_generatedRecoveryKey);
        KeyWrittenCheck.IsEnabled = true;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ShowError(null);

        bool useKey = EnableRecoveryKeyCheck.IsChecked == true;
        bool useQuestions = EnableQuestionsCheck.IsChecked == true;

        if (!useKey && !useQuestions)
        {
            ShowError("Please enable at least one recovery method.");
            return;
        }

        if (useKey)
        {
            if (string.IsNullOrEmpty(_generatedRecoveryKey))
            {
                ShowError("Please generate a recovery key first.");
                return;
            }
            if (KeyWrittenCheck.IsChecked != true)
            {
                ShowError("Please confirm that you have written down your recovery key.");
                return;
            }
        }

        if (useQuestions)
        {
            var qA = Question1Box.SelectedItem?.ToString();
            var qB = Question2Box.SelectedItem?.ToString();
            var qC = Question3Box.SelectedItem?.ToString();
            if (qA == qB || qA == qC || qB == qC)
            {
                ShowError("Please select three different security questions.");
                return;
            }
            if (string.IsNullOrWhiteSpace(Answer1Box.Text) ||
                string.IsNullOrWhiteSpace(Answer2Box.Text) ||
                string.IsNullOrWhiteSpace(Answer3Box.Text))
            {
                ShowError("Please answer all three security questions.");
                return;
            }
        }

        // Capture all UI values before going async
        string? keySnapshot = useKey ? _generatedRecoveryKey : null;
        var questionsList = useQuestions ? new List<string>
        {
            Question1Box.SelectedItem?.ToString() ?? "",
            Question2Box.SelectedItem?.ToString() ?? "",
            Question3Box.SelectedItem?.ToString() ?? ""
        } : null;
        var answersList = useQuestions ? new List<string>
        {
            Answer1Box.Text,
            Answer2Box.Text,
            Answer3Box.Text
        } : null;

        SetBusy(true);
        try
        {
            var (vaultKey, _, _) = _vaultService.GetVaultKeyMaterial();
            try
            {
                Models.RecoveryData? data = null;

                if (useKey)
                {
                    byte[] rawKey = Services.RecoveryService.ParseRecoveryKey(keySnapshot!);
                    var (ciphertext, nonce, tag) = EncryptVaultKeyWithRawKey(vaultKey, rawKey);
                    System.Security.Cryptography.CryptographicOperations.ZeroMemory(rawKey);

                    data = new Models.RecoveryData
                    {
                        HasRecoveryKey = true,
                        RecoveryKeyNonce = Convert.ToBase64String(nonce),
                        RecoveryKeyTag = Convert.ToBase64String(tag),
                        VaultKeyByRecoveryKey = Convert.ToBase64String(ciphertext)
                    };
                }

                if (useQuestions)
                {
                    // Copy key so the background thread has its own buffer
                    byte[] vaultKeyCopy = new byte[vaultKey.Length];
                    vaultKey.CopyTo(vaultKeyCopy, 0);
                    Models.RecoveryData? existingData = data;
                    try
                    {
                        // PBKDF2-SHA512 (300k iterations) — off the UI thread
                        data = await Task.Run(() =>
                            _recoveryService.SetupSecurityQuestions(
                                vaultKeyCopy, questionsList!, answersList!, existingData));
                    }
                    finally
                    {
                        System.Security.Cryptography.CryptographicOperations.ZeroMemory(vaultKeyCopy);
                    }
                }

                _recoveryService.Save(data!);
            }
            finally
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(vaultKey);
            }

            MessageBox.Show(
                "Recovery options saved successfully." +
                (useKey ? "\n\nKeep your recovery key safe — it cannot be shown again." : ""),
                "Recovery Saved", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ShowError($"Failed to save recovery: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private (byte[] Ciphertext, byte[] Nonce, byte[] Tag) EncryptVaultKeyWithRawKey(byte[] vaultKey, byte[] rawKey)
    {
        // We need to encrypt vaultKey using rawKey as AES-256-GCM key
        // The RecoveryService doesn't expose encrypt directly, so we use its method via 
        // a temporary setup call. Instead, inline the AES-GCM here.
        byte[] nonce = System.Security.Cryptography.RandomNumberGenerator.GetBytes(12);
        byte[] ciphertext = new byte[vaultKey.Length];
        byte[] tag = new byte[16];

        using var aes = new System.Security.Cryptography.AesGcm(rawKey, 16);
        aes.Encrypt(nonce, vaultKey, ciphertext, tag);
        return (ciphertext, nonce, tag);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "This will permanently remove all recovery settings. You will not be able to recover the vault without your master password.\n\nAre you sure?",
            "Remove Recovery Settings",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            _recoveryService.Delete();
            MessageBox.Show("Recovery settings removed.", "Done",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = false;
        }
    }

    private void SetBusy(bool busy)
    {
        SaveBtn.IsEnabled = !busy;
        CancelBtn.IsEnabled = !busy;
        RemoveBtn.IsEnabled = !busy;
        SavingText.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetRecoveryKeyEnabled(bool enabled)
    {
        GenerateKeyBtn.IsEnabled = enabled;
        CopyKeyBtn.IsEnabled = enabled;
        if (!enabled)
        {
            _generatedRecoveryKey = null;
            RecoveryKeyText.Text = "Click 'Generate Key' to create your recovery key";
            KeyWrittenCheck.IsChecked = false;
            KeyWrittenCheck.IsEnabled = false;
        }
    }

    private void ShowError(string? message)
    {
        ErrorText.Text = message ?? "";
        ErrorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }
}
