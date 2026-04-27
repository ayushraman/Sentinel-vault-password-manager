using System.Windows;
using System.Windows.Input;
using SentinelVault.ViewModels;

namespace SentinelVault.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            ViewModel?.OnMinimized();
        }
    }

    private void Window_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        ViewModel?.ResetInactivity();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        ViewModel?.ResetInactivity();
    }
}
