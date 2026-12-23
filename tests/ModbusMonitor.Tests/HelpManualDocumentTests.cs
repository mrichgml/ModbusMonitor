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

    [TestMethod]
    public void FindTopicByFragment_Resolves_Shipped_Contents_Heading()
    {
        var topics = LoadShippedTopics();
        var topic = HelpManualDocument.FindTopicByFragment(
            topics,
            "#11-scanning-for-addresses-and-slaves");

        Assert.IsNotNull(topic);
        StringAssert.Contains(topic.Title, "Scanning for addresses and slaves");
        Assert.AreEqual("11-scanning-for-addresses-and-slaves", topic.Id);
    }

    [TestMethod]
    public void Shipped_Contents_Links_Match_Chapter_Topics()
    {
        var repoRoot = FindRepoRoot();
        var raw = File.ReadAllText(Path.Combine(repoRoot, "docs", "user-manual.md"));
        var prepared = HelpManualDocument.PrepareForDisplay(
            raw,
            "avares://ModbusMonitor.App/Assets/Help");
        var topics = HelpManualDocument.ParseTopics(prepared);

        var fragments = ContentsSectionFragments(raw).ToList();
        Assert.IsTrue(fragments.Count >= 18, $"Expected contents links, got {fragments.Count}");

        foreach (var fragment in fragments)
        {
            var topic = HelpManualDocument.FindTopicByFragment(topics, fragment);
            Assert.IsNotNull(topic, fragment);
        }
    }

    [TestMethod]
    public void FindTopicContainingHeading_Finds_Subsection()
    {
        var topics = LoadShippedTopics();
        var topic = HelpManualDocument.FindTopicContainingHeading(topics, "#watching-a-value");

        Assert.IsNotNull(topic);
        StringAssert.Contains(topic.Title, "register grid");
        Assert.IsTrue(HelpManualDocument.ContainsHeading(topic.Markdown, "watching-a-value"));
    }

    [TestMethod]
    public void FindTopicByFragment_Unknown_Returns_Null()
    {
        var topics = LoadShippedTopics();
        Assert.IsNull(HelpManualDocument.FindTopicByFragment(topics, "#16-menu-reference"));
        Assert.IsNull(HelpManualDocument.FindTopicByFragment(topics, "#does-not-exist"));
    }

    private static IReadOnlyList<HelpManualDocument.Topic> LoadShippedTopics()
    {
        var repoRoot = FindRepoRoot();
        var raw = File.ReadAllText(Path.Combine(repoRoot, "docs", "user-manual.md"));
        var prepared = HelpManualDocument.PrepareForDisplay(
            raw,
            "avares://ModbusMonitor.App/Assets/Help");
        return HelpManualDocument.ParseTopics(prepared);
    }

    private static IEnumerable<string> ContentsSectionFragments(string markdown)
    {
        var inContents = false;
        foreach (var line in markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                if (inContents)
                {
                    yield break;
                }

                inContents = line.Equals("## Contents", StringComparison.Ordinal);
                continue;
            }

            if (!inContents)
            {
                continue;
            }

            var start = line.IndexOf("](#", StringComparison.Ordinal);
            if (start < 0)
            {
                continue;
            }

            var end = line.IndexOf(')', start);
            if (end < 0)
            {
                continue;
            }

            yield return line[(start + 2)..end];
        }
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
