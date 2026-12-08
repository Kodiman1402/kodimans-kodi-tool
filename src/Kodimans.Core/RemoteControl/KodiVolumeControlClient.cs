using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

/// <summary>Fixed outcome of one explicitly requested volume request.</summary>
public enum KodiVolumeControlState { Accepted, Rejected, Unavailable, OutcomeUnknown }

/// <summary>
/// Ergebnis einer Lautstärkeabfrage. <see cref="Volume"/> ist nur gesetzt, wenn Kodi einen
/// ganzzahligen Wert von 0 bis 100 bestätigt hat; sonst bleibt der Wert unbekannt.
/// </summary>
public sealed record KodiVolumeStatus(KodiVolumeControlState State, int? Volume);

/// <summary>
/// Ein ausdrücklich ausgelöstes <c>Application.GetVolume</c>/<c>Application.SetVolume</c> gegen
/// einen Endpunkt. Berechtigung (<c>readdata</c>/<c>controlplayback</c>) und die genaue Methode
/// werden unmittelbar vor jeder Anfrage erneut geprüft, wie beim Playback-Client. Keine
/// Wiederholung, keine Umleitung, keine Cookies, keine Speicherung von Zugangsdaten.
/// Prüfung und Wirkung sind Momentaufnahmen und nicht atomar.
/// </summary>
public sealed class KodiVolumeControlClient : IDisposable
{
    private const int MaxBytes = 64 * 1024;
    private readonly KodiHttpEndpoint endpoint;
    private readonly HttpClient client;
    private readonly TimeSpan timeout;
    private long nextId;

