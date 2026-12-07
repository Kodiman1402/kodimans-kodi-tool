using System.Diagnostics;

namespace Kodimans.Core.Backup;

/// <summary>Feste Zustände; es werden weder Prozessnamen noch Pfade oder Ausnahmetexte zurückgegeben.</summary>
public enum KodiBackupPreflightStatus { Ready, KodiRunning, SourceBusy, Unavailable }

/// <summary>Ergebnis der Vorprüfung; <see cref="KodiBackupPreflightStatus.Ready"/> ist die einzige Freigabe.</summary>
public sealed record KodiBackupPreflightResult(KodiBackupPreflightStatus Status);

/// <summary>Prüft, ob ein Kodi-Prozess läuft; injizierbar, damit Tests keinen echten Prozess starten.</summary>
public interface IKodiProcessProbe
{
    /// <summary>Liefert <c>true</c>, wenn ein Kodi-Prozess angenommen wird. Ausnahmen gelten als "nicht entscheidbar".</summary>
    bool IsKodiRunning();
}

/// <summary>
/// Prüft ausschließlich den Prozessnamen <c>kodi</c> (also <c>kodi.exe</c>), so wie ihn die portable
/// und die installierte Windows-Version verwenden. Andere Programme werden nicht beendet oder geprüft.
/// </summary>
public sealed class SystemKodiProcessProbe : IKodiProcessProbe
{
    public bool IsKodiRunning()
    {
        var processes = Process.GetProcessesByName("kodi");
        try { return processes.Length > 0; }
        finally { foreach (var process in processes) process.Dispose(); }
    }
}

/// <summary>
/// M6-2-Vorprüfung vor einer Sicherung: erkennt einen laufenden Kodi-Prozess und exklusiv belegte
/// Dateien der obersten Benutzerdaten-Ebene. Es wird nur gelesen: keine Datei wird geöffnet, um sie
/// zu ändern, und die Prüfung verändert keine Inhalte, Zeitstempel oder Attribute. Die Prüfung ist
/// bestenfalls eine Momentaufnahme und nicht atomar; ein Kodi-Start nach der Prüfung bleibt möglich.
/// </summary>
public sealed class KodiBackupPreflight
{
    /// <summary>Obergrenze der geprüften Dateien; mehr Dateien werden nicht geprüft (Momentaufnahme).</summary>
    public const int MaximumProbeFiles = 512;

    private readonly IKodiProcessProbe _probe;

    public KodiBackupPreflight(IKodiProcessProbe? probe = null) => _probe = probe ?? new SystemKodiProcessProbe();

    public KodiBackupPreflightResult Check(string userDataDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userDataDirectory)) return new(KodiBackupPreflightStatus.Unavailable);
        try
        {
            var root = Path.GetFullPath(userDataDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!Directory.Exists(root)) return new(KodiBackupPreflightStatus.Unavailable);
            var attributes = File.GetAttributes(root);
            if ((attributes & FileAttributes.Directory) == 0 || (attributes & FileAttributes.ReparsePoint) != 0)
                return new(KodiBackupPreflightStatus.Unavailable);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            return new(KodiBackupPreflightStatus.Unavailable);
        }

        bool running;
        try { running = _probe.IsKodiRunning(); }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or
            System.ComponentModel.Win32Exception or PlatformNotSupportedException)
        {
            // Nicht entscheidbar: keine Freigabe ohne verlässliche Prozessprüfung.
            return new(KodiBackupPreflightStatus.Unavailable);
        }
        if (running) return new(KodiBackupPreflightStatus.KodiRunning);

        try
        {
            var probe = new DirectoryInfo(userDataDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var checkedFiles = 0;
            foreach (var file in probe.EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                         .OrderBy(item => item.Name, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (checkedFiles++ >= MaximumProbeFiles) break;
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                // Exklusives Lesen belegt eine fremde Sperre, ohne die Datei zu verändern.
                using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.None);
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (IOException) { return new(KodiBackupPreflightStatus.SourceBusy); }
        catch (UnauthorizedAccessException) { return new(KodiBackupPreflightStatus.Unavailable); }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or
            System.Security.SecurityException)
        {
            return new(KodiBackupPreflightStatus.Unavailable);
        }

        return new(KodiBackupPreflightStatus.Ready);
    }
}
