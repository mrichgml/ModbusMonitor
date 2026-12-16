using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.App.ViewModels;

public partial class ThemeEditorViewModel : ViewModelBase
{
    private readonly string _themeId;
    private readonly IReadOnlyList<CustomTheme> _existingThemes;
    private bool _ready;

    public ThemeEditorViewModel(CustomTheme draft, bool editingExisting, IReadOnlyList<CustomTheme> existingThemes)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(existingThemes);
        draft.Normalize();
        _themeId = draft.Id;
        _existingThemes = existingThemes;
        Name = draft.Name;
        IsDark = draft.IsDark;
        Title = editingExisting ? "Edit theme" : "New theme";
        SaveLabel = editingExisting ? "Save theme" : "Save as new theme";

        string? group = null;
        foreach (var slot in ThemeColorSlots.All)
        {
            var header = slot.Group == group ? null : slot.Group;
            group = slot.Group;
            Colors.Add(new ThemeColorRowViewModel(slot.Key, slot.Label, header, draft.GetColor(slot.Key), Preview));
        }

        _ready = true;
    }

    public string Title { get; }

    public string SaveLabel { get; }

    public ObservableCollection<ThemeColorRowViewModel> Colors { get; } = [];

    [ObservableProperty] private string _name;

    [ObservableProperty] private bool _isDark;

    [ObservableProperty] private string _feedback = string.Empty;

    public event EventHandler<CustomTheme>? PreviewRequested;

    public event EventHandler<bool>? CloseRequested;

    partial void OnNameChanged(string value) => Feedback = string.Empty;

    partial void OnIsDarkChanged(bool value) => Preview();

    [RelayCommand]
    private void Save()
    {
        var error = ThemeLibrary.NameError(Name, _existingThemes, _themeId);
        if (error is not null)
        {
            Feedback = error;
            return;
        }

        if (Colors.Any(row => !row.IsValid))
        {
            Feedback = "Enter each color as #RGB or #RRGGBB.";
            return;
        }

        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public CustomTheme ToTheme()
    {
        var theme = BuildTheme();
        theme.Name = Name.Trim();
        theme.Normalize();
        return theme;
    }

    private void Preview()
    {
        if (!_ready)
        {
            return;
        }

        PreviewRequested?.Invoke(this, BuildTheme());
    }

    private CustomTheme BuildTheme() => new()
    {
        Id = _themeId,
        Name = string.IsNullOrWhiteSpace(Name) ? "Custom" : Name.Trim(),
        IsDark = IsDark,
        Colors = Colors.ToDictionary(row => row.Key, row => row.ValidHex, StringComparer.OrdinalIgnoreCase)
    };
}

public partial class ThemeColorRowViewModel : ObservableObject
{
    private readonly Action _changed;

    public ThemeColorRowViewModel(string key, string label, string? groupHeader, string hex, Action changed)
    {
        Key = key;
        Label = label;
        GroupHeader = groupHeader;
        _changed = changed;
        ValidHex = hex;
        Swatch = new SolidColorBrush(Color.Parse(hex));
        Hex = hex;
    }

    public string Key { get; }

    public string Label { get; }

    public string? GroupHeader { get; }

    public bool HasGroupHeader => GroupHeader is not null;

    public string ValidHex { get; private set; }

    public bool HasError => !IsValid;

    [ObservableProperty] private string _hex;

    [ObservableProperty] private bool _isValid = true;

    [ObservableProperty] private IBrush _swatch;

    partial void OnHexChanged(string value)
    {
        if (ThemeColors.TryNormalize(value, out var hex))
        {
            IsValid = true;
            ValidHex = hex;
            Swatch = new SolidColorBrush(Color.Parse(hex));
            _changed();
            return;
        }

        IsValid = false;
    }

    partial void OnIsValidChanged(bool value) => OnPropertyChanged(nameof(HasError));
}
