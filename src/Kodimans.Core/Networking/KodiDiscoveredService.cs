using System.Net;

namespace Kodimans.Core.Networking;

/// <summary>
/// Ein über mDNS gemeldeter Kodi-Dienst. Das Ergebnis belegt nur die Meldung im Netz,
/// nicht Erreichbarkeit, Echtheit des Absenders oder eine funktionierende Anmeldung.
/// </summary>
public sealed record KodiDiscoveredService
{
    public required string ServiceType { get; init; }

    public required string InstanceName { get; init; }

    public required string HostName { get; init; }

    public required int Port { get; init; }

    /// <summary>Gemeldete Adressen des Zielhosts; leer, wenn die Antwort keine enthielt.</summary>
    public IReadOnlyList<IPAddress> Addresses { get; init; } = [];

    /// <summary>Wahr, wenn der Diensttyp nach Kodis Konvention eine Anmeldung erfordert.</summary>
    public bool RequiresAuthentication => KodiDiscoveryServiceType.RequiresAuthentication(ServiceType);

    public override string ToString() => "Gefundener Kodi-Dienst";
}

/// <summary>Ausgang einer mDNS-Suche.</summary>
public enum KodiDiscoveryState
{
    /// <summary>Zeitfenster ohne Fehler abgelaufen; die Liste kann leer sein.</summary>
    Completed = 0,

    /// <summary>Vom Aufrufer abgebrochen.</summary>
    Cancelled = 1,

    /// <summary>Die Anfrage konnte nicht gesendet werden.</summary>
    Unreachable = 2,
}

/// <summary>Ergebnis einer mDNS-Suche; enthält nur gemeldete Dienste, niemals Zugangsdaten.</summary>
public sealed record KodiDiscoveryResult(KodiDiscoveryState State, IReadOnlyList<KodiDiscoveredService> Services)
{
    public override string ToString() => "mDNS-Ergebnis";
}
