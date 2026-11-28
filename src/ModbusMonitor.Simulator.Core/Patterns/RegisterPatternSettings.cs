namespace ModbusMonitor.Simulator.Core.Patterns;

/// <summary>Parameters for register value patterns.</summary>
public sealed class RegisterPatternSettings
{
    public RegisterPatternKind Kind { get; set; } = RegisterPatternKind.Manual;

    public int StartAddress { get; set; }
    public int Count { get; set; } = 10;

    public double Min { get; set; }
    public double Max { get; set; } = 100;
    public double Step { get; set; } = 1;
    public double Mid { get; set; } = 50;
    public double Amplitude { get; set; } = 50;
    public double PeriodTicks { get; set; } = 40;
    public double SpatialPeriod { get; set; } = 20;
    public double PhaseDegrees { get; set; }
    public double DutyPercent { get; set; } = 50;
    public string AsciiText { get; set; } = "HELLO";
    public double Offset { get; set; }

    /// <summary>When Kind is TimedJump: pattern to run first.</summary>
    public RegisterPatternKind PrimaryKind { get; set; } = RegisterPatternKind.Sine;

    /// <summary>Ticks (animation steps) before the jump fires.</summary>
    public int JumpAfterTicks { get; set; } = 40;

    /// <summary>Pattern to switch to after the jump (ignored if JumpToConstant).</summary>
    public RegisterPatternKind JumpToKind { get; set; } = RegisterPatternKind.Constant;

    /// <summary>If true, after jump fill with JumpConstantValue instead of JumpToKind.</summary>
    public bool JumpToConstant { get; set; }

    public ushort JumpConstantValue { get; set; }

    /// <summary>If true, after jump keep running JumpToKind; if false, freeze at jump instant values.</summary>
    public bool ContinueAfterJump { get; set; } = true;

    public RegisterPatternSettings Clone() => new()
    {
        Kind = Kind,
        StartAddress = StartAddress,
        Count = Count,
        Min = Min,
        Max = Max,
        Step = Step,
        Mid = Mid,
        Amplitude = Amplitude,
        PeriodTicks = PeriodTicks,
        SpatialPeriod = SpatialPeriod,
        PhaseDegrees = PhaseDegrees,
        DutyPercent = DutyPercent,
        AsciiText = AsciiText,
        Offset = Offset,
        PrimaryKind = PrimaryKind,
        JumpAfterTicks = JumpAfterTicks,
        JumpToKind = JumpToKind,
        JumpToConstant = JumpToConstant,
        JumpConstantValue = JumpConstantValue,
        ContinueAfterJump = ContinueAfterJump
    };
}

public sealed class CoilPatternSettings
{
    public CoilPatternKind Kind { get; set; } = CoilPatternKind.Manual;
    public int StartAddress { get; set; }
    public int Count { get; set; } = 10;
    public bool ConstantValue { get; set; }
    public double DutyPercent { get; set; } = 50;
    public double PeriodTicks { get; set; } = 20;
    public double Mid { get; set; } = 0.5;
    public double Amplitude { get; set; } = 0.5;

    public CoilPatternKind PrimaryKind { get; set; } = CoilPatternKind.Pulse;
    public int JumpAfterTicks { get; set; } = 40;
    public CoilPatternKind JumpToKind { get; set; } = CoilPatternKind.Constant;
    public bool JumpToConstant { get; set; }
    public bool JumpConstantValue { get; set; }
    public bool ContinueAfterJump { get; set; } = true;

    public CoilPatternSettings Clone() => new()
    {
        Kind = Kind,
        StartAddress = StartAddress,
        Count = Count,
        ConstantValue = ConstantValue,
        DutyPercent = DutyPercent,
        PeriodTicks = PeriodTicks,
        Mid = Mid,
        Amplitude = Amplitude,
        PrimaryKind = PrimaryKind,
        JumpAfterTicks = JumpAfterTicks,
        JumpToKind = JumpToKind,
        JumpToConstant = JumpToConstant,
        JumpConstantValue = JumpConstantValue,
        ContinueAfterJump = ContinueAfterJump
    };
}
