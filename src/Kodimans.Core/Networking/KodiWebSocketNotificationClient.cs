using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

namespace Kodimans.Core.Networking;

public enum KodiWebSocketConnectOutcome
{
    Connected,
    AuthenticationRequired,
    RejectedByServer,
    Unreachable,
    Timeout,
}

/// <summary>Ergebnis eines Verbindungsversuchs ohne Serverdetails, Hostnamen oder Ausnahmetexte.</summary>
public sealed record KodiWebSocketConnectResult(KodiWebSocketConnectOutcome Outcome);

/// <summary>Ergebnis eines Lesevorgangs. <c>InvalidMessage</c> steht für einen Binärframe als Protokollverstoß.</summary>
public enum KodiNotificationReadOutcome
{
    Notification,
    ClosedByServer,
    InvalidMessage,
    MessageTooLarge,
    TransportError,
}

/// <summary>Ergebnis eines Lesevorgangs. Nur bei <c>Notification</c> ist eine Nachricht enthalten.</summary>
public sealed record KodiNotificationReadResult(KodiNotificationReadOutcome Outcome, KodiNotification? Notification)
{
    public static KodiNotificationReadResult FromNotification(KodiNotification notification) =>
        new(KodiNotificationReadOutcome.Notification, notification);
}

/// <summary>
/// Liest JSON-RPC-Notifications über eine ausdrücklich aufgebaute WebSocket-Sitzung.
/// </summary>
/// <remarks>
/// Grenzen: genau eine Sitzung je Instanz, höchstens 64 KiB je Nachricht, kein
/// Wiederaufbau, keine Wiederverbindung, kein Senden von Anfragen und keine
/// Discovery. Der Server wird nicht als Kodi authentifiziert; Transportfehler,
/// Binärframes und Übergröße beenden die Sitzung, Textnachrichten ohne passende
/// Form werden verworfen. Ausnahmetexte, Nutzdaten und
/// Zugangsdaten werden weder protokolliert noch in Ergebnissen weitergegeben.
/// Optional übergebene Basic-Zugangsdaten gelten für einen Verbindungsaufbau und
/// liegen während des Aufbaus temporär als Kopfzeile im Arbeitsspeicher; die
/// verwalteten Zeichenketten können anschließend nicht sicher überschrieben werden.
/// </remarks>
public sealed class KodiWebSocketNotificationClient : IAsyncDisposable
{
    public const int MaximumMessageBytes = 64 * 1024;

    private readonly TimeSpan timeout;
    private ClientWebSocket? socket;

