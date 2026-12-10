namespace Kodimans.Core.Networking;

/// <summary>
/// Ordnet gemeldete Gerätedaten ein. Grundlage sind die öffentlich belegten Vega-OS-Modellcodes,
/// die offen dokumentierten Fire-OS-Modellcodes (<c>AFT…</c>) und der Herstellername. Amazon vergibt
/// <c>AFT…</c>-Codes auch für Vega-OS-Geräte (etwa <c>AFTCR001</c> = Fire TV Stick 4K, 3. Generation
/// 2026) — der Code allein beweist deshalb kein Fire OS. Jeder andere Fall bleibt „unbekannt“ oder
/// ein Verdacht, niemals ein Beweis.
/// </summary>
public static class MediaDeviceClassifier
{
    public const string FireOsModelPrefix = "AFT";

    /// <summary>
    /// Modellcode-Präfixe, die öffentlich als Vega-OS-Geräte belegt sind (Stand 10.12.2026):
    /// <c>AFTCR</c> = Fire TV Stick 4K, 3. Generation (2026), Vega OS 2.0 (Quellen: FTVDB,
    /// DeviceAtlas, AFTVnews). Die Liste ist bewusst klein und wird nur mit Beleg erweitert.
    /// </summary>
    private static readonly string[] VegaModelPrefixes = ["AFTCR"];

    /// <summary>
    /// Ein Modellcode, der als Vega-OS-Gerät belegt ist. Hat Vorrang vor dem <c>AFT…</c>-Muster,
    /// weil Amazon beide Betriebssysteme unter demselben Präfix führt.
    /// </summary>
    public static bool IsKnownVegaModel(string? modelName)
    {
        if (modelName is not { Length: >= 5 }) return false;
        var model = modelName.Trim();
        foreach (var prefix in VegaModelPrefixes)
        {
            // Der Präfix allein ist kein Gerät: erst ein Code wie AFTCR001 zählt.
            if (model.Length > prefix.Length && model.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    public static bool IsFireOsModel(string? modelName) =>
        modelName is { Length: >= 3 } && modelName.Trim().StartsWith(FireOsModelPrefix, StringComparison.OrdinalIgnoreCase);

    public static bool MentionsAmazon(string? value) =>
        value is { Length: > 0 } && value.Contains("Amazon", StringComparison.OrdinalIgnoreCase);

    /// <summary>Ein Fire-OS-Hinweis im Serverkopf ist schwächer als ein Modellcode, aber belastbarer als nichts.</summary>
    public static bool MentionsFireOs(string? server) =>
        server is { Length: > 0 } &&
        (server.Contains("FireOS", StringComparison.OrdinalIgnoreCase) ||
         server.Contains("Fire OS", StringComparison.OrdinalIgnoreCase) ||
         server.Contains("FireTV", StringComparison.OrdinalIgnoreCase) ||
         server.Contains("Fire TV", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Reihenfolge der Prüfung: belegter Vega-Modellcode vor Fire-OS-Modellcode vor Hersteller vor
    /// Serverkopf. Ein Amazon-Gerät ohne Modellcode wird als Vega-Verdacht geführt, weil Vega OS
    /// keinen Android-Modellcode meldet.
    /// </summary>
    public static MediaDeviceKind Classify(string? modelName, string? manufacturer, string? server = null)
    {
        if (IsKnownVegaModel(modelName)) return MediaDeviceKind.VegaSuspected;
        if (IsFireOsModel(modelName)) return MediaDeviceKind.FireOs;
        if (MentionsAmazon(manufacturer)) return MediaDeviceKind.VegaSuspected;
        if (MentionsFireOs(server)) return MediaDeviceKind.FireOs;
        if (MentionsAmazon(server)) return MediaDeviceKind.VegaSuspected;
        return MediaDeviceKind.Unknown;
    }
}
