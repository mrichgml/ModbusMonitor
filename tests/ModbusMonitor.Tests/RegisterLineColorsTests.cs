using ModbusMonitor.Core.Display;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterLineColorsTests
{
    [TestMethod]
    public void IsSet_Treats_Blank_As_Default()
    {
        Assert.IsFalse(RegisterLineColors.IsSet(null));
        Assert.IsFalse(RegisterLineColors.IsSet(""));
        Assert.IsFalse(RegisterLineColors.IsSet("   "));
        Assert.IsTrue(RegisterLineColors.IsSet("#FFF3B0"));
    }

    [TestMethod]
    public void Presets_Are_Parseable_Hex_Colors()
    {
        Assert.IsTrue(RegisterLineColors.Presets.Count >= 6);
        foreach (var (name, hex) in RegisterLineColors.Presets)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(name));
            Assert.IsTrue(hex.StartsWith('#') && hex.Length == 7, name);
        }
    }
}
