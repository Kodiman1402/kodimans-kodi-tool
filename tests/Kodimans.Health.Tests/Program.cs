using Kodimans.Core.Health;

var failures = 0;
void Test(string name, Action test)
{
    try { test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}.");
}

Test("Nicht geprüfte, fehlende und nicht verfügbare Logs bleiben unterscheidbar", () =>
{
    foreach (var state in new[] { LogObservationState.NotChecked, LogObservationState.Missing, LogObservationState.Unavailable })
    {
        var result = LogObservationRules.Evaluate(new(state, 0, 0, 0, 0, 0));
        Check(result.State == state && result.Findings.Count == 0 && result.RecognizedMarkers == 0);
    }
});

Test("Beobachtete Marker ergeben sortierte Zählbefunde ohne Ursachenbehauptung", () =>
{
    var result = LogObservationRules.Evaluate(new(LogObservationState.Read, 40, 35, 3, 2, 1));
    Check(result.Findings.Count == 3 && result.Findings[0] == new LogFinding(LogFindingCode.FatalMarkers, 1));
    Check(result.Findings[1] == new LogFinding(LogFindingCode.ErrorMarkers, 2));
    Check(result.Findings[2] == new LogFinding(LogFindingCode.WarningMarkers, 3));
    Check(result.LinesExamined == 40 && result.RecognizedMarkers == 35);
});

Test("Teilweise gelesene Daten behalten Ungewissheit trotz Markern", () =>
{
    var result = LogObservationRules.Evaluate(new(LogObservationState.PartiallyRead, 5, 3, 0, 1, 0));
    Check(result.State == LogObservationState.PartiallyRead && result.Findings.Single().Count == 1);
});

Test("Nullbefund bleibt bloße Zählung und keine Gesundmeldung", () =>
{
    var result = LogObservationRules.Evaluate(new(LogObservationState.Read, 7, 0, 0, 0, 0));
    Check(result.Findings.Count == 0 && result.RecognizedMarkers == 0 && result.LinesExamined == 7);
});

Test("Widersprüchliche und negative Werte werden abgelehnt", () =>
{
    Throws<ArgumentOutOfRangeException>(() => LogObservationRules.Evaluate(new(LogObservationState.Read, -1, 0, 0, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => LogObservationRules.Evaluate(new(LogObservationState.Read, 1, 1, 1, 1, 0)));
    Throws<ArgumentOutOfRangeException>(() => LogObservationRules.Evaluate(new(LogObservationState.Read, 1, 2, 0, 0, 0)));
    Throws<ArgumentException>(() => LogObservationRules.Evaluate(new(LogObservationState.Missing, 1, 0, 0, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => LogObservationRules.Evaluate(new((LogObservationState)99, 0, 0, 0, 0, 0)));
});

Console.WriteLine(failures == 0 ? "Alle Health-Regeltests bestanden." : $"{failures} Health-Regeltest(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
