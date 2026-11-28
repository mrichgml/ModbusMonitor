using ModbusMonitor.Core.Charting;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ChartSeriesBufferTests
{
    [TestMethod]
    public void Ring_Keeps_Latest_Samples()
    {
        var buffer = new ChartSeriesBuffer("a", "A", capacity: 3);
        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);
        buffer.Add(4);
        CollectionAssert.AreEqual(new double[] { 2, 3, 4 }, buffer.Snapshot());
    }

    [TestMethod]
    public void SeriesSet_Caps_At_Twelve()
    {
        var set = new ChartSeriesSet();
        for (var i = 0; i < ChartSeriesSet.MaxSeries; i++)
        {
            Assert.IsTrue(set.TryAdd($"k{i}", $"S{i}", out _));
        }

        Assert.IsFalse(set.TryAdd("overflow", "X", out _));
        Assert.AreEqual(ChartSeriesSet.MaxSeries, set.Series.Count);
    }
}
