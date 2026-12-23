using System.Net;
using System.Net.Sockets;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class StaleTransactionTests
{
    [TestMethod]
    public async Task Read_Skips_An_Older_Transaction_And_Keeps_The_Current_Reply()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var serverDone = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync(serverDone.Token);
            var stream = client.GetStream();
            var request = await ReadFrameAsync(stream, serverDone.Token);
            var transactionId = (ushort)((request[0] << 8) | request[1]);
            if (transactionId == 0)
            {
                throw new InvalidOperationException("Expected the first request id to be above zero.");
            }

            // A paused server answers the previous request first, then the one just sent.
            await stream.WriteAsync(ReadHoldingResponse((ushort)(transactionId - 1), 0x1111), serverDone.Token);
            await stream.WriteAsync(ReadHoldingResponse(transactionId, 0xABCD), serverDone.Token);
            await stream.FlushAsync(serverDone.Token);
            try
            {
                await Task.Delay(Timeout.Infinite, serverDone.Token);
            }
            catch (OperationCanceledException)
            {
                // client finished
            }
        }, serverDone.Token);

        try
        {
            var traffic = new TrafficLog();
            await using var session = new NModbusSession(new ConnectionSettings
            {
                ConnectionType = ConnectionType.TcpIp,
                Host = "127.0.0.1",
                Port = port,
                ConnectTimeoutMs = 2000,
                ResponseTimeoutMs = 2000
            }, traffic);

            await session.ConnectAsync();
            var result = await session.ReadAsync(new PollDefinition
            {
                SlaveId = 1,
                Address = 0,
                Quantity = 1,
                Function = ModbusFunction.ReadHoldingRegisters
            });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual((ushort)0xABCD, result.Registers[0]);
            Assert.IsFalse(traffic.Entries.Any(entry => entry.IsError),
                string.Join(" | ", traffic.Entries.Where(entry => entry.IsError).Select(entry => entry.Message)));
        }
        finally
        {
            await serverDone.CancelAsync();
            listener.Stop();
            try
            {
                await server;
            }
            catch (OperationCanceledException)
            {
                // accept or delay was cancelled
            }
        }
    }

    private static byte[] ReadHoldingResponse(ushort transactionId, ushort value) =>
    [
        (byte)(transactionId >> 8),
        (byte)transactionId,
        0,
        0,
        0,
        5,
        1,
        3,
        2,
        (byte)(value >> 8),
        (byte)value
    ];

    private static async Task<byte[]> ReadFrameAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var header = await ReadExactAsync(stream, 6, cancellationToken);
        var length = (header[4] << 8) | header[5];
        var body = await ReadExactAsync(stream, length, cancellationToken);
        var frame = new byte[header.Length + body.Length];
        header.CopyTo(frame, 0);
        body.CopyTo(frame, header.Length);
        return frame;
    }

    private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken);
            if (read == 0)
            {
                throw new IOException("Server closed the connection.");
            }

            offset += read;
        }

        return buffer;
    }
}
