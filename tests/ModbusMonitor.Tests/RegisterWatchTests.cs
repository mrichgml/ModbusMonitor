using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterWatchTests
{
    [TestMethod]
    public void Matches_Displayed_Text_Ignoring_Case()
    {
        var cell = Cell("Off", "0", "off");
        Assert.IsTrue(RegisterWatch.Matches(cell));
    }

    [TestMethod]
    public void Matches_Formatted_Number_When_Display_Is_A_Name()
    {
        var cell = Cell("Running", "1", "1");
        Assert.IsTrue(RegisterWatch.Matches(cell));
    }

    [TestMethod]
    public void Matches_Equivalent_Float_Text()
    {
        var cell = Cell("1.5", "1.5", "1.50");
        cell.Format = DisplayFormat.Float32BigEndian;
        Assert.IsTrue(RegisterWatch.Matches(cell));
    }

    [TestMethod]
    public void Matches_Hex_With_Or_Without_Leading_Zeros()
    {
        var cell = Cell("002A", "002A", "2A");
        cell.Format = DisplayFormat.Hex16;
        Assert.IsTrue(RegisterWatch.Matches(cell));
    }

    [TestMethod]
    public void Matches_Coil_Words_True_And_One()
    {
        var cell = Cell("1", "1", "true");
        cell.Format = DisplayFormat.Boolean;
        Assert.IsTrue(RegisterWatch.Matches(cell));
    }

    [TestMethod]
    public void Misses_Different_Value_Empty_Watch_Placeholder_And_Continuation()
    {
        Assert.IsFalse(RegisterWatch.Matches(Cell("7", "7", "8")));
        Assert.IsFalse(RegisterWatch.Matches(Cell("7", "7", "")));
        Assert.IsFalse(RegisterWatch.Matches(Cell("—", "—", "7")));

        var continuation = Cell("", "—", "7");
        continuation.IsGroupContinuation = true;
        Assert.IsFalse(RegisterWatch.Matches(continuation));
    }

    [TestMethod]
    public void Find_Returns_Only_Matching_Heads()
    {
        var head = Cell("42", "42", "42");
        head.Name = "Debug";
        var other = Cell("1", "1", "99");

        var hits = RegisterWatch.Find([head, other]);
        Assert.AreEqual(1, hits.Count);
        Assert.AreEqual((ushort)0, hits[0].Address);
        Assert.AreEqual("Debug", hits[0].Name);
        Assert.AreEqual("42", hits[0].DisplayValue);
    }

    private static RegisterCell Cell(string display, string formatted, string watch) => new()
    {
        DisplayValue = display,
        FormattedValue = formatted,
        WatchValue = watch,
        Format = DisplayFormat.Unsigned16
    };
}
