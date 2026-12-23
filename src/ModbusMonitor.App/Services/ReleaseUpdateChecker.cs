using System.Net.Http.Headers;
using System.Reflection;
using ModbusMonitor.Core.Updates;

namespace ModbusMonitor.App.Services;

/// <summary>
/// Asks GitHub for the latest published release and compares it with this build.
/// </summary>
public sealed class ReleaseUpdateChecker
{
    private static readonly HttpClient Client = CreateClient();

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        if (!AppVersion.TryParse(CurrentVersionText(), out var installed))
        {
            return UpdateCheckResult.Failed("This build does not report a version that can be compared.");
        }

        try
        {
            using var response = await Client.GetAsync(ReleaseCatalog.LatestReleaseApiUrl, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return UpdateCheckResult.Failed($"The release server returned {(int)response.StatusCode}.");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return Compare(installed, json);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return UpdateCheckResult.Failed("The update check timed out.");
        }
        catch (HttpRequestException)
        {
            return UpdateCheckResult.Failed("The release server could not be reached.");
        }
    }

    private static UpdateCheckResult Compare(AppVersion installed, string json)
    {
        if (!ReleaseCatalog.TryReadLatest(json, out var release) || release is null)
        {
            return UpdateCheckResult.Failed("The latest release could not be read.");
        }

        return ReleaseCatalog.IsNewer(installed, release)
            ? UpdateCheckResult.Newer(installed, release)
            : UpdateCheckResult.Current(installed, release);
    }

    public static string CurrentVersionText()
    {
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "0.0.0";
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ModbusMonitor", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}

public sealed record UpdateCheckResult(
    bool Succeeded,
    bool UpdateAvailable,
    string InstalledVersion,
    LatestRelease? Release,
    string? Error)
{
    public static UpdateCheckResult Newer(AppVersion installed, LatestRelease release) =>
        new(true, true, installed.ToString(), release, null);

    public static UpdateCheckResult Current(AppVersion installed, LatestRelease release) =>
        new(true, false, installed.ToString(), release, null);

    public static UpdateCheckResult Failed(string error) =>
        new(false, false, string.Empty, null, error);
}