    public KodiWebSocketNotificationClient(TimeSpan? timeout = null)
    {
        this.timeout = timeout ?? TimeSpan.FromSeconds(10);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(1))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }
    }

    public bool IsConnected => socket is { State: WebSocketState.Open };

    public async Task<KodiWebSocketConnectResult> ConnectAsync(
        KodiWebSocketEndpoint endpoint,
        KodiBasicCredentials? credentials = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        cancellationToken.ThrowIfCancellationRequested();
        if (socket is not null)
        {
            throw new InvalidOperationException("Es besteht bereits eine WebSocket-Sitzung.");
        }

        var candidate = new ClientWebSocket();
        candidate.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
        candidate.Options.CollectHttpResponseDetails = true;
        if (credentials is not null)
        {
            candidate.Options.SetRequestHeader("Authorization", CreateBasicHeader(credentials));
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            await candidate.ConnectAsync(endpoint.Uri, limit.Token).ConfigureAwait(false);
            socket = candidate;
            return new(KodiWebSocketConnectOutcome.Connected);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            candidate.Dispose();
            throw;
        }
        catch (OperationCanceledException)
        {
            candidate.Dispose();
            return new(KodiWebSocketConnectOutcome.Timeout);
        }
        catch (WebSocketException ex)
        {
            var outcome = ClassifyFailure(candidate, ex);
            candidate.Dispose();
            return new(outcome);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException or InvalidOperationException)
        {
            candidate.Dispose();
            return new(KodiWebSocketConnectOutcome.Unreachable);
        }
    }

    public async Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        var current = socket ?? throw new InvalidOperationException("Es besteht keine WebSocket-Sitzung.");
        cancellationToken.ThrowIfCancellationRequested();
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        try
        {
            while (true)
            {
                var result = await current.ReceiveAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await CloseQuietlyAsync().ConfigureAwait(false);
                    return new(KodiNotificationReadOutcome.ClosedByServer, null);
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    await AbortAsync().ConfigureAwait(false);
                    return new(KodiNotificationReadOutcome.InvalidMessage, null);
                }

                if (buffer.Length + result.Count > MaximumMessageBytes)
                {
                    await AbortAsync().ConfigureAwait(false);
                    return new(KodiNotificationReadOutcome.MessageTooLarge, null);
                }

                buffer.Write(chunk, 0, result.Count);
                if (!result.EndOfMessage)
                {
                    continue;
                }

                if (KodiNotificationParser.TryParse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), out var notification))
                {
                    return KodiNotificationReadResult.FromNotification(notification!);
                }

                // Kodi erzeugt z. B. über JSONRPC.NotifyAll freie Methodennamen (Other.<Text>).
                // Formal unpassende Textnachrichten werden deshalb verworfen, ohne die Sitzung zu beenden.
                buffer.SetLength(0);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            await AbortAsync().ConfigureAwait(false);
            return new(KodiNotificationReadOutcome.TransportError, null);
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or SocketException)
        {
            await AbortAsync().ConfigureAwait(false);
            return new(KodiNotificationReadOutcome.TransportError, null);
        }
    }

    /// <summary>
    /// Beendet die Sitzung best effort mit normalem Schließen; Fehler und abgelaufene
    /// Zeitlimits werden nicht weitergereicht, damit das Schließen nie blockiert.
    /// </summary>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        var current = socket;
        if (current is null)
        {
            return;
        }

        socket = null;
        try
        {
            if (current.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                limit.CancelAfter(timeout);
                await current.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or IOException or ObjectDisposedException)
        {
        }
        finally
        {
            current.Dispose();
        }
    }

    private static string CreateBasicHeader(KodiBasicCredentials credentials)
    {
        var bytes = Encoding.UTF8.GetBytes(credentials.UserName + ":" + credentials.Password);
        try
        {
            return "Basic " + Convert.ToBase64String(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static KodiWebSocketConnectOutcome ClassifyFailure(ClientWebSocket candidate, WebSocketException failure)
    {
        HttpStatusCode? status;
        try
        {
            status = candidate.HttpStatusCode;
        }
        catch (Exception ex) when (ex is InvalidOperationException or WebSocketException)
        {
            status = null;
        }

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return KodiWebSocketConnectOutcome.AuthenticationRequired;
        }

        return HasSocketFailure(failure) ? KodiWebSocketConnectOutcome.Unreachable : KodiWebSocketConnectOutcome.RejectedByServer;
    }

    private static bool HasSocketFailure(Exception? failure)
    {
        for (var current = failure; current is not null; current = current.InnerException)
        {
            if (current is SocketException)
            {
                return true;
            }
        }

        return false;
    }

    private Task AbortAsync()
    {
        var current = socket;
        socket = null;
        if (current is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            current.Abort();
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException)
        {
        }

        current.Dispose();
        return Task.CompletedTask;
    }

    private async Task CloseQuietlyAsync()
    {
        var current = socket;
        socket = null;
        if (current is null)
        {
            return;
        }

        try
        {
            if (current.State == WebSocketState.CloseReceived)
            {
                using var limit = new CancellationTokenSource(timeout);
                await current.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or IOException or ObjectDisposedException)
        {
        }
        finally
        {
            current.Dispose();
        }
    }


    public async ValueTask DisposeAsync() => await CloseAsync(CancellationToken.None).ConfigureAwait(false);
}
