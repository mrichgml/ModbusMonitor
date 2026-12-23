namespace ModbusMonitor.Core.Help;

/// <summary>
/// Classifies a help-viewer hyperlink so in-document headings stay inside the app.
/// </summary>
public static class HelpLink
{
    public enum TargetKind
    {
        None,
        Fragment,
        ExternalHttp
    }

    public readonly record struct Target(TargetKind Kind, string Value);

    /// <summary>
    /// Reads a markdown href. Fragment links such as <c>#11-scanning-for-addresses-and-slaves</c>
    /// are in-app navigation. Only absolute http and https URLs are treated as external.
    /// Anything else is ignored so the viewer never launches it as a process.
    /// </summary>
    public static Target Parse(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return new Target(TargetKind.None, string.Empty);
        }

        var trimmed = url.Trim();
        if (trimmed.StartsWith('#'))
        {
            var fragment = UnescapeFragment(trimmed[1..]);
            return string.IsNullOrEmpty(fragment)
                ? new Target(TargetKind.None, string.Empty)
                : new Target(TargetKind.Fragment, fragment);
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return new Target(TargetKind.ExternalHttp, uri.AbsoluteUri);
        }

        return new Target(TargetKind.None, trimmed);
    }

    private static string UnescapeFragment(string fragment)
    {
        var trimmed = fragment.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        try
        {
            return Uri.UnescapeDataString(trimmed).Trim().TrimStart('#');
        }
        catch (UriFormatException)
        {
            return trimmed;
        }
    }
}
