using System.IO;
using System.Windows;
using SentinelVault.Services;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels;
using SentinelVault.Views;

namespace SentinelVault;

/// <summary>
/// Application entry point. Composes all services and launches the main window.
/// All data is stored in the application directory (portable).
/// </summary>
public partial class App : Application
{
    private VaultService? _vaultService;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // All data next to the executable
        string appDir = AppDomain.CurrentDomain.BaseDirectory;
        string vaultPath = Path.Combine(appDir, "vault.dat");
        string configPath = Path.Combine(appDir, "config.json");

        // Create services
        ICryptoService crypto = new CryptoService();
        _vaultService = new VaultService(crypto, vaultPath);
        IConfigService configService = new ConfigService(configPath);
        IInactivityService inactivityService = new InactivityService();
        IClipboardService clipboardService = new ClipboardService();
        IExportService exportService = new ExportService(crypto);
        IPasswordGeneratorService generatorService = new PasswordGeneratorService();
        string recoveryPath = Path.Combine(appDir, "vault.recovery");
        IRecoveryService recoveryService = new RecoveryService(crypto, recoveryPath);

        // Create main ViewModel
        var mainVm = new MainViewModel(
            _vaultService,
            configService,
            inactivityService,
            clipboardService,
            exportService,
            generatorService,
            recoveryService);

        // Create and show main window
        var mainWindow = new MainWindow
        {
            DataContext = mainVm
        };

        // Save window size on close
        var config = configService.Load();
        if (!double.IsNaN(config.WindowWidth)) mainWindow.Width = config.WindowWidth;
        if (!double.IsNaN(config.WindowHeight)) mainWindow.Height = config.WindowHeight;

        mainWindow.Closing += (_, _) =>
        {
            config.WindowWidth = mainWindow.Width;
            config.WindowHeight = mainWindow.Height;
            configService.Save(config);

            // Lock vault on exit
            _vaultService?.LockVault();
        };

        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _vaultService?.Dispose();
        base.OnExit(e);
    }
}

