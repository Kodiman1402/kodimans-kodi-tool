using System.IO.Compression;
using System.Security.Cryptography;
using Kodimans.Core.Diagnostics;

namespace Kodimans.Core.Backup;

public enum UserDataRestoreEntryState { New, Identical, Conflict }

/// <summary>
/// Trockenlauf-Ergebnis ohne jede Schreibaktion. <see cref="Conflicts"/> enthält ausschließlich
/// relative Archivnamen (begrenzt) und niemals absolute Pfade, Dateiinhalte oder Zeitstempel.
/// </summary>
public sealed record UserDataRestorePlan(int EntryCount, long TotalBytes, int NewFiles,
    int IdenticalFiles, int ConflictingFiles, bool ConflictsTruncated, IReadOnlyList<string> Conflicts);

public enum UserDataRestoreInspectionStatus { Ready, RefusedIntegrity, RefusedDestination }

public sealed record UserDataRestoreInspection(UserDataRestoreInspectionStatus Status, UserDataRestorePlan? Plan);

/// <summary>
/// Ausdrückliche Bestätigung für das Überschreiben: der Aufrufer nennt die Anzahl der zuvor
/// angezeigten Konflikte und stimmt dem Überschreiben zu. Weicht die Anzahl ab, wird nichts
/// geschrieben; damit muss jeder Konflikt einzeln angezeigt und bestätigt worden sein.
/// </summary>
public sealed record UserDataRestoreConfirmation(int ConflictCount, bool AcceptOverwrite);

public enum UserDataRestoreStatus
{
    Completed, RefusedIntegrity, RefusedConflicts, RefusedKodiRunning, RefusedDestination, Failed
}

public sealed record UserDataRestoreResult(UserDataRestoreStatus Status, int FilesWritten, int FilesSkipped,
    int ConflictsObserved, long BytesWritten);

/// <summary>
/// M6-4/M6-5-Wiederherstellung eines <c>userdata</c>-Backups, das von <see cref="UserDataBackupWriter"/>
/// erstellt wurde. Vor dem ersten Schreiben wird das gesamte Archiv über <see cref="UserDataBackupVerifier"/>
/// geprüft (Anzahl, Pfade, Längen, SHA-256, UTC-Pflicht, Grenzen). Danach folgt ein Trockenlauf
/// (<see cref="InspectAsync"/>) und, bei Konflikten, eine ausdrückliche Bestätigung. Jede Datei wird
/// über eine temporäre Nachbardatei atomar veröffentlicht und dabei erneut gegen das Manifest gehasht;
/// ein halb geschriebenes Ziel entsteht nicht. Laufendes Kodi und ein gesperrtes Ziel werden verweigert.
/// Ein gescheiterter Lauf hinterlässt einen festen Journaleintrag. Bestehende identische Dateien werden
/// nicht angefasst (Zeitstempel bleiben erhalten). SHA-256 belegt Unversehrtheit, nicht Echtheit.
/// </summary>
public sealed class UserDataRestoreService
{
    public const int MaximumReportedConflicts = 200;

    private readonly UserDataBackupVerifier _verifier;
    private readonly KodiBackupPreflight _preflight;
    private readonly DiagnosticEventLog? _log;

    public UserDataRestoreService(UserDataBackupVerifier? verifier = null, KodiBackupPreflight? preflight = null,
        DiagnosticEventLog? log = null)
    {
        _verifier = verifier ?? new UserDataBackupVerifier();
        _preflight = preflight ?? new KodiBackupPreflight();
        _log = log;
    }

