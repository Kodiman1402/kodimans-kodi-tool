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

Test("Speicherschwellen sind explizite Beobachtungen und keine Gesundmeldung", () =>
{
    var unknown = LocalObservationRules.AssessStorage(new(LocalObservationCoverage.NotChecked, null));
    Check(unknown.Finding == StorageFinding.NotEvaluated && unknown.FreeBytes is null);
    var empty = LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Complete, 0));
    Check(empty.Finding == StorageFinding.UnderOneGiB && empty.ThresholdOneBytes == 1_073_741_824);
    Check(LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Partial, LocalObservationRules.OneGiB)).Finding == StorageFinding.UnderFiveGiB);
    var ample = LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Complete, LocalObservationRules.FiveGiB));
    Check(ample.Finding == StorageFinding.NoThresholdCrossed && ample.ThresholdFiveBytes == 5_368_709_120);
    Throws<ArgumentException>(() => LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Unavailable, 100)));
    Throws<ArgumentException>(() => LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Complete, null)));
    Throws<ArgumentException>(() => LocalObservationRules.AssessStorage(new(LocalObservationCoverage.Complete, -1)));
});

Test("XML-Einzelstatus erhalten fehlende, unbekannte und ungültige Daten", () =>
{
    var observations = new List<XmlObservation> { new(LocalXmlFile.Sources, XmlSyntaxObservation.Invalid), new(LocalXmlFile.Profiles, XmlSyntaxObservation.Missing), new(LocalXmlFile.GuiSettings, XmlSyntaxObservation.Valid) };
    var result = LocalObservationRules.AssessXml(observations);
    observations.Clear();
    Check(result.Files.Count == 3 && result.Files[0].State == XmlSyntaxObservation.Invalid && result.Files[1].State == XmlSyntaxObservation.Missing);
    Check(LocalObservationRules.AssessXml(Array.Empty<XmlObservation>()).Files.Count == 0);
    Throws<ArgumentException>(() => LocalObservationRules.AssessXml(new[] { new XmlObservation(LocalXmlFile.Sources, XmlSyntaxObservation.Valid), new XmlObservation(LocalXmlFile.Sources, XmlSyntaxObservation.Invalid) }));
    Throws<ArgumentException>(() => LocalObservationRules.AssessXml(new[] { new XmlObservation((LocalXmlFile)99, XmlSyntaxObservation.Valid) }));
});

Test("Add-on-Graphbeobachtung bewahrt Teilstatus und Inventargrenzen", () =>
{
    var partial = LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.Partial, 3, 2, 1, 1));
    Check(partial.Coverage == LocalObservationCoverage.Partial && partial.RequiredOutsideInventory == 3 && partial.OptionalOutsideInventory == 2 && partial.AmbiguousReferences == 1 && partial.CyclicGroups == 1);
    var zero = LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.NotChecked, 0, 0, 0, 0));
    Check(zero.Coverage == LocalObservationCoverage.NotChecked);
    Throws<ArgumentException>(() => LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.Unavailable, 1, 0, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.Complete, -1, 0, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.Complete, LocalObservationRules.MaximumGraphReferences, 1, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => LocalObservationRules.AssessAddonGraph(new(LocalObservationCoverage.Complete, 0, 0, 0, LocalObservationRules.MaximumGraphGroups + 1)));
});

Console.WriteLine(failures == 0 ? "Alle Health-Regeltests bestanden." : $"{failures} Health-Regeltest(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
