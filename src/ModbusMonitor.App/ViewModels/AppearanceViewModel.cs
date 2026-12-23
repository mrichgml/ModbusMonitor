using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.App.Services;
using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.App.ViewModels;

public partial class AppearanceViewModel : ViewModelBase
{
    private readonly AppearanceSettings _snapshot;
    private readonly List<CustomTheme> _customThemes = [];
    private ColorTheme _builtInTheme = ColorTheme.Steel;
    private bool _ready;

    public AppearanceViewModel(AppearanceSettings current)
    {
        ArgumentNullException.ThrowIfNull(current);
        _snapshot = current.Clone();
        _builtInTheme = current.Theme;
        _customThemes.AddRange(current.CustomThemes.Select(theme => theme.Clone()));

        StyleOptions =
        [
            new LabeledChoice("Classic (square corners)", UiStyle.Classic),
            new LabeledChoice("Modern (rounded corners)", UiStyle.Modern)
        ];
        DensityOptions =
        [
            new LabeledChoice("Compact", GridDensity.Compact),
            new LabeledChoice("Normal", GridDensity.Normal),
            new LabeledChoice("Comfortable", GridDensity.Comfortable)
        ];

        UiFonts = Including(AppearanceCatalog.UiFonts, current.UiFont);
        GridFonts = Including(AppearanceCatalog.GridFonts, current.GridFont);

        SelectedStyle = StyleOptions.First(option => (UiStyle)option.Value == current.Style);
        SelectedDensity = DensityOptions.First(option => (GridDensity)option.Value == current.Density);
        UiFont = UiFonts.First(font => string.Equals(font, current.UiFont, StringComparison.OrdinalIgnoreCase));
        GridFont = GridFonts.First(font => string.Equals(font, current.GridFont, StringComparison.OrdinalIgnoreCase));
        UiFontSize = (decimal)current.UiFontSize;
        GridFontSize = (decimal)current.GridFontSize;
        RebuildThemeOptions(current.CustomThemeId, current.Theme);
        _ready = true;
        DeleteThemeCommand.NotifyCanExecuteChanged();
    }

    public ObservableCollection<ThemeChoice> ThemeOptions { get; } = [];

    public IReadOnlyList<LabeledChoice> StyleOptions { get; }

    public IReadOnlyList<LabeledChoice> DensityOptions { get; }

    public IReadOnlyList<string> UiFonts { get; }

    public IReadOnlyList<string> GridFonts { get; }

    public IReadOnlyList<CustomTheme> CustomThemes => _customThemes;

    [ObservableProperty] private LabeledChoice _selectedStyle;

    [ObservableProperty] private ThemeChoice? _selectedTheme;

    [ObservableProperty] private LabeledChoice _selectedDensity;

    [ObservableProperty] private string _uiFont;

    [ObservableProperty] private decimal _uiFontSize;

    [ObservableProperty] private string _gridFont;

    [ObservableProperty] private decimal _gridFontSize;

    [ObservableProperty] private string _feedback = string.Empty;

    public event EventHandler<bool>? CloseRequested;

    public event EventHandler? EditThemeRequested;

    partial void OnSelectedStyleChanged(LabeledChoice value) => ApplyLive();

    partial void OnSelectedThemeChanged(ThemeChoice? value)
    {
        if (value?.BuiltIn is ColorTheme builtIn)
        {
            _builtInTheme = builtIn;
        }

        DeleteThemeCommand.NotifyCanExecuteChanged();
        ApplyLive();
    }

    partial void OnSelectedDensityChanged(LabeledChoice value) => ApplyLive();

    partial void OnUiFontChanged(string value) => ApplyLive();

    partial void OnUiFontSizeChanged(decimal value) => ApplyLive();

    partial void OnGridFontChanged(string value) => ApplyLive();

    partial void OnGridFontSizeChanged(decimal value) => ApplyLive();

