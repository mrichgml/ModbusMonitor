using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ModbusMonitor.Core.Polling;

namespace ModbusMonitor.App.Views;

public partial class WatchHitWindow : Window
{
    public WatchHitWindow()
    {
        InitializeComponent();
    }

    public WatchHitWindow(RegisterWatchHit hit) : this()
    {
        MessageText.Text = Describe(hit);
    }

    private static string Describe(RegisterWatchHit hit)
    {
        var text = new StringBuilder();
        text.Append(hit.StoppedPolling
            ? "Polling is paused. The connection stays open."
            : "A watched value was read.");
        text.AppendLine();
        text.AppendLine();

        foreach (var match in hit.Matches)
        {
            var name = string.IsNullOrWhiteSpace(match.Name) ? string.Empty : $" {match.Name}";
            text.Append("Address ");
            text.Append(match.Address);
            text.Append(name);
            text.Append(" is ");
            text.Append(match.DisplayValue);
            text.Append(" (watch ");
            text.Append(match.WatchValue);
            text.AppendLine(").");
        }

        text.AppendLine();
        text.Append("The watch stays set. Start polling to keep waiting, or clear the watch.");
        return text.ToString().TrimEnd();
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Close();
}
