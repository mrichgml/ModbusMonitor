namespace ModbusMonitor.Core.Appearance;

public static class ThemeColors
{
    public static bool TryNormalize(string? input, out string hex)
    {
        hex = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var text = input.Trim();
        if (text.StartsWith('#'))
        {
            text = text[1..];
        }

        if (text.Length == 3)
        {
            text = string.Concat(text.Select(character => new string(char.ToUpperInvariant(character), 2)));
        }

        if (text.Length is not (6 or 8) || !text.All(Uri.IsHexDigit))
        {
            return false;
        }

        if (text.Length == 8 && text.StartsWith("FF", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        hex = "#" + text.ToUpperInvariant();
        return true;
    }
}
