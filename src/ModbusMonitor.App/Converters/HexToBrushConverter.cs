using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ModbusMonitor.App.Converters;

public sealed class HexToBrushConverter : IValueConverter
{
    public static readonly HexToBrushConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string hex && !string.IsNullOrWhiteSpace(hex) && Color.TryParse(hex, out var color))
        {
            return new SolidColorBrush(color);
        }

        if (parameter is string hint &&
            hint.Equals("transparent", StringComparison.OrdinalIgnoreCase))
        {
            return Brushes.Transparent;
        }

        return Brushes.Black;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
