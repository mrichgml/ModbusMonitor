using System.Text.RegularExpressions;

namespace ModbusMonitor.Core.Help;

/// <summary>
/// Parses the shipped user-manual markdown into help topics for the in-app viewer.
/// </summary>
public static partial class HelpManualDocument
{
    public sealed record Topic(string Id, string Title, string Markdown);

    /// <summary>
    /// Rewrites relative image links so the help viewer can load Avalonia resources,
    /// and drops repository-relative links that do not resolve inside the app.
    /// </summary>
    public static string PrepareForDisplay(string markdown, string assetPathRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(markdown);
        ArgumentException.ThrowIfNullOrWhiteSpace(assetPathRoot);

        var root = assetPathRoot.TrimEnd('/') + "/";
        var withImages = ImageLink().Replace(
            markdown,
            m => $"![{m.Groups[1].Value}]({root}{m.Groups[2].Value})");

        return RepoLink().Replace(withImages, m => m.Groups[1].Value);
    }

    public static IReadOnlyList<Topic> ParseTopics(string markdown)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(markdown);

        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var topics = new List<Topic>();
        string? currentTitle = null;
        var buffer = new List<string>();

        void Flush()
        {
            if (currentTitle is null && buffer.Count == 0)
            {
                return;
            }

            var title = currentTitle ?? "Introduction";
            var body = string.Join('\n', buffer).Trim();
            if (string.IsNullOrWhiteSpace(body) && currentTitle is null)
            {
                return;
            }

            var markdownBody = currentTitle is null
                ? body
                : $"## {currentTitle}\n\n{body}".Trim();

            topics.Add(new Topic(Slugify(title), title, markdownBody));
            buffer.Clear();
        }

        foreach (var line in lines)
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                Flush();
                currentTitle = line[3..].Trim();
                continue;
            }

            if (currentTitle is null && line.StartsWith("# ", StringComparison.Ordinal))
            {
                continue;
            }

            buffer.Add(line);
        }

        Flush();

        if (topics.Count == 0)
        {
            topics.Add(new Topic("manual", "User manual", markdown.Trim()));
        }

        return topics;
    }

    public static string BuildFullManual(IReadOnlyList<Topic> topics)
    {
        ArgumentNullException.ThrowIfNull(topics);
        return string.Join("\n\n---\n\n", topics.Select(t => t.Markdown.Trim()));
    }

    /// <summary>
    /// Finds the chapter whose id matches an in-document fragment, such as
    /// <c>11-scanning-for-addresses-and-slaves</c>.
    /// </summary>
    public static Topic? FindTopicByFragment(IReadOnlyList<Topic> topics, string? fragment)
    {
        ArgumentNullException.ThrowIfNull(topics);
        var slug = NormalizeFragment(fragment);
        if (slug.Length == 0)
        {
            return null;
        }

        return topics.FirstOrDefault(topic =>
            string.Equals(topic.Id, slug, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Slugify(topic.Title), slug, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Finds the chapter that contains a heading matching <paramref name="fragment"/>,
    /// including subsection headings such as <c>watching-a-value</c>.
    /// </summary>
    public static Topic? FindTopicContainingHeading(IReadOnlyList<Topic> topics, string? fragment)
    {
        ArgumentNullException.ThrowIfNull(topics);
        var slug = NormalizeFragment(fragment);
        if (slug.Length == 0)
        {
            return null;
        }

        return topics.FirstOrDefault(topic => ContainsHeading(topic.Markdown, slug));
    }

    public static bool ContainsHeading(string markdown, string? fragment)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        var slug = NormalizeFragment(fragment);
        if (slug.Length == 0)
        {
            return false;
        }

        return HeadingSlugs(markdown).Any(heading =>
            string.Equals(heading, slug, StringComparison.OrdinalIgnoreCase));
    }

    public static IEnumerable<string> HeadingSlugs(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        foreach (var raw in markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = raw.TrimEnd();
            if (!line.StartsWith('#'))
            {
                continue;
            }

            var hashes = 0;
            while (hashes < line.Length && line[hashes] == '#')
            {
                hashes++;
            }

            if (hashes is < 1 or > 6 || hashes >= line.Length || line[hashes] != ' ')
            {
                continue;
            }

            var title = line[(hashes + 1)..].Trim().TrimEnd('#').Trim();
            if (title.Length == 0)
            {
                continue;
            }

            yield return Slugify(title);
        }
    }

    public static string Slugify(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        var chars = title.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return slug.Trim('-');
    }

    private static string NormalizeFragment(string? fragment)
    {
        if (string.IsNullOrWhiteSpace(fragment))
        {
            return string.Empty;
        }

        var value = fragment.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        try
        {
            value = Uri.UnescapeDataString(value);
        }
        catch (UriFormatException)
        {
            // Keep the raw fragment when it is not valid percent-encoding.
        }

        return Slugify(value);
    }

    [GeneratedRegex(@"!\[([^\]]*)\]\((images/[^)\s]+)\)")]
    private static partial Regex ImageLink();

    [GeneratedRegex(@"\[([^\]]+)\]\((?!https?:|avares:|#)([^)]+)\)")]
    private static partial Regex RepoLink();
}
