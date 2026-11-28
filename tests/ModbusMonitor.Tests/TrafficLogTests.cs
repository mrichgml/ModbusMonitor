using ModbusMonitor.Core.Logging;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class TrafficLogTests
{
    [TestMethod]
    public void Recording_Appends_Lines_To_File()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-traffic-{Guid.NewGuid():N}.log");
        try
        {
            var log = new TrafficLog(50);
            log.StartRecording(path);
            Assert.IsTrue(log.IsRecording);

            log.Add(new TrafficEntry
            {
                Direction = "TX",
                Connection = "TCP 127.0.0.1:502",
                Message = "FC03"
            });
            log.Add(new TrafficEntry
            {
                Direction = "RX",
                Connection = "TCP 127.0.0.1:502",
                Message = "OK"
            });

            log.StopRecording();
            Assert.IsFalse(log.IsRecording);

            var text = File.ReadAllText(path);
            StringAssert.Contains(text, "TX");
            StringAssert.Contains(text, "FC03");
            StringAssert.Contains(text, "RX");
            StringAssert.Contains(text, "stopped");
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
    public void Stopped_Recording_Does_Not_Write()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-traffic-{Guid.NewGuid():N}.log");
        try
        {
            var log = new TrafficLog(50);
            log.StartRecording(path);
            log.StopRecording();
            var afterStop = File.ReadAllText(path);

            log.Add(new TrafficEntry { Direction = "TX", Message = "SHOULD-NOT-APPEAR" });

            var afterAdd = File.ReadAllText(path);
            Assert.AreEqual(afterStop, afterAdd);
            Assert.IsFalse(afterAdd.Contains("SHOULD-NOT-APPEAR", StringComparison.Ordinal));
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
    public void SaveSnapshot_Writes_Current_Entries()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-traffic-{Guid.NewGuid():N}.log");
        try
        {
            var log = new TrafficLog(50);
            log.Add(new TrafficEntry { Direction = "ERR", Message = "timeout" });
            log.SaveSnapshot(path);

            var text = File.ReadAllText(path);
            StringAssert.Contains(text, "snapshot");
            StringAssert.Contains(text, "timeout");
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
