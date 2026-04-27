using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels.Base;
using SentinelVault.Views.Dialogs;

namespace SentinelVault.ViewModels;

/// <summary>
/// Orchestrates the application's top-level state machine:
///   Setup → Unlock → Vault → (Lock → Unlock)
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly IVaultService _vaultService;
    private readonly IConfigService _configService;
    private readonly IInactivityService _inactivityService;
    private readonly IClipboardService _clipboardService;
    private readonly IExportService _exportService;
    private readonly IPasswordGeneratorService _generatorService;
    private readonly IRecoveryService _recoveryService;

    private ViewModelBase _currentView = null!;
    private string _statusMessage = "Ready";
    private string _currentTime = DateTime.Now.ToString("M/d/yyyy, h:mm:ss tt");
    private AppConfig _config;
    private DispatcherTimer? _clockTimer;

    public MainViewModel(
        IVaultService vaultService,
        IConfigService configService,
        IInactivityService inactivityService,
        IClipboardService clipboardService,
        IExportService exportService,
        IPasswordGeneratorService generatorService,
        IRecoveryService recoveryService)
    {
        _vaultService = vaultService;
        _configService = configService;
        _inactivityService = inactivityService;
        _clipboardService = clipboardService;
        _exportService = exportService;
        _generatorService = generatorService;
        _recoveryService = recoveryService;

        _config = _configService.Load();

        // Wire up inactivity timeout
        _inactivityService.InactivityTimeout += OnInactivityTimeout;

        // Start the clock
        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => CurrentTime = DateTime.Now.ToString("M/d/yyyy, h:mm:ss tt");
        _clockTimer.Start();

        // Determine initial view
        if (_vaultService.VaultExists())
            NavigateToUnlock();
        else
            NavigateToSetup();
    }

    // ── Properties ──────────────────────────────────────────────

    public ViewModelBase CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string CurrentTime
    {
        get => _currentTime;
        set => SetProperty(ref _currentTime, value);
    }

    public AppConfig Config => _config;
    public string Title => _vaultService.IsUnlocked
        ? "Password Manager - Local Storage"
        : "Password Manager - Locked";

    // ── Commands ────────────────────────────────────────────────

    public ICommand LockCommand => new RelayCommand(ExecuteLock, () => _vaultService.IsUnlocked);
    public ICommand ExitCommand => new RelayCommand(() => Application.Current.Shutdown());

    // Keyboard shortcut commands — route to VaultViewModel if active
    public ICommand NewEntryShortcutCommand => new RelayCommand(
        () => { if (CurrentView is VaultViewModel vm) vm.NewEntryCommand.Execute(null); },
        () => CurrentView is VaultViewModel);

    public ICommand LockShortcutCommand => new RelayCommand(
        () => ExecuteLock(),
        () => _vaultService.IsUnlocked);

    public ICommand FocusSearchShortcutCommand => new RelayCommand(
        () =>
        {
            // Find the search TextBox and focus it
            if (Application.Current.MainWindow != null)
            {
                var searchBox = FindVisualChild<System.Windows.Controls.TextBox>(
                    Application.Current.MainWindow, "Search passwords...");
                searchBox?.Focus();
            }
        },
        () => CurrentView is VaultViewModel);

    // ── Navigation ──────────────────────────────────────────────

    public void NavigateToSetup()
    {
        var setupVm = new SetupViewModel(_vaultService);
        setupVm.VaultCreated += (_, _) =>
        {
            StatusMessage = "Vault created successfully.";
            NavigateToVault();
        };
        CurrentView = setupVm;
        StatusMessage = "Create your master password to get started.";
        OnPropertyChanged(nameof(Title));
    }

    public void NavigateToUnlock()
    {
        bool hasRecovery = _recoveryService.RecoveryExists();
        var unlockVm = new UnlockViewModel(_vaultService, _config, hasRecovery);
        unlockVm.UnlockSucceeded += (_, _) =>
        {
            StatusMessage = "Vault unlocked.";
            NavigateToVault();
        };
        unlockVm.ForgotPasswordRequested += OnForgotPassword;
        CurrentView = unlockVm;
        StatusMessage = "Enter your master password.";
        OnPropertyChanged(nameof(Title));
    }

    public void NavigateToVault()
    {
        var vaultVm = new VaultViewModel(
            _vaultService, _clipboardService, _exportService,
            _generatorService, _configService, _config, this, _recoveryService);
        CurrentView = vaultVm;

        // Start inactivity tracking
        _inactivityService.Start(_config.AutoLockMinutes);
        StatusMessage = "Ready";
        OnPropertyChanged(nameof(Title));
    }

    public void ExecuteLock()
    {
        _inactivityService.Stop();
        _clipboardService.ClearClipboard();
        _vaultService.LockVault();
        NavigateToUnlock();
        StatusMessage = "Vault locked.";
    }

    public void ResetInactivity()
    {
        _inactivityService.Reset();
    }

    public void SaveConfig()
    {
        _configService.Save(_config);
    }

    public void OnMinimized()
    {
        if (_config.LockOnMinimize && _vaultService.IsUnlocked)
        {
            ExecuteLock();
        }
    }

    private void OnForgotPassword(object? sender, EventArgs e)
    {
        var dlg = new RecoverVaultDialog(_vaultService, _recoveryService)
        {
            Owner = Application.Current.MainWindow
        };
        if (dlg.ShowDialog() == true)
        {
            _vaultService.LockVault();
            StatusMessage = "Vault recovered. Please log in with your new password.";
            NavigateToUnlock();
        }
    }

    private void OnInactivityTimeout(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_vaultService.IsUnlocked)
            {
                ExecuteLock();
                StatusMessage = "Vault locked due to inactivity.";
            }
        });
    }

    private static T? FindVisualChild<T>(System.Windows.DependencyObject parent, string tag) where T : System.Windows.FrameworkElement
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T fe && fe.Tag?.ToString() == tag)
                return fe;
            var result = FindVisualChild<T>(child, tag);
            if (result != null) return result;
        }
        return null;
    }
}
