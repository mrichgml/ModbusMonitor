using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class EnronDanielModeTests
{
    [TestMethod]
    public void WireQuantity_Doubles_For_Enron_Register_Reads()
    {
        var definition = new PollDefinition
        {
            Quantity = 5,
            AddressMode = RegisterAddressMode.EnronDaniel,
            Function = ModbusFunction.ReadHoldingRegisters
        };

        Assert.AreEqual((ushort)10, definition.WireQuantity);
        Assert.AreEqual(2, definition.RegisterStride);
        Assert.IsTrue(definition.Uses32BitRegisters);
    }

    [TestMethod]
    public void WireQuantity_Unchanged_For_Coils()
    {
        var definition = new PollDefinition
        {
            Quantity = 8,
            AddressMode = RegisterAddressMode.EnronDaniel,
            Function = ModbusFunction.ReadCoils
        };

        Assert.AreEqual((ushort)8, definition.WireQuantity);
        Assert.AreEqual(1, definition.RegisterStride);
        Assert.IsFalse(definition.Uses32BitRegisters);
    }

    [TestMethod]
    public void WireQuantity_Caps_At_125()
    {
        var definition = new PollDefinition
        {
            Quantity = 80,
            AddressMode = RegisterAddressMode.EnronDaniel,
            Function = ModbusFunction.ReadInputRegisters
        };

        Assert.AreEqual((ushort)125, definition.WireQuantity);
    }

    [TestMethod]
    public void Clone_Preserves_AddressMode()
    {
        var clone = new PollDefinition { AddressMode = RegisterAddressMode.EnronDaniel }.Clone();
        Assert.AreEqual(RegisterAddressMode.EnronDaniel, clone.AddressMode);
    }
}
