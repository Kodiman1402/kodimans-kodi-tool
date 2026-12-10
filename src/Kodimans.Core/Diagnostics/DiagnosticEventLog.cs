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
    UserDataRestoreFailed,
    AdbBackupStarted,
    AdbBackupCompleted,
    AdbBackupCancelled,
    AdbBackupRefused,
    AdbBackupFailed,
    AdbRestoreStarted,
    AdbRestoreCompleted,
    AdbRestoreCancelled,
    AdbRestoreRefused,
    AdbRestoreFailed,
    AdbInstallStarted,
    AdbInstallCompleted,
    AdbInstallRefused,
    AdbInstallFailed,
    VegaProbeStarted,
    VegaProbeAnswered,
    VegaProbeUnanswered,
    VegaProbeCancelled,
    VegaProbeFailed,
    DeviceDiscoveryStarted,
    DeviceDiscoveryCompleted,
    DeviceDiscoveryCancelled,
    DeviceDiscoveryFailed,
    DeviceDescriptionLoaded,
    DeviceDescriptionFailed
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
        DiagnosticEventCode.UserDataRestoreCompleted or
        DiagnosticEventCode.AdbBackupStarted or DiagnosticEventCode.AdbBackupCompleted or
        DiagnosticEventCode.AdbRestoreStarted or DiagnosticEventCode.AdbRestoreCompleted or
        DiagnosticEventCode.AdbInstallStarted or DiagnosticEventCode.AdbInstallCompleted or
        DiagnosticEventCode.VegaProbeStarted or DiagnosticEventCode.VegaProbeAnswered or
        DiagnosticEventCode.VegaProbeCancelled or
        DiagnosticEventCode.DeviceDiscoveryStarted or DiagnosticEventCode.DeviceDiscoveryCompleted or
        DiagnosticEventCode.DeviceDiscoveryCancelled or DiagnosticEventCode.DeviceDescriptionLoaded
        => DiagnosticSeverity.Information,
        DiagnosticEventCode.SettingsLoadFailed or DiagnosticEventCode.SettingsSaveFailed or
        DiagnosticEventCode.DiagnosticJournalFailed or DiagnosticEventCode.NetworkSessionConnectFailed or
        DiagnosticEventCode.NetworkSessionEnded or DiagnosticEventCode.NetworkSessionReconnectFailed or
        DiagnosticEventCode.NetworkSessionPingEnded or DiagnosticEventCode.KodiLogDiagnosticsPartial or
        DiagnosticEventCode.KodiLogDiagnosticsFailed or
        DiagnosticEventCode.UserDataBackupCancelled or DiagnosticEventCode.UserDataBackupRefused or
        DiagnosticEventCode.UserDataRestoreCancelled or
        DiagnosticEventCode.UserDataRestoreRefused or
        DiagnosticEventCode.AdbBackupCancelled or DiagnosticEventCode.AdbBackupRefused or
        DiagnosticEventCode.AdbRestoreCancelled or DiagnosticEventCode.AdbRestoreRefused or
        DiagnosticEventCode.AdbInstallRefused or DiagnosticEventCode.VegaProbeUnanswered or
        DiagnosticEventCode.DeviceDescriptionFailed
        => DiagnosticSeverity.Warning,
        DiagnosticEventCode.LocalScanFailed or DiagnosticEventCode.UnhandledUiException or
        DiagnosticEventCode.UnhandledTaskException or DiagnosticEventCode.UnhandledBackgroundException or
        DiagnosticEventCode.NetworkSessionProtocolFailure or
        DiagnosticEventCode.UserDataBackupFailed or
        DiagnosticEventCode.UserDataRestoreFailed or
        DiagnosticEventCode.AdbBackupFailed or DiagnosticEventCode.AdbRestoreFailed or
        DiagnosticEventCode.AdbInstallFailed or DiagnosticEventCode.VegaProbeFailed or
        DiagnosticEventCode.DeviceDiscoveryFailed
        => DiagnosticSeverity.Error,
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

