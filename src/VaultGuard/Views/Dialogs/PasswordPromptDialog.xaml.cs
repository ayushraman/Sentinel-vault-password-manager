using System.Windows;

namespace SentinelVault.Views.Dialogs;

public partial class PasswordPromptDialog : Window
{
    public string Password { get; private set; } = string.Empty;

    public PasswordPromptDialog(string message)
    {
        InitializeComponent();
        PromptText.Text = message;
        Owner = Application.Current.MainWindow;
        PasswordInput.Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Password = PasswordInput.Password;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
