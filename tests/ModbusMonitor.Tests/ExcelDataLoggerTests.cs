using ClosedXML.Excel;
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

    [TestMethod]
    public void ExcelDataLogger_Stores_Numeric_Value_As_Number()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mm-excel-num-{Guid.NewGuid():N}.xlsx");
        try
        {
            using (var logger = new ExcelDataLogger())
            {
                logger.Start(path);
                logger.Append(
                [
                    new DataLogSample
                    {
                        Document = "Poll 1",
                        Connection = "TCP",
                        SlaveId = 1,
                        Address = 0,
                        Name = "U32",
                        DisplayValue = "On",
                        FormattedValue = "4294967295",
                        NumericValue = 4294967295d,
                        Format = "U32 BE"
                    }
                ]);
                logger.Stop();
            }

            using var workbook = new XLWorkbook(path);
            var cell = workbook.Worksheet(1).Cell(2, 7);
            Assert.AreEqual(XLDataType.Number, cell.DataType);
            Assert.AreEqual(4294967295d, cell.GetDouble());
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
    public void ExcelDataLogger_Parses_FormattedValue_When_NumericValue_Missing()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mm-excel-fmt-{Guid.NewGuid():N}.xlsx");
        try
        {
            using (var logger = new ExcelDataLogger())
            {
                logger.Start(path);
                logger.Append(
                [
                    new DataLogSample
                    {
                        Document = "Poll 1",
                        DisplayValue = "On",
                        FormattedValue = "21.5",
                        Format = "F32 BE"
                    }
                ]);
                logger.Stop();
            }

            using var workbook = new XLWorkbook(path);
            var cell = workbook.Worksheet(1).Cell(2, 7);
            Assert.AreEqual(XLDataType.Number, cell.DataType);
            Assert.AreEqual(21.5, cell.GetDouble());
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
