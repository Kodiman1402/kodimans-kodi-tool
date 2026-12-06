namespace Kodimans.Core.Networking;

/// <summary>An explicitly entered HTTP(S) Kodi endpoint. This does not prove a server is Kodi.</summary>
public sealed class KodiHttpEndpoint
{
    private KodiHttpEndpoint(Uri jsonRpcUri) => JsonRpcUri = jsonRpcUri;

    public Uri JsonRpcUri { get; }

    /// <summary>Accepts only an origin or its /jsonrpc endpoint; embedded credentials, query and fragment are forbidden.</summary>
    public static bool TryCreate(string? input, out KodiHttpEndpoint? endpoint)
    {
        endpoint = null;
        if (string.IsNullOrWhiteSpace(input) || input.Length > 2048 ||
            !Uri.TryCreate(input, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
            (uri.AbsolutePath != "/" && uri.AbsolutePath != "/jsonrpc")) return false;

        endpoint = new KodiHttpEndpoint(new UriBuilder(uri) { Path = "/jsonrpc" }.Uri);
        return true;
    }
}
