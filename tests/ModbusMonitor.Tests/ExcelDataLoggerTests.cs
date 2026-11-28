using ModbusMonitor.Core.Logging;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ExcelDataLoggerTests
{
    [TestMethod]
    public void DataLogger_Writes_Xlsx_When_Extension_Is_Excel()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mm-excel-{Guid.NewGuid():N}.xlsx");
        try
        {
            using var logger = new DataLogger();
            logger.Start(path);
            Assert.IsTrue(logger.IsExcel);

            logger.Append(
            [
                new DataLogSample
                {
                    Document = "Poll 1",
                    Connection = "TCP",
                    SlaveId = 1,
                    Address = 10,
                    Name = "Temp",
                    DisplayValue = "21.5",
                    Format = "F32 BE"
                }
            ]);
            Assert.AreEqual(1, logger.RowsWritten);
            logger.Stop();

            Assert.IsTrue(File.Exists(path));
            Assert.IsTrue(new FileInfo(path).Length > 0);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
