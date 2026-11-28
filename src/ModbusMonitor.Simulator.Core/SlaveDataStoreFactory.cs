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

        var irCount = Math.Max(0, config.InputRegisterCount);
        if (irCount > 0)
        {
            var values = BuildUshortSeries(irCount, config.InitialInputRegisters);
            store.InputRegisters.WritePoints(0, values);
        }

        var coilCount = Math.Max(0, config.CoilCount);
        if (coilCount > 0)
        {
            var values = BuildBoolSeries(coilCount, config.InitialCoils);
            store.CoilDiscretes.WritePoints(0, values);
        }

        var diCount = Math.Max(0, config.DiscreteInputCount);
        if (diCount > 0)
        {
            var values = BuildBoolSeries(diCount, config.InitialDiscreteInputs);
            store.CoilInputs.WritePoints(0, values);
        }

        return store;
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