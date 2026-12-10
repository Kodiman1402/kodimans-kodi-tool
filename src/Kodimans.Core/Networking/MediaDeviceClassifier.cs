namespace Kodimans.Core.Networking;

/// <summary>
/// Ordnet gemeldete Gerätedaten ein. Grundlage sind ausschließlich die offen dokumentierten
/// Fire-OS-Modellcodes (<c>AFT…</c>) und der Herstellername; jeder andere Fall bleibt „unbekannt“.
/// Ein Vega-OS-Gerät hat kein ADB und meldet keinen Android-Modellcode — daraus folgt nur ein
/// Verdacht, niemals ein Beweis.
/// </summary>
public static class MediaDeviceClassifier
{
    public const string FireOsModelPrefix = "AFT";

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
    /// Reihenfolge der Prüfung: Modellcode vor Hersteller vor Serverkopf. Ein Amazon-Gerät ohne
    /// Modellcode wird als Vega-Verdacht geführt, weil Vega OS keinen Android-Modellcode meldet.
    /// </summary>
    public static MediaDeviceKind Classify(string? modelName, string? manufacturer, string? server = null)
    {
        if (IsFireOsModel(modelName)) return MediaDeviceKind.FireOs;
        if (MentionsAmazon(manufacturer)) return MediaDeviceKind.VegaSuspected;
        if (MentionsFireOs(server)) return MediaDeviceKind.FireOs;
        if (MentionsAmazon(server)) return MediaDeviceKind.VegaSuspected;
        return MediaDeviceKind.Unknown;
    }
}
