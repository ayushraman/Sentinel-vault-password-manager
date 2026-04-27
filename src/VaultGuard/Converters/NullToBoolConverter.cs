using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SentinelVault.Converters;

/// <summary>
/// Converts a non-null/non-empty object to true (or Visibility.Visible).
/// ConverterParameter: "Invert" → inverts, "Visibility" → returns Visibility.
/// </summary>
public sealed class NullToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool hasValue = value != null && !(value is string s2 && string.IsNullOrWhiteSpace(s2));
        string param = parameter as string ?? "";

        if (param.Contains("Invert", StringComparison.OrdinalIgnoreCase))
            hasValue = !hasValue;

        if (param.Contains("Visibility", StringComparison.OrdinalIgnoreCase))
            return hasValue ? Visibility.Visible : Visibility.Collapsed;

        return hasValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
