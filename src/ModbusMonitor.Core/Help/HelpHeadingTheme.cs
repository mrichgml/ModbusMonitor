using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.Core.Help;

/// <summary>
/// Help heading, body, and link colors taken from the active appearance palette.
/// </summary>
public static class HelpHeadingTheme
{
    public static string HeadingForeground(AppearancePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.Accent;
    }

    public static string BodyForeground(AppearancePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.Text;
    }

    public static string LinkForeground(AppearancePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.Accent;
    }

    /// <summary>WCAG contrast ratio of two #RRGGBB colors.</summary>
    public static double ContrastRatio(string foregroundHex, string backgroundHex)
    {
        var lighter = Math.Max(RelativeLuminance(foregroundHex), RelativeLuminance(backgroundHex));
        var darker = Math.Min(RelativeLuminance(foregroundHex), RelativeLuminance(backgroundHex));
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static double RelativeLuminance(string hex)
    {
        var (r, g, b) = ParseRgb(hex);
        return 0.2126 * Linearize(r) + 0.7152 * Linearize(g) + 0.0722 * Linearize(b);
    }

    private static double Linearize(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static (byte R, byte G, byte B) ParseRgb(string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hex);
        var value = hex.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        if (value.Length != 6)
        {
            throw new ArgumentException("Expected a #RRGGBB color.", nameof(hex));
        }

        return (
            Convert.ToByte(value[..2], 16),
            Convert.ToByte(value[2..4], 16),
            Convert.ToByte(value[4..6], 16));
    }
}
