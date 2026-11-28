using ModbusMonitor.Core.Logging;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class DataLoggerTests
{
    [TestMethod]
    public void Writes_Header_And_Rows()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-data-{Guid.NewGuid():N}.csv");
        try
        {
            using var logger = new DataLogger();
            logger.Start(path);
            logger.Append(
            [
                new DataLogSample
                {
                    Document = "Poll 1",
                    Connection = "TCP 127.0.0.1:502",
                    SlaveId = 1,
                    Address = 10,
                    Name = "Speed",
                    DisplayValue = "123",
                    Format = "U16"
                }
            ]);
            logger.Stop();

            var text = File.ReadAllText(path);
            StringAssert.Contains(text, "Timestamp,Document,Connection");
            StringAssert.Contains(text, "Poll 1");
            StringAssert.Contains(text, "Speed");
            StringAssert.Contains(text, "123");
            Assert.AreEqual(1, logger.RowsWritten);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Escape_Quotes_Fields_With_Commas()
    {
        Assert.AreEqual("\"a,b\"", DataLogger.Escape("a,b"));
        Assert.AreEqual("\"a\"\"b\"", DataLogger.Escape("a\"b"));
        Assert.AreEqual("plain", DataLogger.Escape("plain"));
    }
}
