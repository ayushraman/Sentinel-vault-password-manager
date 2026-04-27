using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Converters;

/// <summary>
/// Converts a PasswordStrength enum value to a color brush for the strength bar.
/// </summary>
public sealed class StrengthToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not PasswordStrength strength)
            return Brushes.Transparent;

        return strength switch
        {
            PasswordStrength.VeryWeak => new SolidColorBrush(Color.FromRgb(220, 38, 38)),   // Red
            PasswordStrength.Weak => new SolidColorBrush(Color.FromRgb(234, 88, 12)),       // Orange
            PasswordStrength.Fair => new SolidColorBrush(Color.FromRgb(202, 138, 4)),       // Yellow
            PasswordStrength.Strong => new SolidColorBrush(Color.FromRgb(22, 163, 74)),     // Green
            PasswordStrength.VeryStrong => new SolidColorBrush(Color.FromRgb(5, 150, 105)), // Emerald
            _ => Brushes.Gray
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converts PasswordStrength to a text label.
/// </summary>
public sealed class StrengthToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not PasswordStrength strength)
            return string.Empty;

        return strength switch
        {
            PasswordStrength.VeryWeak => "Very Weak",
            PasswordStrength.Weak => "Weak",
            PasswordStrength.Fair => "Fair",
            PasswordStrength.Strong => "Strong",
            PasswordStrength.VeryStrong => "Very Strong",
            _ => ""
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converts PasswordStrength to a width percentage (0-100) for the strength bar.
/// </summary>
public sealed class StrengthToWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not PasswordStrength strength)
            return 0.0;

        return strength switch
        {
            PasswordStrength.VeryWeak => 20.0,
            PasswordStrength.Weak => 40.0,
            PasswordStrength.Fair => 60.0,
            PasswordStrength.Strong => 80.0,
            PasswordStrength.VeryStrong => 100.0,
            _ => 0.0
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
