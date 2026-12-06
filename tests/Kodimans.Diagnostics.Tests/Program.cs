using Kodimans.Core.Diagnostics;

var failures = 0;
void Check(string name, Action test)
{
    try { test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Assert(bool condition) { if (!condition) throw new InvalidOperationException("Prüfung fehlgeschlagen."); }
void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new InvalidOperationException($"{typeof(T).Name} erwartet.");
}

Check("Feste Codes, Schweregrade und injizierte Zeit", () =>
{
    var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.FromHours(1)));
    var log = new DiagnosticEventLog(3, time);
    log.Record(DiagnosticEventCode.ApplicationStarted);
    log.Record(DiagnosticEventCode.SettingsLoadFailed);
    log.Record(DiagnosticEventCode.LocalScanFailed);
    var entries = log.Snapshot();
    Assert(entries.Count == 3 && entries[0].TimestampUtc == new DateTimeOffset(2026, 12, 6, 11, 0, 0, TimeSpan.Zero));
    Assert(entries[0].Severity == DiagnosticSeverity.Information && entries[1].Severity == DiagnosticSeverity.Warning && entries[2].Severity == DiagnosticSeverity.Error);
});
Check("Ringpuffer begrenzt und ältestes Ereignis entfernt", () =>
{
    var log = new DiagnosticEventLog(2);
    log.Record(DiagnosticEventCode.ApplicationStarted);
    var snapshot = log.Snapshot();
    log.Record(DiagnosticEventCode.LocalScanStarted);
    log.Record(DiagnosticEventCode.LocalScanCompleted);
    var current = log.Snapshot();
    Assert(snapshot.Count == 1 && snapshot[0].Code == DiagnosticEventCode.ApplicationStarted);
    Assert(current.Count == 2 && current[0].Code == DiagnosticEventCode.LocalScanStarted && current[1].Code == DiagnosticEventCode.LocalScanCompleted);
});
Check("Ungültige Kapazität und unbekannter Code werden abgelehnt", () =>
{
    Throws<ArgumentOutOfRangeException>(() => new DiagnosticEventLog(0));
    Throws<ArgumentOutOfRangeException>(() => new DiagnosticEventLog(10001));
    var log = new DiagnosticEventLog();
    Throws<ArgumentOutOfRangeException>(() => log.Record((DiagnosticEventCode)999));
    Assert(log.Snapshot().Count == 0);
});
Check("Nebenläufige Ereignisse bleiben vollständig innerhalb des Limits", () =>
{
    var log = new DiagnosticEventLog(4000);
    Parallel.For(0, 4000, _ => log.Record(DiagnosticEventCode.LocalScanStarted));
    Assert(log.Snapshot().Count == 4000);
});
Console.WriteLine(failures == 0 ? "Alle Diagnostiktests bestanden." : $"{failures} Diagnostiktest(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
