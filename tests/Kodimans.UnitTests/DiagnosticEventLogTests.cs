using Kodimans.Core.Diagnostics;

namespace Kodimans.UnitTests;

public sealed class DiagnosticEventLogTests
{
    [Fact]
    public void JournalErhaeltAlleEreignisseInReihenfolge()
    {
        var journal = new RecordingJournal();
        var log = new DiagnosticEventLog(4, null, journal);

        log.Record(DiagnosticEventCode.ApplicationStarted);
        log.Record(DiagnosticEventCode.LocalScanFailed);
        log.Record(DiagnosticEventCode.UnhandledUiException);

        Assert.Equal(
            new[]
            {
                DiagnosticEventCode.ApplicationStarted,
                DiagnosticEventCode.LocalScanFailed,
                DiagnosticEventCode.UnhandledUiException
            },
            journal.Entries.Select(x => x.Code).ToArray());
    }

    [Fact]
    public void NeueFehlercodesHabenFesteSchweregrade()
    {
        var log = new DiagnosticEventLog();

        log.Record(DiagnosticEventCode.UnhandledUiException);
        log.Record(DiagnosticEventCode.UnhandledTaskException);
        log.Record(DiagnosticEventCode.UnhandledBackgroundException);
        log.Record(DiagnosticEventCode.DiagnosticJournalFailed);

        Assert.Equal(
            new[]
            {
                DiagnosticSeverity.Error, DiagnosticSeverity.Error, DiagnosticSeverity.Error,
                DiagnosticSeverity.Warning
            },
            log.Snapshot().Select(x => x.Severity).ToArray());
    }

    [Fact]
    public void SitzungscodesHabenFesteSchweregrade()
    {
        var log = new DiagnosticEventLog();

        log.Record(DiagnosticEventCode.NetworkSessionConnected);
        log.Record(DiagnosticEventCode.NetworkSessionConnectFailed);
        log.Record(DiagnosticEventCode.NetworkSessionDisconnected);
        log.Record(DiagnosticEventCode.NetworkSessionProtocolFailure);
        log.Record(DiagnosticEventCode.NetworkSessionEnded);
        log.Record(DiagnosticEventCode.NetworkSessionReconnectSucceeded);
        log.Record(DiagnosticEventCode.NetworkSessionReconnectFailed);
        log.Record(DiagnosticEventCode.NetworkSessionPingAnswered);
        log.Record(DiagnosticEventCode.NetworkSessionPingEnded);

        Assert.Equal(
            new[]
            {
                DiagnosticSeverity.Information, DiagnosticSeverity.Warning, DiagnosticSeverity.Information,
                DiagnosticSeverity.Error, DiagnosticSeverity.Warning, DiagnosticSeverity.Information,
                DiagnosticSeverity.Warning, DiagnosticSeverity.Information, DiagnosticSeverity.Warning
            },
            log.Snapshot().Select(x => x.Severity).ToArray());
    }

    [Fact]
    public void JournalAusfallUnterbrichtDenBetriebNichtUndWirdEinmaligVermerkt()
    {
        var journal = new RecordingJournal(0);
        var log = new DiagnosticEventLog(8, null, journal);

        log.Record(DiagnosticEventCode.ApplicationStarted);
        log.Record(DiagnosticEventCode.ApplicationStopped);
        log.Record(DiagnosticEventCode.SettingsSaveFailed);

        var snapshot = log.Snapshot();
        Assert.Equal(3, journal.Attempts);
        Assert.Equal(4, snapshot.Count);
        Assert.Equal(DiagnosticEventCode.DiagnosticJournalFailed, snapshot[1].Code);
        Assert.Equal(DiagnosticSeverity.Warning, snapshot[1].Severity);
        Assert.Single(snapshot, x => x.Code == DiagnosticEventCode.DiagnosticJournalFailed);
    }

    [Fact]
    public void UnbekannterCodeWirdWeiterhinAbgelehntUndNichtProtokolliert()
    {
        var journal = new RecordingJournal();
        var log = new DiagnosticEventLog(256, null, journal);

        Assert.Throws<ArgumentOutOfRangeException>(() => log.Record((DiagnosticEventCode)999));
        Assert.Empty(log.Snapshot());
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public void SpeicherpufferBleibtUnabhaengigVomJournal()
    {
        var journal = new RecordingJournal();
        var log = new DiagnosticEventLog(2, null, journal);

        log.Record(DiagnosticEventCode.ApplicationStarted);
        log.Record(DiagnosticEventCode.LocalScanStarted);
        log.Record(DiagnosticEventCode.LocalScanCompleted);

        Assert.Equal(3, journal.Entries.Count);
        Assert.Equal(
            new[] { DiagnosticEventCode.LocalScanStarted, DiagnosticEventCode.LocalScanCompleted },
            log.Snapshot().Select(x => x.Code).ToArray());
    }

    private sealed class RecordingJournal(int failFrom = int.MaxValue) : IDiagnosticJournal
    {
        private readonly List<DiagnosticEvent> entries = [];

        public int Attempts { get; private set; }

        public IReadOnlyList<DiagnosticEvent> Entries => entries;

        public void Write(DiagnosticEvent entry)
        {
            Attempts++;
            if (Attempts > failFrom) throw new IOException("Journal nicht verfügbar.");
            entries.Add(entry);
        }
    }
}