    [RelayCommand]
    private void EditTheme() => EditThemeRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand(CanExecute = nameof(CanDeleteTheme))]
    private void DeleteTheme()
    {
        if (SelectedTheme?.CustomId is not string id)
        {
            return;
        }

        _customThemes.RemoveAll(theme => theme.Id == id);
        RebuildThemeOptions(null, _builtInTheme);
        ApplyLive();
    }

    private bool CanDeleteTheme() => SelectedTheme?.IsCustom == true;

    public CustomTheme CreateDraft()
    {
        if (SelectedTheme?.CustomId is string id)
        {
            var existing = _customThemes.First(theme => theme.Id == id);
            return existing.Clone();
        }

        var palette = AppearanceCatalog.GetPalette(SelectedTheme?.BuiltIn ?? _builtInTheme);
        return CustomTheme.FromPalette(
            palette,
            ThemeLibrary.CopyName(palette.Name, _customThemes.Select(theme => theme.Name)));
    }

    public void CommitTheme(CustomTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        theme.Normalize();
        var index = _customThemes.FindIndex(existing => existing.Id == theme.Id);
        if (index >= 0)
        {
            _customThemes[index] = theme;
        }
        else
        {
            _customThemes.Add(theme);
        }

        RebuildThemeOptions(theme.Id, null);
        ApplyLive();
    }

    public void PreviewTheme(CustomTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        AppearanceApplicator.Apply(ToSettings(), theme.ToPalette());
    }

    public void ApplyCurrent() => ApplyLive();

    [RelayCommand]
    private void Reset()
    {
        var defaults = new AppearanceSettings();
        _ready = false;
        _builtInTheme = defaults.Theme;
        SelectedStyle = StyleOptions.First(option => (UiStyle)option.Value == defaults.Style);
        SelectedDensity = DensityOptions.First(option => (GridDensity)option.Value == defaults.Density);
        UiFont = defaults.UiFont;
        GridFont = defaults.GridFont;
        UiFontSize = (decimal)defaults.UiFontSize;
        GridFontSize = (decimal)defaults.GridFontSize;
        _ready = true;
        RebuildThemeOptions(null, defaults.Theme);
        ApplyLive();
    }

    [RelayCommand]
    private void Accept()
    {
        ApplyLive();
        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel()
    {
        Revert();
        CloseRequested?.Invoke(this, false);
    }

    public void Revert()
    {
        AppearanceApplicator.Apply(_snapshot);
        TrySave(_snapshot);
    }

    private void ApplyLive()
    {
        if (!_ready || SelectedTheme is null)
        {
            return;
        }

        var settings = ToSettings();
        AppearanceApplicator.Apply(settings);
        TrySave(settings);
    }

    private AppearanceSettings ToSettings() => new()
    {
        Style = (UiStyle)SelectedStyle.Value,
        Theme = SelectedTheme?.BuiltIn ?? _builtInTheme,
        CustomThemeId = SelectedTheme?.IsCustom == true ? SelectedTheme.CustomId : null,
        Density = (GridDensity)SelectedDensity.Value,
        UiFont = UiFont,
        UiFontSize = (double)UiFontSize,
        GridFont = GridFont,
        GridFontSize = (double)GridFontSize,
        CustomThemes = _customThemes.Select(theme => theme.Clone()).ToList()
    };

    private void RebuildThemeOptions(string? customId, ColorTheme? builtIn)
    {
        var wasReady = _ready;
        _ready = false;
        ThemeOptions.Clear();
        foreach (var (label, theme) in ThemeLibrary.BuiltInThemes)
        {
            ThemeOptions.Add(new ThemeChoice(label, theme, null));
        }

        foreach (var theme in _customThemes.OrderBy(theme => theme.Name, StringComparer.OrdinalIgnoreCase))
        {
            ThemeOptions.Add(new ThemeChoice(theme.Name, null, theme.Id));
        }

        ThemeChoice? match = null;
        if (!string.IsNullOrEmpty(customId))
        {
            match = ThemeOptions.FirstOrDefault(option => option.CustomId == customId);
        }
        else if (builtIn is ColorTheme builtInTheme)
        {
            match = ThemeOptions.FirstOrDefault(option => option.BuiltIn == builtInTheme);
        }

        SelectedTheme = match ?? ThemeOptions[0];
        _ready = wasReady;
        DeleteThemeCommand.NotifyCanExecuteChanged();
    }

    private void TrySave(AppearanceSettings settings)
    {
        try
        {
            AppearanceStore.Save(settings);
            Feedback = string.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback = "Could not save appearance settings.";
        }
    }

    private static IReadOnlyList<string> Including(IReadOnlyList<string> fonts, string current)
    {
        if (fonts.Any(font => string.Equals(font, current, StringComparison.OrdinalIgnoreCase)))
        {
            return fonts;
        }

        return [current, .. fonts];
    }
}

public sealed class ThemeChoice(string label, ColorTheme? builtIn, string? customId)
{
    public string Label { get; } = label;

    public ColorTheme? BuiltIn { get; } = builtIn;

    public string? CustomId { get; } = customId;

    public bool IsCustom => CustomId is not null;

    public override string ToString() => Label;
}

public sealed class LabeledChoice(string label, object value)
{
    public string Label { get; } = label;

    public object Value { get; } = value;

    public override string ToString() => Label;
}
