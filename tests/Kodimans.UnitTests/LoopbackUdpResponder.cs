using System.Net;
using System.Net.Sockets;

namespace Kodimans.UnitTests;

/// <summary>
/// Kleiner UDP-Antwortgeber auf 127.0.0.1 für echte mDNS-Sitzungen über Loopback.
/// Er merkt sich jede Anfrage und antwortet über die eingestellte Fabrik mit null oder
/// mehr Paketen. Damit bleiben die Prüfungen ohne Multicast und ohne Netzwerkzugriff.
/// </summary>
internal sealed class LoopbackUdpResponder : IAsyncDisposable
{
    private readonly UdpClient listener;
    private readonly CancellationTokenSource shutdown = new();
    private readonly Func<byte[], byte[][]?> responder;
    private readonly List<byte[]> queries = [];
    private readonly Lock gate = new();
    private readonly Task loop;

    public LoopbackUdpResponder(Func<byte[], byte[][]?> responder)
    {
        this.responder = responder;
        listener = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        Port = ((IPEndPoint)listener.Client.LocalEndPoint!).Port;
        loop = LoopAsync();
    }

    public int Port { get; }

    public IPEndPoint EndPoint => new(IPAddress.Loopback, Port);

    public IReadOnlyList<byte[]> Queries
    {
        get
        {
            lock (gate)
            {
                return queries.ToArray();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        shutdown.Cancel();
        listener.Dispose();
        try
        {
            await loop.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }

        shutdown.Dispose();
    }

    private async Task LoopAsync()
    {
        while (!shutdown.IsCancellationRequested)
        {
            UdpReceiveResult received;
            try
            {
                received = await listener.ReceiveAsync(shutdown.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            lock (gate)
            {
                queries.Add(received.Buffer);
            }

            var payloads = responder(received.Buffer);
            if (payloads is null)
            {
                continue;
            }

            foreach (var payload in payloads)
            {
                try
                {
                    await listener.SendAsync(payload, received.RemoteEndPoint, shutdown.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
                {
                    return;
                }
            }
        }
    }
}
