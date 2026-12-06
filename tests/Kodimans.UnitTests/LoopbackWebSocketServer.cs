using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

namespace Kodimans.UnitTests;

/// <summary>
/// Kleiner Loopback-Server für echte WebSocket-Sitzungen. Er lauscht ausschließlich
/// auf 127.0.0.1, führt den HTTP-Upgrade-Handshake selbst durch und überlässt die
/// Frame-Verarbeitung der BCL (<see cref="WebSocket.CreateFromStream"/>).
/// </summary>
internal sealed class LoopbackWebSocketServer : IAsyncDisposable
{
    private const string WebSocketGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    private readonly TcpListener listener;
    private readonly CancellationTokenSource shutdown = new();
    private readonly TaskCompletionSource<WebSocket> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task acceptLoop;
    private readonly int statusCode;
    private readonly bool silent;
    private TcpClient? client;

    public LoopbackWebSocketServer(int statusCode = 101, bool silent = false)
    {
        this.statusCode = statusCode;
        this.silent = silent;
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(1);
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        acceptLoop = AcceptAsync();
    }

    public int Port { get; }

    public string? AuthorizationHeader { get; private set; }

    public string? RequestedPath { get; private set; }

    public Task<WebSocket> WaitForConnectionAsync() => pending.Task;

    public async ValueTask DisposeAsync()
    {
        shutdown.Cancel();
        client?.Dispose();
        listener.Stop();
        try
        {
            await acceptLoop.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or IOException or ObjectDisposedException)
        {
        }

        shutdown.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            client = await listener.AcceptTcpClientAsync(shutdown.Token).ConfigureAwait(false);
            var stream = client.GetStream();
            var request = await ReadRequestAsync(stream, shutdown.Token).ConfigureAwait(false);
            RequestedPath = ReadRequestPath(request);
            AuthorizationHeader = ReadHeader(request, "Authorization");
            if (silent)
            {
                return;
            }

            if (statusCode != 101)
            {
                var rejection = "HTTP/1.1 " + statusCode + " Unauthorized\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(rejection), shutdown.Token).ConfigureAwait(false);
                await stream.FlushAsync(shutdown.Token).ConfigureAwait(false);
                pending.TrySetException(new InvalidOperationException("Handshake wurde mit Status " + statusCode + " abgelehnt."));
                return;
            }

            var key = ReadHeader(request, "Sec-WebSocket-Key");
            if (key is null)
            {
                pending.TrySetException(new InvalidDataException("Sec-WebSocket-Key fehlt."));
                return;
            }

            var accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + WebSocketGuid)));
            var handshake = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                "Sec-WebSocket-Accept: " + accept + "\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(handshake), shutdown.Token).ConfigureAwait(false);
            await stream.FlushAsync(shutdown.Token).ConfigureAwait(false);
            var socket = WebSocket.CreateFromStream(stream, isServer: true, subProtocol: null, keepAliveInterval: TimeSpan.Zero);
            pending.TrySetResult(socket);
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or IOException or ObjectDisposedException)
        {
            pending.TrySetException(ex);
        }
    }

    private static async Task<string> ReadRequestAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        var buffer = new byte[4096];
        using var received = new MemoryStream();
        while (true)
        {
            var count = await stream.ReadAsync(buffer.AsMemory(), limit.Token).ConfigureAwait(false);
            if (count == 0)
            {
                throw new IOException("Verbindung wurde vor dem Handshake geschlossen.");
            }

            received.Write(buffer, 0, count);
            if (received.Length > 16 * 1024)
            {
                throw new InvalidDataException("Anfrage überschreitet das Größenlimit.");
            }

            var text = Encoding.ASCII.GetString(received.GetBuffer(), 0, (int)received.Length);
            if (text.Contains("\r\n\r\n", StringComparison.Ordinal))
            {
                return text;
            }
        }
    }

    private static string? ReadRequestPath(string request)
    {
        var firstLine = request.Split("\r\n")[0];
        var parts = firstLine.Split(' ');
        return parts.Length >= 2 ? parts[1] : null;
    }

    private static string? ReadHeader(string request, string name)
    {
        foreach (var line in request.Split("\r\n"))
        {
            var separator = line.IndexOf(':', StringComparison.Ordinal);
            if (separator <= 0 || !line.AsSpan(0, separator).Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return line[(separator + 1)..].Trim();
        }

        return null;
    }
}
