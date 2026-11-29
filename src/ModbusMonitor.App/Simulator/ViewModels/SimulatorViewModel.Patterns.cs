using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Simulator.Core;
using ModbusMonitor.Simulator.Core.Patterns;

namespace ModbusMonitor.App.Simulator.ViewModels;

public sealed partial class SimulatorViewModel
{
    private readonly RegisterPatternEngine _holdingEngine = new();
    private readonly RegisterPatternEngine _inputEngine = new();
    private readonly Dictionary<string, SeriesRingBuffer> _graphBuffers = new();
    private int _graphRevision;

    public Array PatternKinds { get; } = Enum.GetValues(typeof(RegisterPatternKind))
        .Cast<RegisterPatternKind>()
        .Where(k => k != RegisterPatternKind.Manual)
        .ToArray();

    public Array JumpPatternKinds { get; } = Enum.GetValues(typeof(RegisterPatternKind))
        .Cast<RegisterPatternKind>()
        .Where(k => k != RegisterPatternKind.TimedJump && k != RegisterPatternKind.Manual)
        .ToArray();

    public Array TableOptions { get; } = new[] { "HR", "IR" };

    public ObservableCollection<PatternRuleViewModel> PatternRules { get; } = [];
    public ObservableCollection<GraphSeriesOption> GraphOptions { get; } = [];
    public IReadOnlyList<SeriesRingBuffer> GraphSeries => _graphBuffers.Values.ToList();

    private PatternRuleViewModel? _selectedPatternRule;
    private int _patternTickMs = 500;
    private bool _animateHolding = true;
    private bool _animateInput;
    private bool _patternRunning;
    private string _patternStatus = "Pattern idle — add rules for independent registers";
    private int _graphStart;
    private int _graphCount = 4;
    private bool _graphFromHolding = true;
    private int _nextRuleAddress;

    public PatternRuleViewModel? SelectedPatternRule
    {
        get => _selectedPatternRule;
        set
        {
            if (SetProperty(ref _selectedPatternRule, value))
            {
                OnPropertyChanged(nameof(HasSelectedPatternRule));
                OnPropertyChanged(nameof(SelectedTableLabel));
            }
        }
    }

    public bool HasSelectedPatternRule => SelectedPatternRule is not null;

    public string SelectedTableLabel
    {
        get => SelectedPatternRule?.TableLabel ?? "HR";
        set
        {
            if (SelectedPatternRule is null)
            {
                return;
            }

            SelectedPatternRule.IsHolding = value == "HR";
        }
    }

    public int PatternTickMs
    {
        get => _patternTickMs;
        set => SetProperty(ref _patternTickMs, Math.Clamp(value, 20, 60000));
    }

    public bool AnimateHolding
    {
        get => _animateHolding;
        set => SetProperty(ref _animateHolding, value);
    }

    public bool AnimateInput
    {
        get => _animateInput;
        set => SetProperty(ref _animateInput, value);
    }

    public bool PatternRunning
    {
        get => _patternRunning;
        private set => SetProperty(ref _patternRunning, value);
    }

    public string PatternStatus
    {
        get => _patternStatus;
        private set => SetProperty(ref _patternStatus, value);
    }

    public int GraphStart
    {
        get => _graphStart;
        set => SetProperty(ref _graphStart, Math.Max(0, value));
    }

    public int GraphCount
    {
        get => _graphCount;
        set => SetProperty(ref _graphCount, Math.Clamp(value, 1, 12));
    }

    public bool GraphFromHolding
    {
        get => _graphFromHolding;
        set => SetProperty(ref _graphFromHolding, value);
    }

    public int GraphRevision
    {
        get => _graphRevision;
        private set => SetProperty(ref _graphRevision, value);
    }

    public ICommand AddPatternRuleCommand { get; private set; } = null!;
    public ICommand RemovePatternRuleCommand { get; private set; } = null!;
    public ICommand ApplyPatternOnceCommand { get; private set; } = null!;
    public ICommand ResetPatternCommand { get; private set; } = null!;
    public ICommand RebuildGraphSeriesCommand { get; private set; } = null!;
    public ICommand ClearGraphCommand { get; private set; } = null!;

