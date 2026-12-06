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
    SettingsSaveFailed
}

public enum DiagnosticSeverity { Information, Warning, Error }

public sealed record DiagnosticEvent(DateTimeOffset TimestampUtc, DiagnosticEventCode Code, DiagnosticSeverity Severity);

/// <summary>Bounded, process-local event history. It does not write files or transmit data.</summary>
public sealed class DiagnosticEventLog
{
    private const int MaximumCapacity = 10_000;
    private readonly object gate = new();
    private readonly Queue<DiagnosticEvent> events;
    private readonly TimeProvider timeProvider;
    private readonly int capacity;

    public DiagnosticEventLog(int capacity = 256, TimeProvider? timeProvider = null)
    {
        if (capacity is < 1 or > MaximumCapacity) throw new ArgumentOutOfRangeException(nameof(capacity));
        this.capacity = capacity;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        events = new Queue<DiagnosticEvent>(capacity);
    }

    public void Record(DiagnosticEventCode code)
    {
        var severity = code switch
        {
            DiagnosticEventCode.ApplicationStarted or DiagnosticEventCode.ApplicationStopped or
            DiagnosticEventCode.LocalScanStarted or DiagnosticEventCode.LocalScanCompleted or
            DiagnosticEventCode.LocalScanCancelled => DiagnosticSeverity.Information,
            DiagnosticEventCode.SettingsLoadFailed or DiagnosticEventCode.SettingsSaveFailed => DiagnosticSeverity.Warning,
            DiagnosticEventCode.LocalScanFailed => DiagnosticSeverity.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        };
        lock (gate)
        {
            var item = new DiagnosticEvent(timeProvider.GetUtcNow().ToUniversalTime(), code, severity);
            if (events.Count == capacity) events.Dequeue();
            events.Enqueue(item);
        }
    }

    /// <summary>Returns an independent oldest-first snapshot.</summary>
    public IReadOnlyList<DiagnosticEvent> Snapshot()
    {
        lock (gate) return Array.AsReadOnly(events.ToArray());
    }
}
