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

    [TestMethod]
    public void TryLocate_RoundTrips_CellIndex()
    {
        Assert.IsTrue(RegisterGridLayout.TryLocate(4, 10, 3, out var row, out var column));
        Assert.AreEqual(0, row);
        Assert.AreEqual(1, column);
        Assert.AreEqual(4, RegisterGridLayout.CellIndex(row, column, 10, 3));
    }

    [TestMethod]
    public void FillIndexes_Down_Same_Group()
    {
        // col0 rows 0–3 are indexes 0–3
        CollectionAssert.AreEqual(
            new[] { 1, 2, 3 },
            RegisterGridLayout.FillIndexes(0, 3, 10, 3).ToArray());
    }

    [TestMethod]
    public void FillIndexes_Across_Groups_Same_Row()
    {
        // row 0: index 0 (col0), 4 (col1), 8 (col2)
        CollectionAssert.AreEqual(
            new[] { 4, 8 },
            RegisterGridLayout.FillIndexes(0, 8, 10, 3).ToArray());
    }

    [TestMethod]
    public void FillIndexes_Rectangle_Excludes_Source()
    {
        // source (0,0)=0 dest (1,1)=5 → rectangle indexes 0,1,4,5 minus 0
        CollectionAssert.AreEqual(
            new[] { 1, 4, 5 },
            RegisterGridLayout.FillIndexes(0, 5, 10, 3).ToArray());
    }

    [TestMethod]
    public void FillIndexes_Empty_When_Same_Cell()
    {
        Assert.AreEqual(0, RegisterGridLayout.FillIndexes(2, 2, 10, 3).Count);
    }

    [TestMethod]
    public void FillIndexes_Skips_Empty_Slots()
    {
        // 10 cells, 3 cols, 4 rows — last two slots of col2 are empty
        var filled = RegisterGridLayout.FillIndexes(8, 3, 10, 3);
        Assert.IsFalse(filled.Contains(-1));
        CollectionAssert.DoesNotContain(filled.ToList(), 8);
        Assert.IsTrue(filled.Contains(9));
    }
}
