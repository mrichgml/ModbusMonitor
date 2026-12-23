using System.Text.Json;

namespace ModbusMonitor.Core.Updates;

/// <summary>
/// Reads the GitHub latest-release document and accepts only links that stay
/// on this project's GitHub releases.
/// </summary>
public static class ReleaseCatalog
{
    public const string Owner = "mrichgml";
    public const string Repo = "ModbusMonitor";
    public const string LatestReleaseApiUrl = "https://api.github.com/repos/mrichgml/ModbusMonitor/releases/latest";

    public static bool TryReadLatest(string json, out LatestRelease? release)
    {
        release = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (IsTrue(root, "draft") || IsTrue(root, "prerelease"))
            {
                return false;
            }

            if (!root.TryGetProperty("tag_name", out var tagElement))
            {
                return false;
            }

            var tag = tagElement.GetString();
            if (!AppVersion.TryParse(tag, out var version) || string.IsNullOrWhiteSpace(tag))
            {
                return false;
            }

            var page = ReadUri(root, "html_url") ?? ReleasePage(tag);
            if (!IsAllowedReleasePage(page))
            {
                return false;
            }

            var installer = FindInstaller(root);
            release = installer is null
                ? new LatestRelease(version, tag, page, page, "Open the release page")
                : new LatestRelease(version, tag, page, installer, "Download the installer");
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool IsNewer(AppVersion installed, LatestRelease release) =>
        release.Version.CompareTo(installed) > 0;

    public static bool IsAllowedLink(Uri url) =>
        IsAllowedReleasePage(url) || IsAllowedInstaller(url);

    public static Uri ReleasePage(string tag) =>
        new($"https://github.com/{Owner}/{Repo}/releases/tag/{Uri.EscapeDataString(tag)}");

    private static Uri? FindInstaller(JsonElement root)
    {
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        Uri? fallback = null;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var name = asset.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
            var url = ReadUri(asset, "browser_download_url");
            if (name is null || url is null || !IsAllowedInstaller(url))
            {
                continue;
            }

            if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }

            fallback ??= url;
        }

        return fallback;
    }

    private static bool IsAllowedReleasePage(Uri url)
    {
        if (!IsGitHubHttps(url))
        {
            return false;
        }

        var path = url.AbsolutePath.TrimEnd('/');
        return path.Equals($"/{Owner}/{Repo}/releases", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"/{Owner}/{Repo}/releases/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAllowedInstaller(Uri url)
    {
        if (!IsGitHubHttps(url))
        {
            return false;
        }

        return url.AbsolutePath.StartsWith(
            $"/{Owner}/{Repo}/releases/download/",
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGitHubHttps(Uri url) =>
        url.IsAbsoluteUri
        && url.Scheme == Uri.UriSchemeHttps
        && url.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
        && string.IsNullOrEmpty(url.UserInfo);

    private static Uri? ReadUri(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property))
        {
            return null;
        }

        var text = property.GetString();
        return Uri.TryCreate(text, UriKind.Absolute, out var uri) ? uri : null;
    }

    private static bool IsTrue(JsonElement element, string name) =>
        element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.True;
}
