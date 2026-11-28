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
                        CellNames = ["Temp", "Pressure"]
                    }
                ]
            };

            await service.SaveAsync(path, original);
            var loaded = await service.LoadAsync(path);

            Assert.AreEqual(1, loaded.Documents.Count);
            Assert.AreEqual("PLC-A", loaded.Documents[0].Connection.DisplayName);
            Assert.AreEqual((byte)3, loaded.Documents[0].Definition.SlaveId);
            Assert.AreEqual("Temp", loaded.Documents[0].CellNames[0]);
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
