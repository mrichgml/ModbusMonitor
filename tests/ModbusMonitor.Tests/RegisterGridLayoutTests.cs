using ModbusMonitor.Core.Formatting;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterGridLayoutTests
{
    [TestMethod]
    public void RowCount_CeilDivisions()
    {
        Assert.AreEqual(10, RegisterGridLayout.RowCount(10, 1));
        Assert.AreEqual(5, RegisterGridLayout.RowCount(10, 2));
        Assert.AreEqual(4, RegisterGridLayout.RowCount(10, 3));
        Assert.AreEqual(0, RegisterGridLayout.RowCount(0, 3));
    }

    [TestMethod]
    public void CellIndex_Is_ColumnMajor()
    {
        // 10 registers, 3 columns => 4 rows
        // col0: 0,1,2,3  col1: 4,5,6,7  col2: 8,9,(empty),(empty)
        Assert.AreEqual(0, RegisterGridLayout.CellIndex(0, 0, 10, 3));
        Assert.AreEqual(3, RegisterGridLayout.CellIndex(3, 0, 10, 3));
        Assert.AreEqual(4, RegisterGridLayout.CellIndex(0, 1, 10, 3));
        Assert.AreEqual(9, RegisterGridLayout.CellIndex(1, 2, 10, 3));
        Assert.AreEqual(-1, RegisterGridLayout.CellIndex(2, 2, 10, 3));
        Assert.AreEqual(-1, RegisterGridLayout.CellIndex(3, 2, 10, 3));
    }

    [TestMethod]
    public void ClampColumns_Limits_Range()
    {
        Assert.AreEqual(1, RegisterGridLayout.ClampColumns(0));
        Assert.AreEqual(8, RegisterGridLayout.ClampColumns(99));
        Assert.AreEqual(3, RegisterGridLayout.ClampColumns(3));
    }
}
