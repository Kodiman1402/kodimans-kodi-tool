using System.Security.Cryptography;
using System.Text;
using Kodimans.Core.Diagnostics;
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

var temporaryFiles = new List<string>();

string LogLine(string level, string text = "Meldung") =>
    $"2026-12-07 04:08:01.843 T:1234   {level} <general>: {text}\n";

string WriteLogBytes(byte[] content)
{
    var path = Path.Combine(Path.GetTempPath(), $"kodimans-m4-{Guid.NewGuid():N}.log");
    File.WriteAllBytes(path, content);
    temporaryFiles.Add(path);
    return path;
}

string WriteLog(string content) => WriteLogBytes(new UTF8Encoding(false).GetBytes(content));

string Sha256Of(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

static bool ContainsNoText(Type type, int depth = 0)
{
    if (depth > 5) return true;
    foreach (var property in type.GetProperties())
    {
        var propertyType = property.PropertyType;
        if (propertyType == typeof(string) || propertyType == typeof(char[]) || propertyType == typeof(byte[]))
            return false;
        if (propertyType.IsGenericType)
        {
            foreach (var argument in propertyType.GetGenericArguments())
                if (!ContainsNoText(argument, depth + 1)) return false;
        }
        else if (propertyType.IsClass && propertyType != typeof(object) && !ContainsNoText(propertyType, depth + 1))
        {
            return false;
        }
    }
    return true;
}

Test("Diagnose liest die Logdatei nur und lässt sie bytegenau unverändert", () =>
{
    var path = WriteLog(LogLine("info") + LogLine("error"));
    var hashBefore = Sha256Of(path);
    var stampBefore = File.GetLastWriteTimeUtc(path);

    var result = KodiLogDiagnosticsReader.Read(path);

    Check(result.Assessment.State == LogObservationState.Read);
    Check(result.Assessment.LinesExamined == 2 && result.Assessment.RecognizedMarkers == 2);
    Check(result.SkippedLines == 0 && !result.LimitReached && result.BytesExamined > 0);
    Check(result.Assessment.Findings.Single() == new LogFinding(LogFindingCode.ErrorMarkers, 1));
    Check(hashBefore == Sha256Of(path) && stampBefore == File.GetLastWriteTimeUtc(path));
});

Test("Nur Kodi-Prefixe werden erkannt, Fremdformat ergibt keinen Befund", () =>
{
    var path = WriteLog("ERROR something\n" +
        "  at StackTrace\n" +
        LogLine("warning", "Warnung") +
        "2026-12-07 04:08:01.843 T:1234   verbose <general>: y\n" +
        LogLine("debug"));

    var result = KodiLogDiagnosticsReader.Read(path);

    Check(result.Assessment.State == LogObservationState.Read);
    Check(result.Assessment.LinesExamined == 5 && result.Assessment.RecognizedMarkers == 2);
    Check(result.SkippedLines == 0);
    Check(result.Assessment.Findings.Single() == new LogFinding(LogFindingCode.WarningMarkers, 1));
});

Test("Ungültiges UTF-8 und Binärinhalt ergeben einen Teilbefund ohne Ausnahme", () =>
{
    var content = new List<byte>();
    content.AddRange(new UTF8Encoding(false).GetBytes(LogLine("info")));
    content.AddRange(new byte[] { 0xFF, 0xFE, (byte)'\n' });
    content.AddRange(new UTF8Encoding(false).GetBytes("abc\0def\n"));
    var path = WriteLogBytes(content.ToArray());

    var result = KodiLogDiagnosticsReader.Read(path);

    Check(result.Assessment.State == LogObservationState.PartiallyRead);
    Check(result.SkippedLines == 2 && result.Assessment.LinesExamined == 3);
    Check(result.Assessment.RecognizedMarkers == 1);
});

Test("Überlange Zeilen und ein Zeilenlimit ergeben einen Teilbefund", () =>
{
    var overlong = new string('x', 200) + "\n";
    var overlongPath = WriteLog(overlong + LogLine("fatal"));
    var overlongResult = KodiLogDiagnosticsReader.Read(overlongPath,
        new KodiLogDiagnosticsOptions(1_048_576, 100, 96));
    Check(overlongResult.Assessment.State == LogObservationState.PartiallyRead);
    Check(overlongResult.SkippedLines == 1 && overlongResult.Assessment.LinesExamined == 2);
    Check(overlongResult.Assessment.Findings.Single() == new LogFinding(LogFindingCode.FatalMarkers, 1));

    var limitedPath = WriteLog(LogLine("info") + LogLine("info") + LogLine("info"));
    var limitedResult = KodiLogDiagnosticsReader.Read(limitedPath,
        new KodiLogDiagnosticsOptions(1_048_576, 2, 8_192));
    Check(limitedResult.Assessment.State == LogObservationState.PartiallyRead);
    Check(limitedResult.LimitReached && limitedResult.Assessment.LinesExamined == 2);
});

Test("Fehlende Datei ist Missing, leerer Pfad und ungültige Grenzen werden abgelehnt", () =>
{
    var missing = KodiLogDiagnosticsReader.Read(
        Path.Combine(Path.GetTempPath(), $"kodimans-missing-{Guid.NewGuid():N}.log"));
    Check(missing.Assessment.State == LogObservationState.Missing);
    Check(missing.Assessment.LinesExamined == 0 && missing.Assessment.Findings.Count == 0);
    Check(missing.SkippedLines == 0 && !missing.LimitReached && missing.BytesExamined == 0);

    var path = WriteLog(LogLine("info"));
    Throws<ArgumentException>(() => KodiLogDiagnosticsReader.Read(" "));
    Throws<ArgumentNullException>(() => KodiLogDiagnosticsReader.Read(path, null!));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path, new KodiLogDiagnosticsOptions(0, 1, 1)));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path, new KodiLogDiagnosticsOptions(1, 0, 1)));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path, new KodiLogDiagnosticsOptions(1, 1, 0)));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path,
        new KodiLogDiagnosticsOptions(KodiLogDiagnosticsOptions.HardMaximumBytes + 1, 1, 1)));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path,
        new KodiLogDiagnosticsOptions(1, KodiLogDiagnosticsOptions.HardMaximumLines + 1, 1)));
    Throws<ArgumentOutOfRangeException>(() => KodiLogDiagnosticsReader.Read(path,
        new KodiLogDiagnosticsOptions(1, 1, KodiLogDiagnosticsOptions.HardMaximumLineLength + 1)));
});