    private void InitPatternCommands()
    {
        AddPatternRuleCommand = new RelayCommand(AddPatternRule);
        RemovePatternRuleCommand = new RelayCommand(RemoveSelectedPatternRule, () => SelectedPatternRule is not null);
        ApplyPatternOnceCommand = new RelayCommand(ApplyPatternOnce);
        ResetPatternCommand = new RelayCommand(() =>
        {
            _holdingEngine.Reset();
            _inputEngine.Reset();
            PatternStatus = "Pattern engines reset";
        });
        RebuildGraphSeriesCommand = new RelayCommand(RebuildGraphOptions);
        ClearGraphCommand = new RelayCommand(() =>
        {
            foreach (var b in _graphBuffers.Values)
            {
                b.Clear();
            }

            GraphRevision++;
        });

        PatternRules.CollectionChanged += (_, _) => RefreshRegisterPatternLabels();
        PatternStatus = "Select registers in Holding/Input → right-click → Configure pattern…";
        RefreshRegisterPatternLabels();
    }

    private void AttachRule(PatternRuleViewModel rule)
    {
        rule.PropertyChanged += OnPatternRulePropertyChanged;
    }

    private void DetachRule(PatternRuleViewModel rule)
    {
        rule.PropertyChanged -= OnPatternRulePropertyChanged;
    }

