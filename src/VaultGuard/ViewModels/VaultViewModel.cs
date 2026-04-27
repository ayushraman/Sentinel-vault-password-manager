using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels.Base;
using SentinelVault.Views.Dialogs;

namespace SentinelVault.ViewModels;

/// <summary>
/// ViewModel for the main vault view (master-detail layout).
/// Entry card list with search/filter, editor overlay, settings overlay,
/// change password, favorites, password generator dialog, about dialog.
/// </summary>
public sealed class VaultViewModel : ViewModelBase
{
    private readonly IVaultService _vaultService;
    private readonly IClipboardService _clipboardService;
    private readonly IExportService _exportService;
    private readonly IPasswordGeneratorService _generatorService;
    private readonly IConfigService _configService;
    private readonly AppConfig _config;
    private readonly MainViewModel _mainVm;
    private readonly IRecoveryService _recoveryService;

    private ObservableCollection<PasswordEntry> _entries = new();
    private PasswordEntry? _selectedEntry;
    private string _searchText = string.Empty;
    private string _selectedCategory = "All";
    private bool _isPasswordRevealed;
    private DispatcherTimer? _autoHideTimer;

    // Editor state
    private bool _isEditorOpen;
    private bool _isEditorEditMode;
    private PasswordEntry? _editorEntry;
    private string _editorTitle = string.Empty;
    private string _editorUsername = string.Empty;
    private string _editorPassword = string.Empty;
    private string _editorUrl = string.Empty;
    private string _editorNotes = string.Empty;
    private string _editorCategory = "Primary";
    private bool _editorIsFavorite;
    private string? _editorError;
    private PasswordStrength _editorPasswordStrength;

    // Settings state
    private bool _isSettingsOpen;

    // Password Generator Dialog state
    private bool _isGeneratorOpen;
    private PasswordGeneratorViewModel? _generatorVm;

    public VaultViewModel(
        IVaultService vaultService,
        IClipboardService clipboardService,
        IExportService exportService,
        IPasswordGeneratorService generatorService,
        IConfigService configService,
        AppConfig config,
        MainViewModel mainVm,
        IRecoveryService recoveryService)
    {
        _vaultService = vaultService;
        _clipboardService = clipboardService;
        _exportService = exportService;
        _generatorService = generatorService;
        _configService = configService;
        _config = config;
        _mainVm = mainVm;
        _recoveryService = recoveryService;

        LoadEntries();
    }

    // ── Entry List Properties ───────────────────────────────────

    public ObservableCollection<PasswordEntry> Entries
    {
        get => _entries;
        set => SetProperty(ref _entries, value);
    }

    public ICollectionView FilteredEntries => CollectionViewSource.GetDefaultView(Entries);

