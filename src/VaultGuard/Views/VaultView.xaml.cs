using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SentinelVault.Models;
using SentinelVault.ViewModels;

namespace SentinelVault.Views;

public partial class VaultView : UserControl
{
    public VaultView()
    {
        InitializeComponent();
    }

    private VaultViewModel? ViewModel => DataContext as VaultViewModel;

    private void EntryCard_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is PasswordEntry entry)
        {
            if (ViewModel != null)
                ViewModel.SelectedEntry = entry;
        }
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PasswordEntry entry && ViewModel != null)
        {
            ViewModel.SelectedEntry = entry;
            ViewModel.EditEntryCommand.Execute(null);
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PasswordEntry entry && ViewModel != null)
        {
            ViewModel.SelectedEntry = entry;
            ViewModel.DeleteEntryCommand.Execute(null);
        }
    }

    private void CopyUsername_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string username && ViewModel != null)
        {
            ViewModel.SelectedEntry = ViewModel.Entries.FirstOrDefault(x => x.Username == username);
            ViewModel.CopyUsernameCommand.Execute(null);
        }
    }

    private void CopyPassword_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string password && ViewModel != null)
        {
            // Find entry with this password to select it
            var entry = ViewModel.Entries.FirstOrDefault(x => x.Password == password);
            if (entry != null) ViewModel.SelectedEntry = entry;
            ViewModel.CopyPasswordCommand.Execute(null);
        }
    }

    private void TogglePassword_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not PasswordEntry entry) return;

        // Navigate: Button -> StackPanel -> Grid to find the password TextBox
        if (btn.Parent is not StackPanel sp || sp.Parent is not Grid grid) return;

        foreach (UIElement child in grid.Children)
        {
            if (child is TextBox tb && Grid.GetRow(tb) == 1 && Grid.GetColumn(tb) == 1)
            {
                bool isMasked = tb.Text.Length > 0 && tb.Text.All(c => c == '●');
                tb.Text = isMasked ? entry.Password : new string('●', entry.Password.Length);
                break;
            }
        }
    }

    private void ToggleFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PasswordEntry entry && ViewModel != null)
        {
            ViewModel.ToggleFavoriteCommand.Execute(entry);
        }
    }
}
