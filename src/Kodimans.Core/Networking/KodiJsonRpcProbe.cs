using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace Kodimans.Core.Networking;

public enum KodiProbeState { Pong, AuthenticationRequired, HttpError, InvalidResponse, ResponseTooLarge, Timeout, Unreachable }

/// <summary>No response contents, host names, credentials or exception details are included.</summary>
public sealed record KodiProbeResult(KodiProbeState State);

/// <summary>
/// Explicit opt-in JSONRPC.Ping only. A matching response establishes protocol compatibility,
/// not identity or authenticity. Optional Basic credentials are used for one request only.
/// No credential persistence, retry, discovery or automatic connection.
/// </summary>
public sealed class KodiJsonRpcProbe : IDisposable
{
    public const int MaximumResponseBytes = 64 * 1024;
    private readonly HttpClient client;
    private readonly TimeSpan timeout;
    private long nextId;

    public KodiJsonRpcProbe(TimeSpan? timeout = null, HttpMessageHandler? handler = null)
    {
        this.timeout = timeout ?? TimeSpan.FromSeconds(5);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(timeout));
        client = new HttpClient(handler ?? new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseDefaultCredentials = false,
            UseProxy = false
        }, disposeHandler: true)
        { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
    }

    public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, CancellationToken cancellationToken = default) =>
        ProbeAsync(endpoint, null, cancellationToken);

    public async Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        cancellationToken.ThrowIfCancellationRequested();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        var id = Interlocked.Increment(ref nextId);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.JsonRpcUri);
        if (credentials is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(credentials.UserName + ":" + credentials.Password);
            try { request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes)); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        var payload = JsonSerializer.Serialize(new { jsonrpc = "2.0", method = "JSONRPC.Ping", id });
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            limit.Token.ThrowIfCancellationRequested();
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new(KodiProbeState.AuthenticationRequired);
            if (!response.IsSuccessStatusCode) return new(KodiProbeState.HttpError);
            if (response.Content.Headers.ContentLength > MaximumResponseBytes)
                return new(KodiProbeState.ResponseTooLarge);
            await using var stream = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            while (true)
            {
                var read = await stream.ReadAsync(chunk.AsMemory(), limit.Token).ConfigureAwait(false);
                if (read == 0) break;
                if (buffer.Length + read > MaximumResponseBytes) return new(KodiProbeState.ResponseTooLarge);
                buffer.Write(chunk, 0, read);
            }
            using var json = JsonDocument.Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length),
                new JsonDocumentOptions { MaxDepth = 16 });
            limit.Token.ThrowIfCancellationRequested();
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("jsonrpc", out var version) || version.ValueKind != JsonValueKind.String || version.GetString() != "2.0" ||
                !root.TryGetProperty("id", out var responseId) || !responseId.TryGetInt64(out var parsedId) || parsedId != id ||
                root.TryGetProperty("error", out _) ||
                !root.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.String || result.GetString() != "pong")
                return new(KodiProbeState.InvalidResponse);
            return new(KodiProbeState.Pong);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) when (limit.IsCancellationRequested) { return new(KodiProbeState.Timeout); }
        catch (JsonException) { return new(KodiProbeState.InvalidResponse); }
        catch (InvalidOperationException) { return new(KodiProbeState.InvalidResponse); }
        catch (Exception ex) when (ex is HttpRequestException or IOException) { return new(KodiProbeState.Unreachable); }
    }

    public void Dispose() => client.Dispose();
}
