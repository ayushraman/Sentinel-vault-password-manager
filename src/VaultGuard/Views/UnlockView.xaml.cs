using System.Windows.Controls;
using SentinelVault.ViewModels;

namespace SentinelVault.Views;

public partial class UnlockView : UserControl
{
    public UnlockView()
    {
        InitializeComponent();
    }

    private UnlockViewModel? ViewModel => DataContext as UnlockViewModel;

    private void PasswordBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ViewModel != null)
            ViewModel.MasterPassword = PasswordBox.Password;
    }
}
