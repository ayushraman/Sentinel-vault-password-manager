using System.Windows.Input;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels.Base;

namespace SentinelVault.ViewModels;

/// <summary>
/// ViewModel for the first-time vault setup screen.
/// Handles master password creation with confirmation.
/// </summary>
public sealed class SetupViewModel : ViewModelBase
{
    private readonly IVaultService _vaultService;

    private string _masterPassword = string.Empty;
    private string _confirmPassword = string.Empty;
    private string? _errorMessage;
    private bool _isBusy;

    public SetupViewModel(IVaultService vaultService)
    {
        _vaultService = vaultService;
    }

    // ── Events ──────────────────────────────────────────────────

    public event EventHandler? VaultCreated;

    // ── Properties ──────────────────────────────────────────────

    public string MasterPassword
    {
        get => _masterPassword;
        set { SetProperty(ref _masterPassword, value); ErrorMessage = null; }
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set { SetProperty(ref _confirmPassword, value); ErrorMessage = null; }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    // ── Commands ────────────────────────────────────────────────

    public ICommand CreateVaultCommand => new RelayCommand(ExecuteCreateVault, () => !IsBusy);

    private async void ExecuteCreateVault()
    {
        ErrorMessage = null;

        if (string.IsNullOrEmpty(MasterPassword))
        {
            ErrorMessage = "Please enter a master password.";
            return;
        }

        if (MasterPassword != ConfirmPassword)
        {
            ErrorMessage = "Passwords do not match.";
            return;
        }

        IsBusy = true;
        try
        {
            await Task.Run(() => _vaultService.CreateVault(MasterPassword));
            VaultCreated?.Invoke(this, EventArgs.Empty);
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to create vault: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            // Wipe password from memory
            MasterPassword = string.Empty;
            ConfirmPassword = string.Empty;
        }
    }
}
