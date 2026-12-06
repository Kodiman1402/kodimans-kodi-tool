using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

public enum KodiPlaybackAction { PlayPause, Stop }
public enum KodiPlaybackControlState { Accepted, Rejected, NoActivePlayer, AmbiguousPlayers, PlayerChanged, Unavailable, OutcomeUnknown }

/// <summary>One explicitly requested action. Checks are snapshots and cannot be atomic with execution.</summary>
public sealed class KodiPlaybackControlClient : IDisposable
{
    private const int MaxBytes = 64 * 1024;
    private readonly KodiHttpEndpoint endpoint;
    private readonly HttpClient client;
    private readonly TimeSpan timeout;
    private long nextId;

    public KodiPlaybackControlClient(KodiHttpEndpoint endpoint, TimeSpan? timeout = null, HttpMessageHandler? handler = null)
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

    /// <summary>Requires an explicitly selected player ID, and independently rechecks it immediately before sending.</summary>
    public async Task<KodiPlaybackControlState> ExecuteAsync(KodiPlaybackAction action, int selectedPlayerId,
        KodiBasicCredentials? credentials = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));
        if (selectedPlayerId < 0) throw new ArgumentOutOfRangeException(nameof(selectedPlayerId));
        var method = action == KodiPlaybackAction.PlayPause ? "Player.PlayPause" : "Player.Stop";
        var permissions = await CallAsync("JSONRPC.Permission", null, credentials, cancellationToken, false).ConfigureAwait(false);
        if (!permissions.Success || permissions.Value.ValueKind != JsonValueKind.Object || !HasPermission(permissions.Value))
            return KodiPlaybackControlState.Unavailable;
        var description = await CallAsync("JSONRPC.Introspect", new
        {
            getdescriptions = false,
            getmetadata = true,
            filterbytransport = true,
            filter = new { id = method, type = "method", getreferences = false }
        }, credentials, cancellationToken, false).ConfigureAwait(false);
        if (!description.Success || description.Value.ValueKind != JsonValueKind.Object ||
            !description.Value.TryGetProperty("methods", out var methods) || methods.ValueKind != JsonValueKind.Object ||
            !methods.TryGetProperty(method, out var item) || item.ValueKind != JsonValueKind.Object ||
            !item.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "method" ||
            !item.TryGetProperty("permission", out var permission) || permission.ValueKind != JsonValueKind.String ||
            !string.Equals(permission.GetString(), "ControlPlayback", StringComparison.OrdinalIgnoreCase))
            return KodiPlaybackControlState.Unavailable;
        var active = await CallAsync("Player.GetActivePlayers", null, credentials, cancellationToken, false).ConfigureAwait(false);
        if (!active.Success || active.Value.ValueKind != JsonValueKind.Array) return KodiPlaybackControlState.Unavailable;
        if (active.Value.GetArrayLength() == 0) return KodiPlaybackControlState.NoActivePlayer;
        if (active.Value.GetArrayLength() != 1) return KodiPlaybackControlState.AmbiguousPlayers;
        var player = active.Value[0];
        if (player.ValueKind != JsonValueKind.Object || !player.TryGetProperty("playerid", out var id) ||
            id.ValueKind != JsonValueKind.Number || !id.TryGetInt32(out var actual) || actual < 0)
            return KodiPlaybackControlState.Unavailable;
        if (actual != selectedPlayerId) return KodiPlaybackControlState.PlayerChanged;
        cancellationToken.ThrowIfCancellationRequested();
        var result = await CallAsync(method, new { playerid = selectedPlayerId }, credentials, cancellationToken, true).ConfigureAwait(false);
        if (result.Error) return KodiPlaybackControlState.Rejected;
        if (!result.Success) return KodiPlaybackControlState.OutcomeUnknown;
        if (action == KodiPlaybackAction.Stop)
            return result.Value.ValueKind == JsonValueKind.String && result.Value.GetString() == "OK" ? KodiPlaybackControlState.Accepted : KodiPlaybackControlState.OutcomeUnknown;
        return result.Value.ValueKind == JsonValueKind.Object && result.Value.TryGetProperty("speed", out var speed) &&
            speed.ValueKind == JsonValueKind.Number && speed.TryGetInt32(out _) ? KodiPlaybackControlState.Accepted : KodiPlaybackControlState.OutcomeUnknown;
    }

    private static bool HasPermission(JsonElement value)
    {
        bool? granted = null;
        foreach (var item in value.EnumerateObject())
        {
            if (item.Name != "controlplayback" && item.Name != "ControlPlayback") continue;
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
