using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Simulator.Core.Patterns;

namespace ModbusMonitor.Simulator.ViewModels;

public sealed partial class MainViewModel
{
    private readonly RegisterPatternEngine _holdingEngine = new();
    private readonly RegisterPatternEngine _inputEngine = new();
    private readonly Dictionary<string, SeriesRingBuffer> _graphBuffers = new();
    private int _graphRevision;

    public Array PatternKinds { get; } = Enum.GetValues(typeof(RegisterPatternKind));
    public Array JumpPatternKinds { get; } = Enum.GetValues(typeof(RegisterPatternKind))
        .Cast<RegisterPatternKind>()
        .Where(k => k != RegisterPatternKind.TimedJump && k != RegisterPatternKind.Manual)
        .ToArray();

    public ObservableCollection<GraphSeriesOption> GraphOptions { get; } = [];
    public IReadOnlyList<SeriesRingBuffer> GraphSeries => _graphBuffers.Values.ToList();

    private RegisterPatternKind _patternKind = RegisterPatternKind.Sine;
    private int _patternStart;
    private int _patternCount = 10;
    private decimal _patternMin;
    private decimal _patternMax = 100;
    private decimal _patternStep = 1;
    private decimal _patternMid = 20000;
    private decimal _patternAmplitude = 15000;
    private decimal _patternPeriod = 40;
    private decimal _patternSpatial = 20;
    private decimal _patternPhase;
    private decimal _patternDuty = 50;
    private string _patternAscii = "HELLO";
    private decimal _patternOffset;
    private RegisterPatternKind _primaryKind = RegisterPatternKind.Sine;
    private int _jumpAfterTicks = 40;
    private RegisterPatternKind _jumpToKind = RegisterPatternKind.Sawtooth;
    private bool _jumpToConstant;
    private decimal _jumpConstant;
    private bool _continueAfterJump = true;
    private int _patternTickMs = 500;
    private bool _animateHolding = true;
    private bool _animateInput;
    private bool _patternRunning;
    private string _patternStatus = "Pattern idle";
    private int _graphStart;
    private int _graphCount = 4;
    private bool _graphFromHolding = true;

    public RegisterPatternKind PatternKind
    {
        get => _patternKind;
        set
        {
            if (SetProperty(ref _patternKind, value))
            {
                OnPropertyChanged(nameof(ShowWaveParams));
                OnPropertyChanged(nameof(ShowRangeParams));
                OnPropertyChanged(nameof(ShowAsciiParams));
                OnPropertyChanged(nameof(ShowJumpParams));
            }
        }
    }

    public int PatternStart
    {
        get => _patternStart;
        set => SetProperty(ref _patternStart, Math.Max(0, value));
    }

    public int PatternCount
    {
        get => _patternCount;
        set => SetProperty(ref _patternCount, Math.Max(1, value));
    }

    public decimal PatternMin
    {
        get => _patternMin;
        set => SetProperty(ref _patternMin, value);
    }

    public decimal PatternMax
    {
        get => _patternMax;
        set => SetProperty(ref _patternMax, value);
    }

    public decimal PatternStep
    {
        get => _patternStep;
        set => SetProperty(ref _patternStep, value);
    }

    public decimal PatternMid
    {
        get => _patternMid;
        set => SetProperty(ref _patternMid, value);
    }

    public decimal PatternAmplitude
    {
        get => _patternAmplitude;
        set => SetProperty(ref _patternAmplitude, value);
    }

    public decimal PatternPeriod
    {
        get => _patternPeriod;
        set => SetProperty(ref _patternPeriod, value);
    }

    public decimal PatternSpatial
    {
        get => _patternSpatial;
        set => SetProperty(ref _patternSpatial, value);
    }

    public decimal PatternPhase
    {
        get => _patternPhase;
        set => SetProperty(ref _patternPhase, value);
    }

    public decimal PatternDuty
    {
        get => _patternDuty;
        set => SetProperty(ref _patternDuty, value);
    }

    public string PatternAscii
    {
        get => _patternAscii;
        set => SetProperty(ref _patternAscii, value);
    }

    public decimal PatternOffset
    {
        get => _patternOffset;
        set => SetProperty(ref _patternOffset, value);
    }

    public RegisterPatternKind PrimaryKind
    {
        get => _primaryKind;
        set => SetProperty(ref _primaryKind, value);
    }

    public int JumpAfterTicks
    {
        get => _jumpAfterTicks;
        set => SetProperty(ref _jumpAfterTicks, Math.Max(1, value));
    }

    public RegisterPatternKind JumpToKind
    {
        get => _jumpToKind;
        set => SetProperty(ref _jumpToKind, value);
    }

    public bool JumpToConstant
    {
        get => _jumpToConstant;
        set => SetProperty(ref _jumpToConstant, value);
    }

    public decimal JumpConstant
    {
        get => _jumpConstant;
        set => SetProperty(ref _jumpConstant, value);
    }

