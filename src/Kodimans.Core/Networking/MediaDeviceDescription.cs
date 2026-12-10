namespace Kodimans.Core.Networking;

/// <summary>Ausgang des Lesens einer Gerätebeschreibung.</summary>
public enum MediaDeviceDescriptionState
{
    /// <summary>Gelesen; Name, Modell und Hersteller sind Angaben des Geräts.</summary>
    Loaded = 0,

    /// <summary>Keine zulässige Adresse (nur HTTP, IP-Literal, Port, keine Zugangsdaten).</summary>
    RefusedTarget = 1,

    /// <summary>Der Dienst antwortete nicht mit Erfolg.</summary>
    NotFound = 2,

    /// <summary>Die Antwort überschreitet 64 KiB.</summary>
    TooLarge = 3,

    /// <summary>Kein lesbares XML, verbotener Inhalt oder Verbindungsfehler.</summary>
    Unreadable = 4,

    /// <summary>Zeitlimit erreicht, ohne dass eine Antwort vorlag.</summary>
    Unanswered = 5,
}

/// <summary>Gelesene Gerätebeschreibung; es werden nur drei Textfelder übernommen.</summary>
public sealed record MediaDeviceDescription(
    MediaDeviceDescriptionState State,
    string? FriendlyName = null,
    string? ModelName = null,
    string? Manufacturer = null)
{
    public MediaDeviceKind Kind => MediaDeviceClassifier.Classify(ModelName, Manufacturer);
}
