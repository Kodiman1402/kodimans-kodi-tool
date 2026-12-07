using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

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
/// Wiederaufbau und keine Wiederverbindung innerhalb der Sitzung sowie keine Discovery.
/// Je Sitzung läuft genau eine Empfängerschleife (Nachrichtenpumpe): Sie ordnet
/// Antworten den wartenden Anfragen zu und legt Notifications in einem begrenzten Puffer
/// (128 Einträge, Rückstau statt Verlust; ein voller Puffer verzögert auch Antworten, deshalb
/// muss der Leser fortlaufend lesen) für <see cref="ReceiveAsync"/> ab. Dadurch
/// können Lesen und Anfragen gleichzeitig genutzt werden. Anfragen laufen ausschließlich
/// serialisiert über <see cref="SendRequestAsync"/>; während einer Anfrage eintreffende
/// Notifications werden zusätzlich mit dem Ergebnis zurückgegeben. Der Server wird nicht
/// als Kodi authentifiziert; Transportfehler, Binärframes und Übergröße beenden die
/// Sitzung, Textnachrichten ohne passende Form werden verworfen. Ausnahmetexte,
/// Nutzdaten und Zugangsdaten werden weder protokolliert noch in Ergebnissen
/// weitergegeben. Optional übergebene Basic-Zugangsdaten gelten für einen
/// Verbindungsaufbau und liegen während des Aufbaus temporär als Kopfzeile im
/// Arbeitsspeicher; die verwalteten Zeichenketten können anschließend nicht sicher
/// überschrieben werden.
/// </remarks>
public sealed class KodiWebSocketNotificationClient : IAsyncDisposable
{
    public const int MaximumMessageBytes = 64 * 1024;

    /// <summary>Obergrenze des Notifications-Puffers zwischen Empfängerschleife und Leser.</summary>
    public const int MaximumBufferedNotifications = 128;

