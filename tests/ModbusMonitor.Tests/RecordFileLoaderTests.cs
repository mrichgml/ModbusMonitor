using ModbusMonitor.Core.Logging;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RecordFileLoaderTests
{
    [TestMethod]
    public void DetectKind_Uses_Extension()
    {
        Assert.AreEqual(RecordFileKind.Traffic, RecordFileLoader.DetectKind("a.log"));
        Assert.AreEqual(RecordFileKind.DataCsv, RecordFileLoader.DetectKind("a.csv"));
        Assert.AreEqual(RecordFileKind.DataExcel, RecordFileLoader.DetectKind("a.xlsx"));
    }

    [TestMethod]
    public void Loads_Traffic_Recording_Written_By_TrafficLog()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-view-traffic-{Guid.NewGuid():N}.log");
        try
        {
            var log = new TrafficLog(50);
            log.StartRecording(path);
            log.Add(new TrafficEntry
            {
                Direction = "TX",
                Connection = "TCP 127.0.0.1:502",
                Message = "FC03 qty=12"
            });
            log.Add(new TrafficEntry
            {
                Direction = "ERR",
                Connection = "TCP 127.0.0.1:502",
                Message = "timeout",
                IsError = true
            });
            log.StopRecording();

            var file = RecordFileLoader.Load(path);
            Assert.AreEqual(RecordFileKind.Traffic, file.Kind);
            Assert.IsNull(file.Error);
            Assert.AreEqual(2, file.Traffic.Count);
            Assert.AreEqual("TX", file.Traffic[0].Direction);
            Assert.IsTrue(file.Traffic[1].IsError);
            StringAssert.Contains(file.Traffic[0].Message, "FC03");
            Assert.IsTrue(file.Notes.Count >= 1);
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
    public void Loads_Csv_Data_Log_With_Quoted_Fields()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-view-csv-{Guid.NewGuid():N}.csv");
        try
        {
            using (var logger = new DataLogger())
            {
                logger.Start(path);
                logger.Append(
                [
                    new DataLogSample
                    {
                        Document = "Poll, 1",
                        Connection = "TCP",
                        SlaveId = 2,
                        Address = 10,
                        Name = "Temp",
                        DisplayValue = "21.5",
                        Format = "F32 BE"
                    }
                ]);
                logger.Stop();
            }

            var file = RecordFileLoader.Load(path);
            Assert.AreEqual(RecordFileKind.DataCsv, file.Kind);
            Assert.AreEqual(1, file.Samples.Count);
            Assert.AreEqual("Poll, 1", file.Samples[0].Document);
            Assert.AreEqual((byte)2, file.Samples[0].SlaveId);
            Assert.AreEqual((ushort)10, file.Samples[0].Address);
            Assert.AreEqual("21.5", file.Samples[0].DisplayValue);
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
    public void Loads_Excel_Data_Log()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-view-xlsx-{Guid.NewGuid():N}.xlsx");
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
                        SlaveId = 1,
                        Address = 3,
                        DisplayValue = "On",
                        FormattedValue = "1",
                        NumericValue = 1,
                        Format = "U16"
                    }
                ]);
                logger.Stop();
            }

            var file = RecordFileLoader.Load(path);
            Assert.AreEqual(RecordFileKind.DataExcel, file.Kind);
            Assert.AreEqual(1, file.Samples.Count);
            Assert.AreEqual("Poll 1", file.Samples[0].Document);
            Assert.AreEqual("1", file.Samples[0].DisplayValue);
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
    public void Truncates_After_Max_Rows()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-view-trunc-{Guid.NewGuid():N}.log");
        try
        {
            File.WriteAllText(path, string.Join('\n',
                "2026-11-29 12:00:00.000\tTX\tTCP\tA",
                "2026-11-29 12:00:00.001\tRX\tTCP\tB",
                "2026-11-29 12:00:00.002\tRX\tTCP\tC"));

            var file = RecordFileLoader.Load(path, maxRows: 2);
            Assert.IsTrue(file.Truncated);
            Assert.AreEqual(2, file.Traffic.Count);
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
    public void Missing_File_Returns_Error()
    {
        var file = RecordFileLoader.Load(Path.Combine(Path.GetTempPath(), $"no-such-{Guid.NewGuid():N}.log"));
        Assert.AreEqual("File not found.", file.Error);
    }

    [TestMethod]
    public void ParseCsvLine_Handles_Escaped_Quotes()
    {
        var fields = RecordFileLoader.ParseCsvLine("a,\"b,c\",\"d\"\"e\"");
        CollectionAssert.AreEqual(new[] { "a", "b,c", "d\"e" }, fields.ToArray());
    }
}