    private void OnPatternRulePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PatternRuleViewModel.StartAddress)
            or nameof(PatternRuleViewModel.Count)
            or nameof(PatternRuleViewModel.Kind)
            or nameof(PatternRuleViewModel.IsHolding)
            or nameof(PatternRuleViewModel.DisplayTitle))
        {
            RefreshRegisterPatternLabels();
        }
    }

    private void AddPatternRule()
    {
        var address = PatternRules.Count == 0
            ? 0
            : PatternRules.Max(r => r.StartAddress + r.Count);
        var rule = PatternRuleViewModel.CreateDefault(isHolding: true, address: address);
        AttachRule(rule);
        PatternRules.Add(rule);
        SelectedPatternRule = rule;
        _holdingEngine.Reset();
        _inputEngine.Reset();
        RefreshRegisterPatternLabels();
        PatternStatus = $"Added {rule.DisplayTitle} — set Start address / Count for any register or group";
    }

    private void RemoveSelectedPatternRule()
    {
        if (SelectedPatternRule is null)
        {
            return;
        }

        var idx = PatternRules.IndexOf(SelectedPatternRule);
        DetachRule(SelectedPatternRule);
        PatternRules.Remove(SelectedPatternRule);
        SelectedPatternRule = PatternRules.Count == 0
            ? null
            : PatternRules[Math.Clamp(idx, 0, PatternRules.Count - 1)];
        _holdingEngine.Reset();
        _inputEngine.Reset();
        RefreshRegisterPatternLabels();
        PatternStatus = PatternRules.Count == 0
            ? "No pattern rules — values stay manual"
            : $"Selected {SelectedPatternRule!.DisplayTitle}";
    }

    /// <summary>
    /// Builds a draft rule for the dialog from selected addresses (min…max inclusive).
    /// Prefills from an existing exact-match rule when present.
    /// </summary>
    public PatternRuleViewModel? PrepareRuleForSelection(IEnumerable<int> addresses, bool isHolding)
    {
        var sorted = addresses.Distinct().OrderBy(a => a).ToList();
        if (sorted.Count == 0)
        {
            PatternStatus = "Select one or more register rows first";
            return null;
        }

        var start = sorted[0];
        var count = sorted[^1] - start + 1;
        var existing = PatternRules.FirstOrDefault(r =>
            r.IsHolding == isHolding && r.StartAddress == start && r.Count == count);

        if (existing is not null)
        {
            return PatternRuleViewModel.FromSettings(existing.ToSettings(), isHolding);
        }

        var draft = PatternRuleViewModel.CreateDefault(isHolding, start);
        draft.Count = count;
        return draft;
    }

    /// <summary>Inserts or replaces overlapping rules for the same table/range.</summary>
    public void UpsertPatternRule(PatternRuleViewModel rule)
    {
        var overlapping = PatternRules
            .Where(r => r.IsHolding == rule.IsHolding && RangesOverlap(r, rule))
            .ToList();

        foreach (var old in overlapping)
        {
            DetachRule(old);
            PatternRules.Remove(old);
        }

        AttachRule(rule);
        PatternRules.Add(rule);
        SelectedPatternRule = rule;
        _holdingEngine.Reset();
        _inputEngine.Reset();
        RefreshRegisterPatternLabels();
        PatternStatus = $"Pattern set: {rule.DisplayTitle}";
    }

    /// <summary>Removes any pattern rules that overlap the selected address span.</summary>
    public void ClearPatternsForAddresses(IEnumerable<int> addresses, bool isHolding)
    {
        var sorted = addresses.Distinct().OrderBy(a => a).ToList();
        if (sorted.Count == 0)
        {
            PatternStatus = "Select one or more register rows first";
            return;
        }

        var start = sorted[0];
        var end = sorted[^1];
        var probe = PatternRuleViewModel.CreateDefault(isHolding, start);
        probe.Count = end - start + 1;

        var overlapping = PatternRules
            .Where(r => r.IsHolding == isHolding && RangesOverlap(r, probe))
            .ToList();

        foreach (var old in overlapping)
        {
            DetachRule(old);
            PatternRules.Remove(old);
        }

        if (SelectedPatternRule is not null && !PatternRules.Contains(SelectedPatternRule))
        {
            SelectedPatternRule = PatternRules.FirstOrDefault();
        }

        _holdingEngine.Reset();
        _inputEngine.Reset();
        RefreshRegisterPatternLabels();
        PatternStatus = overlapping.Count == 0
            ? "No patterns covered that selection"
            : $"Cleared {overlapping.Count} pattern rule(s)";
    }

    private static bool RangesOverlap(PatternRuleViewModel a, PatternRuleViewModel b)
    {
        var aEnd = a.StartAddress + a.Count;
        var bEnd = b.StartAddress + b.Count;
        return a.StartAddress < bEnd && b.StartAddress < aEnd;
    }

    public void RefreshRegisterPatternLabels()
    {
        ApplyPatternLabels(HoldingRegisters, isHolding: true);
        ApplyPatternLabels(InputRegisters, isHolding: false);
    }

    private void ApplyPatternLabels(
        ObservableCollection<RegisterPointRowViewModel> rows,
        bool isHolding)
    {
        var rules = PatternRules.Where(r => r.IsHolding == isHolding).ToList();
        foreach (var row in rows)
        {
            var match = rules.LastOrDefault(r =>
                row.Address >= r.StartAddress &&
                row.Address < r.StartAddress + r.Count);
            row.PatternLabel = match?.Kind.ToString() ?? "—";
        }
    }

    private void ApplyPatternSettingsToConfig(SimulatorConfig config)
    {
        config.PatternTickMs = PatternTickMs;
        config.AnimateHoldingRegisters = AnimateHolding;
        config.AnimateInputRegisters = AnimateInput;
        config.HoldingPatterns = PatternRules.Where(r => r.IsHolding).Select(r => r.ToSettings()).ToList();
        config.InputPatterns = PatternRules.Where(r => !r.IsHolding).Select(r => r.ToSettings()).ToList();
        config.HoldingPattern = config.HoldingPatterns.FirstOrDefault()?.Clone()
            ?? new RegisterPatternSettings { Kind = RegisterPatternKind.Manual };
        config.InputPattern = config.InputPatterns.FirstOrDefault()?.Clone()
            ?? new RegisterPatternSettings { Kind = RegisterPatternKind.Manual };
    }

    private void LoadPatternSettingsFromConfig(SimulatorConfig config)
    {
        config.NormalizePatternLists();
        PatternTickMs = config.PatternTickMs;
        AnimateHolding = config.AnimateHoldingRegisters;
        AnimateInput = config.AnimateInputRegisters;

        foreach (var existing in PatternRules)
        {
            DetachRule(existing);
        }

        PatternRules.Clear();
        foreach (var p in config.HoldingPatterns)
        {
            var rule = PatternRuleViewModel.FromSettings(p, isHolding: true);
            AttachRule(rule);
            PatternRules.Add(rule);
        }

        foreach (var p in config.InputPatterns)
        {
            var rule = PatternRuleViewModel.FromSettings(p, isHolding: false);
            AttachRule(rule);
            PatternRules.Add(rule);
        }

        SelectedPatternRule = PatternRules.FirstOrDefault();
        _nextRuleAddress = PatternRules.Count == 0
            ? 0
            : PatternRules.Max(r => r.StartAddress + r.Count);
        RefreshRegisterPatternLabels();
    }

    private void ApplyPatternOnce() => ApplyAllRules(advanceTick: true, updateStatus: true);

    private void TickPatterns() => ApplyAllRules(advanceTick: true, updateStatus: true);

    private void ApplyAllRules(bool advanceTick, bool updateStatus)
    {
        var holdingRules = PatternRules.Where(r => r.IsHolding).Select(r => r.ToSettings()).ToList();
        var inputRules = PatternRules.Where(r => !r.IsHolding).Select(r => r.ToSettings()).ToList();

        if ((AnimateHolding || !IsRunning) && holdingRules.Count > 0 && HoldingRegisters.Count > 0)
        {
            // Seed from the live store when running so master writes on unpatterned
            // addresses survive the tick (UI copy can be stale while Animate HR is on).
            var table = ReadHoldingTableForPatterns();
            _holdingEngine.ApplyRegisters(table, holdingRules, advanceTick);
            for (var i = 0; i < table.Length && i < HoldingRegisters.Count; i++)
            {
                HoldingRegisters[i].Value = table[i];
            }

            if (IsRunning)
            {
                _host.DataStore.HoldingRegisters.WritePoints(0, table);
            }
        }

        if (AnimateInput && inputRules.Count > 0 && InputRegisters.Count > 0)
        {
            var table = ReadInputTableForPatterns();
            _inputEngine.ApplyRegisters(table, inputRules, advanceTick);
            for (var i = 0; i < table.Length && i < InputRegisters.Count; i++)
            {
                InputRegisters[i].Value = table[i];
            }

            if (IsRunning)
            {
                _host.DataStore.InputRegisters.WritePoints(0, table);
            }
        }

        SampleGraph();
        if (updateStatus)
        {
            PatternRunning = PatternRules.Count > 0;
            var jumped = _holdingEngine.HasJumped || _inputEngine.HasJumped;
            PatternStatus = PatternRules.Count == 0
                ? "No pattern rules"
                : $"Animating {PatternRules.Count} rule(s) · tick {_holdingEngine.Tick}" +
                  (jumped ? " · jumped" : string.Empty);
            GraphRevision++;
        }
    }

    private ushort[] ReadHoldingTableForPatterns()
    {
        var count = HoldingRegisters.Count;
        if (IsRunning && count > 0)
        {
            return _host.DataStore.HoldingRegisters.ReadPoints(0, (ushort)count);
        }

        return HoldingRegisters.Select(r => r.Value).ToArray();
    }

    private ushort[] ReadInputTableForPatterns()
    {
        var count = InputRegisters.Count;
        if (IsRunning && count > 0)
        {
            return _host.DataStore.InputRegisters.ReadPoints(0, (ushort)count);
        }

        return InputRegisters.Select(r => r.Value).ToArray();
    }

    public void RebuildGraphOptions()
    {
        GraphOptions.Clear();
        _graphBuffers.Clear();
        var source = GraphFromHolding ? HoldingRegisters : InputRegisters;
        var prefix = GraphFromHolding ? "HR" : "IR";
        for (var i = 0; i < GraphCount; i++)
        {
            var addr = GraphStart + i;
            if (addr >= source.Count)
            {
                break;
            }

            var key = $"{prefix}{addr}";
            var option = new GraphSeriesOption(key, $"{prefix} {addr}", addr, GraphFromHolding)
            {
                IsSelected = true
            };
            GraphOptions.Add(option);
            _graphBuffers[key] = new SeriesRingBuffer(key, option.Title);
        }

        GraphRevision++;
    }

    private void SampleGraph()
    {
        foreach (var option in GraphOptions.Where(o => o.IsSelected))
        {
            if (!_graphBuffers.TryGetValue(option.Key, out var buffer))
            {
                continue;
            }

            var rows = option.IsHolding ? HoldingRegisters : InputRegisters;
            if (option.Address < 0 || option.Address >= rows.Count)
            {
                continue;
            }

            buffer.Add(rows[option.Address].Value);
        }
    }
}
