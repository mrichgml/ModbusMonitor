using ModbusMonitor.Core.Help;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class HelpManualDocumentTests
{
    private const string Sample = """
        # Modbus Monitor — User Manual

        Intro paragraph.

        ## Contents

        1. [Getting started](#1-getting-started)

        ## 1. Getting started

        Use the single-file build.

        ![First launch](images/01-first-launch.png)

        See [publishing.md](publishing.md) for details.

        ## 15. Keyboard shortcuts

        | Key | Action |
        |-----|--------|
        | **F1** | Help |
        """;

    [TestMethod]
    public void PrepareForDisplay_Rewrites_Image_Paths_And_Strips_Repo_Links()
    {
        var prepared = HelpManualDocument.PrepareForDisplay(
            Sample,
            "avares://ModbusMonitor.App/Assets/Help");

        StringAssert.Contains(prepared, "](avares://ModbusMonitor.App/Assets/Help/images/01-first-launch.png)");
        StringAssert.Contains(prepared, "See publishing.md for details.");
        Assert.IsFalse(prepared.Contains("](publishing.md)", StringComparison.Ordinal));
        StringAssert.Contains(prepared, "[Getting started](#1-getting-started)");
    }

    [TestMethod]
    public void ParseTopics_Splits_On_H2_And_Keeps_Introduction()
    {
        var prepared = HelpManualDocument.PrepareForDisplay(
            Sample,
            "avares://ModbusMonitor.App/Assets/Help");
        var topics = HelpManualDocument.ParseTopics(prepared);

        Assert.IsTrue(topics.Count >= 3);
        Assert.AreEqual("Introduction", topics[0].Title);
        StringAssert.Contains(topics[0].Markdown, "Intro paragraph.");
        Assert.IsTrue(topics.Any(t => t.Title.Contains("Getting started", StringComparison.Ordinal)));
        Assert.IsTrue(topics.Any(t => t.Title.Contains("Keyboard shortcuts", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ParseTopics_Uses_Shipped_User_Manual_File()
    {
        var repoRoot = FindRepoRoot();
        var path = Path.Combine(repoRoot, "docs", "user-manual.md");
        Assert.IsTrue(File.Exists(path), path);

        var raw = File.ReadAllText(path);
        var prepared = HelpManualDocument.PrepareForDisplay(
            raw,
            "avares://ModbusMonitor.App/Assets/Help");
        var topics = HelpManualDocument.ParseTopics(prepared);

        Assert.IsTrue(topics.Count >= 10, $"Expected many topics, got {topics.Count}");
        Assert.IsTrue(topics.Any(t => t.Title.Contains("Getting started", StringComparison.Ordinal)));
        Assert.IsTrue(topics.Any(t => t.Title.Contains("Keyboard shortcuts", StringComparison.Ordinal)));
        Assert.IsTrue(topics.Any(t => t.Markdown.Contains("avares://ModbusMonitor.App/Assets/Help/images/", StringComparison.Ordinal)));
        StringAssert.Contains(raw, "Help → Contents");

        var full = HelpManualDocument.BuildFullManual(topics);
        Assert.IsTrue(full.Length > 1000);
        StringAssert.Contains(full, "MIT License");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ModbusMonitor.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        Assert.Fail("Could not locate repo root from test base directory.");
        return "";
    }
}
