using ModbusMonitor.Core.Display;
using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Models;

/// <summary>
/// Read/write definition for a single MDI poll window.
/// </summary>
public sealed class PollDefinition
{
    public byte SlaveId { get; set; } = 1;

    /// <summary>Protocol/message address (base 0).</summary>
    public ushort Address { get; set; }

    public ushort Quantity { get; set; } = 10;

    public ModbusFunction Function { get; set; } = ModbusFunction.ReadHoldingRegisters;

    /// <summary>Scan rate in milliseconds (0 = as fast as possible).</summary>
    public int ScanRateMs { get; set; } = 500;

    public bool PollingEnabled { get; set; } = true;

    public bool DisableOnError { get; set; }

    public bool UsePlcAddresses { get; set; }

    public DisplayFormat DefaultDisplayFormat { get; set; } = DisplayFormat.Unsigned16;

    /// <summary>
    /// How many Addr/Name/Value/Format column groups to show side by side (1–8).
    /// </summary>
    public int DisplayColumns { get; set; } = 3;

    public List<ValueNameEntry> ValueNames { get; set; } = [];

    public List<ConditionalColorRule> ColorRules { get; set; } = [];

    public PollDefinition Clone() => new()
    {
        SlaveId = SlaveId,
        Address = Address,
        Quantity = Quantity,
        Function = Function,
        ScanRateMs = ScanRateMs,
        PollingEnabled = PollingEnabled,
        DisableOnError = DisableOnError,
        UsePlcAddresses = UsePlcAddresses,
        DefaultDisplayFormat = DefaultDisplayFormat,
        DisplayColumns = DisplayColumns,
        ValueNames = ValueNames.Select(v => new ValueNameEntry { Value = v.Value, Name = v.Name }).ToList(),
        ColorRules = ColorRules.Select(r => new ConditionalColorRule
        {
            Min = r.Min,
            Max = r.Max,
            Foreground = r.Foreground
        }).ToList()
    };

    public bool IsCoilOrDiscrete =>
        Function is ModbusFunction.ReadCoils or ModbusFunction.ReadDiscreteInputs
            or ModbusFunction.WriteSingleCoil or ModbusFunction.WriteMultipleCoils;

    public bool IsReadFunction =>
        Function is ModbusFunction.ReadCoils or ModbusFunction.ReadDiscreteInputs
            or ModbusFunction.ReadHoldingRegisters or ModbusFunction.ReadInputRegisters;
}
