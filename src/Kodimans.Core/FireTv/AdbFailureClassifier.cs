namespace Kodimans.Core.FireTv;

/// <summary>
/// Fixed reasons for a failed ADB call. The values are derived from a small set of documented
/// markers in the captured text; the text itself is never shown, stored or journaled.
/// </summary>
public enum AdbFailureReason
{
    None,
    /// <summary>No device (or not this serial) attached, for example after an unplug.</summary>
    DeviceNotFound,
    /// <summary>The device shows the authorisation dialog and has not been confirmed yet.</summary>
    DeviceUnauthorized,
    /// <summary>The device is listed but not reachable; usually a stale wireless connection.</summary>
    DeviceOffline,
    /// <summary>The device refused the access, typical on newer Fire OS versions (scoped storage).</summary>
    PermissionDenied,
    /// <summary>The remote path does not exist (for example Kodi was never started).</summary>
    RemotePathMissing,
    /// <summary>The device reports a full file system.</summary>
    InsufficientStorage,
    /// <summary>The ADB server itself answered, for example a version mismatch with another tool.</summary>
    ServerProblem,
    /// <summary>A network connection to the endpoint was refused or not possible.</summary>
    ConnectionFailed,
    /// <summary>The bounded time limit was reached; the child process was terminated.</summary>
    TimedOut,
    /// <summary>
    /// The shell ran but does not know the command (for example <c>getprop</c> on Vega OS, which has
    /// no Android tooling). Reachable through ADB, but nothing Android-specific works.
    /// </summary>
    ShellCommandMissing,
    /// <summary>Any other failure; no marker matched.</summary>
    Unknown
}

/// <summary>
/// Turns the bounded ADB output into a fixed reason. Markers are checked in a fixed order, because
/// one answer can contain several of them (for example a missing path together with a permission
/// error). Only a lower-cased copy is compared; nothing is ever returned verbatim.
/// </summary>
public static class AdbFailureClassifier
{
    public static AdbFailureReason Classify(AdbProcessResult? result)
    {
        if (result is null) return AdbFailureReason.Unknown;
        if (result.State == AdbProcessState.TimedOut) return AdbFailureReason.TimedOut;
        if (result.Succeeded) return AdbFailureReason.None;
        if (result.State == AdbProcessState.NotStarted) return AdbFailureReason.Unknown;

        var text = (result.StandardOutput + "\n" + result.StandardError).ToLowerInvariant();
        if (text.Contains("unauthorized", StringComparison.Ordinal)) return AdbFailureReason.DeviceUnauthorized;
        if (text.Contains("device offline", StringComparison.Ordinal) || text.Contains(": offline", StringComparison.Ordinal))
            return AdbFailureReason.DeviceOffline;
        // A shell that answers but does not know the command. Checked before the "not found" markers,
        // because "command not found" would otherwise be read as a missing device. Observed on a Vega
        // OS device: adb reaches it, /bin/sh runs, getprop does not exist.
        if (text.Contains(": command not found", StringComparison.Ordinal) ||
            text.Contains("inaccessible or not found", StringComparison.Ordinal))
            return AdbFailureReason.ShellCommandMissing;
        if (text.Contains("permission denied", StringComparison.Ordinal) ||
            text.Contains("operation not permitted", StringComparison.Ordinal) ||
            text.Contains("read-only file system", StringComparison.Ordinal))
            return AdbFailureReason.PermissionDenied;
        if (text.Contains("no space left on device", StringComparison.Ordinal) ||
            text.Contains("insufficient storage", StringComparison.Ordinal))
            return AdbFailureReason.InsufficientStorage;
        if (text.Contains("no such file or directory", StringComparison.Ordinal) ||
            text.Contains("does not exist", StringComparison.Ordinal))
            return AdbFailureReason.RemotePathMissing;
        if (text.Contains("no devices/emulators found", StringComparison.Ordinal) ||
            text.Contains("device not found", StringComparison.Ordinal) ||
            text.Contains("not found", StringComparison.Ordinal) && text.Contains("device", StringComparison.Ordinal))
            return AdbFailureReason.DeviceNotFound;
        if (text.Contains("adb server version", StringComparison.Ordinal) ||
            text.Contains("cannot start server", StringComparison.Ordinal) ||
            text.Contains("protocol fault", StringComparison.Ordinal) ||
            text.Contains("server didn't ack", StringComparison.Ordinal) ||
            text.Contains("failed to start daemon", StringComparison.Ordinal))
            return AdbFailureReason.ServerProblem;
        if (text.Contains("connection refused", StringComparison.Ordinal) ||
            text.Contains("failed to connect", StringComparison.Ordinal) ||
            text.Contains("unable to connect", StringComparison.Ordinal) ||
            text.Contains("cannot connect", StringComparison.Ordinal) ||
            text.Contains("connection reset", StringComparison.Ordinal))
            return AdbFailureReason.ConnectionFailed;
        return AdbFailureReason.Unknown;
    }