    /// <summary>Trockenlauf ohne jede Schreibaktion; liefert nur feste Zählwerte und relative Konfliktnamen.</summary>
    public async Task<UserDataRestoreInspection> InspectAsync(Stream archive, string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(archive);
        cancellationToken.ThrowIfCancellationRequested();
        var root = TryResolveDestination(destinationDirectory);
        if (root is null) return new(UserDataRestoreInspectionStatus.RefusedDestination, null);
        if (!archive.CanRead || !archive.CanSeek) return new(UserDataRestoreInspectionStatus.RefusedIntegrity, null);

        archive.Position = 0;
        var verification = await _verifier.VerifyAsync(archive, cancellationToken).ConfigureAwait(false);
        if (verification.State != UserDataBackupVerificationState.Verified)
            return new(UserDataRestoreInspectionStatus.RefusedIntegrity, null);

        archive.Position = 0;
        using var zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
        var manifestEntry = FindManifest(zip);
        if (manifestEntry is null) return new(UserDataRestoreInspectionStatus.RefusedIntegrity, null);
        var manifest = await UserDataManifestReader.TryReadAsync(manifestEntry, cancellationToken).ConfigureAwait(false);
        if (manifest is null) return new(UserDataRestoreInspectionStatus.RefusedIntegrity, null);
        var plan = await BuildPlanAsync(root, manifest, cancellationToken).ConfigureAwait(false);
        if (plan is null) return new(UserDataRestoreInspectionStatus.RefusedDestination, null);
        return new(UserDataRestoreInspectionStatus.Ready, plan.Value.Plan);
    }

