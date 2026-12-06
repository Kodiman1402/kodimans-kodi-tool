namespace Kodimans.Core.Networking;

/// <summary>
/// Bekannte mDNS/DNS-SD-Diensttypen von Kodi. Der Diensttyp mit dem Zusatz <c>-h</c>
/// kennzeichnet Kodis Konvention für einen Dienst mit Anmeldung; er belegt keine
/// erreichbare oder authentifizierte Instanz. Die portable Testinstallation
/// (Kodi 21.3, Windows) veröffentlicht keinen dieser Dienste.
/// </summary>
public static class KodiDiscoveryServiceType
{
    public const string JsonRpcWithAuthentication = "_xbmc-jsonrpc-h._tcp.local";
    public const string JsonRpcWithoutAuthentication = "_xbmc-jsonrpc._tcp.local";
    public const string EventServer = "_xbmc-events._tcp.local";

    public static IReadOnlyList<string> All { get; } =
        [JsonRpcWithAuthentication, JsonRpcWithoutAuthentication, EventServer];

    public static bool IsKnown(string? serviceType) =>
        serviceType is not null && All.Contains(serviceType, StringComparer.OrdinalIgnoreCase);

    /// <summary>Wahr, wenn der Diensttyp nach Kodis Konvention eine Anmeldung erfordert.</summary>
    public static bool RequiresAuthentication(string? serviceType) =>
        string.Equals(serviceType, JsonRpcWithAuthentication, StringComparison.OrdinalIgnoreCase);
}