    private readonly TimeSpan timeout;
    private readonly SemaphoreSlim requestGate = new(1, 1);
    private readonly Channel<KodiNotification> notifications = Channel.CreateBounded<KodiNotification>(
        new BoundedChannelOptions(MaximumBufferedNotifications)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait,
        });

    private ClientWebSocket? socket;
    private CancellationTokenSource? pumpCancellation;
    private Task? pump;
    private PendingRequest? pending;
    private int terminalOutcome = (int)KodiNotificationReadOutcome.TransportError;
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
            var cancellation = new CancellationTokenSource();
            pumpCancellation = cancellation;
            pump = PumpAsync(candidate, cancellation.Token);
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

    /// <summary>
    /// Liefert die nächste Notification aus dem begrenzten Puffer der Empfängerschleife.
    /// Der Aufruf läuft nicht mehr exklusiv zum Senden: <see cref="SendRequestAsync"/>
    /// kann gleichzeitig genutzt werden. Endet die Sitzung, liefert der Aufruf den Ausgang
    /// des Endes (z. B. Verbindung durch den Server geschlossen) ohne Ausnahme; ohne
    /// bestehende Sitzung wird eine <see cref="InvalidOperationException"/> ausgelöst.
    /// </summary>
    public async Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        if (socket is null)
        {
            throw new InvalidOperationException("Es besteht keine WebSocket-Sitzung.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        while (true)
        {
            if (notifications.Reader.TryRead(out var notification))
            {
                return KodiNotificationReadResult.FromNotification(notification);
            }

            if (!await notifications.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return new((KodiNotificationReadOutcome)Volatile.Read(ref terminalOutcome), null);
            }
        }
    }

    /// <summary>
    /// Sendet genau eine parameterlose Anfrage und wartet auf die Antwort mit passender
    /// ID. Anfragen laufen serialisiert; während der Anfrage eintreffende Notifications
    /// werden mit dem Ergebnis zurückgegeben und zusätzlich über
    /// <see cref="ReceiveAsync"/> bereitgestellt. Es gibt keine automatische Wiederholung:
    /// Nach einem Zeitlimit bleibt offen, ob der Server die Anfrage ausgeführt hat. Ein
    /// Zeitlimit oder eine abgebrochene Anfrage beendet die Sitzung; danach ist ein neuer
    /// Verbindungsaufbau nötig.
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
        await requestGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (current.State != WebSocketState.Open)
            {
                return new(KodiJsonRpcCallOutcome.NotConnected);
            }

            var id = Interlocked.Increment(ref lastRequestId);
            var request = new PendingRequest(id);
            Volatile.Write(ref pending, request);
            var payload = JsonSerializer.SerializeToUtf8Bytes(new { jsonrpc = "2.0", method, id });
            try
            {
                await current.SendAsync(payload, WebSocketMessageType.Text, endOfMessage: true, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or SocketException or InvalidOperationException)
            {
                ClearPending(request);
                await AbortAsync().ConfigureAwait(false);
                return new(KodiJsonRpcCallOutcome.TransportError) { Notifications = request.Snapshot() };
            }

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(timeout);
            try
            {
                return await request.Completion.WaitAsync(limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                ClearPending(request);
                await AbortAsync().ConfigureAwait(false);
                throw;
            }
            catch (OperationCanceledException)
            {
                // Zeitlimit: Das Ergebnis bleibt ungewiss; die Sitzung ist nach dem Abbruch nicht mehr nutzbar.
                ClearPending(request);
                await AbortAsync().ConfigureAwait(false);
                return new(KodiJsonRpcCallOutcome.Timeout) { Notifications = request.Snapshot() };
            }
        }
        finally
        {
            requestGate.Release();
        }
    }

    private void ClearPending(PendingRequest request) => Interlocked.CompareExchange(ref pending, null, request);

    private void Complete(PendingRequest request, KodiJsonRpcResponse response)
    {
        Interlocked.CompareExchange(ref pending, null, request);
        request.TrySetResponse(response);
    }

    /// <summary>
    /// Einzige Empfängerschleife der Sitzung. Sie liest fortlaufend und verteilt Antworten
    /// mit passender ID an die wartende Anfrage sowie Notifications an die wartende
    /// Anfrage und an den begrenzten Puffer für <see cref="ReceiveAsync"/>. Fremde
    /// Antwort-IDs und formal unpassende Texte werden verworfen. Der Puffer arbeitet mit
    /// Rückstau (begrenzt), damit ein langsamer Leser keine Nachrichten verliert.
    /// </summary>
    private async Task PumpAsync(WebSocket current, CancellationToken cancellationToken)
    {
        var outcome = KodiNotificationReadOutcome.TransportError;
        try
        {
            while (true)
            {
                var message = await ReadMessageAsync(current, cancellationToken).ConfigureAwait(false);
                if (message.Outcome == KodiNotificationReadOutcome.ClosedByServer)
                {
                    outcome = KodiNotificationReadOutcome.ClosedByServer;
                    await CloseQuietlyAsync().ConfigureAwait(false);
                    return;
                }

                if (message.Outcome is KodiNotificationReadOutcome.InvalidMessage or KodiNotificationReadOutcome.MessageTooLarge)
                {
                    outcome = message.Outcome;
                    await AbortAsync().ConfigureAwait(false);
                    return;
                }

                if (Volatile.Read(ref pending) is { } request
                    && KodiJsonRpcResponseParser.TryParse(message.Payload, request.Id, out var response))
                {
                    Complete(request, response!);
                    continue;
                }

                // Kodi erzeugt z. B. über JSONRPC.NotifyAll freie Methodennamen (Other.<Text>).
                // Formal unpassende Textnachrichten werden deshalb verworfen, ohne die Sitzung zu beenden.
                if (KodiNotificationParser.TryParse(message.Payload, out var notification))
                {
                    Volatile.Read(ref pending)?.AddNotification(notification!);
                    await notifications.Writer.WriteAsync(notification!, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or SocketException or InvalidOperationException)
        {
        }
        finally
        {
            Volatile.Write(ref terminalOutcome, (int)outcome);
            socket = null;
            notifications.Writer.TryComplete();
            var open = Interlocked.Exchange(ref pending, null);
            open?.TrySetOutcome(ToCallOutcome(outcome));
            var cancellation = Interlocked.Exchange(ref pumpCancellation, null);
            cancellation?.Dispose();
            try
            {
                current.Dispose();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    private static KodiJsonRpcCallOutcome ToCallOutcome(KodiNotificationReadOutcome outcome) => outcome switch
    {
        KodiNotificationReadOutcome.ClosedByServer => KodiJsonRpcCallOutcome.ClosedByServer,
        KodiNotificationReadOutcome.InvalidMessage => KodiJsonRpcCallOutcome.InvalidMessage,
        KodiNotificationReadOutcome.MessageTooLarge => KodiJsonRpcCallOutcome.MessageTooLarge,
        _ => KodiJsonRpcCallOutcome.TransportError,
    };

    /// <summary>Offene Anfrage mit den während ihrer Laufzeit eingetroffenen Notifications.</summary>
    private sealed class PendingRequest(long id)
    {
        private readonly object sync = new();
        private readonly List<KodiNotification> collected = [];
        private readonly TaskCompletionSource<KodiJsonRpcCallResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public long Id { get; } = id;

        public Task<KodiJsonRpcCallResult> Completion => completion.Task;

        public void AddNotification(KodiNotification notification)
        {
            lock (sync)
            {
                collected.Add(notification);
            }
        }

        public IReadOnlyList<KodiNotification> Snapshot()
        {
            lock (sync)
            {
                return collected.Count == 0 ? [] : collected.ToArray();
            }
        }

        public void TrySetResponse(KodiJsonRpcResponse response)
        {
            completion.TrySetResult(new KodiJsonRpcCallResult(response.Outcome, response.ErrorCode, response.ResultText)
            {
                Notifications = Snapshot(),
            });
        }

        public void TrySetOutcome(KodiJsonRpcCallOutcome outcome)
        {
            completion.TrySetResult(new KodiJsonRpcCallResult(outcome) { Notifications = Snapshot() });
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
    /// Zeitlimits werden nicht weitergereicht, damit das Schließen nie blockiert. Offene
    /// Leser werden mit <see cref="KodiNotificationReadOutcome.ClosedByServer"/> geweckt.
    /// </summary>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        var current = socket;
        if (current is null)
        {
            notifications.Writer.TryComplete();
            return;
        }

        socket = null;
        Volatile.Write(ref terminalOutcome, (int)KodiNotificationReadOutcome.ClosedByServer);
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
            notifications.Writer.TryComplete();
            CancelPump();
            current.Dispose();
        }
    }

    private void CancelPump()
    {
        var cancellation = pumpCancellation;
        if (cancellation is null)
        {
            return;
        }

        try
        {
            cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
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
        CancelPump();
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


    public async ValueTask DisposeAsync()
    {
        await CloseAsync(CancellationToken.None).ConfigureAwait(false);
        var running = Interlocked.Exchange(ref pump, null);
        if (running is null)
        {
            return;
        }

        try
        {
            await running.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
        }
    }
}
