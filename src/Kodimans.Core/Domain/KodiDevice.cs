namespace Kodimans.Core.Domain;

/// <summary>Herkunft eines Geräteeintrags.</summary>
public enum DeviceSource
{
    /// <summary>Über mDNS/Zeroconf im LAN gefunden.</summary>
    Discovery = 0,

    /// <summary>Vom Benutzer manuell (IP/Hostname + Port) angelegt.</summary>
    Manual = 1,

    /// <summary>Auf diesem Rechner installierte Kodi-Instanz.</summary>
    Local = 2,
}

/// <summary>Transportverschlüsselung der JSON-RPC-Verbindung.</summary>
public enum KodiTransport
{
    Http = 0,
    Https = 1,
}

/// <summary>
/// Ein verwaltetes Kodi-Gerät inklusive Fähigkeitsprofil.
/// Zugangsdaten werden nie im Modell gehalten, sondern über
/// <c>ICredentialStore</c> referenziert.
/// </summary>
public sealed record KodiDevice
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Host { get; init; }

    public int Port { get; init; } = 8080;

    public KodiTransport Transport { get; init; } = KodiTransport.Http;

    /// <summary>Benutzername für HTTP-Basic-Auth (optional).</summary>
    public string? UserName { get; init; }

    /// <summary>Name des DPAPI-Eintrags im <c>ICredentialStore</c> (optional).</summary>
    public string? CredentialKey { get; init; }

    public DeviceSource Source { get; init; } = DeviceSource.Manual;

    public KodiVersion Version { get; init; } = KodiVersion.Zero;

    public CapabilityProfile Capabilities { get; init; } = CapabilityProfile.Empty;

    public DateTimeOffset? LastSeenUtc { get; init; }

    /// <summary>Vollständige JSON-RPC-Endpunkt-URL.</summary>
    public Uri JsonRpcUri => new UriBuilder(
        Transport == KodiTransport.Https ? Uri.UriSchemeHttps : Uri.UriSchemeHttp,
        Host,
        Port,
        "/jsonrpc").Uri;

    /// <summary>WebSocket-Endpunkt-URL für JSON-RPC-Notifications.</summary>
    public Uri WebSocketUri => new UriBuilder(
        Transport == KodiTransport.Https ? "wss" : "ws",
        Host,
        Port,
        "/jsonrpc").Uri;

    /// <summary>Anzeigename für die Oberfläche.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? $"{Host}:{Port}" : Name;

    /// <summary>Warnhinweis für unverschlüsselte Authentifizierung (UI-Pflicht).</summary>
    public bool HasInsecureCredentials =>
        Transport == KodiTransport.Http && !string.IsNullOrWhiteSpace(UserName);
}
