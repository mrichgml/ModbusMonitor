using NModbus;
using NModbus.Data;

namespace ModbusMonitor.Simulator.Core;

internal static class SlaveDataStoreFactory
{
    public static SlaveDataStore Create(SimulatorConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var store = new SlaveDataStore();

        var hrCount = Math.Max(0, config.HoldingRegisterCount);
        if (hrCount > 0)
        {
            var values = BuildUshortSeries(hrCount, config.InitialHoldingRegisters);
            store.HoldingRegisters.WritePoints(0, values);
        }

        BindAddressBounds(store.HoldingRegisters, hrCount);

        var irCount = Math.Max(0, config.InputRegisterCount);
        if (irCount > 0)
        {
            var values = BuildUshortSeries(irCount, config.InitialInputRegisters);
            store.InputRegisters.WritePoints(0, values);
        }

        BindAddressBounds(store.InputRegisters, irCount);

        var coilCount = Math.Max(0, config.CoilCount);
        if (coilCount > 0)
        {
            var values = BuildBoolSeries(coilCount, config.InitialCoils);
            store.CoilDiscretes.WritePoints(0, values);
        }

        BindAddressBounds(store.CoilDiscretes, coilCount);

        var diCount = Math.Max(0, config.DiscreteInputCount);
        if (diCount > 0)
        {
            var values = BuildBoolSeries(diCount, config.InitialDiscreteInputs);
            store.CoilInputs.WritePoints(0, values);
        }

        BindAddressBounds(store.CoilInputs, diCount);

        return store;
    }

    /// <summary>
    /// NModbus <see cref="PointSource{T}"/> allocates the full 0–65535 map and returns zeros
    /// past the configured size. Hook BeforeRead/BeforeWrite so out-of-range requests become
    /// illegal-data-address exception responses.
    /// </summary>
    private static void BindAddressBounds<T>(PointSource<T> source, int configuredSize)
        where T : struct
    {
        source.BeforeRead += (_, e) => EnsureInRange(e.StartAddress, e.NumberOfPoints, configuredSize);
        source.BeforeWrite += (_, e) => EnsureInRange(e.StartAddress, (ushort)e.Points.Length, configuredSize);
    }

    private static void EnsureInRange(ushort startAddress, ushort numberOfPoints, int configuredSize)
    {
        if (numberOfPoints == 0)
        {
            return;
        }

        if (configuredSize <= 0 ||
            startAddress >= configuredSize ||
            (int)startAddress + numberOfPoints > configuredSize)
        {
            throw new InvalidModbusRequestException(SlaveExceptionCodes.IllegalDataAddress);
        }
    }

    private static ushort[] BuildUshortSeries(int count, ushort[]? seed)
    {
        var result = new ushort[count];
        if (seed is not null)
        {
            var copy = Math.Min(count, seed.Length);
            Array.Copy(seed, result, copy);
        }

        return result;
    }

    private static bool[] BuildBoolSeries(int count, bool[]? seed)
    {
        var result = new bool[count];
        if (seed is not null)
        {
            var copy = Math.Min(count, seed.Length);
            Array.Copy(seed, result, copy);
        }

        return result;
    }
}
