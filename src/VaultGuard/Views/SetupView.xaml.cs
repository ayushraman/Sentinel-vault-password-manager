using System.Windows.Controls;
using SentinelVault.ViewModels;

namespace SentinelVault.Views;

public partial class SetupView : UserControl
{
    public SetupView()
    {
        InitializeComponent();
    }

    private SetupViewModel? ViewModel => DataContext as SetupViewModel;

    private void PasswordBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ViewModel != null)
            ViewModel.MasterPassword = PasswordBox.Password;
    }

    private void ConfirmPasswordBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ViewModel != null)
            ViewModel.ConfirmPassword = ConfirmPasswordBox.Password;
    }
}
