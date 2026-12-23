using Avalonia.Controls;
using Avalonia.Interactivity;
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

    public HelpWindow()
    {
        InitializeComponent();
        LoadManual();
    }

    private void LoadManual()
    {
        try
        {
            var (_, topics) = HelpManualLoader.Load();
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

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
