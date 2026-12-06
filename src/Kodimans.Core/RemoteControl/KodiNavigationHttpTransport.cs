using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

public enum KodiNavigationPermission { Granted, Denied, Unknown }
public enum KodiNavigationMethodState { Described, NotDescribed, Unknown }

/// <summary>Observations are snapshots, not a guarantee of authorization or action success.</summary>
public sealed record KodiNavigationDiscovery(KodiNavigationPermission Permission,
    IReadOnlyDictionary<KodiNavigationAction, KodiNavigationMethodState> Methods,
    KodiNavigationCapabilities Capabilities);

/// <summary>
/// Explicit opt-in HTTP navigation for a single endpoint. No automatic discovery, retries,
/// redirects, cookies or credential storage. Each send rechecks permission and the exact method.
/// Snapshot and checks are not atomic with the device action; permission can change in between.
/// </summary>
public sealed class KodiNavigationHttpTransport : IKodiNavigationTransport, IDisposable
{
    private const int MaxResponseBytes = 64 * 1024;
    private readonly KodiHttpEndpoint endpoint;
    private readonly HttpClient client;
    private readonly TimeSpan timeout;
    private long nextId;
    public string DeviceId { get; }

    public KodiNavigationHttpTransport(string deviceId, KodiHttpEndpoint endpoint,
        TimeSpan? timeout = null, HttpMessageHandler? handler = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        DeviceId = deviceId;
        this.endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        this.timeout = timeout ?? TimeSpan.FromSeconds(5);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(timeout));
        client = new HttpClient(handler ?? new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseDefaultCredentials = false,
            UseProxy = false
        }, true)
        { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
    }

    public async Task<KodiNavigationDiscovery> DiscoverAsync(KodiBasicCredentials? credentials = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var permission = await ReadPermissionAsync(credentials, cancellationToken).ConfigureAwait(false);
        var methods = new Dictionary<KodiNavigationAction, KodiNavigationMethodState>();
        foreach (var action in Enum.GetValues<KodiNavigationAction>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            methods[action] = await ReadMethodAsync(action, credentials, cancellationToken).ConfigureAwait(false);
        }
        var allowed = permission == KodiNavigationPermission.Granted
            ? methods.Where(pair => pair.Value == KodiNavigationMethodState.Described).Select(pair => pair.Key).ToArray()
            : Array.Empty<KodiNavigationAction>();
        return new(permission, new System.Collections.ObjectModel.ReadOnlyDictionary<KodiNavigationAction, KodiNavigationMethodState>(methods),
            new KodiNavigationCapabilities(DeviceId, allowed));
    }

    public async Task<KodiNavigationTransportResult> SendAsync(KodiNavigationAction action,
        KodiBasicCredentials? credentials, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var method = MethodFor(action);
        // Caller-supplied capabilities alone cannot bypass these checks.
        if (await ReadPermissionAsync(credentials, cancellationToken).ConfigureAwait(false) != KodiNavigationPermission.Granted ||
            await ReadMethodAsync(action, credentials, cancellationToken).ConfigureAwait(false) != KodiNavigationMethodState.Described)
            return KodiNavigationTransportResult.Unavailable;
        cancellationToken.ThrowIfCancellationRequested();
        var response = await CallAsync(method, null, credentials, cancellationToken, actionDispatched: true).ConfigureAwait(false);
        if (response.State == RpcState.Error) return KodiNavigationTransportResult.Rejected;
        if (response.State != RpcState.Success || response.Result.ValueKind != JsonValueKind.String || response.Result.GetString() != "OK")
            return KodiNavigationTransportResult.OutcomeUnknown;
        return KodiNavigationTransportResult.Accepted;
    }

    private async Task<KodiNavigationPermission> ReadPermissionAsync(KodiBasicCredentials? credentials, CancellationToken token)
    {
        var response = await CallAsync("JSONRPC.Permission", null, credentials, token, false).ConfigureAwait(false);
        if (response.State != RpcState.Success || response.Result.ValueKind != JsonValueKind.Object)
            return KodiNavigationPermission.Unknown;
        // Kodi 21 may return "Navigate" while the published schema spells it "navigate".
        // Enumerate, rather than take the last value, so conflicting duplicates never grant access.
        bool? granted = null;
        foreach (var item in response.Result.EnumerateObject())
        {
            if (item.Name != "navigate" && item.Name != "Navigate") continue;
            if (item.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return KodiNavigationPermission.Unknown;
            bool value = item.Value.GetBoolean();
            if (granted.HasValue && granted.Value != value) return KodiNavigationPermission.Unknown;
            granted = value;
        }
        return granted switch
        {
            true => KodiNavigationPermission.Granted,
            false => KodiNavigationPermission.Denied,
            _ => KodiNavigationPermission.Unknown
        };
    }

    private async Task<KodiNavigationMethodState> ReadMethodAsync(KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken token)
    {
        var method = MethodFor(action);
        var parameters = new
        {
            getdescriptions = false,
            getmetadata = true,
            filterbytransport = true,
            filter = new { id = method, type = "method", getreferences = false }
        };
        var response = await CallAsync("JSONRPC.Introspect", parameters, credentials, token, false).ConfigureAwait(false);
        if (response.State != RpcState.Success || response.Result.ValueKind != JsonValueKind.Object ||
            !response.Result.TryGetProperty("methods", out var methods) || methods.ValueKind != JsonValueKind.Object)
            return KodiNavigationMethodState.Unknown;
        if (!methods.TryGetProperty(method, out var description)) return KodiNavigationMethodState.NotDescribed;
        if (description.ValueKind != JsonValueKind.Object || !description.TryGetProperty("type", out var type) ||
            type.ValueKind != JsonValueKind.String || type.GetString() != "method" ||
            !description.TryGetProperty("permission", out var permission) || permission.ValueKind != JsonValueKind.String ||
            !string.Equals(permission.GetString(), "Navigate", StringComparison.OrdinalIgnoreCase))
            return KodiNavigationMethodState.Unknown;
        return KodiNavigationMethodState.Described;
    }

    private enum RpcState { Success, Error, Unknown }
    private readonly record struct RpcResult(RpcState State, JsonElement Result);
    private async Task<RpcResult> CallAsync(string method, object? parameters, KodiBasicCredentials? credentials,
        CancellationToken token, bool actionDispatched)
    {
        token.ThrowIfCancellationRequested();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(timeout);
        long id = Interlocked.Increment(ref nextId);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.JsonRpcUri);
        if (credentials is not null)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(credentials.UserName + ":" + credentials.Password);
            try { request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes)); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        string payload = parameters is null
            ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, id })
            : JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters, id });
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxResponseBytes) return new(RpcState.Unknown, default);
            await using var stream = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            while (true)
            {
                int read = await stream.ReadAsync(chunk.AsMemory(), limit.Token).ConfigureAwait(false);
                if (read == 0) break;
                if (buffer.Length + read > MaxResponseBytes) return new(RpcState.Unknown, default);
                buffer.Write(chunk, 0, read);
            }
            using var json = JsonDocument.Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), new JsonDocumentOptions { MaxDepth = 16 });
            limit.Token.ThrowIfCancellationRequested();
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("jsonrpc", out var version) ||
                version.ValueKind != JsonValueKind.String || version.GetString() != "2.0" ||
                !root.TryGetProperty("id", out var rpcId) || rpcId.ValueKind != JsonValueKind.Number || !rpcId.TryGetInt64(out var actual) || actual != id)
                return new(RpcState.Unknown, default);
            if (root.TryGetProperty("error", out var error))
                return error.ValueKind == JsonValueKind.Object && !root.TryGetProperty("result", out _) &&
                    error.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out _) &&
                    error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String
                    ? new(RpcState.Error, default) : new(RpcState.Unknown, default);
            return root.TryGetProperty("result", out var result) ? new(RpcState.Success, result.Clone()) : new(RpcState.Unknown, default);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested && !actionDispatched) { throw; }
        catch (OperationCanceledException) { return new(RpcState.Unknown, default); }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException)
        { return new(RpcState.Unknown, default); }
    }

    private static string MethodFor(KodiNavigationAction action) => action switch
    {
        KodiNavigationAction.Up => "Input.Up",
        KodiNavigationAction.Down => "Input.Down",
        KodiNavigationAction.Left => "Input.Left",
        KodiNavigationAction.Right => "Input.Right",
        KodiNavigationAction.Select => "Input.Select",
        KodiNavigationAction.Back => "Input.Back",
        KodiNavigationAction.Home => "Input.Home",
        KodiNavigationAction.ContextMenu => "Input.ContextMenu",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    public void Dispose() => client.Dispose();
}
