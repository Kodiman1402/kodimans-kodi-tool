namespace Kodimans.Core.Diagnostics;

/// <summary>Herkunft einer nicht behandelten Ausnahme im Anwendungsprozess.</summary>
public enum ApplicationErrorOrigin
{
    /// <summary>Ausnahme auf dem Oberflächenthread (Dispatcher).</summary>
    UiThread,

    /// <summary>Ausnahme aus einer nicht beobachteten Aufgabe.</summary>
    Task,

    /// <summary>Ausnahme aus einem Hintergrundthread; der Prozess ist nicht mehr zu retten.</summary>
    BackgroundThread
}

/// <summary>
/// Ordnet Fehlerursachen festen Codes und festen Meldungen zu.
/// </summary>
/// <remarks>
/// Ausnahmen selbst werden nie übernommen: kein <c>Message</c>, kein <c>StackTrace</c>,
/// kein Pfad, kein Benutzername. Die Klassifikation ist deshalb auch dann
/// protokollierbar, wenn der Ausnahmetext Zugangsdaten oder Kodi-Pfade enthielte.
/// </remarks>
public static class ApplicationErrorClassifier
{
    /// <summary>Fester Ereigniscode für die Herkunft.</summary>
    public static DiagnosticEventCode Classify(ApplicationErrorOrigin origin) => origin switch
    {
        ApplicationErrorOrigin.UiThread => DiagnosticEventCode.UnhandledUiException,
        ApplicationErrorOrigin.Task => DiagnosticEventCode.UnhandledTaskException,
        ApplicationErrorOrigin.BackgroundThread => DiagnosticEventCode.UnhandledBackgroundException,
        _ => throw new ArgumentOutOfRangeException(nameof(origin))
    };

    /// <summary>
    /// Gibt an, ob der Prozess nach dem Fehler weiterlaufen darf.
    /// Nur Ausnahmen auf dem Oberflächenthread und in Aufgaben sind behebbar.
    /// </summary>
    public static bool CanContinueAfter(ApplicationErrorOrigin origin) => origin switch
    {
        ApplicationErrorOrigin.UiThread => true,
        ApplicationErrorOrigin.Task => true,
        ApplicationErrorOrigin.BackgroundThread => false,
        _ => throw new ArgumentOutOfRangeException(nameof(origin))
    };

    /// <summary>Feste Benutzermeldung ohne technische Details.</summary>
    public static string UserMessageFor(ApplicationErrorOrigin origin) => origin switch
    {
        ApplicationErrorOrigin.UiThread =>
            "Die Anwendung hat einen unerwarteten Fehler abgefangen und läuft weiter. " +
            "Es wurden keine Kodi-Daten verändert.",
        ApplicationErrorOrigin.Task =>
            "Eine Hintergrundaufgabe ist fehlgeschlagen. Die Anwendung läuft weiter.",
        ApplicationErrorOrigin.BackgroundThread =>
            "Die Anwendung muss wegen eines unerwarteten Fehlers beendet werden. " +
            "Es wurden keine Kodi-Daten verändert.",
        _ => throw new ArgumentOutOfRangeException(nameof(origin))
    };
}
