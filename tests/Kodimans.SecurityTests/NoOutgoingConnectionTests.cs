using System.Net;
using System.Net.Sockets;
using Kodimans.Core.Networking;

namespace Kodimans.SecurityTests;

/// <summary>
/// Kein ausgehender Netzwerkverkehr ohne ausdrückliche Benutzeraktion: Das Erzeugen der
/// mDNS-Suche sendet nichts. Erst der ausdrückliche Aufruf von <c>DiscoverAsync</c> sendet
/// genau eine Anfrage; ohne Antwort bleibt die Suche ergebnislos und öffnet keine Verbindung.
/// </summary>
public sealed class NoOutgoingConnectionTests
{
    [Fact]
    public async Task SucheSendetErstBeiAusdruecklichemAufrufGenauEineAnfrage()
    {
        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)receiver.Client.LocalEndPoint!).Port;
        receiver.Client.ReceiveTimeout = 500;

        var discovery = new KodiMdnsDiscovery(new IPEndPoint(IPAddress.Loopback, port), TimeSpan.FromMilliseconds(300));

        // Vor dem ausdrücklichen Aufruf darf keine Anfrage im Netz landen.
        Assert.False(TryReceive(receiver, out _));

        var result = await discovery.DiscoverAsync();

        // Nach dem Aufruf genau eine Anfrage, keine Wiederholung.
        Assert.True(TryReceive(receiver, out var query));
        Assert.True(query.Length > 0);
        Assert.False(TryReceive(receiver, out _));

        Assert.Equal(KodiDiscoveryState.Completed, result.State);
        Assert.Empty(result.Services);
    }

    private static bool TryReceive(UdpClient socket, out byte[] data)
    {
        var remote = new IPEndPoint(IPAddress.Any, 0);
        try
        {
            data = socket.Receive(ref remote);
            return true;
        }
        catch (SocketException)
        {
            data = [];
            return false;
        }
    }
}
