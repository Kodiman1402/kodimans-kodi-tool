using Kodimans.Core.Networking;

namespace Kodimans.App;

/// <summary>
/// Eine ausdrücklich aufgebaute Netzwerksitzung, die ausschließlich JSON-RPC-Notifications
/// empfängt. Es gibt keinen Wiederaufbau, keine Wiederverbindung und keinen Versand von
/// Anfragen; der Server wird nicht als Kodi authentifiziert.
/// </summary>
public interface IKodiNotificationSession : IAsyncDisposable
{
    bool IsConnected { get; }

    Task<KodiWebSocketConnectResult> ConnectAsync(
        KodiWebSocketEndpoint endpoint,
        KodiBasicCredentials? credentials,
        CancellationToken cancellationToken);

    Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken);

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

    public Task CloseAsync(CancellationToken cancellationToken) =>
        client.CloseAsync(cancellationToken);

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
