namespace Kodimans.Core.Networking;

/// <summary>
/// Eine geprüfte JSON-RPC-Notification. Es werden ausschließlich der Methodenname
/// übernommen; Nutzdaten (Titel, Pfade, IDs, Benutzereingaben) werden nicht
/// gespeichert, protokolliert oder weitergereicht.
/// </summary>
public sealed record KodiNotification(string Method)
{
    public override string ToString() => "JSON-RPC-Notification";
}
