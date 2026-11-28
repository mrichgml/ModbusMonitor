using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterFormatterTests
{
    [TestMethod]
    public void Formats_Unsigned_Signed_Hex()
    {
        ushort[] regs = [0xFFFF, 0x000A];
        Assert.AreEqual("65535", RegisterFormatter.Format(regs, 0, DisplayFormat.Unsigned16));
        Assert.AreEqual("-1", RegisterFormatter.Format(regs, 0, DisplayFormat.Signed16));
        Assert.AreEqual("000A", RegisterFormatter.Format(regs, 1, DisplayFormat.Hex16));
    }

    [TestMethod]
    public void Formats_Float32_BigEndian()
    {
        // 123456.0f => 0x47F12000 => registers 0x47F1, 0x2000
        ushort[] regs = [0x47F1, 0x2000];
        var text = RegisterFormatter.Format(regs, 0, DisplayFormat.Float32BigEndian);
        Assert.AreEqual("123456", text);
    }

    [TestMethod]
    public void Formats_Int32_BigEndian()
    {
        // 123456789 => 0x075BCD15
        ushort[] regs = [0x075B, 0xCD15];
        Assert.AreEqual("123456789", RegisterFormatter.Format(regs, 0, DisplayFormat.Int32BigEndian));
    }

    [TestMethod]
    public void Applies_Scale_And_Offset()
    {
        ushort[] regs = [100];
        var text = RegisterFormatter.Format(regs, 0, DisplayFormat.Unsigned16, scale: 0.1, offset: 5);
        Assert.AreEqual("15", text);
    }

    [TestMethod]
    public void Parses_Write_Values()
    {
        Assert.IsTrue(RegisterFormatter.TryParseWriteValue("42", DisplayFormat.Unsigned16, out var u16));
        CollectionAssert.AreEqual(new ushort[] { 42 }, u16);

        Assert.IsTrue(RegisterFormatter.TryParseWriteValue("123456.0", DisplayFormat.Float32BigEndian, out var f32));
        Assert.AreEqual(2, f32.Length);
        Assert.AreEqual(0x47F1, f32[0]);
        Assert.AreEqual(0x2000, f32[1]);
    }

    [TestMethod]
    public void RegistersRequired_Matches_Format_Width()
    {
        Assert.AreEqual(1, RegisterFormatter.RegistersRequired(DisplayFormat.Unsigned16));
        Assert.AreEqual(2, RegisterFormatter.RegistersRequired(DisplayFormat.Float32BigEndian));
        Assert.AreEqual(4, RegisterFormatter.RegistersRequired(DisplayFormat.Double64BigEndian));
    }

    [TestMethod]
    public void Abbreviate_Uses_Short_Labels()
    {
        Assert.AreEqual("U16", DisplayFormatNames.Abbreviate(DisplayFormat.Unsigned16));
        Assert.AreEqual("S16", DisplayFormatNames.Abbreviate(DisplayFormat.Signed16));
        Assert.AreEqual("F32 BE", DisplayFormatNames.Abbreviate(DisplayFormat.Float32BigEndian));
        Assert.AreEqual("Bool", DisplayFormatNames.Abbreviate(DisplayFormat.Boolean));
    }
}