Test("Leere Datei ergibt einen gelesenen Lauf ohne Befund", () =>
{
    var result = KodiLogDiagnosticsReader.Read(WriteLog(string.Empty));
    Check(result.Assessment.State == LogObservationState.Read);
    Check(result.Assessment.LinesExamined == 0 && result.Assessment.Findings.Count == 0);
    Check(result.BytesExamined == 0 && result.SkippedLines == 0);
});

Test("Abbruch ergibt Cancelled und keine Ausnahme", () =>
{
    var path = WriteLog(LogLine("error"));
    using var cancelled = new CancellationTokenSource();
    cancelled.Cancel();

    var result = KodiLogDiagnosticsReader.Read(path, cancelled.Token);

    Check(result.Assessment.State == LogObservationState.Cancelled);
    Check(result.Assessment.Findings.Count == 0 && result.BytesExamined == 0);

    var partial = LogObservationRules.Evaluate(new(LogObservationState.Cancelled, 3, 1, 0, 0, 1));
    Check(partial.State == LogObservationState.Cancelled && partial.Findings.Single().Count == 1);
});

Test("Ein gleichzeitig offener Schreiber blockiert die Diagnose nicht", () =>
{
    var path = WriteLog(LogLine("info") + LogLine("error"));
    using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
    var extra = new UTF8Encoding(false).GetBytes(LogLine("warning") + LogLine("fatal"));
    writer.Seek(0, SeekOrigin.End);
    writer.Write(extra, 0, extra.Length);
    writer.Flush();

    var result = KodiLogDiagnosticsReader.Read(path);

    Check(result.Assessment.State == LogObservationState.Read);
    Check(result.Assessment.LinesExamined == 4 && result.Assessment.RecognizedMarkers == 4);
    Check(result.Assessment.Findings.SequenceEqual(new[]
    {
        new LogFinding(LogFindingCode.FatalMarkers, 1),
        new LogFinding(LogFindingCode.ErrorMarkers, 1),
        new LogFinding(LogFindingCode.WarningMarkers, 1)
    }));
    // Nach dem Lesen kann der Schreiber weiter anhängen (kein Sperrkonflikt).
    writer.Seek(0, SeekOrigin.End);
    writer.Write(extra, 0, extra.Length);
    writer.Flush();
    Check(new FileInfo(path).Length > 0);
});

