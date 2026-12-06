using System.Globalization;
using System.Text;
using Kodimans.Core.Diagnostics;

namespace Kodimans.Infrastructure.Diagnostics;

/// <summary>
/// Rotierendes Dateijournal für feste Diagnosecodes.
/// </summary>
/// <remarks>
/// <para>
/// Geschrieben wird ausschließlich <c>Zeitstempel (UTC) Schweregrad Code</c>.
/// Ausnahmetexte, Pfade, Benutzernamen, Hostnamen und Endpunkte werden nie
/// übernommen, weil der Vertrag von <see cref="IDiagnosticJournal"/> keinen
/// Freitext zulässt.
/// </para>
/// <para>
/// Grenzen: Es gibt kein gemeinsam genutztes Schreibrecht zwischen Prozessen
/// (Append mit <see cref="FileShare.Read"/>); parallele Instanzen derselben
/// Anwendung können einen Eintrag verlieren. Rotation ist best effort und nicht
/// atomar. Reparse-Punkte werden nur auf dem Protokollverzeichnis geprüft.
/// </para>
/// </remarks>
public sealed class RollingFileDiagnosticJournal : IDiagnosticJournal
{
    public const int MaximumFileBytesLimit = 4 * 1024 * 1024;
    public const int MaximumFilesLimit = 20;
    private const string FileName = "diagnostics.log";
    private static readonly UTF8Encoding LogEncoding = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string directoryPath;
    private readonly int maximumFileBytes;
    private readonly int maximumFiles;
    private readonly object gate = new();

    public RollingFileDiagnosticJournal(string directoryPath, int maximumFileBytes = 256 * 1024, int maximumFiles = 3)
    {
        if (string.IsNullOrWhiteSpace(directoryPath)) throw new ArgumentException("Verzeichnis fehlt.", nameof(directoryPath));
        if (maximumFileBytes is < 1024 or > MaximumFileBytesLimit)
            throw new ArgumentOutOfRangeException(nameof(maximumFileBytes));
        if (maximumFiles is < 1 or > MaximumFilesLimit) throw new ArgumentOutOfRangeException(nameof(maximumFiles));
        this.directoryPath = Path.GetFullPath(directoryPath);
        this.maximumFileBytes = maximumFileBytes;
        this.maximumFiles = maximumFiles;
    }

    /// <summary>Aktive Protokolldatei; ältere Dateien enden auf <c>.1</c>, <c>.2</c> und so weiter.</summary>
    public string CurrentFilePath => Path.Combine(directoryPath, FileName);

    public void Write(DiagnosticEvent entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var line = FormatLine(entry);
        lock (gate)
        {
            EnsureDirectory();
            RotateIfNeeded(LogEncoding.GetByteCount(line + Environment.NewLine));
            File.AppendAllText(CurrentFilePath, line + Environment.NewLine, LogEncoding);
        }
    }

    /// <summary>Zeilenformat ohne jede benutzerabhängige Zeichenkette.</summary>
    internal static string FormatLine(DiagnosticEvent entry) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{entry.TimestampUtc.ToUniversalTime():yyyy-MM-dd'T'HH:mm:ss.fff'Z'} {SeverityText(entry.Severity),-11} {entry.Code}");

    private static string SeverityText(DiagnosticSeverity severity) => severity switch
    {
        DiagnosticSeverity.Information => "INFORMATION",
        DiagnosticSeverity.Warning => "WARNING",
        DiagnosticSeverity.Error => "ERROR",
        _ => throw new ArgumentOutOfRangeException(nameof(severity))
    };

    private string ArchivePath(int index) => Path.Combine(directoryPath, $"{FileName}.{index}");

    private void EnsureDirectory()
    {
        Directory.CreateDirectory(directoryPath);
        var root = Path.GetPathRoot(directoryPath);
        var current = directoryPath;
        while (!string.IsNullOrEmpty(current) && !string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Das Protokollverzeichnis darf kein Verweis sein.");
            current = Path.GetDirectoryName(current);
        }
    }

    private void RotateIfNeeded(int incomingBytes)
    {
        var path = CurrentFilePath;
        if (!File.Exists(path)) return;
        if (new FileInfo(path).Length + incomingBytes <= maximumFileBytes) return;
        if (maximumFiles == 1)
        {
            File.Delete(path);
            return;
        }
        var oldest = ArchivePath(maximumFiles - 1);
        if (File.Exists(oldest)) File.Delete(oldest);
        for (var index = maximumFiles - 2; index >= 1; index--)
        {
            var source = ArchivePath(index);
            if (File.Exists(source)) File.Move(source, ArchivePath(index + 1), overwrite: true);
        }
        File.Move(path, ArchivePath(1), overwrite: true);
    }
}
