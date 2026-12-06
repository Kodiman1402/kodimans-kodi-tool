namespace Kodimans.Core.Networking;

/// <summary>
/// Ein ausdrücklich angegebener WebSocket-Endpunkt für JSON-RPC-Notifications.
/// Er belegt weder, dass ein Server Kodi ist, noch dass Notifications zugestellt werden.
/// </summary>
public sealed class KodiWebSocketEndpoint
{
    /// <summary>Kodis Standardport des TCP-Dienstes, der rohes JSON-RPC und WebSocket bedient; der HTTP-Webserver nutzt 8080.</summary>
    public const int DefaultPort = 9090;

    private KodiWebSocketEndpoint(Uri uri) => Uri = uri;

    public Uri Uri { get; }

    /// <summary>Akzeptiert nur <c>ws</c>/<c>wss</c> mit Ursprung oder <c>/jsonrpc</c>; Zugangsdaten, Abfrage und Fragment sind verboten.</summary>
    public static bool TryCreate(string? input, out KodiWebSocketEndpoint? endpoint)
    {
        endpoint = null;
        if (string.IsNullOrWhiteSpace(input) || input.Length > 2048 ||
            !Uri.TryCreate(input, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "ws" && uri.Scheme != "wss") ||
            string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
            (uri.AbsolutePath != "/" && uri.AbsolutePath != "/jsonrpc"))
        {
            return false;
        }

        endpoint = new KodiWebSocketEndpoint(new UriBuilder(uri) { Path = "/jsonrpc" }.Uri);
        return true;
    }

    /// <summary>Bildet einen Endpunkt aus Host und Port; ungültige Angaben werfen eine Ausnahme.</summary>
    public static KodiWebSocketEndpoint FromHost(string host, int port, bool secure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port));
        }

        var trimmed = host.Trim();
        if (trimmed.Length > 253 || trimmed.Any(char.IsControl) || trimmed.Any(char.IsWhiteSpace) ||
            trimmed.IndexOfAny(['/', '\\', '@', '?', '#', ':', '[', ']']) >= 0)
        {
            throw new ArgumentException("Host ist ungültig.", nameof(host));
        }

        var uri = new UriBuilder(secure ? "wss" : "ws", trimmed, port, "/jsonrpc").Uri;
        return new KodiWebSocketEndpoint(uri);
    }
}
