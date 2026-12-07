using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class KodiWebSocketNotificationClientTests
{
    [Fact]
    public async Task NotificationWirdGelesen()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        Assert.True(client.IsConnected);
        using var session = await server.WaitForConnectionAsync();
        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"params\":{\"data\":{\"player\":{\"speed\":1}}}}");

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.Notification, read.Outcome);
        Assert.Equal("Player.OnPlay", read.Notification!.Method);
        await client.CloseAsync();
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task FragmentierteNachrichtWirdZusammengesetzt()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",", endOfMessage: false);
        await SendAsync(session, WebSocketMessageType.Text, "\"method\":\"System.OnQuit\"}");

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.Notification, read.Outcome);
        Assert.Equal("System.OnQuit", read.Notification!.Method);
    }

    [Fact]
    public async Task ZweiNotificationsWerdenNacheinanderGelesen()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}");
        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnStop\"}");

        Assert.Equal("Player.OnPlay", (await client.ReceiveAsync()).Notification!.Method);
        Assert.Equal("Player.OnStop", (await client.ReceiveAsync()).Notification!.Method);
    }

    [Fact]
    public async Task AntwortMitIdWirdUebersprungenOhneDieSitzungZuBeenden()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"pong\"}");
        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}");

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.Notification, read.Outcome);
        Assert.Equal("Player.OnPlay", read.Notification!.Method);
        Assert.True(client.IsConnected);
    }

    [Fact]
    public async Task FreiBenannteNotificationWirdUebersprungenOhneDieSitzungZuBeenden()
    {
        // Kodi bildet JSONRPC.NotifyAll auf "Other.<freier Text>" ab; solche Namen sind formal ungültig.
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Other.a3-live\",\"params\":{\"data\":null,\"sender\":\"probe\"}}");
        await SendAsync(session, WebSocketMessageType.Text, "{\"jsonrpc\":\"2.0\",\"method\":\"Application.OnVolumeChanged\",\"params\":{\"data\":{\"muted\":true},\"sender\":\"xbmc\"}}");

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.Notification, read.Outcome);
        Assert.Equal("Application.OnVolumeChanged", read.Notification!.Method);
        Assert.True(client.IsConnected);
    }

    [Fact]
    public async Task BinärnachrichtWirdAbgelehnt()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await SendAsync(session, WebSocketMessageType.Binary, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}");

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.InvalidMessage, read.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task ZuGrosseNachrichtBeendetDieSitzung()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();
        var oversized = "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"params\":{\"text\":\"" +
            new string('x', KodiWebSocketNotificationClient.MaximumMessageBytes) + "\"}}";

        await SendIgnoringAbortAsync(session, oversized);

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.MessageTooLarge, read.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task SchliessenDurchServerWirdGemeldet()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await session.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);

        var read = await client.ReceiveAsync();

        Assert.Equal(KodiNotificationReadOutcome.ClosedByServer, read.Outcome);
        Assert.Null(read.Notification);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task VollerPufferVerliertKeineNachrichten()
    {
        // Mehr Nachrichten als der begrenzte Puffer: Die Empfängerschleife arbeitet mit
        // Rückstau weiter, sodass nach dem Leeren alle Nachrichten in Reihenfolge vorliegen.
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        const int count = KodiWebSocketNotificationClient.MaximumBufferedNotifications + 5;
        for (var index = 0; index < count; index++)
        {
            await SendIgnoringAbortAsync(session, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}");
        }

        for (var index = 0; index < count; index++)
        {
            var read = await client.ReceiveAsync();
            Assert.Equal(KodiNotificationReadOutcome.Notification, read.Outcome);
            Assert.Equal("Player.OnPlay", read.Notification!.Method);
        }

        Assert.True(client.IsConnected);
    }

    [Fact]
    public async Task AnmeldungWirdAlsBasicKopfzeileGesendet()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        var credentials = new KodiBasicCredentials("benutzer", "geheim");

        var result = await client.ConnectAsync(Endpoint(server), credentials);

        Assert.Equal(KodiWebSocketConnectOutcome.Connected, result.Outcome);
        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("benutzer:geheim"));
        Assert.Equal(expected, server.AuthorizationHeader);
        Assert.Equal("/jsonrpc", server.RequestedPath);
    }

    [Fact]
    public async Task OhneAnmeldungWirdKeineKopfzeileGesendet()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();

        await client.ConnectAsync(Endpoint(server));

        Assert.Null(server.AuthorizationHeader);
    }

    [Fact]
    public async Task AbgelehnterHandshakeMeldetAnmeldebedarf()
    {
        await using var server = new LoopbackWebSocketServer(statusCode: 401);
        await using var client = NewClient();

        var result = await client.ConnectAsync(Endpoint(server));

        Assert.Equal(KodiWebSocketConnectOutcome.AuthenticationRequired, result.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task NichtErreichbarerPortWirdGemeldet()
    {
        await using var client = NewClient();

        var result = await client.ConnectAsync(KodiWebSocketEndpoint.FromHost("127.0.0.1", ClosedPort(), secure: false));

        Assert.Equal(KodiWebSocketConnectOutcome.Unreachable, result.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task ZeitlimitBeimAufbauWirdGemeldet()
    {
        await using var server = new LoopbackWebSocketServer(silent: true);
        await using var client = new KodiWebSocketNotificationClient(TimeSpan.FromMilliseconds(300));

        var result = await client.ConnectAsync(Endpoint(server));

        Assert.Equal(KodiWebSocketConnectOutcome.Timeout, result.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task ZweiteVerbindungWirdAbgelehnt()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ConnectAsync(Endpoint(server)));
    }

    [Fact]
    public async Task LesenOhneSitzungWirdAbgelehnt()
    {
        await using var client = NewClient();

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ReceiveAsync());
    }

    [Fact]
    public async Task SchliessenOhneSitzungIstHarmlos()
    {
        var client = NewClient();

        await client.CloseAsync();
        await client.DisposeAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("http://127.0.0.1:9090/jsonrpc")]
    [InlineData("ws://127.0.0.1:9090/andere")]
    [InlineData("ws://benutzer:geheim@127.0.0.1:9090/jsonrpc")]
    [InlineData("ws://127.0.0.1:9090/jsonrpc?x=1")]
    [InlineData("ws://127.0.0.1:9090/jsonrpc#frag")]
    [InlineData("ws:///jsonrpc")]
    public void UngueltigeEndpunkteWerdenAbgelehnt(string? input)
    {
        Assert.False(KodiWebSocketEndpoint.TryCreate(input, out var endpoint));
        Assert.Null(endpoint);
    }

    [Theory]
    [InlineData("ws://127.0.0.1:9090", "ws://127.0.0.1:9090/jsonrpc")]
    [InlineData("ws://127.0.0.1:9090/jsonrpc", "ws://127.0.0.1:9090/jsonrpc")]
    [InlineData("WSS://KODI.local:9090/", "wss://kodi.local:9090/jsonrpc")]
    public void GueltigeEndpunkteWerdenVereinheitlicht(string input, string expected)
    {
        Assert.True(KodiWebSocketEndpoint.TryCreate(input, out var endpoint));
        Assert.Equal(expected, endpoint!.Uri.AbsoluteUri);
    }

    [Theory]
    [InlineData("127.0.0.1", 9090, false, "ws://127.0.0.1:9090/jsonrpc")]
    [InlineData("kodi.local", 9090, true, "wss://kodi.local:9090/jsonrpc")]
    public void EndpunktAusHostWirdGebildet(string host, int port, bool secure, string expected)
    {
        var endpoint = KodiWebSocketEndpoint.FromHost(host, port, secure);

        Assert.Equal(expected, endpoint.Uri.AbsoluteUri);
    }

    [Theory]
    [InlineData("", 9090)]
    [InlineData("host mit leerzeichen", 9090)]
    [InlineData("host:9090", 9090)]
    [InlineData("host/pfad", 9090)]
    [InlineData("127.0.0.1", 0)]
    [InlineData("127.0.0.1", 70000)]
    public void UngueltigeHostangabenWerdenAbgelehnt(string host, int port)
    {
        Assert.ThrowsAny<ArgumentException>(() => KodiWebSocketEndpoint.FromHost(host, port, secure: false));
    }

    private static KodiWebSocketNotificationClient NewClient() => new(TimeSpan.FromSeconds(10));

    private static KodiWebSocketEndpoint Endpoint(LoopbackWebSocketServer server) =>
        KodiWebSocketEndpoint.FromHost("127.0.0.1", server.Port, secure: false);

    private static async Task ConnectAsync(KodiWebSocketNotificationClient client, LoopbackWebSocketServer server)
    {
        var result = await client.ConnectAsync(Endpoint(server));
        Assert.Equal(KodiWebSocketConnectOutcome.Connected, result.Outcome);
    }

    private static Task SendAsync(WebSocket socket, WebSocketMessageType type, string payload, bool endOfMessage = true) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(payload), type, endOfMessage, CancellationToken.None);

    private static async Task SendIgnoringAbortAsync(WebSocket socket, string payload)
    {
        try
        {
            await SendAsync(socket, WebSocketMessageType.Text, payload);
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or SocketException)
        {
        }
    }

    private static int ClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