    public PasswordEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (SetProperty(ref _selectedEntry, value))
            {
                IsPasswordRevealed = false;
                OnPropertyChanged(nameof(HasSelectedEntry));
            }
        }
    }

    public bool HasSelectedEntry => SelectedEntry != null;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                ApplyFilter();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                ApplyFilter();
        }
    }

    public List<string> Categories
    {
        get
        {
            var cats = new List<string> { "All" };
            var allEntries = _vaultService.GetEntries();
            var distinctCats = allEntries
                .Select(e => e.Category)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();

            foreach (var cat in distinctCats)
            {
                int count = allEntries.Count(e => e.Category.Equals(cat, StringComparison.OrdinalIgnoreCase));
                cats.Add($"{cat} ({count})");
            }
            return cats;
        }
    }

    public int TotalPasswords => _entries.Count;
    public int FilteredCount => FilteredEntries.Cast<object>().Count();
    public bool HasEntries => _entries.Count > 0;

    // ── Detail Properties ───────────────────────────────────────

    public bool IsPasswordRevealed
    {
        get => _isPasswordRevealed;
        set => SetProperty(ref _isPasswordRevealed, value);
    }

    public List<string> EditorCategories { get; } = new() { "Primary", "Secondary", "Other" };

    // ── Editor Properties ───────────────────────────────────────

    public bool IsEditorOpen
    {
        get => _isEditorOpen;
        set => SetProperty(ref _isEditorOpen, value);
    }

    public bool IsEditorEditMode
    {
        get => _isEditorEditMode;
        set => SetProperty(ref _isEditorEditMode, value);
    }

    public string EditorTitle
    {
        get => _editorTitle;
        set { SetProperty(ref _editorTitle, value); EditorError = null; }
    }

    public string EditorUsername
    {
        get => _editorUsername;
        set { SetProperty(ref _editorUsername, value); EditorError = null; }
    }

    public string EditorPassword
    {
        get => _editorPassword;
        set
        {
            if (SetProperty(ref _editorPassword, value))
            {
                EditorError = null;
                EditorPasswordStrength = _generatorService.EstimateStrength(value);
            }
        }
    }

    public string EditorUrl
    {
        get => _editorUrl;
        set => SetProperty(ref _editorUrl, value);
    }

    public string EditorNotes
    {
        get => _editorNotes;
        set => SetProperty(ref _editorNotes, value);
    }

    public string EditorCategory
    {
        get => _editorCategory;
        set => SetProperty(ref _editorCategory, value);
    }

    public bool EditorIsFavorite
    {
        get => _editorIsFavorite;
        set => SetProperty(ref _editorIsFavorite, value);
    }

    public string? EditorError
    {
        get => _editorError;
        set => SetProperty(ref _editorError, value);
    }

    public PasswordStrength EditorPasswordStrength
    {
        get => _editorPasswordStrength;
        set
        {
            SetProperty(ref _editorPasswordStrength, value);
            OnPropertyChanged(nameof(EditorPasswordStrengthText));
        }
    }

    public string EditorPasswordStrengthText => EditorPasswordStrength switch
    {
        PasswordStrength.VeryWeak => "Very Weak",
        PasswordStrength.Weak => "Weak",
        PasswordStrength.Fair => "Fair",
        PasswordStrength.Strong => "Strong",
        PasswordStrength.VeryStrong => "Very Strong",
        _ => ""
    };

    // ── Settings Properties ──────────────────────────────────────

    public bool IsSettingsOpen
    {
        get => _isSettingsOpen;
        set => SetProperty(ref _isSettingsOpen, value);
    }

    public AppConfig Config => _config;

    // ── Password Generator Dialog Properties ─────────────────────

    public bool IsGeneratorOpen
    {
        get => _isGeneratorOpen;
        set => SetProperty(ref _isGeneratorOpen, value);
    }

    public PasswordGeneratorViewModel? GeneratorVm
    {
        get => _generatorVm;
        set => SetProperty(ref _generatorVm, value);
    }

    // ── Commands ────────────────────────────────────────────────

    // Toolbar
    public ICommand NewEntryCommand => new RelayCommand(ExecuteNewEntry);
    public ICommand LockCommand => new RelayCommand(() => _mainVm.ExecuteLock());
    public ICommand OpenSettingsCommand => new RelayCommand(() => IsSettingsOpen = true);
    public ICommand ExportCommand => new RelayCommand(ExecuteExport);
    public ICommand ExportAsTxtCommand => new RelayCommand(ExecuteExportAsTxt);
    public ICommand ExportAsCsvCommand => new RelayCommand(ExecuteExportAsCsv);
    public ICommand ImportCommand => new RelayCommand(ExecuteImport);

    // Detail panel
    public ICommand CopyUsernameCommand => new RelayCommand(
        () => CopyToClipboard(SelectedEntry?.Username),
        () => SelectedEntry != null);

    public ICommand CopyPasswordCommand => new RelayCommand(
        () => CopyToClipboard(SelectedEntry?.Password),
        () => SelectedEntry != null);

    public ICommand TogglePasswordCommand => new RelayCommand(ExecuteTogglePassword, () => SelectedEntry != null);
    public ICommand EditEntryCommand => new RelayCommand(ExecuteEditEntry, () => SelectedEntry != null);
    public ICommand DeleteEntryCommand => new RelayCommand(ExecuteDeleteEntry, () => SelectedEntry != null);

    // Editor dialog
    public ICommand SaveEntryCommand => new RelayCommand(ExecuteSaveEntry);
    public ICommand CancelEditorCommand => new RelayCommand(() => IsEditorOpen = false);
    public ICommand GeneratePasswordCommand => new RelayCommand(ExecuteGeneratePassword);

    // Settings dialog
    public ICommand SaveSettingsCommand => new RelayCommand(ExecuteSaveSettings);
    public ICommand CancelSettingsCommand => new RelayCommand(() => IsSettingsOpen = false);

    // New features
    public ICommand ChangeMasterPasswordCommand => new RelayCommand(ExecuteChangeMasterPassword);
    public ICommand ToggleFavoriteCommand => new RelayCommand<PasswordEntry>(ExecuteToggleFavorite);
    public ICommand OpenGeneratorDialogCommand => new RelayCommand(ExecuteOpenGeneratorDialog);
    public ICommand SetupRecoveryCommand => new RelayCommand(ExecuteSetupRecovery);
    public ICommand CloseGeneratorDialogCommand => new RelayCommand(() => IsGeneratorOpen = false);
    public ICommand UseGeneratedPasswordCommand => new RelayCommand(ExecuteUseGeneratedPassword);
    public ICommand AboutCommand => new RelayCommand(ExecuteAbout);

    // ── Command Implementations ─────────────────────────────────

    private void ExecuteNewEntry()
    {
        IsEditorEditMode = false;
        _editorEntry = null;
        EditorTitle = string.Empty;
        EditorUsername = string.Empty;
        EditorPassword = string.Empty;
        EditorUrl = string.Empty;
        EditorNotes = string.Empty;
        EditorCategory = "Primary";
        EditorIsFavorite = false;
        EditorPasswordStrength = PasswordStrength.VeryWeak;
        EditorError = null;
        IsEditorOpen = true;
    }

    private void ExecuteEditEntry()
    {
        if (SelectedEntry == null) return;

        IsEditorEditMode = true;
        _editorEntry = SelectedEntry;
        EditorTitle = SelectedEntry.Title;
        EditorUsername = SelectedEntry.Username;
        EditorPassword = SelectedEntry.Password;
        EditorUrl = SelectedEntry.Url ?? string.Empty;
        EditorNotes = SelectedEntry.Notes ?? string.Empty;
        EditorCategory = SelectedEntry.Category;
        EditorIsFavorite = SelectedEntry.IsFavorite;
        EditorPasswordStrength = _generatorService.EstimateStrength(SelectedEntry.Password);
        EditorError = null;
        IsEditorOpen = true;
    }

    private void ExecuteSaveEntry()
    {
        if (string.IsNullOrWhiteSpace(EditorTitle))
        {
            EditorError = "Title is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(EditorUsername))
        {
            EditorError = "Username is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(EditorPassword))
        {
            EditorError = "Password is required.";
            return;
        }

        try
        {
            if (IsEditorEditMode && _editorEntry != null)
            {
                var updated = _editorEntry.Clone();
                updated.Title = EditorTitle.Trim();
                updated.Username = EditorUsername.Trim();
                updated.Password = EditorPassword;
                updated.Url = string.IsNullOrWhiteSpace(EditorUrl) ? null : EditorUrl.Trim();
                updated.Notes = string.IsNullOrWhiteSpace(EditorNotes) ? null : EditorNotes.Trim();
                updated.Category = EditorCategory.Trim();
                updated.IsFavorite = EditorIsFavorite;
                _vaultService.UpdateEntry(updated);
            }
            else
            {
                var newEntry = new PasswordEntry
                {
                    Title = EditorTitle.Trim(),
                    Username = EditorUsername.Trim(),
                    Password = EditorPassword,
                    Url = string.IsNullOrWhiteSpace(EditorUrl) ? null : EditorUrl.Trim(),
                    Notes = string.IsNullOrWhiteSpace(EditorNotes) ? null : EditorNotes.Trim(),
                    Category = EditorCategory.Trim(),
                    IsFavorite = EditorIsFavorite
                };
                _vaultService.AddEntry(newEntry);
            }

            IsEditorOpen = false;
            LoadEntries();
            _mainVm.StatusMessage = IsEditorEditMode ? "Entry updated." : "Entry created.";
        }
        catch (Exception ex)
        {
            EditorError = ex.Message;
        }
    }

    private void ExecuteDeleteEntry()
    {
        if (SelectedEntry == null) return;

        var result = MessageBox.Show(
            $"Are you sure you want to delete \"{SelectedEntry.Title}\"?\n\nThis action cannot be undone.",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            _vaultService.DeleteEntry(SelectedEntry.Id);
            SelectedEntry = null;
            LoadEntries();
            _mainVm.StatusMessage = "Entry deleted.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to delete entry: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteToggleFavorite(PasswordEntry? entry)
    {
        if (entry == null) return;

        try
        {
            var updated = entry.Clone();
            updated.IsFavorite = !updated.IsFavorite;
            _vaultService.UpdateEntry(updated);
            LoadEntries();
            _mainVm.StatusMessage = updated.IsFavorite
                ? $"\"{entry.Title}\" added to favorites."
                : $"\"{entry.Title}\" removed from favorites.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to toggle favorite: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteChangeMasterPassword()
    {
        var dialog = new Views.Dialogs.ChangeMasterPasswordDialog
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            _vaultService.ChangeMasterPassword(dialog.CurrentPassword, dialog.NewPassword);

            if (_recoveryService.RecoveryExists())
            {
                _recoveryService.Delete();
                _mainVm.StatusMessage = "Master password changed. Recovery settings removed.";
                MessageBox.Show(
                    "Master password changed successfully.\n\n" +
                    "\u26a0 Your recovery settings have been removed because they are tied to your old password. " +
                    "Please set up recovery again via File \u2192 Set Up Recovery...",
                    "Password Changed \u2014 Recovery Invalidated",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                _mainVm.StatusMessage = "Master password changed successfully.";
                MessageBox.Show("Master password has been changed successfully.", "Password Changed",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Current password is incorrect.", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to change password: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteAbout()
    {
        var dialog = new Views.Dialogs.AboutDialog
        {
            Owner = Application.Current.MainWindow
        };
        dialog.ShowDialog();
    }

    private void ExecuteOpenGeneratorDialog()
    {
        GeneratorVm = new PasswordGeneratorViewModel(_generatorService);
        IsGeneratorOpen = true;
    }

    private void ExecuteSetupRecovery()
    {
        var dlg = new SetupRecoveryDialog(_vaultService, _recoveryService)
        {
            Owner = Application.Current.MainWindow
        };
        dlg.ShowDialog();
    }

    private void ExecuteUseGeneratedPassword()
    {
        if (GeneratorVm != null && !string.IsNullOrEmpty(GeneratorVm.GeneratedPassword))
        {
            EditorPassword = GeneratorVm.GeneratedPassword;
        }
        IsGeneratorOpen = false;
    }

    private void CopyToClipboard(string? text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _clipboardService.CopyWithAutoClear(text, _config.ClearClipboardSeconds);
        _mainVm.StatusMessage = $"Copied to clipboard. Will clear in {_config.ClearClipboardSeconds}s.";
    }

    private void ExecuteTogglePassword()
    {
        if (IsPasswordRevealed)
        {
            IsPasswordRevealed = false;
            _autoHideTimer?.Stop();
            return;
        }

        IsPasswordRevealed = true;

        // Auto-hide after configured seconds
        _autoHideTimer?.Stop();
        _autoHideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(_config.AutoHidePasswordSeconds)
        };
        _autoHideTimer.Tick += (_, _) =>
        {
            IsPasswordRevealed = false;
            _autoHideTimer.Stop();
        };
        _autoHideTimer.Start();
    }

    private void ExecuteGeneratePassword()
    {
        EditorPassword = _generatorService.Generate(
            _config.GeneratorLength,
            _config.GeneratorIncludeUppercase,
            _config.GeneratorIncludeLowercase,
            _config.GeneratorIncludeNumbers,
            _config.GeneratorIncludeSymbols);
    }

    private void ExecuteExport()
    {
        var dlg = new SaveFileDialog
        {
            Title = "Export Encrypted Vault",
            Filter = "SentinelVault Export (*.vgexp)|*.vgexp",
            DefaultExt = ".vgexp",
            FileName = $"vault_export_{DateTime.Now:yyyyMMdd}"
        };

        if (dlg.ShowDialog() != true) return;

        string? password = PromptForPassword("Enter a password to encrypt the export file:");
        if (string.IsNullOrEmpty(password)) return;

        try
        {
            _exportService.ExportEncrypted(dlg.FileName, password, _vaultService.GetEntries());
            _mainVm.StatusMessage = $"Exported {_vaultService.GetEntries().Count} entries.";
            MessageBox.Show("Export completed successfully.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteExportAsTxt()
    {
        var entries = _vaultService.GetEntries();
        if (entries.Count == 0)
        {
            MessageBox.Show("No entries to export.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            "This will export all passwords as PLAIN TEXT.\n\n" +
            "Anyone who opens this file can see your passwords.\n" +
            "Make sure to store it securely and delete it after use.\n\n" +
            "Continue?",
            "Plain-Text Export Warning",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        var dlg = new SaveFileDialog
        {
            Title = "Export as Text File",
            Filter = "Text File (*.txt)|*.txt",
            DefaultExt = ".txt",
            FileName = $"vault_export_{DateTime.Now:yyyyMMdd}"
        };

        if (dlg.ShowDialog() != true) return;

        try
        {
            _exportService.ExportAsText(dlg.FileName, entries);
            _mainVm.StatusMessage = $"Exported {entries.Count} entries as TXT.";
            MessageBox.Show($"Exported {entries.Count} entries to text file.", "Export",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteExportAsCsv()
    {
        var entries = _vaultService.GetEntries();
        if (entries.Count == 0)
        {
            MessageBox.Show("No entries to export.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            "This will export all passwords as a CSV spreadsheet.\n\n" +
            "Anyone who opens this file can see your passwords.\n" +
            "Make sure to store it securely and delete it after use.\n\n" +
            "Continue?",
            "CSV Export Warning",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        var dlg = new SaveFileDialog
        {
            Title = "Export as CSV",
            Filter = "CSV File (*.csv)|*.csv",
            DefaultExt = ".csv",
            FileName = $"vault_export_{DateTime.Now:yyyyMMdd}"
        };

        if (dlg.ShowDialog() != true) return;

        try
        {
            _exportService.ExportAsCsv(dlg.FileName, entries);
            _mainVm.StatusMessage = $"Exported {entries.Count} entries as CSV.";
            MessageBox.Show($"Exported {entries.Count} entries to CSV file.", "Export",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteImport()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Import Encrypted Vault",
            Filter = "SentinelVault Export (*.vgexp)|*.vgexp|All Files (*.*)|*.*",
            DefaultExt = ".vgexp"
        };

        if (dlg.ShowDialog() != true) return;

        string? password = PromptForPassword("Enter the export file password:");
        if (string.IsNullOrEmpty(password)) return;

        try
        {
            var entries = _exportService.ImportEncrypted(dlg.FileName, password);
            foreach (var entry in entries)
            {
                _vaultService.AddEntry(entry);
            }
            LoadEntries();
            _mainVm.StatusMessage = $"Imported {entries.Count} entries.";
            MessageBox.Show($"Successfully imported {entries.Count} entries.", "Import",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Invalid export password.", "Import Failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Import failed: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExecuteSaveSettings()
    {
        _configService.Save(_config);
        IsSettingsOpen = false;
        _mainVm.StatusMessage = "Settings saved.";
    }

    // ── Helpers ─────────────────────────────────────────────────

    private void LoadEntries()
    {
        var entries = _vaultService.GetEntries();
        // Sort: favorites first, then by title
        var sorted = entries.OrderByDescending(e => e.IsFavorite).ThenBy(e => e.Title).ToList();
        Entries = new ObservableCollection<PasswordEntry>(sorted);
        ApplyFilter();
        OnPropertyChanged(nameof(FilteredEntries));
        OnPropertyChanged(nameof(Categories));
        OnPropertyChanged(nameof(TotalPasswords));
        OnPropertyChanged(nameof(FilteredCount));
        OnPropertyChanged(nameof(HasEntries));
    }

    private void ApplyFilter()
    {
        var view = CollectionViewSource.GetDefaultView(Entries);
        view.Filter = obj =>
        {
            if (obj is not PasswordEntry entry) return false;

            // Category filter — strip the "(N)" count suffix for comparison
            if (SelectedCategory != "All")
            {
                string catName = SelectedCategory;
                int parenIdx = catName.LastIndexOf(" (");
                if (parenIdx > 0) catName = catName[..parenIdx];

                if (!entry.Category.Equals(catName, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            // Search filter
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string q = SearchText.Trim();
                return entry.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                       entry.Username.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                       (entry.Url?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                       entry.Category.Contains(q, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        };

        OnPropertyChanged(nameof(FilteredCount));
    }

    private static string? PromptForPassword(string message)
    {
        var dialog = new Views.Dialogs.PasswordPromptDialog(message);
        return dialog.ShowDialog() == true ? dialog.Password : null;
    }
}

/// <summary>
/// RelayCommand that supports a typed parameter.
/// </summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;
    public void Execute(object? parameter) => _execute((T?)parameter);
}
