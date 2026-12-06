namespace Kodimans.Core.Diagnostics;

/// <summary>
/// Senke für feste Diagnoseereignisse, etwa eine rotierende Datei.
/// </summary>
/// <remarks>
/// Der Vertrag ist bewusst inhaltsarm: Übergeben wird ausschließlich ein
/// <see cref="DiagnosticEvent"/> mit festem Code, festem Schweregrad und
/// Zeitstempel. Ausnahmetexte, Pfade, Benutzernamen, Endpunkte und andere
/// benutzer- oder geräteabhängige Zeichenketten dürfen nicht in ein Journal
/// gelangen; deshalb gibt es keinen Freitextparameter (siehe SECURITY.md).
/// Implementierungen dürfen Ausnahmen melden (I/O-Fehler), müssen aber frei von
/// fachlichen Nebenwirkungen sein: Protokollieren verändert keine Anwendungsdaten.
/// </remarks>
public interface IDiagnosticJournal
{
    /// <summary>Schreibt genau einen Eintrag.</summary>
    /// <exception cref="IOException">Der Eintrag konnte nicht geschrieben werden.</exception>
    /// <exception cref="InvalidDataException">Der Ablageort ist nicht vertrauenswürdig (etwa ein Verweis).</exception>
    void Write(DiagnosticEvent entry);
}
