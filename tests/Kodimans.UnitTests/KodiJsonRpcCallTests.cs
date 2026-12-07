using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class KodiJsonRpcCallTests
{
    [Fact]
    public async Task AnfrageWirdGesendetUndAntwortGelesen()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("JSONRPC.Ping");
        var id = await ReadRequestAsync(session, "JSONRPC.Ping");

        await SendTextAsync(session, Response(id, "\"result\":\"pong\""));
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.Result, result.Outcome);
        Assert.Equal("pong", result.ResultText);
        Assert.Null(result.ErrorCode);
        Assert.Empty(result.Notifications);
    }

    [Fact]
    public async Task FehlerantwortLiefertNurDenFehlercode()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("Player.GetActivePlayers");
        var id = await ReadRequestAsync(session, "Player.GetActivePlayers");

        await SendTextAsync(session, Response(id, "\"error\":{\"code\":-32601,\"message\":\"nicht verfuegbar\"}"));
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.ErrorResponse, result.Outcome);
        Assert.Equal(-32601, result.ErrorCode);
        Assert.Null(result.ResultText);
    }

    [Fact]
    public async Task FremdeAntwortIdWirdVerworfen()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("JSONRPC.Ping");
        var id = await ReadRequestAsync(session, "JSONRPC.Ping");

        await SendTextAsync(session, Response(id + 1, "\"result\":\"fremd\""));
        await SendTextAsync(session, "{\"jsonrpc\":\"2.0\",\"result\":\"ohne-id\"}");
        await SendTextAsync(session, "{\"jsonrpc\":\"2.0\",\"result\":\"pong\",\"id\":\"" + id + "\"}");
        await SendTextAsync(session, Response(id, "\"result\":\"pong\""));
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.Result, result.Outcome);
        Assert.Equal("pong", result.ResultText);
        Assert.True(client.IsConnected);
    }

    [Fact]
    public async Task NotificationWaehrendDerAnfrageBleibtErhalten()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("JSONRPC.Ping");
        var id = await ReadRequestAsync(session, "JSONRPC.Ping");

        await SendTextAsync(session, "{\"jsonrpc\":\"2.0\",\"method\":\"System.OnQuit\"}");
        await SendTextAsync(session, Response(id, "\"result\":\"pong\""));
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.Result, result.Outcome);
        var notification = Assert.Single(result.Notifications);
        Assert.Equal("System.OnQuit", notification.Method);
    }

    [Fact]
    public async Task UnbrauchbareAntwortWirdVerworfenOhneDieSitzungZuBeenden()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("JSONRPC.Ping");
        var id = await ReadRequestAsync(session, "JSONRPC.Ping");

        await SendTextAsync(session, "kein json");
        await SendTextAsync(session, "{\"jsonrpc\":\"1.0\",\"result\":\"pong\",\"id\":" + id + "}");
        await SendTextAsync(session, Response(id, "\"result\":\"a\",\"error\":{\"code\":1}"));
        await SendTextAsync(session, Response(id, "\"result\":\"pong\""));
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.Result, result.Outcome);
        Assert.Equal("pong", result.ResultText);
        Assert.True(client.IsConnected);
    }

    [Fact]
    public async Task ZeitlimitMeldetUngewissesErgebnisUndBeendetDieSitzung()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = new KodiWebSocketNotificationClient(TimeSpan.FromMilliseconds(300));
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var result = await client.SendRequestAsync("JSONRPC.Ping");

        Assert.Equal(KodiJsonRpcCallOutcome.Timeout, result.Outcome);
        Assert.Empty(result.Notifications);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task SchliessenDurchServerWaehrendAnfrageWirdGemeldet()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var call = client.SendRequestAsync("JSONRPC.Ping");
        await ReadRequestAsync(session, "JSONRPC.Ping");
        await session.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        var result = await call;

        Assert.Equal(KodiJsonRpcCallOutcome.ClosedByServer, result.Outcome);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task AnfrageOhneSitzungWirdAbgelehnt()
    {
        await using var client = NewClient();

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendRequestAsync("JSONRPC.Ping"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ping")]
    [InlineData(".Ping")]
    [InlineData("JSONRPC.")]
    [InlineData("JSONRPC..Ping")]
    [InlineData("JSONRPC.Ping ")]
    [InlineData("JSONRPC.Pi ng")]
    [InlineData("JSONRPC.Ping?x")]
    public async Task UngueltigerMethodennameWirdAbgelehnt(string method)
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.SendRequestAsync(method));
    }

    [Fact]
    public async Task AnfragenWerdenSerialisiert()
    {
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        var first = client.SendRequestAsync("JSONRPC.Ping");
        var firstId = await ReadRequestAsync(session, "JSONRPC.Ping");
        var second = client.SendRequestAsync("JSONRPC.Ping");

        await SendTextAsync(session, Response(firstId, "\"result\":\"pong\""));
        Assert.Equal("pong", (await first).ResultText);

        var secondId = await ReadRequestAsync(session, "JSONRPC.Ping");
        Assert.NotEqual(firstId, secondId);
        await SendTextAsync(session, Response(secondId, "\"result\":\"pong\""));

        Assert.Equal(KodiJsonRpcCallOutcome.Result, (await second).Outcome);
    }

    [Fact]
    public async Task LesenUndAnfrageLaufenGleichzeitig()
    {
        // Die Empfängerschleife verteilt Nachrichten: Ein laufendes Lesen blockiert eine
        // Anfrage nicht mehr, und während der Anfrage eintreffende Notifications erreichen
        // sowohl das Aufrufergebnis als auch den Leser.
        await using var server = new LoopbackWebSocketServer();
        await using var client = NewClient();
        await ConnectAsync(client, server);
        using var session = await server.WaitForConnectionAsync();

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var read = client.ReceiveAsync(cancellation.Token);
        var call = client.SendRequestAsync("JSONRPC.Ping", cancellation.Token);
        var id = await ReadRequestAsync(session, "JSONRPC.Ping");

        await SendTextAsync(session, "{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}");
        await SendTextAsync(session, Response(id, "\"result\":\"pong\""));

        var result = await call;
        var notification = await read;

        Assert.Equal(KodiJsonRpcCallOutcome.Result, result.Outcome);
        Assert.Equal("pong", result.ResultText);
        Assert.Equal("Player.OnPlay", Assert.Single(result.Notifications).Method);
        Assert.Equal(KodiNotificationReadOutcome.Notification, notification.Outcome);
        Assert.Equal("Player.OnPlay", notification.Notification!.Method);
        Assert.True(client.IsConnected);
    }

    private static KodiWebSocketNotificationClient NewClient() => new(TimeSpan.FromSeconds(10));

    private static string Response(long id, string body) => "{\"jsonrpc\":\"2.0\"," + body + ",\"id\":" + id + "}";

    private static async Task ConnectAsync(KodiWebSocketNotificationClient client, LoopbackWebSocketServer server)
    {
        var result = await client.ConnectAsync(KodiWebSocketEndpoint.FromHost("127.0.0.1", server.Port, secure: false));
        Assert.Equal(KodiWebSocketConnectOutcome.Connected, result.Outcome);
    }

    private static Task SendTextAsync(WebSocket socket, string payload) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(payload), WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);

    /// <summary>Liest genau eine Anfrage und gibt ihre ID zurück; fremde Methoden gelten als Fehler.</summary>
    private static async Task<long> ReadRequestAsync(WebSocket socket, string expectedMethod)
    {
        var request = await ReceiveTextAsync(socket);
        using var document = JsonDocument.Parse(request);
        var root = document.RootElement;
        Assert.Equal("2.0", root.GetProperty("jsonrpc").GetString());
        Assert.Equal(expectedMethod, root.GetProperty("method").GetString());
        Assert.Equal(JsonValueKind.Number, root.GetProperty("id").ValueKind);
        var id = root.GetProperty("id").GetInt64();
        Assert.True(id > 0);
        Assert.Equal(3, root.EnumerateObject().Count());
        return id;
    }

    private static async Task<string> ReceiveTextAsync(WebSocket socket)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            var result = await socket.ReceiveAsync(chunk.AsMemory(), CancellationToken.None);
            Assert.NotEqual(WebSocketMessageType.Close, result.MessageType);
            buffer.Write(chunk, 0, result.Count);
            if (result.EndOfMessage)
            {
                return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
            }
        }
    }
}

