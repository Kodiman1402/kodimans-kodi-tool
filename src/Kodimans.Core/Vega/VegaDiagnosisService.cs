using Kodimans.Core.Diagnostics;

namespace Kodimans.Core.Vega;

public sealed record VegaDiagnosisReport(VegaTarget Target, VegaTargetError Error, VegaProbeResult? Probe, string Text)
{
    public bool IsValidTarget => Error == VegaTargetError.None;
}

/// <summary>
/// The whole diagnosis of the reduced Vega scope in one place: validate the entered target, make
/// exactly one attempt and translate the outcome into one fixed German sentence. The report carries
/// the target for the caller, but the text and the journal never contain the address or the port.
/// </summary>
public sealed class VegaDiagnosisService(IVegaProbe probe, DiagnosticEventLog? journal = null)
{
    private readonly IVegaProbe probe = probe ?? throw new ArgumentNullException(nameof(probe));

    public async Task<VegaDiagnosisReport> DiagnoseAsync(string? host, string? port,
        CancellationToken cancellationToken = default)
    {
        if (!VegaTarget.TryCreate(host, port, out var target, out var error))
        {
            journal?.Record(DiagnosticEventCode.VegaProbeFailed);
            return new VegaDiagnosisReport(default, error, null, VegaDiagnosisText.Describe(error));
        }

        journal?.Record(DiagnosticEventCode.VegaProbeStarted);
        var result = await probe.ProbeAsync(target, cancellationToken).ConfigureAwait(false);
        journal?.Record(CodeOf(result));
        return new VegaDiagnosisReport(target, VegaTargetError.None, result, VegaDiagnosisText.Describe(result));
    }

    private static DiagnosticEventCode CodeOf(VegaProbeResult result) => result.State switch
    {
        VegaProbeState.Answered => DiagnosticEventCode.VegaProbeAnswered,
        VegaProbeState.Cancelled => DiagnosticEventCode.VegaProbeCancelled,
        VegaProbeState.Refused or VegaProbeState.TimedOut or VegaProbeState.Unreachable or
            VegaProbeState.Unresolved => DiagnosticEventCode.VegaProbeUnanswered,
        _ => DiagnosticEventCode.VegaProbeFailed
    };
}

/// <summary>Fixed German texts for the reduced scope. They never repeat the entered target.</summary>
public static class VegaDiagnosisText
{
    public const string NotProbed = "Noch nicht geprüft.";

    public static string Describe(VegaTargetError error) => error switch
    {
        VegaTargetError.None => NotProbed,
        VegaTargetError.MissingHost => "Bitte die Adresse des Geräts eingeben (zum Beispiel 192.0.2.50).",
        VegaTargetError.MissingPort => "Bitte den Port eingeben; ADB über TCP und VDA nutzen üblicherweise 5555.",
        VegaTargetError.InvalidHost =>
            "Die Adresse ist ungültig: erlaubt sind eine IPv4-Adresse oder ein Name, jeweils ohne Schema, Pfad und Leerzeichen.",
        VegaTargetError.InvalidPort => "Der Port ist ungültig: erlaubt sind ganze Zahlen von 1 bis 65535.",
        _ => throw new ArgumentOutOfRangeException(nameof(error))
    };

    public static string Describe(VegaProbeResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.State switch
        {
            VegaProbeState.Answered => result.Evidence switch
            {
                VegaEvidence.AdbGreeting =>
                    "Antwort mit ADB-Kennung: Das Gerät spricht ADB. Das belegt einen ADB-Dienst, aber kein " +
                    "Betriebssystem: ein Vega-OS-Gerät ist über ADB erreichbar (geprüft am 10.12.2026) und kennt " +
                    "trotzdem kein getprop, pm oder input. Ob Android vorliegt, zeigt erst die Abfrage der " +
                    "Geräteeigenschaften im Fire-TV-Bereich.",
                VegaEvidence.NotAdb =>
                    "Der Port antwortet, aber ohne ADB-Kennung: möglicherweise Vega OS – nicht bestätigt. " +
                    "Ein offener Port ist kein Beweis, denn VDA und ADB über TCP nutzen denselben Port.",
                VegaEvidence.NoGreeting =>
                    "Der Port antwortet, sendet aber nichts: keine Aussage möglich. " +
                    "Ein Dienst, der eine Anmeldung des Werkzeugs erwartet, bleibt stumm; so verhielt sich am " +
                    "10.12.2026 ein Vega-OS-Gerät. Auch das ist kein Beweis.",
                _ => "Der Versuch wurde abgebrochen; es wurde nichts verändert."
            },
            VegaProbeState.Refused =>
                "Verbindung abgelehnt: Unter dieser Adresse und diesem Port nimmt kein Dienst Verbindungen an. " +
                "ADB über TCP und VDA müssen am Gerät erst eingeschaltet werden.",
            VegaProbeState.TimedOut =>
                "Keine Antwort innerhalb des Zeitlimits: Adresse falsch, Gerät aus oder Port blockiert. " +
                "Es wurde genau ein Versuch unternommen.",
            VegaProbeState.Unreachable =>
                "Netz nicht erreichbar: Die Adresse gehört nicht zu einem erreichbaren Netz oder der Port ist unerreichbar.",
            VegaProbeState.Unresolved =>
                "Der Name ließ sich nicht auflösen; eine Adresse (IPv4) ist zuverlässiger.",
            VegaProbeState.Cancelled => "Abgebrochen; es wurde nichts verändert.",
            _ => throw new ArgumentOutOfRangeException(nameof(result))
        };
    }
}
