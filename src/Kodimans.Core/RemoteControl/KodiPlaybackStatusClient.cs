using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

public enum KodiPlaybackState { NoActivePlayers, Available, Partial, AuthenticationRequired, Unavailable }
public enum KodiPlaybackKind { Audio, Video, Picture }
public sealed record KodiPlaybackPlayer(int Id, KodiPlaybackKind Kind, int? Speed, double? Percentage,
    TimeSpan? Position, TimeSpan? Duration);
/// <summary>Point-in-time observation; playback can change between requests.</summary>
public sealed record KodiPlaybackStatus(KodiPlaybackState State, IReadOnlyList<KodiPlaybackPlayer> Players);

/// <summary>
/// One explicit read-only snapshot, no polling or control actions. Only fixed methods and
/// bounded numeric properties are returned. No titles, paths, URLs or server errors are exposed.
/// The presence of an empty player array is not inferred from a failed request.
/// </summary>
public sealed class KodiPlaybackStatusClient : IDisposable
{
    public const int MaximumResponseBytes = 64 * 1024;
    public const int MaximumPlayers = 16;
    private readonly KodiHttpEndpoint endpoint;
    private readonly HttpClient client;
    private readonly TimeSpan timeout;
    private long nextId;

    public KodiPlaybackStatusClient(KodiHttpEndpoint endpoint, TimeSpan? timeout = null, HttpMessageHandler? handler = null)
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

    public async Task<KodiPlaybackStatus> ReadAsync(KodiBasicCredentials? credentials = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var active = await CallAsync("Player.GetActivePlayers", null, credentials, cancellationToken).ConfigureAwait(false);
        if (active.AuthRequired) return new(KodiPlaybackState.AuthenticationRequired, Array.Empty<KodiPlaybackPlayer>());
        if (!active.Success || active.Result.ValueKind != JsonValueKind.Array || active.Result.GetArrayLength() > MaximumPlayers)
            return new(KodiPlaybackState.Unavailable, Array.Empty<KodiPlaybackPlayer>());
        if (active.Result.GetArrayLength() == 0) return new(KodiPlaybackState.NoActivePlayers, Array.Empty<KodiPlaybackPlayer>());
        var players = new List<KodiPlaybackPlayer>();
        var ids = new HashSet<int>();
        foreach (var item in active.Result.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("playerid", out var idElement) ||
                idElement.ValueKind != JsonValueKind.Number || !idElement.TryGetInt32(out var id) || id < 0 || !ids.Add(id) ||
                !item.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String)
                return new(KodiPlaybackState.Unavailable, Array.Empty<KodiPlaybackPlayer>());
            KodiPlaybackKind? kind = type.GetString() switch
            {
                "audio" => KodiPlaybackKind.Audio,
                "video" => KodiPlaybackKind.Video,
                "picture" => KodiPlaybackKind.Picture,
                _ => null
            };
            if (kind is null) return new(KodiPlaybackState.Unavailable, Array.Empty<KodiPlaybackPlayer>());
            players.Add(new(id, kind.Value, null, null, null, null));
        }
        bool partial = false;
        for (int i = 0; i < players.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var player = players[i];
            var properties = await CallAsync("Player.GetProperties", new
            {
                playerid = player.Id,
                properties = new[] { "speed", "percentage", "time", "totaltime" }
            }, credentials, cancellationToken).ConfigureAwait(false);
            if (!properties.Success || properties.Result.ValueKind != JsonValueKind.Object)
            { partial = true; continue; }
            var value = properties.Result;
            int? speed = value.TryGetProperty("speed", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt32(out var n) && n is >= -32 and <= 32 ? n : null;
            double? percentage = value.TryGetProperty("percentage", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out var pct) && double.IsFinite(pct) && pct is >= 0 and <= 100 ? pct : null;
            var position = value.TryGetProperty("time", out var t) ? ParseTime(t) : null;
            var duration = value.TryGetProperty("totaltime", out var d) ? ParseTime(d) : null;
            if (speed is null || percentage is null || position is null || duration is null) partial = true;
            players[i] = player with { Speed = speed, Percentage = percentage, Position = position, Duration = duration };
        }
        return new(partial ? KodiPlaybackState.Partial : KodiPlaybackState.Available, players.AsReadOnly());
    }

    private static TimeSpan? ParseTime(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || !GetInt(value, "hours", 0, 100000, out var h) ||
            !GetInt(value, "minutes", 0, 59, out var m) || !GetInt(value, "seconds", 0, 59, out var s) ||
            !GetInt(value, "milliseconds", 0, 999, out var ms)) return null;
        return TimeSpan.FromMilliseconds(((long)h * 3600 + m * 60 + s) * 1000 + ms);
    }
    private static bool GetInt(JsonElement obj, string name, int min, int max, out int result)
    {
        result = 0;
        return obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out result) && result >= min && result <= max;
    }
    private readonly record struct RpcResult(bool Success, bool AuthRequired, JsonElement Result);
    private async Task<RpcResult> CallAsync(string method, object? parameters, KodiBasicCredentials? credentials, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(timeout);
        var id = Interlocked.Increment(ref nextId);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.JsonRpcUri);
        if (credentials is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(credentials.UserName + ":" + credentials.Password);
            try { request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes)); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        string payload = parameters is null ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, id }) :
            JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters, id });
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) return new(false, true, default);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaximumResponseBytes) return default;
            await using var stream = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            while (true)
            {
                int read = await stream.ReadAsync(chunk.AsMemory(), limit.Token).ConfigureAwait(false);
                if (read == 0) break;
                if (buffer.Length + read > MaximumResponseBytes) return default;
                buffer.Write(chunk, 0, read);
            }
            using var doc = JsonDocument.Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), new JsonDocumentOptions { MaxDepth = 16 });
            limit.Token.ThrowIfCancellationRequested();
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("jsonrpc", out var v) || v.ValueKind != JsonValueKind.String || v.GetString() != "2.0" ||
                !root.TryGetProperty("id", out var rid) || rid.ValueKind != JsonValueKind.Number || !rid.TryGetInt64(out var actual) || actual != id ||
                root.TryGetProperty("error", out _) || !root.TryGetProperty("result", out var result)) return default;
            return new(true, false, result.Clone());
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return default; }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException) { return default; }
    }
    public void Dispose() => client.Dispose();
}