Test("Eine mitten im Schreiben endende Datei ergibt einen Teilbefund", () =>
{
    var truncated = LogLine("info") + "2026-12-07 04:08:01.843 T:12";
    var result = KodiLogDiagnosticsReader.Read(WriteLog(truncated));

    Check(result.Assessment.State == LogObservationState.PartiallyRead);
    Check(result.SkippedLines == 1 && result.Assessment.LinesExamined == 1);
    Check(result.Assessment.RecognizedMarkers == 1 && result.Assessment.Findings.Count == 0);
});

Test("Ein Umbenennen während eines offenen Lesehandles gelingt (Rotation)", () =>
{
    var path = WriteLog(LogLine("info") + LogLine("error"));
    var moved = path + ".rotated";
    // Gleiche Freigabe wie KodiLogDiagnosticsReader: Delete ist mitfreigegeben, damit eine
    // laufende Kodi-Instanz die Datei trotz offenem Lesehandle umbenennen (rotieren) darf.
    using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
    {
        File.Move(path, moved);
        Check(!File.Exists(path) && File.Exists(moved));
    }

    temporaryFiles.Add(moved);
    var result = KodiLogDiagnosticsReader.Read(moved);
    Check(result.Assessment.State == LogObservationState.Read);
    Check(result.Assessment.LinesExamined == 2 && result.Assessment.RecognizedMarkers == 2);
});

Test("Dauerlast: gleichzeitiges Anhängen während wiederholter Läufe bleibt konsistent", () =>
{
    var path = WriteLog(LogLine("info"));
    var block = new UTF8Encoding(false).GetBytes(LogLine("warning"));
    using var stop = new CancellationTokenSource();
    var writer = Task.Run(() =>
    {
        using var stream = new FileStream(path, FileMode.Append, FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete);
        while (!stop.IsCancellationRequested)
        {
            stream.Write(block, 0, block.Length);
            stream.Flush();
            Thread.Sleep(1);
        }
    });

    var previousLines = 0;
    var rounds = 0;
    var deadline = Environment.TickCount64 + 1_500;
    while (Environment.TickCount64 < deadline)
    {
        var result = KodiLogDiagnosticsReader.Read(path);
        Check(result.Assessment.State is LogObservationState.Read or LogObservationState.PartiallyRead);
        Check(result.SkippedLines <= 1);
        Check(result.Assessment.LinesExamined >= previousLines);
        previousLines = result.Assessment.LinesExamined;
        rounds++;
    }

    stop.Cancel();
    Check(writer.Wait(TimeSpan.FromSeconds(5)) && writer.IsCompletedSuccessfully);
    Check(rounds > 5 && previousLines > 1);
});

Test("Diagnoseergebnis führt keine Zeichenketten und damit keine Logtexte", () =>
{
    Check(ContainsNoText(typeof(KodiLogDiagnosticsResult)));
    Check(ContainsNoText(typeof(LogAssessment)));
    Check(ContainsNoText(typeof(LogFinding)));
    Check(ContainsNoText(typeof(KodiLogDiagnosticsOptions)));

    var path = WriteLog(LogLine("error", "SEKRET_MARKER C:\\Benutzer\\jemand\\passwort"));
    var result = KodiLogDiagnosticsReader.Read(path);
    Check(result.GetType().GetProperties().All(property => property.PropertyType != typeof(string)));
});

Test("Journalcodes der Log-Diagnose haben feste Schweregrade", () =>
{
    var log = new DiagnosticEventLog();
    log.Record(DiagnosticEventCode.KodiLogDiagnosticsStarted);
    log.Record(DiagnosticEventCode.KodiLogDiagnosticsCompleted);
    log.Record(DiagnosticEventCode.KodiLogDiagnosticsPartial);
    log.Record(DiagnosticEventCode.KodiLogDiagnosticsFailed);

    var severities = log.Snapshot().Select(entry => entry.Severity).ToArray();
    Check(severities.Length == 4);
    Check(severities[0] == DiagnosticSeverity.Information && severities[1] == DiagnosticSeverity.Information);
    Check(severities[2] == DiagnosticSeverity.Warning && severities[3] == DiagnosticSeverity.Warning);
});

foreach (var path in temporaryFiles)
{
    try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
}

Console.WriteLine(failures == 0 ? "Alle Health-Regeltests bestanden." : $"{failures} Health-Regeltest(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
