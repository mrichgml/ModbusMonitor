using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Workspace;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class WorkspaceServiceTests
{
    [TestMethod]
    public async Task RoundTrips_Workspace_Json()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-ws-{Guid.NewGuid():N}.mmws");
        try
        {
            var service = new WorkspaceService();
            var original = new WorkspaceFile
            {
                Documents =
                [
                    new WorkspaceDocument
                    {
                        Title = "Line A",
                        Connection = new ConnectionSettings
                        {
                            ConnectionType = ConnectionType.TcpIp,
                            Host = "192.168.1.10",
                            Port = 502,
                            DisplayName = "PLC-A"
                        },
                        Definition = new PollDefinition
                        {
                            SlaveId = 3,
                            Address = 100,
                            Quantity = 20,
                            Function = ModbusFunction.ReadHoldingRegisters,
                            ScanRateMs = 500
                        },
                        CellNames = ["Temp", "Pressure"],
                        CellFormats = [DisplayFormat.Float32BigEndian, DisplayFormat.Unsigned16],
                        CellScales = [0.1, 1],
                        CellOffsets = [0, 5],
                        CellBackgrounds = ["#FFF3B0", ""],
                        CellWatches = ["42", ""],
                        IsFloating = true
                    }
                ]
            };

            await service.SaveAsync(path, original);
            var loaded = await service.LoadAsync(path);

            Assert.AreEqual(1, loaded.Documents.Count);
            Assert.AreEqual("PLC-A", loaded.Documents[0].Connection.DisplayName);
            Assert.AreEqual((byte)3, loaded.Documents[0].Definition.SlaveId);
            Assert.AreEqual("Temp", loaded.Documents[0].CellNames[0]);
            Assert.AreEqual(DisplayFormat.Float32BigEndian, loaded.Documents[0].CellFormats[0]);
            Assert.AreEqual(0.1, loaded.Documents[0].CellScales[0]);
            Assert.AreEqual(5, loaded.Documents[0].CellOffsets[1]);
            Assert.AreEqual("#FFF3B0", loaded.Documents[0].CellBackgrounds[0]);
            Assert.AreEqual("42", loaded.Documents[0].CellWatches[0]);
            Assert.AreEqual(string.Empty, loaded.Documents[0].CellWatches[1]);
            Assert.IsTrue(loaded.Documents[0].IsFloating);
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
    public async Task Older_Workspace_Json_Defaults_Docked_Without_Highlights()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-ws-old-{Guid.NewGuid():N}.mmws");
        try
        {
            await File.WriteAllTextAsync(path, """
                {
                  "version": 1,
                  "documents": [
                    {
                      "title": "Legacy",
                      "connection": { "connectionType": "TcpIp", "host": "127.0.0.1", "port": 502 },
                      "definition": { "slaveId": 1, "quantity": 10 }
                    }
                  ]
                }
                """);

            var loaded = await new WorkspaceService().LoadAsync(path);
            Assert.AreEqual(1, loaded.Documents.Count);
            Assert.IsFalse(loaded.Documents[0].IsFloating);
            Assert.AreEqual(0, loaded.Documents[0].CellBackgrounds.Count);
            Assert.AreEqual(0, loaded.Documents[0].CellWatches.Count);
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
