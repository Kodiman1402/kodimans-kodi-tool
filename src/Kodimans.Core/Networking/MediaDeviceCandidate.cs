using System.Net;

namespace Kodimans.Core.Networking;

/// <summary>
/// Einordnung eines im lokalen Netz gefundenen Geräts. <see cref="FireOs"/> stützt sich auf den
/// Amazon-Modellcode (<c>AFT…</c>), <see cref="VegaSuspected"/> auf einen Amazon-Hersteller ohne
/// diesen Code. Beides sind Angaben des Absenders, keine geprüfte Identität.
/// </summary>
public enum MediaDeviceKind
{
    /// <summary>Kein belastbares Merkmal gelesen; das Gerät bleibt ein unbekannter Kandidat.</summary>
    Unknown = 0,

    /// <summary>
    /// Modellcode <c>AFT…</c> ohne Vega-Beleg oder Fire-OS-Hinweis im Absender: Fire OS vermutet.
    /// Das Präfix allein ist kein Beweis, weil Amazon es auch bei Vega-OS-Geräten vergibt.
    /// </summary>
    FireOs = 1,

    /// <summary>
    /// Amazon-Gerät ohne Fire-OS-Modellcode oder belegter Vega-Modellcode (<c>AFTCR…</c>):
    /// Vega OS möglich, nicht bestätigt.
    /// </summary>
    VegaSuspected = 2,
}

/// <summary>
/// Ein Kandidat aus der SSDP-Suche. Der Eintrag belegt nur, dass ein Absender auf die eine
/// Suchanfrage geantwortet hat: Adresse, Modell und Name stammen ungeprüft vom Gerät im lokalen
/// Netz, es wurde keine Verbindung aufgebaut und nichts gespeichert.
/// </summary>
public sealed record MediaDeviceCandidate
{
    public required IPAddress Address { get; init; }

    /// <summary>Angekündigter Diensttyp, etwa die DIAL-Kennung.</summary>
    public string ServiceType { get; init; } = "";

    /// <summary>Der <c>SERVER</c>-Kopf der Antwort; kann leer sein.</summary>
    public string Server { get; init; } = "";

    /// <summary>Die <c>USN</c>-Kennung der Antwort; kann leer sein.</summary>
    public string Usn { get; init; } = "";

    /// <summary>
    /// Die gemeldete Beschreibungsadresse (<c>LOCATION</c>). Sie wird nicht automatisch geladen;
    /// erst eine ausdrückliche Aktion liest die Gerätebeschreibung.
    /// </summary>
    public string DetailsLocation { get; init; } = "";

    public string? FriendlyName { get; init; }

    public string? ModelName { get; init; }

    public string? Manufacturer { get; init; }

    public MediaDeviceKind Kind { get; init; }

    /// <summary>Fester Text je Einordnung; es wird keine Sicherheit behauptet, die nicht belegt ist.</summary>
    public string KindText => Kind switch
    {
        MediaDeviceKind.FireOs => "Fire OS vermutet (Modellcode AFT…)",
        MediaDeviceKind.VegaSuspected when MediaDeviceClassifier.IsKnownVegaModel(ModelName)
            => "Vega OS vermutet (Modellcode ist als Vega-Gerät belegt)",
        MediaDeviceKind.VegaSuspected => "möglicherweise Vega OS – nicht bestätigt",
        _ => "Typ unbekannt",
    };

    /// <summary>Nur für die Anzeige gedacht; enthält weder Ports noch Zugangsdaten.</summary>
    public override string ToString() => "Netzgerät";
}

/// <summary>Ausgang einer SSDP-Suche.</summary>
public enum MediaDeviceDiscoveryState
{
    /// <summary>Zeitfenster ohne Fehler abgelaufen; die Liste kann leer sein.</summary>
    Completed = 0,

    /// <summary>Vom Aufrufer abgebrochen.</summary>
    Cancelled = 1,

    /// <summary>Die eine Suchanfrage konnte nicht gesendet werden.</summary>
    Unreachable = 2,
}

/// <summary>Ergebnis einer SSDP-Suche; enthält nur gemeldete Kandidaten, niemals Zugangsdaten.</summary>
public sealed record MediaDeviceDiscoveryResult(
    MediaDeviceDiscoveryState State,
    IReadOnlyList<MediaDeviceCandidate> Candidates)
{
    public override string ToString() => "SSDP-Ergebnis";
}
