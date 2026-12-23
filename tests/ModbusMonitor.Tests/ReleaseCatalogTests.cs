using ModbusMonitor.Core.Updates;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ReleaseCatalogTests
{
    [TestMethod]
    public void TryParse_Accepts_Tag_And_Build_Metadata()
    {
        Assert.IsTrue(AppVersion.TryParse("v1.2.3", out var tagged));
        Assert.AreEqual(new AppVersion(1, 2, 3), tagged);

        Assert.IsTrue(AppVersion.TryParse("1.0.0+7f6f77a", out var built));
        Assert.AreEqual(new AppVersion(1, 0, 0), built);
    }

    [TestMethod]
    public void Newer_Release_Is_Detected()
    {
        Assert.IsTrue(AppVersion.TryParse("1.0.0", out var installed));
        var release = Read("""
            {
              "tag_name": "v1.1.0",
              "html_url": "https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.1.0",
              "draft": false,
              "prerelease": false,
              "assets": []
            }
            """);

        Assert.IsTrue(ReleaseCatalog.IsNewer(installed, release));
        Assert.AreEqual("Open the release page", release.LinkLabel);
    }

    [TestMethod]
    public void Same_Release_Is_Not_Newer()
    {
        Assert.IsTrue(AppVersion.TryParse("1.0.0+abc", out var installed));
        var release = Read("""
            {
              "tag_name": "v1.0.0",
              "html_url": "https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.0.0",
              "assets": []
            }
            """);

        Assert.IsFalse(ReleaseCatalog.IsNewer(installed, release));
    }

    [TestMethod]
    public void Installer_Asset_Becomes_The_Link()
    {
        var release = Read("""
            {
              "tag_name": "v1.2.0",
              "html_url": "https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.2.0",
              "assets": [
                {
                  "name": "ModbusMonitor.App.exe",
                  "browser_download_url": "https://github.com/mrichgml/ModbusMonitor/releases/download/v1.2.0/ModbusMonitor.App.exe"
                },
                {
                  "name": "ModbusMonitor-Setup-1.2.0.exe",
                  "browser_download_url": "https://github.com/mrichgml/ModbusMonitor/releases/download/v1.2.0/ModbusMonitor-Setup-1.2.0.exe"
                }
              ]
            }
            """);

        Assert.AreEqual(
            "https://github.com/mrichgml/ModbusMonitor/releases/download/v1.2.0/ModbusMonitor-Setup-1.2.0.exe",
            release.LinkUrl.AbsoluteUri);
        Assert.AreEqual("Download the installer", release.LinkLabel);
        Assert.IsTrue(ReleaseCatalog.IsAllowedLink(release.LinkUrl));
    }

    [TestMethod]
    public void Foreign_Release_Url_Is_Rejected()
    {
        var ok = ReleaseCatalog.TryReadLatest("""
            {
              "tag_name": "v9.0.0",
              "html_url": "https://example.com/not-this-project",
              "assets": []
            }
            """, out _);

        Assert.IsFalse(ok);
        Assert.IsFalse(ReleaseCatalog.IsAllowedLink(new Uri("https://example.com/setup.exe")));
        Assert.IsFalse(ReleaseCatalog.IsAllowedLink(new Uri("http://github.com/mrichgml/ModbusMonitor/releases/tag/v1.0.0")));
    }

    [TestMethod]
    public void Draft_And_Prerelease_Are_Ignored()
    {
        Assert.IsFalse(ReleaseCatalog.TryReadLatest("""
            { "tag_name": "v2.0.0", "html_url": "https://github.com/mrichgml/ModbusMonitor/releases/tag/v2.0.0", "draft": true }
            """, out _));
        Assert.IsFalse(ReleaseCatalog.TryReadLatest("""
            { "tag_name": "v2.0.0", "html_url": "https://github.com/mrichgml/ModbusMonitor/releases/tag/v2.0.0", "prerelease": true }
            """, out _));
    }

    private static LatestRelease Read(string json)
    {
        Assert.IsTrue(ReleaseCatalog.TryReadLatest(json, out var release));
        Assert.IsNotNull(release);
        return release;
    }
}
