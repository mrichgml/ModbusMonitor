using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ColorTextBlock.Avalonia;
using Markdown.Avalonia;
using ModbusMonitor.App.Help;
using ModbusMonitor.Core.Help;

namespace ModbusMonitor.App.Views;

public partial class HelpWindow : Window
{
    private sealed record TopicItem(string Title, string Markdown)
    {
        public override string ToString() => Title;
    }

    private readonly List<TopicItem> _allTopics = [];
    private IReadOnlyList<HelpManualDocument.Topic> _manualTopics = [];
    private readonly HelpHyperlinkCommand _linkCommand;

    public HelpWindow()
    {
        InitializeComponent();
        _linkCommand = new HelpHyperlinkCommand(OnHelpLink);
        if (Viewer.Engine is Markdown.Avalonia.Markdown engine)
        {
            engine.HyperlinkCommand = _linkCommand;
        }
        else
        {
            Viewer.Engine.GetType()
                .GetProperty("HyperlinkCommand")
                ?.SetValue(Viewer.Engine, _linkCommand);
        }

        LoadManual();
    }

    private void LoadManual()
    {
        try
        {
            var (_, topics) = HelpManualLoader.Load();
            _manualTopics = topics;
            _allTopics.Clear();
            _allTopics.Add(new TopicItem("Full manual", HelpManualDocument.BuildFullManual(topics)));
            foreach (var topic in topics)
            {
                _allTopics.Add(new TopicItem(topic.Title, topic.Markdown));
            }

            ApplyFilter(string.Empty);
            if (TopicList.ItemCount > 0)
            {
                TopicList.SelectedIndex = 0;
            }

            var version = HelpManualLoader.TryGetInformationalVersion();
            VersionText.Text = string.IsNullOrWhiteSpace(version)
                ? "User manual"
                : $"Version {version} · User manual";
        }
        catch (Exception ex)
        {
            Viewer.Markdown =
                "# Help unavailable\n\n" +
                "The embedded user manual could not be loaded.\n\n" +
                $"`{ex.Message}`\n\n" +
                "ModbusMonitor is open source under the MIT License.";
            VersionText.Text = "Help";
        }
    }

    private void ApplyFilter(string filter)
    {
        var needle = filter.Trim();
        IEnumerable<TopicItem> items = _allTopics;
        if (!string.IsNullOrEmpty(needle))
        {
            items = _allTopics.Where(t =>
                t.Title.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                t.Markdown.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }

        TopicList.ItemsSource = items.ToList();
    }

    private void OnFilterChanged(object? sender, TextChangedEventArgs e)
    {
        var selectedTitle = (TopicList.SelectedItem as TopicItem)?.Title;
        ApplyFilter(FilterBox.Text ?? string.Empty);

        if (selectedTitle is not null &&
            TopicList.ItemsSource is IEnumerable<TopicItem> visible)
        {
            var match = visible.FirstOrDefault(t => t.Title == selectedTitle);
            if (match is not null)
            {
                TopicList.SelectedItem = match;
                return;
            }
        }

        if (TopicList.ItemCount > 0)
        {
            TopicList.SelectedIndex = 0;
        }
    }

    private void OnTopicSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (TopicList.SelectedItem is TopicItem item)
        {
            Viewer.Markdown = item.Markdown;
        }
    }

    private void OnHelpLink(string url)
    {
        var target = HelpLink.Parse(url);
        switch (target.Kind)
        {
            case HelpLink.TargetKind.Fragment:
                NavigateToFragment(target.Value);
                break;
            case HelpLink.TargetKind.ExternalHttp:
                OpenExternal(target.Value);
                break;
        }
    }

    private void NavigateToFragment(string fragment)
    {
        var current = (TopicList.SelectedItem as TopicItem)?.Markdown ?? Viewer.Markdown ?? string.Empty;
        if (HelpManualDocument.ContainsHeading(current, fragment))
        {
            ScrollToHeading(fragment);
            return;
        }

        var topic = HelpManualDocument.FindTopicByFragment(_manualTopics, fragment)
                    ?? HelpManualDocument.FindTopicContainingHeading(_manualTopics, fragment);
        if (topic is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(FilterBox.Text))
        {
            FilterBox.Text = string.Empty;
        }

        var item = _allTopics.FirstOrDefault(t => t.Title == topic.Title);
        if (item is null)
        {
            return;
        }

        if (!ReferenceEquals(TopicList.SelectedItem, item))
        {
            TopicList.SelectedItem = item;
        }
        else
        {
            Viewer.Markdown = item.Markdown;
        }

        ScrollToHeading(fragment);
    }

    private void ScrollToHeading(string fragment)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var heading = FindHeading(fragment);
            heading?.BringIntoView();
        }, DispatcherPriority.Loaded);
    }

    private CTextBlock? FindHeading(string fragment)
    {
        var slug = HelpManualDocument.Slugify(fragment.TrimStart('#'));
        foreach (var block in Viewer.GetVisualDescendants().OfType<CTextBlock>())
        {
            if (!IsHeading(block))
            {
                continue;
            }

            var text = block.Text ?? string.Empty;
            if (string.Equals(HelpManualDocument.Slugify(text), slug, StringComparison.OrdinalIgnoreCase))
            {
                return block;
            }
        }

        return null;
    }

    private static bool IsHeading(CTextBlock block) =>
        block.Classes.Contains("Heading1") ||
        block.Classes.Contains("Heading2") ||
        block.Classes.Contains("Heading3") ||
        block.Classes.Contains("Heading4") ||
        block.Classes.Contains("Heading5") ||
        block.Classes.Contains("Heading6");

    private static void OpenExternal(string url)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
                return;
            }

            if (OperatingSystem.IsLinux())
            {
                Process.Start("xdg-open", url);
                return;
            }

            if (OperatingSystem.IsMacOS())
            {
                Process.Start("open", url);
            }
        }
        catch (Exception)
        {
            // Ignore a missing browser or handler; help stays open.
        }
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
