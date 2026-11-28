using System.Net.Security;
using NModbus.IO;

namespace ModbusMonitor.Core.Transport;

/// <summary>
/// NModbus stream resource over an authenticated <see cref="SslStream"/>.
/// </summary>
internal sealed class SslStreamResource : IStreamResource
{
    private readonly SslStream _stream;

    public SslStreamResource(SslStream stream)
    {
        _stream = stream;
    }

    public int InfiniteTimeout => Timeout.Infinite;

    public int ReadTimeout
    {
        get => _stream.ReadTimeout;
        set => _stream.ReadTimeout = value;
    }

    public int WriteTimeout
    {
        get => _stream.WriteTimeout;
        set => _stream.WriteTimeout = value;
    }

    public void DiscardInBuffer()
    {
        // SslStream has no discard; best-effort no-op.
    }

    public int Read(byte[] buffer, int offset, int size) =>
        _stream.Read(buffer, offset, size);

    public void Write(byte[] buffer, int offset, int size) =>
        _stream.Write(buffer, offset, size);

    public void Dispose() => _stream.Dispose();
}
