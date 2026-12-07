namespace Kodimans.Core.Health;

/// <summary>Describes reading coverage, not whether Kodi or the entire log is healthy.</summary>
public enum LogObservationState { NotChecked, Missing, Unavailable, Read, PartiallyRead, Cancelled }
public enum LogFindingCode { FatalMarkers, ErrorMarkers, WarningMarkers }

/// <summary>
/// A summary from an explicitly executed reader of Kodi 21-style prefixes only.
/// The caller supplies counts and never passes log contents, paths or credentials.
/// Read means only that the reader finished its input, not that every format was recognized.
/// </summary>
public sealed record LogObservation(LogObservationState State, int LinesExamined,
    int RecognizedMarkers, int WarningMarkers, int ErrorMarkers, int FatalMarkers);

/// <summary>Observed markers, not an explanation or confirmed root cause.</summary>
public sealed record LogFinding(LogFindingCode Code, int Count);

/// <summary>
/// An absence of findings never asserts health: other formats and unexamined portions
/// may contain relevant entries. No diagnosis score or automated repair is produced.
/// </summary>
public sealed record LogAssessment(LogObservationState State, int LinesExamined,
    int RecognizedMarkers, IReadOnlyList<LogFinding> Findings);

/// <summary>Deterministic, bounded and side-effect-free rules for a single supplied observation.</summary>
public static class LogObservationRules
{
    public static LogAssessment Evaluate(LogObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (!Enum.IsDefined(observation.State)) throw new ArgumentOutOfRangeException(nameof(observation));
        if (observation.LinesExamined < 0 || observation.RecognizedMarkers < 0 ||
            observation.WarningMarkers < 0 || observation.ErrorMarkers < 0 || observation.FatalMarkers < 0 ||
            observation.RecognizedMarkers > observation.LinesExamined ||
            (long)observation.WarningMarkers + observation.ErrorMarkers + observation.FatalMarkers > observation.RecognizedMarkers)
            throw new ArgumentOutOfRangeException(nameof(observation), "Ungültige Zählwerte.");
        if (observation.State is LogObservationState.NotChecked or LogObservationState.Missing or LogObservationState.Unavailable &&
            observation.LinesExamined != 0)
            throw new ArgumentException("Für nicht gelesene Daten dürfen keine Zählwerte vorliegen.", nameof(observation));

        var findings = new List<LogFinding>(3);
        if (observation.FatalMarkers > 0) findings.Add(new(LogFindingCode.FatalMarkers, observation.FatalMarkers));
        if (observation.ErrorMarkers > 0) findings.Add(new(LogFindingCode.ErrorMarkers, observation.ErrorMarkers));
        if (observation.WarningMarkers > 0) findings.Add(new(LogFindingCode.WarningMarkers, observation.WarningMarkers));
        return new(observation.State, observation.LinesExamined, observation.RecognizedMarkers, findings.AsReadOnly());
    }
}