    /// <summary>Fixed German text per reason; it carries no detail from the device answer.</summary>
    public static string Describe(AdbFailureReason reason) => reason switch
    {
        AdbFailureReason.None => "kein Fehler",
        AdbFailureReason.DeviceNotFound =>
            "Das Gerät ist nicht mehr verbunden. Kabel beziehungsweise WLAN-Verbindung prüfen und die Geräteliste neu lesen.",
        AdbFailureReason.DeviceUnauthorized =>
            "Das Gerät hat den Zugriff nicht bestätigt. Am Fire TV die Rückfrage „USB-Debugging zulassen“ bestätigen und die Geräteliste neu lesen.",
        AdbFailureReason.DeviceOffline =>
            "Das Gerät ist gemeldet, aber nicht erreichbar. Bei kabelloser Verbindung neu verbinden oder das Kabel prüfen.",
        AdbFailureReason.PermissionDenied =>
            "Das Gerät verweigert den Zugriff auf diesen Ordner. Neuere Fire-OS-Versionen schützen App-Daten (Scoped Storage); ohne Zugriff auf den Kodi-Ordner ist keine Sicherung möglich.",
        AdbFailureReason.RemotePathMissing =>
            "Der Ordner ist am Gerät nicht vorhanden. Kodi einmal am Fire TV starten, damit es seine Benutzerdaten anlegt.",
        AdbFailureReason.ShellCommandMissing =>
            "Die Shell des Geräts läuft, kennt den Befehl aber nicht. Auf Vega OS fehlen die Android-Werkzeuge wie getprop; Geräteeigenschaften, APK-Installation und Kodi-Steuerung sind dort deshalb nicht möglich.",
        AdbFailureReason.InsufficientStorage => "Auf dem Gerät ist nicht genügend Speicherplatz frei.",
        AdbFailureReason.ServerProblem =>
            "Der ADB-Dienst auf diesem Rechner meldet ein Problem, etwa eine andere gleichzeitig laufende ADB-Version. Andere ADB-Programme beenden und erneut versuchen.",
        AdbFailureReason.ConnectionFailed =>
            "Die Verbindung zum Gerät ist fehlgeschlagen. Adresse, Port und dasselbe Netzwerk prüfen.",
        AdbFailureReason.TimedOut =>
            "Das Zeitlimit wurde erreicht und der Vorgang abgebrochen. Es wurde nichts übernommen.",
        _ => "Die Ursache lässt sich aus der Antwort des Geräts nicht bestimmen."
    };

    /// <summary>Reason plus short text for the interface; unknown stays a generic sentence.</summary>
    public static string DescribeWithFallback(AdbFailureReason reason, string fallback) =>
        reason == AdbFailureReason.None || reason == AdbFailureReason.Unknown
            ? fallback
            : fallback + " Ursache: " + Describe(reason);
}
