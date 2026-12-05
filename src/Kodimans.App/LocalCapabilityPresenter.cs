using Kodimans.Core;
using Kodimans.LocalAccess;

namespace Kodimans.App;

/// <summary>Conservative, per-observation presentation; paths and process state do not prove access or connectivity.</summary>
internal static class LocalCapabilityPresenter
{
    public static string Describe(KodiInstallation installation, int ordinal)
    {
        // The identifier is a transient scan identifier, not a persistent device identity.
        var profile = new KodiCapabilityProfile($"local-scan-{ordinal}");
        if (!string.IsNullOrWhiteSpace(installation.Version))
            profile.Record(new(KodiCapability.Version, CapabilityState.Available,
                "Versionsmetadaten einer Programmdatei gelesen; Kodi-Identität nicht verifiziert."));
        else
            profile.Record(new(KodiCapability.Version, CapabilityState.NotChecked,
                "Keine Versionsmetadaten nachgewiesen; Kodi-Version ungeprüft."));

        profile.Record(installation.UserDataDirectory is null
            ? new(KodiCapability.LocalFileAccess, CapabilityState.Unavailable,
                "Für diesen Eintrag ist kein Benutzerprofil zugeordnet; lokale Profilaktionen sind nicht verfügbar.")
            : new(KodiCapability.LocalFileAccess, CapabilityState.NotChecked,
                "Profilpfad erkannt; umfassende Lese- oder Schreibberechtigung ist nicht geprüft."));

        foreach (var feature in new[] { KodiCapability.Backup, KodiCapability.Restore })
            profile.Record(new(feature, CapabilityState.Unavailable,
                "In dieser Entwicklungsfassung nicht implementiert; Gerätefähigkeit ungeprüft."));

        var labels = new (KodiCapability Capability, string Label)[]
        {
            (KodiCapability.Version, "Versionsmetadaten"),
            (KodiCapability.LocalFileAccess, "Lokaler Profilzugriff"),
            (KodiCapability.LogAccess, "Loginhalt lesen"),
            (KodiCapability.Reachable, "Gerät erreichbar"),
            (KodiCapability.JsonRpc, "JSON-RPC"),
            (KodiCapability.WebSocket, "WebSocket"),
            (KodiCapability.PlaybackControl, "Wiedergabesteuerung"),
            (KodiCapability.AddonQuery, "Add-on-Abfrage über Kodi"),
            (KodiCapability.RemoteFileAccess, "Entfernter Dateizugriff"),
            (KodiCapability.Backup, "Sicherung durch diese App"),
            (KodiCapability.Restore, "Wiederherstellung durch diese App"),
            (KodiCapability.Restart, "Geräteneustart"),
            (KodiCapability.Shutdown, "Herunterfahren")
        };
        var lines = labels.Select(item =>
        {
            var value = profile.Get(item.Capability);
            var state = value.State switch
            {
                CapabilityState.Available => "nachgewiesen",
                CapabilityState.Unavailable => "nicht verfügbar",
                _ => "nicht geprüft"
            };
            return $"  {item.Label}: {state} – {value.Explanation}";
        });
        return "Fähigkeiten dieses Eintrags (Momentaufnahme):\n" + string.Join("\n", lines);
    }
}
