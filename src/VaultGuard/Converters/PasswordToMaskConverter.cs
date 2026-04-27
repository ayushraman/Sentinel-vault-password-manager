using System.Globalization;
using System.Windows.Data;

namespace SentinelVault.Converters;

/// <summary>
/// Converts a password string to a masked string of ● characters.
/// Used for default password display in entry cards.
/// </summary>
public sealed class PasswordToMaskConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string password)
            return new string('●', password.Length);
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
