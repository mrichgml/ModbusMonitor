using ModbusMonitor.Simulator.Core.Patterns;

namespace ModbusMonitor.App.Simulator.ViewModels;

/// <summary>One independent simulator pattern rule (holding or input registers).</summary>
public sealed class PatternRuleViewModel : SimulatorViewModelBase
{
    private bool _isHolding = true;
    private RegisterPatternKind _kind = RegisterPatternKind.Increment;
    private int _startAddress;
    private int _count = 1;
    private decimal _min;
    private decimal _max = 100;
    private decimal _step = 1;
    private decimal _mid = 20000;
    private decimal _amplitude = 15000;
    private decimal _period = 40;
    private decimal _spatial;
    private decimal _phase;
    private decimal _duty = 50;
    private string _ascii = "HELLO";
    private decimal _offset;
    private RegisterPatternKind _primaryKind = RegisterPatternKind.Sine;
    private int _jumpAfterTicks = 40;
    private RegisterPatternKind _jumpToKind = RegisterPatternKind.Sawtooth;
    private bool _jumpToConstant;
    private decimal _jumpConstant;
    private bool _continueAfterJump = true;

    public bool IsHolding
    {
        get => _isHolding;
        set
        {
            if (SetProperty(ref _isHolding, value))
            {
                OnPropertyChanged(nameof(TableLabel));
                OnPropertyChanged(nameof(DisplayTitle));
            }
        }
    }

    public string TableLabel => IsHolding ? "HR" : "IR";

    public RegisterPatternKind Kind
    {
        get => _kind;
        set
        {
            if (SetProperty(ref _kind, value))
            {
                OnPropertyChanged(nameof(DisplayTitle));
                OnPropertyChanged(nameof(ShowWaveParams));
                OnPropertyChanged(nameof(ShowRangeParams));
                OnPropertyChanged(nameof(ShowAsciiParams));
                OnPropertyChanged(nameof(ShowJumpParams));
            }
        }
    }

    public int StartAddress
    {
        get => _startAddress;
        set
        {
            if (SetProperty(ref _startAddress, Math.Max(0, value)))
            {
                OnPropertyChanged(nameof(DisplayTitle));
            }
        }
    }

    public int Count
    {
        get => _count;
        set
        {
            if (SetProperty(ref _count, Math.Max(1, value)))
            {
                OnPropertyChanged(nameof(DisplayTitle));
            }
        }
    }

    public decimal Min
    {
        get => _min;
        set => SetProperty(ref _min, value);
    }

    public decimal Max
    {
        get => _max;
        set => SetProperty(ref _max, value);
    }

    public decimal Step
    {
        get => _step;
        set => SetProperty(ref _step, value);
    }

    public decimal Mid
    {
        get => _mid;
        set => SetProperty(ref _mid, value);
    }

    public decimal Amplitude
    {
        get => _amplitude;
        set => SetProperty(ref _amplitude, value);
    }

    public decimal Period
    {
        get => _period;
        set => SetProperty(ref _period, value);
    }

    public decimal Spatial
    {
        get => _spatial;
        set => SetProperty(ref _spatial, value);
    }

    public decimal Phase
    {
        get => _phase;
        set => SetProperty(ref _phase, value);
    }

    public decimal Duty
    {
        get => _duty;
        set => SetProperty(ref _duty, value);
    }

    public string Ascii
    {
        get => _ascii;
        set => SetProperty(ref _ascii, value);
    }

    public decimal Offset
    {
        get => _offset;
        set => SetProperty(ref _offset, value);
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

    public string DisplayTitle
    {
        get
        {
            var range = Count <= 1
                ? $"{StartAddress}"
                : $"{StartAddress}–{StartAddress + Count - 1}";
            return $"{TableLabel} {range} · {Kind}";
        }
    }

    public bool ShowWaveParams =>
        Kind is RegisterPatternKind.Sine or RegisterPatternKind.Sawtooth
            or RegisterPatternKind.Triangle or RegisterPatternKind.Square
            or RegisterPatternKind.Float32Sine
            or RegisterPatternKind.TimedJump;

    public bool ShowRangeParams =>
        Kind is RegisterPatternKind.Random or RegisterPatternKind.Increment
            or RegisterPatternKind.Decrement or RegisterPatternKind.Ramp
            or RegisterPatternKind.RandomWalk or RegisterPatternKind.Constant
            or RegisterPatternKind.TimedJump;

    public bool ShowAsciiParams => Kind == RegisterPatternKind.Ascii;
    public bool ShowJumpParams => Kind == RegisterPatternKind.TimedJump;

    public RegisterPatternSettings ToSettings() => new()
    {
        Kind = Kind,
        StartAddress = StartAddress,
        Count = Count,
        Min = (double)Min,
        Max = (double)Max,
        Step = (double)Step,
        Mid = (double)Mid,
        Amplitude = (double)Amplitude,
        PeriodTicks = (double)Period,
        SpatialPeriod = (double)Spatial,
        PhaseDegrees = (double)Phase,
        DutyPercent = (double)Duty,
        AsciiText = Ascii,
        Offset = (double)Offset,
        PrimaryKind = PrimaryKind,
        JumpAfterTicks = JumpAfterTicks,
        JumpToKind = JumpToKind,
        JumpToConstant = JumpToConstant,
        JumpConstantValue = (ushort)Math.Clamp((int)JumpConstant, 0, 65535),
        ContinueAfterJump = ContinueAfterJump
    };

    public static PatternRuleViewModel FromSettings(RegisterPatternSettings s, bool isHolding) => new()
    {
        IsHolding = isHolding,
        Kind = s.Kind == RegisterPatternKind.Manual ? RegisterPatternKind.Increment : s.Kind,
        StartAddress = s.StartAddress,
        Count = Math.Max(1, s.Count),
        Min = (decimal)s.Min,
        Max = (decimal)s.Max,
        Step = (decimal)s.Step,
        Mid = (decimal)s.Mid,
        Amplitude = (decimal)s.Amplitude,
        Period = (decimal)s.PeriodTicks,
        Spatial = (decimal)s.SpatialPeriod,
        Phase = (decimal)s.PhaseDegrees,
        Duty = (decimal)s.DutyPercent,
        Ascii = s.AsciiText,
        Offset = (decimal)s.Offset,
        PrimaryKind = s.PrimaryKind,
        JumpAfterTicks = s.JumpAfterTicks,
        JumpToKind = s.JumpToKind,
        JumpToConstant = s.JumpToConstant,
        JumpConstant = s.JumpConstantValue,
        ContinueAfterJump = s.ContinueAfterJump
    };

    public static PatternRuleViewModel CreateDefault(bool isHolding, int address) => new()
    {
        IsHolding = isHolding,
        Kind = RegisterPatternKind.Increment,
        StartAddress = address,
        Count = 1,
        Min = 0,
        Max = 100,
        Step = 1
    };
}
