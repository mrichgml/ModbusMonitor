namespace ModbusMonitor.Simulator.Core.Patterns;

/// <summary>How simulated register values are generated or animated.</summary>
public enum RegisterPatternKind
{
    Manual = 0,
    Constant = 1,
    Random = 2,
    Increment = 3,
    Decrement = 4,
    Ramp = 5,
    Sine = 6,
    Sawtooth = 7,
    Triangle = 8,
    Square = 9,
    Ascii = 10,
    AddressMirror = 11,
    BitWalk = 12,
    RandomWalk = 13,
    Float32Sine = 14,

    /// <summary>
    /// Run <see cref="RegisterPatternSettings.PrimaryKind"/> until
    /// <see cref="RegisterPatternSettings.JumpAfterTicks"/>, then switch to
    /// <see cref="RegisterPatternSettings.JumpToKind"/> (or a constant jump value).
    /// </summary>
    TimedJump = 15
}

public enum CoilPatternKind
{
    Manual = 0,
    Constant = 1,
    Random = 2,
    Toggle = 3,
    WalkingOne = 4,
    Pulse = 5,
    SineThreshold = 6,
    TimedJump = 7
}
