using Kodimans.Core.Networking;

namespace Kodimans.App;

/// <summary>
/// Eine ausdrücklich aufgebaute Netzwerksitzung: Sie empfängt JSON-RPC-Notifications und
/// erlaubt genau eine parameterlose, fest geprüfte Anfrage (<c>JSONRPC.Ping</c>). Zugangsdaten
/// gelten ausschließlich für den Aufbau; der Server wird nicht als Kodi authentifiziert.
/// </summary>
public interface IKodiNotificationSession : IAsyncDisposable
{
    bool IsConnected { get; }

    Task<KodiWebSocketConnectResult> ConnectAsync(
        KodiWebSocketEndpoint endpoint,
        KodiBasicCredentials? credentials,
        CancellationToken cancellationToken);

    Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Sendet eine parameterlose Anfrage (der Methodenname wird vor dem Senden geprüft) und
    /// liefert den formal geprüften Ausgang ohne Servertexte. Während der Anfrage eintreffende
    /// Notifications gehen nicht verloren.
    /// </summary>
    Task<KodiJsonRpcCallResult> SendRequestAsync(string method, CancellationToken cancellationToken);

    Task CloseAsync(CancellationToken cancellationToken);
}

/// <summary>Dünner Adapter um den geprüften Client; er ergänzt keine eigene Netzwerklogik.</summary>
public sealed class KodiNotificationSession : IKodiNotificationSession
{
    private readonly KodiWebSocketNotificationClient client = new();

    public bool IsConnected => client.IsConnected;

    public Task<KodiWebSocketConnectResult> ConnectAsync(
        KodiWebSocketEndpoint endpoint,
        KodiBasicCredentials? credentials,
        CancellationToken cancellationToken) =>
        client.ConnectAsync(endpoint, credentials, cancellationToken);

    public Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken) =>
        client.ReceiveAsync(cancellationToken);

    public Task<KodiJsonRpcCallResult> SendRequestAsync(string method, CancellationToken cancellationToken) =>
        client.SendRequestAsync(method, cancellationToken);

    public Task CloseAsync(CancellationToken cancellationToken) =>
        client.CloseAsync(cancellationToken);

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
