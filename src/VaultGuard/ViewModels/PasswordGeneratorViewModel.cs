using System.Windows.Input;
using SentinelVault.Services.Interfaces;
using SentinelVault.ViewModels.Base;

namespace SentinelVault.ViewModels;

/// <summary>
/// ViewModel for the password generator dialog.
/// </summary>
public sealed class PasswordGeneratorViewModel : ViewModelBase
{
    private readonly IPasswordGeneratorService _generator;

    private int _length = 20;
    private bool _includeUppercase = true;
    private bool _includeLowercase = true;
    private bool _includeNumbers = true;
    private bool _includeSymbols = true;
    private string _generatedPassword = string.Empty;
    private PasswordStrength _strength;

    public PasswordGeneratorViewModel(IPasswordGeneratorService generator)
    {
        _generator = generator;
        Generate();
    }

    public ICommand RegenerateCommand => new RelayCommand(() => Generate());

    public int Length
    {
        get => _length;
        set { SetProperty(ref _length, Math.Clamp(value, 4, 128)); Generate(); }
    }

    public bool IncludeUppercase
    {
        get => _includeUppercase;
        set { SetProperty(ref _includeUppercase, value); Generate(); }
    }

    public bool IncludeLowercase
    {
        get => _includeLowercase;
        set { SetProperty(ref _includeLowercase, value); Generate(); }
    }

    public bool IncludeNumbers
    {
        get => _includeNumbers;
        set { SetProperty(ref _includeNumbers, value); Generate(); }
    }

    public bool IncludeSymbols
    {
        get => _includeSymbols;
        set { SetProperty(ref _includeSymbols, value); Generate(); }
    }

    public string GeneratedPassword
    {
        get => _generatedPassword;
        set => SetProperty(ref _generatedPassword, value);
    }

    public PasswordStrength Strength
    {
        get => _strength;
        set => SetProperty(ref _strength, value);
    }

    public string StrengthText => Strength switch
    {
        PasswordStrength.VeryWeak => "Very Weak",
        PasswordStrength.Weak => "Weak",
        PasswordStrength.Fair => "Fair",
        PasswordStrength.Strong => "Strong",
        PasswordStrength.VeryStrong => "Very Strong",
        _ => ""
    };

    public void Generate()
    {
        if (!IncludeUppercase && !IncludeLowercase && !IncludeNumbers && !IncludeSymbols)
        {
            GeneratedPassword = string.Empty;
            Strength = PasswordStrength.VeryWeak;
            OnPropertyChanged(nameof(StrengthText));
            return;
        }

        try
        {
            GeneratedPassword = _generator.Generate(Length, IncludeUppercase, IncludeLowercase, IncludeNumbers, IncludeSymbols);
            Strength = _generator.EstimateStrength(GeneratedPassword);
            OnPropertyChanged(nameof(StrengthText));
        }
        catch
        {
            GeneratedPassword = string.Empty;
        }
    }
}
