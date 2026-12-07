using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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
/// Liest JSON-RPC-Notifications und führt einzelne JSON-RPC-Anfragen über eine
/// ausdrücklich aufgebaute WebSocket-Sitzung aus.
/// </summary>
/// <remarks>
/// Grenzen: genau eine Sitzung je Instanz, höchstens 64 KiB je Nachricht, kein
/// Wiederaufbau, keine Wiederverbindung und keine Discovery. Anfragen laufen
/// ausschließlich serialisiert über <see cref="SendRequestAsync"/>; während einer
/// Anfrage eintreffende Notifications werden mit dem Ergebnis zurückgegeben. Der
/// Server wird nicht als Kodi authentifiziert; Transportfehler, Binärframes und
/// Übergröße beenden die Sitzung, Textnachrichten ohne passende Form werden
/// verworfen. Ausnahmetexte, Nutzdaten und Zugangsdaten werden weder protokolliert
/// noch in Ergebnissen weitergegeben. Optional übergebene Basic-Zugangsdaten gelten
/// für einen Verbindungsaufbau und liegen während des Aufbaus temporär als Kopfzeile
/// im Arbeitsspeicher; die verwalteten Zeichenketten können anschließend nicht sicher
/// überschrieben werden.
/// </remarks>
public sealed class KodiWebSocketNotificationClient : IAsyncDisposable
{
    public const int MaximumMessageBytes = 64 * 1024;

    private readonly TimeSpan timeout;
    private readonly SemaphoreSlim receiveGate = new(1, 1);
    private ClientWebSocket? socket;
    private long lastRequestId = Random.Shared.NextInt64(1, 1_000_000);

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
        await receiveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReceiveCoreAsync(current, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            receiveGate.Release();
        }
    }

    /// <summary>
    /// Sendet genau eine parameterlose Anfrage und wartet auf die Antwort mit passender
    /// ID. Anfragen laufen serialisiert; während der Anfrage eintreffende Notifications
    /// werden mit dem Ergebnis zurückgegeben, statt verloren zu gehen. Es gibt keine
    /// automatische Wiederholung: Nach einem Zeitlimit bleibt offen, ob der Server die
    /// Anfrage ausgeführt hat. Ein Zeitlimit oder eine abgebrochene Anfrage beendet die
    /// Sitzung, weil <see cref="ClientWebSocket"/> ein abgebrochenes Empfangen nicht
    /// fortsetzbar macht; danach ist ein neuer Verbindungsaufbau nötig.
    /// </summary>
    public async Task<KodiJsonRpcCallResult> SendRequestAsync(string method, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(method);
        if (!KodiNotificationParser.IsValidMethodName(method))
        {
            throw new ArgumentException("Der Methodenname ist ungültig.", nameof(method));
        }

        var current = socket ?? throw new InvalidOperationException("Es besteht keine WebSocket-Sitzung.");
        cancellationToken.ThrowIfCancellationRequested();
        var id = Interlocked.Increment(ref lastRequestId);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { jsonrpc = "2.0", method, id });
        var notifications = new List<KodiNotification>();
        await receiveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (current.State != WebSocketState.Open)
            {
                return new(KodiJsonRpcCallOutcome.NotConnected);
            }

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(timeout);
            try
            {
                await current.SendAsync(payload, WebSocketMessageType.Text, endOfMessage: true, limit.Token).ConfigureAwait(false);
                while (true)
                {
                    var message = await ReadMessageAsync(current, limit.Token).ConfigureAwait(false);
                    switch (message.Outcome)
                    {
                        case KodiNotificationReadOutcome.ClosedByServer:
                            await CloseQuietlyAsync().ConfigureAwait(false);
                            return new(KodiJsonRpcCallOutcome.ClosedByServer) { Notifications = notifications };
                        case KodiNotificationReadOutcome.InvalidMessage:
                            await AbortAsync().ConfigureAwait(false);
                            return new(KodiJsonRpcCallOutcome.InvalidMessage) { Notifications = notifications };
                        case KodiNotificationReadOutcome.MessageTooLarge:
                            await AbortAsync().ConfigureAwait(false);
                            return new(KodiJsonRpcCallOutcome.MessageTooLarge) { Notifications = notifications };
                    }

                    if (KodiJsonRpcResponseParser.TryParse(message.Payload, id, out var response))
                    {
                        return new(response!.Outcome, response.ErrorCode, response.ResultText) { Notifications = notifications };
                    }

                    if (KodiNotificationParser.TryParse(message.Payload, out var notification))
                    {
                        notifications.Add(notification!);
                    }

                    // Fremde Antwort-IDs und formal unpassende Texte werden verworfen.
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                await AbortAsync().ConfigureAwait(false);
                throw;
            }
            catch (OperationCanceledException)
            {
                // Zeitlimit: Das Ergebnis bleibt ungewiss; die Sitzung ist nach dem Abbruch nicht mehr nutzbar.
                await AbortAsync().ConfigureAwait(false);
                return new(KodiJsonRpcCallOutcome.Timeout) { Notifications = notifications };
            }
            catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or SocketException or InvalidOperationException)
            {
                await AbortAsync().ConfigureAwait(false);
                return new(KodiJsonRpcCallOutcome.TransportError) { Notifications = notifications };
            }
        }
        finally
        {
            receiveGate.Release();
        }
    }

    private async Task<KodiNotificationReadResult> ReceiveCoreAsync(WebSocket current, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                var message = await ReadMessageAsync(current, cancellationToken).ConfigureAwait(false);
                switch (message.Outcome)
                {
                    case KodiNotificationReadOutcome.ClosedByServer:
                        await CloseQuietlyAsync().ConfigureAwait(false);
                        return new(KodiNotificationReadOutcome.ClosedByServer, null);
                    case KodiNotificationReadOutcome.InvalidMessage:
                    case KodiNotificationReadOutcome.MessageTooLarge:
                        await AbortAsync().ConfigureAwait(false);
                        return new(message.Outcome, null);
                }

                if (KodiNotificationParser.TryParse(message.Payload, out var notification))
                {
                    return KodiNotificationReadResult.FromNotification(notification!);
                }

                // Kodi erzeugt z. B. über JSONRPC.NotifyAll freie Methodennamen (Other.<Text>).
                // Formal unpassende Textnachrichten werden deshalb verworfen, ohne die Sitzung zu beenden.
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

    private readonly record struct ReadMessage(KodiNotificationReadOutcome Outcome, ReadOnlyMemory<byte> Payload);

    /// <summary>Liest genau eine Textnachricht vollständig; Transportfehler werden geworfen.</summary>
    private static async Task<ReadMessage> ReadMessageAsync(WebSocket current, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            var result = await current.ReceiveAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return new(KodiNotificationReadOutcome.ClosedByServer, ReadOnlyMemory<byte>.Empty);
            }

            if (result.MessageType != WebSocketMessageType.Text)
            {
                return new(KodiNotificationReadOutcome.InvalidMessage, ReadOnlyMemory<byte>.Empty);
            }

            if (buffer.Length + result.Count > MaximumMessageBytes)
            {
                return new(KodiNotificationReadOutcome.MessageTooLarge, ReadOnlyMemory<byte>.Empty);
            }

            buffer.Write(chunk, 0, result.Count);
            if (!result.EndOfMessage)
            {
                continue;
            }

            return new(KodiNotificationReadOutcome.Notification, buffer.ToArray());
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
