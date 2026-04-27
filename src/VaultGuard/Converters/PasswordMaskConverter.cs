using System.Globalization;
using System.Windows.Data;

namespace SentinelVault.Converters;

/// <summary>
/// Masks a password string with bullet characters unless revealing is enabled.
/// Usage: MultiBinding with [0] = password, [1] = IsPasswordRevealed.
/// </summary>
public sealed class PasswordMaskConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2) return string.Empty;

        string password = values[0] as string ?? string.Empty;
        bool isRevealed = values[1] is bool b && b;

        return isRevealed ? password : new string('●', password.Length);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
