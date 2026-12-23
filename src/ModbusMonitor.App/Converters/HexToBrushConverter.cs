using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ModbusMonitor.Core.Display;

namespace ModbusMonitor.App.Converters;

public sealed class HexToBrushConverter : IValueConverter
{
    public static readonly HexToBrushConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isBackground = parameter is string hint &&
                           hint.Equals("transparent", StringComparison.OrdinalIgnoreCase);
        var hex = value as string;

        if (!isBackground && DisplayStyleResolver.UsesThemeForeground(hex))
        {
            return ThemeTextBrush();
        }

        if (!string.IsNullOrWhiteSpace(hex) && Color.TryParse(hex, out var color))
        {
            return new SolidColorBrush(color);
        }

        if (isBackground)
        {
            return Brushes.Transparent;
        }

        return ThemeTextBrush();
    }

    private static IBrush ThemeTextBrush()
    {
        if (Application.Current?.Resources.TryGetValue("AppText", out var resource) == true &&
            resource is IBrush brush)
        {
            return brush;
        }

        return Brushes.Black;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