    public bool ContinueAfterJump
    {
        get => _continueAfterJump;
        set => SetProperty(ref _continueAfterJump, value);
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

    public bool ShowWaveParams =>
        PatternKind is RegisterPatternKind.Sine or RegisterPatternKind.Sawtooth
            or RegisterPatternKind.Triangle or RegisterPatternKind.Square
            or RegisterPatternKind.Float32Sine
            or RegisterPatternKind.TimedJump;

    public bool ShowRangeParams =>
        PatternKind is RegisterPatternKind.Random or RegisterPatternKind.Increment
            or RegisterPatternKind.Decrement or RegisterPatternKind.Ramp
            or RegisterPatternKind.RandomWalk or RegisterPatternKind.Constant
            or RegisterPatternKind.TimedJump;

    public bool ShowAsciiParams => PatternKind == RegisterPatternKind.Ascii;
    public bool ShowJumpParams => PatternKind == RegisterPatternKind.TimedJump;

    public ICommand ApplyPatternOnceCommand { get; private set; } = null!;
    public ICommand ResetPatternCommand { get; private set; } = null!;
    public ICommand RebuildGraphSeriesCommand { get; private set; } = null!;
    public ICommand ClearGraphCommand { get; private set; } = null!;

    private void InitPatternCommands()
    {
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
    }

    private RegisterPatternSettings BuildPatternSettings() => new()
    {
        Kind = PatternKind,
        StartAddress = PatternStart,
        Count = PatternCount,
        Min = (double)PatternMin,
        Max = (double)PatternMax,
        Step = (double)PatternStep,
        Mid = (double)PatternMid,
        Amplitude = (double)PatternAmplitude,
        PeriodTicks = (double)PatternPeriod,
        SpatialPeriod = (double)PatternSpatial,
        PhaseDegrees = (double)PatternPhase,
        DutyPercent = (double)PatternDuty,
        AsciiText = PatternAscii,
        Offset = (double)PatternOffset,
        PrimaryKind = PrimaryKind,
        JumpAfterTicks = JumpAfterTicks,
        JumpToKind = JumpToKind,
        JumpToConstant = JumpToConstant,
        JumpConstantValue = (ushort)Math.Clamp((int)JumpConstant, 0, 65535),
        ContinueAfterJump = ContinueAfterJump
    };

    private void ApplyPatternSettingsToConfig(Core.SimulatorConfig config)
    {
        config.PatternTickMs = PatternTickMs;
        config.AnimateHoldingRegisters = AnimateHolding;
        config.AnimateInputRegisters = AnimateInput;
        config.HoldingPattern = BuildPatternSettings();
        config.InputPattern = BuildPatternSettings();
    }

    private void LoadPatternSettingsFromConfig(Core.SimulatorConfig config)
    {
        PatternTickMs = config.PatternTickMs;
        AnimateHolding = config.AnimateHoldingRegisters;
        AnimateInput = config.AnimateInputRegisters;
        var p = config.HoldingPattern;
        PatternKind = p.Kind;
        PatternStart = p.StartAddress;
        PatternCount = Math.Max(1, p.Count);
        PatternMin = (decimal)p.Min;
        PatternMax = (decimal)p.Max;
        PatternStep = (decimal)p.Step;
        PatternMid = (decimal)p.Mid;
        PatternAmplitude = (decimal)p.Amplitude;
        PatternPeriod = (decimal)p.PeriodTicks;
        PatternSpatial = (decimal)p.SpatialPeriod;
        PatternPhase = (decimal)p.PhaseDegrees;
        PatternDuty = (decimal)p.DutyPercent;
        PatternAscii = p.AsciiText;
        PatternOffset = (decimal)p.Offset;
        PrimaryKind = p.PrimaryKind;
        JumpAfterTicks = p.JumpAfterTicks;
        JumpToKind = p.JumpToKind;
        JumpToConstant = p.JumpToConstant;
        JumpConstant = p.JumpConstantValue;
        ContinueAfterJump = p.ContinueAfterJump;
    }

    private void ApplyPatternOnce()
    {
        var settings = BuildPatternSettings();
        if (AnimateHolding || !IsRunning)
        {
            var table = ReadHoldingTableForPatterns();
            _holdingEngine.ApplyRegisters(table, settings, advanceTick: true);
            for (var i = 0; i < table.Length && i < HoldingRegisters.Count; i++)
            {
                HoldingRegisters[i].Value = table[i];
            }

            if (IsRunning)
            {
                _host.DataStore.HoldingRegisters.WritePoints(0, table);
            }
        }

        if (AnimateInput)
        {
            var table = ReadInputTableForPatterns();
            _inputEngine.ApplyRegisters(table, settings, advanceTick: true);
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
        PatternStatus = $"Tick {_holdingEngine.Tick}" +
                        (_holdingEngine.HasJumped ? " (jumped)" : string.Empty);
    }

    private void TickPatterns()
    {
        if (PatternKind == RegisterPatternKind.Manual)
        {
            SampleGraph();
            return;
        }

        var settings = BuildPatternSettings();
        if (AnimateHolding && HoldingRegisters.Count > 0)
        {
            var table = ReadHoldingTableForPatterns();
            _holdingEngine.ApplyRegisters(table, settings, advanceTick: true);
            for (var i = 0; i < table.Length && i < HoldingRegisters.Count; i++)
            {
                HoldingRegisters[i].Value = table[i];
            }

            if (IsRunning)
            {
                _host.DataStore.HoldingRegisters.WritePoints(0, table);
            }
        }

        if (AnimateInput && InputRegisters.Count > 0)
        {
            var table = ReadInputTableForPatterns();
            _inputEngine.ApplyRegisters(table, settings, advanceTick: true);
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
        PatternRunning = true;
        PatternStatus = $"Animating tick {_holdingEngine.Tick}" +
                        (_holdingEngine.HasJumped ? " · jumped" : string.Empty);
        GraphRevision++;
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
