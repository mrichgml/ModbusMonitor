using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Display;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

public partial class DisplayStylesViewModel : ViewModelBase
{
    public DisplayStylesViewModel(PollDefinition definition)
    {
        ValueNamesText = FormatNames(definition.ValueNames);
        ColorRulesText = FormatRules(definition.ColorRules);
    }

    [ObservableProperty] private string _valueNamesText = string.Empty;

    [ObservableProperty] private string _colorRulesText = string.Empty;

    [ObservableProperty] private string _feedback = string.Empty;

    public event EventHandler<bool>? CloseRequested;

    [RelayCommand]
    private void Accept()
    {
        if (!TryParse(out _, out _, out var error))
        {
            Feedback = error;
            return;
        }

        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public bool TryApply(PollDefinition definition)
    {
        if (!TryParse(out var names, out var rules, out var error))
        {
            Feedback = error;
            return false;
        }

        definition.ValueNames = names;
        definition.ColorRules = rules;
        return true;
    }

    private bool TryParse(out List<ValueNameEntry> names, out List<ConditionalColorRule> rules, out string error)
    {
        names = [];
        rules = [];
        error = string.Empty;

        foreach (var line in ValueNamesText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                error = $"Invalid value name line: '{line}'. Use value=Name";
                return false;
            }

            names.Add(new ValueNameEntry { Value = value, Name = parts[1] });
        }

        foreach (var line in ColorRulesText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
            {
                error = $"Invalid color rule: '{line}'. Use min:max:#RRGGBB (use * for open bound)";
                return false;
            }

            double? min = parts[0] == "*" ? null : double.Parse(parts[0], CultureInfo.InvariantCulture);
            double? max = parts[1] == "*" ? null : double.Parse(parts[1], CultureInfo.InvariantCulture);
            rules.Add(new ConditionalColorRule { Min = min, Max = max, Foreground = parts[2] });
        }

        return true;
    }

    private static string FormatNames(IEnumerable<ValueNameEntry> names)
    {
        var sb = new StringBuilder();
        foreach (var entry in names)
        {
            sb.Append(entry.Value.ToString(CultureInfo.InvariantCulture)).Append('=').AppendLine(entry.Name);
        }

        return sb.ToString();
    }

    private static string FormatRules(IEnumerable<ConditionalColorRule> rules)
    {
        var sb = new StringBuilder();
        foreach (var rule in rules)
        {
            sb.Append(rule.Min?.ToString(CultureInfo.InvariantCulture) ?? "*").Append(':')
                .Append(rule.Max?.ToString(CultureInfo.InvariantCulture) ?? "*").Append(':')
                .AppendLine(rule.Foreground);
        }

        return sb.ToString();
    }
}
