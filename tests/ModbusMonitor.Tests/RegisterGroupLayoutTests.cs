using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterGroupLayoutTests
{
    [TestMethod]
    public void Double_Occupies_Four_Cells_And_Hides_The_Rest()
    {
        var formats = new DisplayFormat[]
        {
            DisplayFormat.Double64BigEndian,
            DisplayFormat.Unsigned16,
            DisplayFormat.Unsigned16,
            DisplayFormat.Unsigned16,
            DisplayFormat.Unsigned16
        };

        var spans = RegisterGroupLayout.Build(formats, registerStride: 1);
        Assert.AreEqual(2, spans.Count);
        Assert.AreEqual(0, spans[0].HeadIndex);
        Assert.AreEqual(4, spans[0].CellCount);
        Assert.AreEqual(4, spans[1].HeadIndex);
        Assert.AreEqual(1, spans[1].CellCount);
        Assert.AreEqual(0, RegisterGroupLayout.HeadIndex(formats, 2, 1));
        Assert.AreEqual(0, RegisterGroupLayout.HeadIndex(formats, 3, 1));
        Assert.AreEqual(4, RegisterGroupLayout.HeadIndex(formats, 4, 1));
    }

    [TestMethod]
    public void Float32_Occupies_Two_Cells()
    {
        var formats = new[]
        {
            DisplayFormat.Float32BigEndian,
            DisplayFormat.Unsigned16,
            DisplayFormat.Hex16
        };

        var spans = RegisterGroupLayout.Build(formats, registerStride: 1);
        Assert.AreEqual(2, spans.Count);
        Assert.AreEqual(2, spans[0].CellCount);
        Assert.AreEqual(2, spans[1].HeadIndex);
    }

    [TestMethod]
    public void Enron_Stride_Makes_Float_One_Cell_And_Double_Two()
    {
        Assert.AreEqual(1, RegisterGroupLayout.CellCountFor(DisplayFormat.Float32BigEndian, 2));
        Assert.AreEqual(2, RegisterGroupLayout.CellCountFor(DisplayFormat.Double64BigEndian, 2));
        Assert.AreEqual(4, RegisterGroupLayout.CellCountFor(DisplayFormat.Double64LittleEndian, 1));
    }

    [TestMethod]
    public void Apply_Shows_Double_On_The_Head_Only()
    {
        var cells = Enumerable.Range(0, 5).Select(i => new RegisterCell
        {
            Index = i,
            Address = (ushort)i,
            Format = i == 0 ? DisplayFormat.Double64BigEndian : DisplayFormat.Unsigned16,
            RawValue = (ushort)(i + 1)
        }).ToList();

        ushort[] wire = [0x3FF0, 0x0000, 0x0000, 0x0000, 9];
        RegisterGroupDisplay.Apply(cells, wire, registerStride: 1, [], [], DateTimeOffset.UnixEpoch);

        Assert.AreEqual("1", cells[0].DisplayValue);
        Assert.IsFalse(cells[0].IsGroupContinuation);
        Assert.IsTrue(cells[1].IsGroupContinuation);
        Assert.IsTrue(cells[2].IsGroupContinuation);
        Assert.IsTrue(cells[3].IsGroupContinuation);
        Assert.AreEqual(string.Empty, cells[1].DisplayValue);
        Assert.AreEqual(string.Empty, cells[3].FormattedValue);
        Assert.IsFalse(cells[4].IsGroupContinuation);
        Assert.AreEqual("9", cells[4].DisplayValue);
    }

    [TestMethod]
    public void Incomplete_Double_Does_Not_Swallow_The_Following_Cell()
    {
        var formats = new[] { DisplayFormat.Unsigned16, DisplayFormat.Double64BigEndian };
        var spans = RegisterGroupLayout.Build(formats, 1);
        Assert.AreEqual(2, spans.Count);
        Assert.AreEqual(1, spans[1].CellCount);
    }
}
