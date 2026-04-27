using System.Windows.Input;
using System.Windows.Threading;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels.Base;

namespace SentinelVault.ViewModels;

/// <summary>
/// ViewModel for the vault unlock screen.
/// Handles brute-force protection with exponential backoff.
/// </summary>
public sealed class UnlockViewModel : ViewModelBase
{
    private readonly IVaultService _vaultService;
    private readonly AppConfig _config;
    private readonly bool _hasRecovery;

    private string _masterPassword = string.Empty;
    private string? _errorMessage;
    private bool _isBusy;
    private int _failedAttempts;
    private bool _isLockedOut;
    private int _lockoutRemainingSeconds;
    private DispatcherTimer? _lockoutTimer;

    public UnlockViewModel(IVaultService vaultService, AppConfig config, bool hasRecovery = false)
    {
        _vaultService = vaultService;
        _config = config;
        _hasRecovery = hasRecovery;
    }

    // ── Events ──────────────────────────────────────────────────

    public event EventHandler? UnlockSucceeded;    public event EventHandler? ForgotPasswordRequested;
    // ── Properties ──────────────────────────────────────────────

    public string MasterPassword
    {
        get => _masterPassword;
        set { SetProperty(ref _masterPassword, value); ErrorMessage = null; }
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

    public bool IsLockedOut
    {
        get => _isLockedOut;
        set => SetProperty(ref _isLockedOut, value);
    }

    public int LockoutRemainingSeconds
    {
        get => _lockoutRemainingSeconds;
        set => SetProperty(ref _lockoutRemainingSeconds, value);
    }

    public int FailedAttempts => _failedAttempts;
    public bool HasRecovery => _hasRecovery;

    // ── Commands ────────────────────────────────────────────────

    public ICommand UnlockCommand => new RelayCommand(ExecuteUnlock, () => !IsBusy && !IsLockedOut);
    public ICommand ForgotPasswordCommand => new RelayCommand(() => ForgotPasswordRequested?.Invoke(this, EventArgs.Empty));

    private async void ExecuteUnlock()
    {
        ErrorMessage = null;

        if (string.IsNullOrEmpty(MasterPassword))
        {
            ErrorMessage = "Please enter your master password.";
            return;
        }

        IsBusy = true;
        try
        {
            await Task.Run(() => _vaultService.UnlockVault(MasterPassword));
            _failedAttempts = 0;
            UnlockSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (UnauthorizedAccessException)
        {
            _failedAttempts++;
            OnPropertyChanged(nameof(FailedAttempts));

            if (_failedAttempts >= _config.MaxFailedAttempts)
            {
                StartLockout();
                ErrorMessage = $"Too many failed attempts. Locked for {_lockoutRemainingSeconds} seconds.";
            }
            else
            {
                int remaining = _config.MaxFailedAttempts - _failedAttempts;
                ErrorMessage = $"Invalid master password. {remaining} attempt(s) remaining.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            MasterPassword = string.Empty;
        }
    }

    private void StartLockout()
    {
        // Exponential backoff: base * 2^(failures - maxAttempts)
        int lockoutBase = _config.LockoutBaseSeconds;
        int exponent = _failedAttempts - _config.MaxFailedAttempts;
        LockoutRemainingSeconds = lockoutBase * (int)Math.Pow(2, Math.Min(exponent, 5));
        IsLockedOut = true;

        _lockoutTimer?.Stop();
        _lockoutTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _lockoutTimer.Tick += (_, _) =>
        {
            LockoutRemainingSeconds--;
            if (LockoutRemainingSeconds <= 0)
            {
                _lockoutTimer.Stop();
                IsLockedOut = false;
                ErrorMessage = null;
            }
            else
            {
                ErrorMessage = $"Too many failed attempts. Try again in {LockoutRemainingSeconds}s.";
            }
        };
        _lockoutTimer.Start();
    }
}
