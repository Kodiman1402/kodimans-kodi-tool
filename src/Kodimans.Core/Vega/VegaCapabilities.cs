namespace Kodimans.Core.Vega;

/// <summary>
/// Capabilities of the Vega module. Only the diagnosis is available: the Amazon SDK (vega CLI and
/// VDA) is documented for macOS and Ubuntu only, and this tool neither bundles nor reimplements it.
/// Every other capability stays disabled with a named reason instead of a silent failure.
/// </summary>
public enum VegaCapability
{
    Diagnosis,
    VdaConnection,
    PackageInstall,
    DebugLogs,
    KodiControl
}

public enum VegaHostPlatform
{
    Windows,
    MacOs,
    Linux
}

public sealed record VegaCapabilityStatus(VegaCapability Capability, bool IsAvailable, string Reason);

public static class VegaCapabilities
{
    public static VegaHostPlatform DetectPlatform() =>
        OperatingSystem.IsWindows() ? VegaHostPlatform.Windows
        : OperatingSystem.IsMacOS() ? VegaHostPlatform.MacOs
        : VegaHostPlatform.Linux;

    public static IReadOnlyList<VegaCapabilityStatus> DescribeAll(VegaHostPlatform platform) =>
        Array.AsReadOnly(Enum.GetValues<VegaCapability>().Select(capability => Describe(capability, platform)).ToArray());

    public static VegaCapabilityStatus Describe(VegaCapability capability, VegaHostPlatform platform) => capability switch
    {
        VegaCapability.Diagnosis => new(capability, true,
            "Diagnose: eine eingegebene Adresse wird einmal verbunden und die Antwort gedeutet. Kein Scan, kein Broadcast."),
        VegaCapability.VdaConnection => new(capability, false, platform switch
        {
            VegaHostPlatform.Windows =>
                "VDA-Verbindungen sind auf Windows nicht möglich: Das Vega SDK (vega, VDA) gibt es laut Amazon nur für macOS und Ubuntu. " +
                "Dieses Werkzeug baut das Protokoll nicht nach und bündelt das SDK nicht.",
            _ =>
                "VDA-Verbindungen sind nicht umgesetzt: Das Modul spricht VDA nicht an, auch wenn das Betriebssystem zum SDK passt."
        }),
        VegaCapability.PackageInstall => new(capability, false,
            "VPKG-Installation setzt eine VDA-Verbindung voraus und ist deshalb nicht verfügbar. Es werden keine VPKG-Dateien geladen."),
        VegaCapability.DebugLogs => new(capability, false,
            "Debug-Protokolle (loggingctl log) laufen über die Developer Shell und damit über VDA; ohne VDA-Verbindung nicht verfügbar."),
        VegaCapability.KodiControl => new(capability, false,
            "Kodi gibt es für Vega OS nicht: Starten, Beenden und Aktualisieren entfallen, solange kein Kodi-VPKG vorliegt."),
        _ => throw new ArgumentOutOfRangeException(nameof(capability))
    };
}
