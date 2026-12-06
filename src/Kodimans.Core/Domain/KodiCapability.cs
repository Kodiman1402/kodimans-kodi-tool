namespace Kodimans.Core.Domain;

/// <summary>
/// Einzelne, prüfbare Fähigkeiten eines Kodi-Geräts. Die UI blendet Funktionen
/// ausschließlich anhand dieser Flags ein bzw. deaktiviert sie mit Begründung.
/// </summary>
[Flags]
public enum KodiCapability
{
    None = 0,
    Reachable = 1 << 0,
    VersionQuery = 1 << 1,
    JsonRpc = 1 << 2,
    WebSocket = 1 << 3,
    PlaybackControl = 1 << 4,
    LibraryUpdate = 1 << 5,
    AddonManagement = 1 << 6,
    TextInput = 1 << 7,
    LocalFileAccess = 1 << 8,
    RemoteFileAccess = 1 << 9,
    LogAccess = 1 << 10,
    Backup = 1 << 11,
    Restore = 1 << 12,
    PowerControl = 1 << 13,
    Discovery = 1 << 14,
}

/// <summary>
/// Unveränderliches Fähigkeitsprofil inklusive Begründung für jede fehlende Fähigkeit.
/// </summary>
public sealed class CapabilityProfile
{
    private readonly IReadOnlyDictionary<KodiCapability, string> _reasons;

    public CapabilityProfile(
        KodiCapability granted = KodiCapability.None,
        IReadOnlyDictionary<KodiCapability, string>? reasons = null)
    {
        Granted = granted;
        _reasons = reasons ?? new Dictionary<KodiCapability, string>();
    }

    public static CapabilityProfile Empty { get; } = new();

    /// <summary>Alle aktuell verfügbaren Fähigkeiten.</summary>
    public KodiCapability Granted { get; }

    /// <summary>Alle einzeln prüfbaren Fähigkeiten (ohne <see cref="KodiCapability.None"/>).</summary>
    public static IReadOnlyList<KodiCapability> AllCapabilities { get; } =
    [
        KodiCapability.Reachable,
        KodiCapability.VersionQuery,
        KodiCapability.JsonRpc,
        KodiCapability.WebSocket,
        KodiCapability.PlaybackControl,
        KodiCapability.LibraryUpdate,
        KodiCapability.AddonManagement,
        KodiCapability.TextInput,
        KodiCapability.LocalFileAccess,
        KodiCapability.RemoteFileAccess,
        KodiCapability.LogAccess,
        KodiCapability.Backup,
        KodiCapability.Restore,
        KodiCapability.PowerControl,
        KodiCapability.Discovery,
    ];

    /// <summary>Prüft, ob alle Bits der übergebenen Fähigkeit vorhanden sind.</summary>
    public bool Has(KodiCapability capability)
    {
        return capability != KodiCapability.None && (Granted & capability) == capability;
    }

    /// <summary>Liefert die Begründung, warum eine Fähigkeit fehlt (oder <c>null</c>).</summary>
    public string? ReasonFor(KodiCapability capability)
    {
        return _reasons.TryGetValue(capability, out var reason) ? reason : null;
    }

    /// <summary>Alle fehlenden Einzelfähigkeiten.</summary>
    public IReadOnlyList<KodiCapability> Missing
    {
        get
        {
            var missing = new List<KodiCapability>();
            foreach (var capability in AllCapabilities)
            {
                if (!Has(capability))
                {
                    missing.Add(capability);
                }
            }

            return missing;
        }
    }

    public CapabilityProfile With(KodiCapability capability, string? reasonWhenMissing = null)
    {
        var reasons = new Dictionary<KodiCapability, string>(_reasons);
        reasons.Remove(capability);
        _ = reasonWhenMissing;
        return new CapabilityProfile(Granted | capability, reasons);
    }

    public CapabilityProfile Without(KodiCapability capability, string reason)
    {
        var reasons = new Dictionary<KodiCapability, string>(_reasons);
        reasons[capability] = reason;
        return new CapabilityProfile(Granted & ~capability, reasons);
    }

    public override string ToString()
    {
        return $"Capabilities: {Granted}";
    }
}