    public KodiVolumeControlClient(KodiHttpEndpoint endpoint, TimeSpan? timeout = null, HttpMessageHandler? handler = null)
    {
        this.endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        this.timeout = timeout ?? TimeSpan.FromSeconds(5);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(1)) throw new ArgumentOutOfRangeException(nameof(timeout));
        client = new HttpClient(handler ?? new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseDefaultCredentials = false,
            UseProxy = false
        }, true)
        { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
    }

    /// <summary>
    /// Liest die aktuelle Lautstärke. Nur eine bestätigte ganzzahlige Antwort zwischen 0 und 100
    /// gilt als <see cref="KodiVolumeControlState.Accepted"/>; eine abweichende oder fehlende
    /// Antwort liefert keinen Wert.
    /// Gelesen wird über <c>Application.GetProperties</c> mit dem Feld <c>volume</c>, weil Kodi 21
    /// die frühere Methode <c>Application.GetVolume</c> nicht mehr kennt (Antwort: „Method not
    /// found“, -32601).
    /// </summary>
    public async Task<KodiVolumeStatus> ReadAsync(KodiBasicCredentials? credentials = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsVerifiedAsync("Application.GetProperties", "ReadData", "readdata", credentials, cancellationToken).ConfigureAwait(false))
            return new(KodiVolumeControlState.Unavailable, null);
        var result = await CallAsync("Application.GetProperties", new { properties = new[] { "volume" } },
            credentials, cancellationToken, false).ConfigureAwait(false);
        if (result.Error) return new(KodiVolumeControlState.Rejected, null);
        if (!result.Success || result.Value.ValueKind != JsonValueKind.Object ||
            !result.Value.TryGetProperty("volume", out var volume) || volume.ValueKind != JsonValueKind.Number ||
            !volume.TryGetInt32(out var value) || value is < 0 or > 100)
            return new(KodiVolumeControlState.OutcomeUnknown, null);
        return new(KodiVolumeControlState.Accepted, value);
    }

    /// <summary>
    /// Setzt die Lautstärke auf einen Wert von 0 bis 100 oder einen Schritt
    /// (<c>increment</c>/<c>decrement</c>). Ein Abbruch vor dem Senden wirft; nach dem Senden
    /// ist ein Abbruch als ungewiss gemeldet.
    /// </summary>
    public async Task<KodiVolumeControlState> SetAsync(KodiVolumeArgument volume,
        KodiBasicCredentials? credentials = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsVerifiedAsync("Application.SetVolume", "ControlPlayback", "controlplayback", credentials, cancellationToken).ConfigureAwait(false))
            return KodiVolumeControlState.Unavailable;
        object parameters = volume.IsAbsolute
            ? new { volume = volume.AbsoluteValue }
            : new { volume = volume.Step > 0 ? "increment" : "decrement" };
        cancellationToken.ThrowIfCancellationRequested();
        var result = await CallAsync("Application.SetVolume", parameters, credentials, cancellationToken, true).ConfigureAwait(false);
        if (result.Error) return KodiVolumeControlState.Rejected;
        if (!result.Success) return KodiVolumeControlState.OutcomeUnknown;
        if (result.Value.ValueKind == JsonValueKind.Number && result.Value.TryGetInt32(out var value) && value is >= 0 and <= 100)
            return KodiVolumeControlState.Accepted;
        // Kodi nennt bei Schrittbefehlen den neuen Wert; manche Fassungen geben das Kürzel zurück.
        if (!volume.IsAbsolute && result.Value.ValueKind == JsonValueKind.String &&
            result.Value.GetString() is "increment" or "decrement")
            return KodiVolumeControlState.Accepted;
        return KodiVolumeControlState.OutcomeUnknown;
    }

    /// <summary>Prüft Berechtigung und genaue Methode unmittelbar vor der Anfrage.</summary>
    private async Task<bool> IsVerifiedAsync(string method, string permission, string permissionKey,
        KodiBasicCredentials? credentials, CancellationToken token)
    {
        var permissions = await CallAsync("JSONRPC.Permission", null, credentials, token, false).ConfigureAwait(false);
        if (!permissions.Success || permissions.Value.ValueKind != JsonValueKind.Object ||
            !HasPermission(permissions.Value, permissionKey))
            return false;
        var description = await CallAsync("JSONRPC.Introspect", new
        {
            getdescriptions = false,
            getmetadata = true,
            filterbytransport = true,
            filter = new { id = method, type = "method", getreferences = false }
        }, credentials, token, false).ConfigureAwait(false);
        return description.Success && description.Value.ValueKind == JsonValueKind.Object &&
            description.Value.TryGetProperty("methods", out var methods) && methods.ValueKind == JsonValueKind.Object &&
            methods.TryGetProperty(method, out var item) && item.ValueKind == JsonValueKind.Object &&
            item.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "method" &&
            item.TryGetProperty("permission", out var value) && value.ValueKind == JsonValueKind.String &&
            string.Equals(value.GetString(), permission, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Liest genau den genannten Schlüssel; widersprüchliche Duplikate gelten nie als Erlaubnis.
    /// Kodi 21 nennt Schlüssel teils großgeschrieben, deshalb wird ohne Beachtung der Schreibung verglichen.
    /// </summary>
    private static bool HasPermission(JsonElement value, string key)
    {
        bool? granted = null;
        foreach (var item in value.EnumerateObject())
        {
            if (!string.Equals(item.Name, key, StringComparison.OrdinalIgnoreCase)) continue;
            if (item.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
            var current = item.Value.GetBoolean();
            if (granted.HasValue && granted.Value != current) return false;
            granted = current;
        }
        return granted == true;
    }

    private readonly record struct RpcResult(bool Success, bool Error, JsonElement Value);
    private async Task<RpcResult> CallAsync(string method, object? parameters, KodiBasicCredentials? credentials,
        CancellationToken token, bool dispatched)
    {
        token.ThrowIfCancellationRequested();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(timeout);
        long id = Interlocked.Increment(ref nextId);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.JsonRpcUri);
        if (credentials is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(credentials.UserName + ":" + credentials.Password);
            try { request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes)); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        var body = parameters is null ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, id }) :
            JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters, id });
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxBytes) return default;
            await using var stream = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
            using var buffer = new MemoryStream(); var chunk = new byte[8192];
            while (true)
            {
                var read = await stream.ReadAsync(chunk.AsMemory(), limit.Token).ConfigureAwait(false);
                if (read == 0) break;
                if (buffer.Length + read > MaxBytes) return default;
                buffer.Write(chunk, 0, read);
            }
            using var json = JsonDocument.Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), new JsonDocumentOptions { MaxDepth = 16 });
            limit.Token.ThrowIfCancellationRequested();
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("jsonrpc", out var version) ||
                version.ValueKind != JsonValueKind.String || version.GetString() != "2.0" ||
                !root.TryGetProperty("id", out var responseId) || responseId.ValueKind != JsonValueKind.Number ||
                !responseId.TryGetInt64(out var parsed) || parsed != id) return default;
            if (root.TryGetProperty("error", out var error))
                return error.ValueKind == JsonValueKind.Object && !root.TryGetProperty("result", out _) &&
                    error.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out _) &&
                    error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String ? new(false, true, default) : default;
            return root.TryGetProperty("result", out var value) ? new(true, false, value.Clone()) : default;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested && !dispatched) { throw; }
        catch (OperationCanceledException) { return default; }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException) { return default; }
    }

    public void Dispose() => client.Dispose();
}