    /// <summary>
    /// Stellt das Archiv wieder her. Es wird nichts geschrieben, bevor die vollständige
    /// Integritätsprüfung bestanden ist und, bei Konflikten, die Anzahl der angezeigten Konflikte
    /// exakt bestätigt wurde. Abbruch wird als <see cref="OperationCanceledException"/> weitergereicht.
    /// </summary>
    public async Task<UserDataRestoreResult> RestoreAsync(Stream archive, string destinationDirectory,
        UserDataRestoreConfirmation confirmation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(confirmation);
        cancellationToken.ThrowIfCancellationRequested();
        var root = TryResolveDestination(destinationDirectory);
        if (root is null)
        {
            _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
            return new(UserDataRestoreStatus.RefusedDestination, 0, 0, 0, 0);
        }
        if (!archive.CanRead || !archive.CanSeek)
        {
            _log?.Record(DiagnosticEventCode.UserDataRestoreFailed);
            return new(UserDataRestoreStatus.Failed, 0, 0, 0, 0);
        }

        // Laufendes Kodi oder gesperrtes Ziel: keine Schreibaktion, feste Verweigerung.
        var preflight = _preflight.Check(root, cancellationToken);
        if (preflight.Status != KodiBackupPreflightStatus.Ready)
        {
            _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
            return new(preflight.Status == KodiBackupPreflightStatus.KodiRunning
                ? UserDataRestoreStatus.RefusedKodiRunning
                : UserDataRestoreStatus.RefusedDestination, 0, 0, 0, 0);
        }

        var written = 0;
        var skipped = 0;
        var conflicts = 0;
        long bytes = 0;
        try
        {
            // Integrität vor dem ersten Schreiben: vollständige Prüfung des gesamten Archivs.
            archive.Position = 0;
            var verification = await _verifier.VerifyAsync(archive, cancellationToken).ConfigureAwait(false);
            if (verification.State != UserDataBackupVerificationState.Verified)
            {
                _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
                return new(UserDataRestoreStatus.RefusedIntegrity, 0, 0, 0, 0);
            }

            archive.Position = 0;
            using var zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
            var manifestEntry = FindManifest(zip);
            var manifest = manifestEntry is null
                ? null
                : await UserDataManifestReader.TryReadAsync(manifestEntry, cancellationToken).ConfigureAwait(false);
            if (manifest is null)
            {
                _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
                return new(UserDataRestoreStatus.RefusedIntegrity, 0, 0, 0, 0);
            }

            var planned = await BuildPlanAsync(root, manifest, cancellationToken).ConfigureAwait(false);
            if (planned is null)
            {
                _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
                return new(UserDataRestoreStatus.RefusedDestination, 0, 0, 0, 0);
            }

            conflicts = planned.Value.Plan.ConflictingFiles;
            if (conflicts > 0 && (!confirmation.AcceptOverwrite || confirmation.ConflictCount != conflicts))
            {
                _log?.Record(DiagnosticEventCode.UserDataRestoreRefused);
                return new(UserDataRestoreStatus.RefusedConflicts, 0, 0, conflicts, 0);
            }

            var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var entry in zip.Entries) entries[entry.FullName] = entry;

            _log?.Record(DiagnosticEventCode.UserDataRestoreStarted);
            foreach (var item in planned.Value.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (item.State == UserDataRestoreEntryState.Identical) { skipped++; continue; }
                if (!entries.TryGetValue(item.Entry.Path, out var entry) || entry.FullName != item.Entry.Path)
                    throw new InvalidDataException("Archiveintrag fehlt.");
                bytes += await ExtractAsync(entry, item, cancellationToken).ConfigureAwait(false);
                written++;
            }
            _log?.Record(DiagnosticEventCode.UserDataRestoreCompleted);
            return new(UserDataRestoreStatus.Completed, written, skipped, conflicts, bytes);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _log?.Record(DiagnosticEventCode.UserDataRestoreCancelled);
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            InvalidDataException or ArgumentException or NotSupportedException or OverflowException or FormatException)
        {
            _log?.Record(DiagnosticEventCode.UserDataRestoreFailed);
            return new(UserDataRestoreStatus.Failed, written, skipped, conflicts, bytes);
        }
    }


    /// <summary>
    /// Schreibt genau eine Datei in eine temporäre Nachbardatei, prüft Länge und SHA-256 gegen das
    /// Manifest und veröffentlicht sie erst danach atomar. Ein Fehlschlag lässt kein Teilziel zurück.
    /// </summary>
    private static async Task<long> ExtractAsync(ZipArchiveEntry entry, PlannedEntry item,
        CancellationToken cancellationToken)
    {
        if (entry.Length != item.Entry.SizeBytes) throw new InvalidDataException("Archivlänge weicht vom Manifest ab.");
        var directory = Path.GetDirectoryName(item.TargetPath) ?? throw new InvalidDataException("Ungültiger Zielpfad.");
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory,
            "." + Path.GetFileName(item.TargetPath) + ".kodiman-restore-" + Guid.NewGuid().ToString("N") + ".tmp");
        var created = false;
        try
        {
            long written;
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192,
                FileOptions.Asynchronous))
            {
                created = true;
                await using var input = entry.Open();
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var buffer = new byte[8192];
                written = 0;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var count = await input.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    written += count;
                    if (written > item.Entry.SizeBytes)
                        throw new InvalidDataException("Archivinhalt überschreitet die Manifestlänge.");
                    hash.AppendData(buffer, 0, count);
                    await output.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                }
                if (written != item.Entry.SizeBytes ||
                    !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(item.Entry.Sha256)))
                    throw new InvalidDataException("Archivinhalt weicht vom Manifest ab.");
                await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            File.Move(temporary, item.TargetPath, overwrite: item.State == UserDataRestoreEntryState.Conflict);
            created = false;
            return written;
        }
        finally
        {
            if (created) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }


    private static async Task<(UserDataRestorePlan Plan, IReadOnlyList<PlannedEntry> Items)?> BuildPlanAsync(
        string root, BackupManifest manifest, CancellationToken cancellationToken)
    {
        var items = new List<PlannedEntry>(manifest.Entries.Count);
        var conflicts = new List<string>();
        long total = 0;
        var newFiles = 0;
        var identical = 0;
        var conflicting = 0;
        try
        {
            foreach (var expected in manifest.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!TryMapTarget(root, expected.Path, out var target) ||
                    HasUnsafeAncestors(root, target) || Directory.Exists(target)) return null;
                var state = UserDataRestoreEntryState.New;
                if (File.Exists(target))
                    state = await IsIdenticalAsync(target, expected, cancellationToken).ConfigureAwait(false)
                        ? UserDataRestoreEntryState.Identical
                        : UserDataRestoreEntryState.Conflict;
                switch (state)
                {
                    case UserDataRestoreEntryState.New: newFiles++; break;
                    case UserDataRestoreEntryState.Identical: identical++; break;
                    default: conflicting++; break;
                }
                if (state == UserDataRestoreEntryState.Conflict && conflicts.Count < MaximumReportedConflicts)
                    conflicts.Add(expected.Path);
                total += expected.SizeBytes;
                items.Add(new(expected, target, state));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or FormatException or System.Security.SecurityException)
        {
            return null;
        }
        var plan = new UserDataRestorePlan(items.Count, total, newFiles, identical, conflicting,
            conflicting > conflicts.Count, Array.AsReadOnly(conflicts.ToArray()));
        return (plan, items.AsReadOnly());
    }

    /// <summary>Vergleicht eine vorhandene Datei inhaltlich mit dem Manifest; Abweichungen gelten als Konflikt.</summary>
    private static async Task<bool> IsIdenticalAsync(string target, BackupManifestEntry expected,
        CancellationToken cancellationToken)
    {
        var info = new FileInfo(target);
        if (!info.Exists || info.Length != expected.SizeBytes ||
            expected.SizeBytes > BackupManifestValidator.MaximumEntryBytes) return false;
        await using var input = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[8192];
        long read = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var count = await input.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
            if (count == 0) break;
            read += count;
            if (read > expected.SizeBytes) return false;
            hash.AppendData(buffer, 0, count);
        }
        return read == expected.SizeBytes &&
            CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(expected.Sha256));
    }


    private static ZipArchiveEntry? FindManifest(ZipArchive zip) =>
        zip.Entries.FirstOrDefault(entry => entry.FullName == UserDataBackupWriter.ManifestEntryName);

    private static string? TryResolveDestination(string destinationDirectory)
    {
        if (string.IsNullOrWhiteSpace(destinationDirectory)) return null;
        try
        {
            var root = Path.GetFullPath(destinationDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!Directory.Exists(root)) return null;
            var attributes = File.GetAttributes(root);
            if ((attributes & FileAttributes.Directory) == 0 || (attributes & FileAttributes.ReparsePoint) != 0)
                return null;
            for (var item = Directory.GetParent(root); item is not null; item = item.Parent)
            {
                var ancestor = File.GetAttributes(item.FullName);
                if ((ancestor & FileAttributes.Directory) == 0 || (ancestor & FileAttributes.ReparsePoint) != 0)
                    return null;
            }
            return root;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            return null;
        }
    }


    /// <summary>
    /// Bildet einen Manifestpfad auf ein Ziel unterhalb des Zielordners ab. Abgelehnt werden fremde
    /// Präfixe, Rückschrägstriche, Laufwerksangaben, leere Segmente, Punktsegmente und Ausbrüche.
    /// </summary>
    private static bool TryMapTarget(string root, string archivePath, out string target)
    {
        target = string.Empty;
        if (!archivePath.StartsWith(UserDataBackupWriter.ArchivePrefix, StringComparison.Ordinal)) return false;
        var relative = archivePath[UserDataBackupWriter.ArchivePrefix.Length..];
        if (relative.Length == 0 || relative.Contains('\\') || relative.Contains(':') || relative[0] == '/')
            return false;
        foreach (var segment in relative.Split('/'))
            if (segment.Length == 0 || segment == "." || segment == "..") return false;
        try
        {
            var candidate = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!IsStrictlyWithin(candidate, root)) return false;
            target = candidate;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or
            PathTooLongException or IOException or System.Security.SecurityException)
        {
            return false;
        }
    }

    /// <summary>Vorhandene Elternordner bis zum Zielstamm dürfen weder Verweise noch Dateien sein.</summary>
    private static bool HasUnsafeAncestors(string root, string target)
    {
        for (var parent = Path.GetDirectoryName(target); parent is not null && parent.Length >= root.Length;
             parent = Path.GetDirectoryName(parent))
        {
            if (Directory.Exists(parent))
            {
                var attributes = File.GetAttributes(parent);
                if ((attributes & FileAttributes.Directory) == 0 || (attributes & FileAttributes.ReparsePoint) != 0)
                    return true;
            }
            if (string.Equals(parent, root, StringComparison.OrdinalIgnoreCase)) break;
        }
        return false;
    }

    private static bool IsStrictlyWithin(string candidate, string root) =>
        candidate.Length > root.Length + 1 &&
        (candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
         candidate.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

    private sealed record PlannedEntry(BackupManifestEntry Entry, string TargetPath, UserDataRestoreEntryState State);
}

