using System.IO.Ports;
using ModbusMonitor.Simulator.Core.Patterns;

namespace ModbusMonitor.Simulator.Core;

/// <summary>
/// Serializable Modbus slave simulator configuration.
/// </summary>
public sealed class SimulatorConfig
{
    public SimulatorTransport Transport { get; set; } = SimulatorTransport.Tcp;

    /// <summary>IPv4/IPv6 address or host name to bind (TCP/UDP). Use 0.0.0.0 to listen on all interfaces.</summary>
    public string ListenAddress { get; set; } = "0.0.0.0";

    /// <summary>TCP/UDP port. Use 0 to pick an ephemeral port (TCP).</summary>
    public int Port { get; set; } = 502;

    public byte UnitId { get; set; } = 1;

    public int HoldingRegisterCount { get; set; } = 100;
    public int InputRegisterCount { get; set; } = 100;
    public int CoilCount { get; set; } = 100;
    public int DiscreteInputCount { get; set; } = 100;

    public ushort[]? InitialHoldingRegisters { get; set; }
    public ushort[]? InitialInputRegisters { get; set; }
    public bool[]? InitialCoils { get; set; }
    public bool[]? InitialDiscreteInputs { get; set; }

    public string? SerialPortName { get; set; } = "COM1";
    public int BaudRate { get; set; } = 9600;
    public Parity SerialParity { get; set; } = Parity.None;
    public int DataBits { get; set; } = 8;
    public StopBits SerialStopBits { get; set; } = StopBits.One;

    /// <summary>Milliseconds between pattern animation ticks.</summary>
    public int PatternTickMs { get; set; } = 500;

    public bool AnimateHoldingRegisters { get; set; } = true;
    public bool AnimateInputRegisters { get; set; }
    public bool AnimateCoils { get; set; }
    public bool AnimateDiscreteInputs { get; set; }

    /// <summary>Legacy single holding pattern — migrated into <see cref="HoldingPatterns"/> on load.</summary>
    public RegisterPatternSettings HoldingPattern { get; set; } = new()
    {
        Kind = RegisterPatternKind.Manual,
        Count = 10,
        Mid = 20000,
        Amplitude = 15000,
        PeriodTicks = 40
    };

    /// <summary>Legacy single input pattern — migrated into <see cref="InputPatterns"/> on load.</summary>
    public RegisterPatternSettings InputPattern { get; set; } = new() { Kind = RegisterPatternKind.Manual, Count = 10 };

    /// <summary>Independent holding-register pattern rules (per address / range).</summary>
    public List<RegisterPatternSettings> HoldingPatterns { get; set; } = [];

    /// <summary>Independent input-register pattern rules (per address / range).</summary>
    public List<RegisterPatternSettings> InputPatterns { get; set; } = [];

    public CoilPatternSettings CoilPattern { get; set; } = new() { Kind = CoilPatternKind.Manual, Count = 10 };
    public CoilPatternSettings DiscretePattern { get; set; } = new() { Kind = CoilPatternKind.Manual, Count = 10 };

    /// <summary>
    /// Ensures list-based patterns are populated when only legacy single patterns exist.
    /// </summary>
    public void NormalizePatternLists()
    {
        if (HoldingPatterns.Count == 0 && HoldingPattern.Kind != RegisterPatternKind.Manual)
        {
            HoldingPatterns.Add(HoldingPattern.Clone());
        }

        if (InputPatterns.Count == 0 && InputPattern.Kind != RegisterPatternKind.Manual)
        {
            InputPatterns.Add(InputPattern.Clone());
        }
    }

    public SimulatorConfig Clone() => new()
    {
        Transport = Transport,
        ListenAddress = ListenAddress,
        Port = Port,
        UnitId = UnitId,
        HoldingRegisterCount = HoldingRegisterCount,
        InputRegisterCount = InputRegisterCount,
        CoilCount = CoilCount,
        DiscreteInputCount = DiscreteInputCount,
        InitialHoldingRegisters = InitialHoldingRegisters is null ? null : (ushort[])InitialHoldingRegisters.Clone(),
        InitialInputRegisters = InitialInputRegisters is null ? null : (ushort[])InitialInputRegisters.Clone(),
        InitialCoils = InitialCoils is null ? null : (bool[])InitialCoils.Clone(),
        InitialDiscreteInputs = InitialDiscreteInputs is null ? null : (bool[])InitialDiscreteInputs.Clone(),
        SerialPortName = SerialPortName,
        BaudRate = BaudRate,
        SerialParity = SerialParity,
        DataBits = DataBits,
        SerialStopBits = SerialStopBits,
        PatternTickMs = PatternTickMs,
        AnimateHoldingRegisters = AnimateHoldingRegisters,
        AnimateInputRegisters = AnimateInputRegisters,
        AnimateCoils = AnimateCoils,
        AnimateDiscreteInputs = AnimateDiscreteInputs,
        HoldingPattern = HoldingPattern.Clone(),
        InputPattern = InputPattern.Clone(),
        HoldingPatterns = HoldingPatterns.Select(p => p.Clone()).ToList(),
        InputPatterns = InputPatterns.Select(p => p.Clone()).ToList(),
        CoilPattern = CoilPattern.Clone(),
        DiscretePattern = DiscretePattern.Clone()
    };
}