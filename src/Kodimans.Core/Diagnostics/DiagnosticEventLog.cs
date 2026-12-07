namespace Kodimans.Core.Diagnostics;

/// <summary>Fixed event codes: no paths, credentials, exception text or user-controlled messages.</summary>
public enum DiagnosticEventCode
{
    ApplicationStarted,
    ApplicationStopped,
    LocalScanStarted,
    LocalScanCompleted,
    LocalScanCancelled,
    LocalScanFailed,
    SettingsLoadFailed,
    SettingsSaveFailed,
    UnhandledUiException,
    UnhandledTaskException,
    UnhandledBackgroundException,
    DiagnosticJournalFailed,
    NetworkSessionConnected,
    NetworkSessionConnectFailed,
    NetworkSessionDisconnected,
    NetworkSessionProtocolFailure,
    NetworkSessionEnded,
    NetworkSessionReconnectSucceeded,
    NetworkSessionReconnectFailed,
    NetworkSessionPingAnswered,
    NetworkSessionPingEnded,
    KodiLogDiagnosticsStarted,
    KodiLogDiagnosticsCompleted,
    KodiLogDiagnosticsPartial,
    KodiLogDiagnosticsFailed,
    UserDataBackupStarted,
    UserDataBackupCompleted,
    UserDataBackupCancelled,
    UserDataBackupRefused,
    UserDataBackupFailed,
    UserDataRestoreStarted,
    UserDataRestoreCompleted,
    UserDataRestoreCancelled,
    UserDataRestoreRefused,
    UserDataRestoreFailed
}

public enum DiagnosticSeverity { Information, Warning, Error }

public sealed record DiagnosticEvent(DateTimeOffset TimestampUtc, DiagnosticEventCode Code, DiagnosticSeverity Severity);

/// <summary>Bounded, process-local event history. Optionally forwarded to a file journal.</summary>
public sealed class DiagnosticEventLog
{
    private const int MaximumCapacity = 10_000;
    private readonly object gate = new();
    private readonly Queue<DiagnosticEvent> events;
    private readonly TimeProvider timeProvider;
    private readonly int capacity;
    private readonly IDiagnosticJournal? journal;
    private bool journalFailureRecorded;

    public DiagnosticEventLog(int capacity = 256, TimeProvider? timeProvider = null, IDiagnosticJournal? journal = null)
    {
        if (capacity is < 1 or > MaximumCapacity) throw new ArgumentOutOfRangeException(nameof(capacity));
        this.capacity = capacity;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        this.journal = journal;
        events = new Queue<DiagnosticEvent>(capacity);
    }

    /// <summary>Records a fixed event code, keeps it in memory and forwards it to the journal, if any.</summary>
    public void Record(DiagnosticEventCode code)
    {
        DiagnosticEvent item;
        lock (gate)
        {
            item = EnqueueLocked(code, SeverityOf(code));
        }
        WriteToJournal(item);
    }

    /// <summary>Returns an independent oldest-first snapshot.</summary>
    public IReadOnlyList<DiagnosticEvent> Snapshot()
    {
        lock (gate) return Array.AsReadOnly(events.ToArray());
    }

    private static DiagnosticSeverity SeverityOf(DiagnosticEventCode code) => code switch
    {
        DiagnosticEventCode.ApplicationStarted or DiagnosticEventCode.ApplicationStopped or
        DiagnosticEventCode.LocalScanStarted or DiagnosticEventCode.LocalScanCompleted or
        DiagnosticEventCode.LocalScanCancelled or DiagnosticEventCode.NetworkSessionConnected or
        DiagnosticEventCode.NetworkSessionDisconnected or
        DiagnosticEventCode.NetworkSessionReconnectSucceeded or
        DiagnosticEventCode.NetworkSessionPingAnswered or
        DiagnosticEventCode.KodiLogDiagnosticsStarted or
        DiagnosticEventCode.KodiLogDiagnosticsCompleted or
        DiagnosticEventCode.UserDataBackupStarted or DiagnosticEventCode.UserDataBackupCompleted or
        DiagnosticEventCode.UserDataRestoreStarted or
        DiagnosticEventCode.UserDataRestoreCompleted => DiagnosticSeverity.Information,
        DiagnosticEventCode.SettingsLoadFailed or DiagnosticEventCode.SettingsSaveFailed or
        DiagnosticEventCode.DiagnosticJournalFailed or DiagnosticEventCode.NetworkSessionConnectFailed or
        DiagnosticEventCode.NetworkSessionEnded or DiagnosticEventCode.NetworkSessionReconnectFailed or
        DiagnosticEventCode.NetworkSessionPingEnded or DiagnosticEventCode.KodiLogDiagnosticsPartial or
        DiagnosticEventCode.KodiLogDiagnosticsFailed or
        DiagnosticEventCode.UserDataBackupCancelled or DiagnosticEventCode.UserDataBackupRefused or
        DiagnosticEventCode.UserDataRestoreCancelled or
        DiagnosticEventCode.UserDataRestoreRefused => DiagnosticSeverity.Warning,
        DiagnosticEventCode.LocalScanFailed or DiagnosticEventCode.UnhandledUiException or
        DiagnosticEventCode.UnhandledTaskException or DiagnosticEventCode.UnhandledBackgroundException or
        DiagnosticEventCode.NetworkSessionProtocolFailure or
        DiagnosticEventCode.UserDataBackupFailed or
        DiagnosticEventCode.UserDataRestoreFailed => DiagnosticSeverity.Error,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };

    private DiagnosticEvent EnqueueLocked(DiagnosticEventCode code, DiagnosticSeverity severity)
    {
        var item = new DiagnosticEvent(timeProvider.GetUtcNow().ToUniversalTime(), code, severity);
        if (events.Count == capacity) events.Dequeue();
        events.Enqueue(item);
        return item;
    }

    /// <summary>
    /// Journal failures must never interrupt the running application and must never expose
    /// details: the first failure is noted in memory only, later ones are suppressed.
    /// </summary>
    private void WriteToJournal(DiagnosticEvent entry)
    {
        if (journal is null) return;
        try
        {
            journal.Write(entry);
        }
        catch (Exception exception) when (IsJournalFailure(exception))
        {
            lock (gate)
            {
                if (journalFailureRecorded) return;
                journalFailureRecorded = true;
                EnqueueLocked(DiagnosticEventCode.DiagnosticJournalFailed, DiagnosticSeverity.Warning);
            }
        }
    }

    private static bool IsJournalFailure(Exception exception) =>
        exception is IOException or InvalidDataException or UnauthorizedAccessException or
            System.Security.SecurityException or NotSupportedException or ObjectDisposedException;
}

