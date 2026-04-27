using System.Windows;

namespace SentinelVault.Views.Dialogs;

public partial class ChangeMasterPasswordDialog : Window
{
    public string CurrentPassword { get; private set; } = string.Empty;
    public string NewPassword { get; private set; } = string.Empty;

    public ChangeMasterPasswordDialog()
    {
        InitializeComponent();
        CurrentPasswordBox.Focus();
    }

    private void Change_Click(object sender, RoutedEventArgs e)
    {
        string current = CurrentPasswordBox.Password;
        string newPwd = NewPasswordBox.Password;
        string confirm = ConfirmPasswordBox.Password;

        if (string.IsNullOrEmpty(current))
        {
            ShowError("Current password is required.");
            return;
        }

        if (string.IsNullOrEmpty(newPwd))
        {
            ShowError("New password is required.");
            return;
        }

        if (newPwd.Length < 12)
        {
            ShowError("New password must be at least 12 characters.");
            return;
        }

        if (newPwd != confirm)
        {
            ShowError("New passwords do not match.");
            return;
        }

        if (current == newPwd)
        {
            ShowError("New password must be different from current password.");
            return;
        }

        CurrentPassword = current;
        NewPassword = newPwd;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
