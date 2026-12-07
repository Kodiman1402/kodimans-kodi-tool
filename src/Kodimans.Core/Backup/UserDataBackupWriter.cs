using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Kodimans.Core.Backup;

/// <summary>Fixed counts only: no paths and no file contents are returned.</summary>
public sealed record UserDataBackupResult(BackupManifest Manifest, int FileCount, long TotalBytes, int SkippedEntries);

/// <summary>
/// Full backup of a Kodi userdata directory with a fixed, documented scope: every regular file
/// below the given directory is included, except the top-level <c>Cache</c> and <c>Thumbnails</c>
/// directories. Reparse points are never followed, and their names are not written.
/// <para>
/// Archive names are relative and always start with <c>userdata/</c>; absolute paths, drive
/// letters, <c>..</c> segments and backslashes never enter the archive. Each manifest entry
/// carries the source file's UTC write time and its SHA-256. An existing destination is never
/// overwritten; the archive is published from a temporary sibling file after it is closed.
/// </para>
/// <para>
/// Limits: 50 000 files, 2 GiB per file, 20 GiB total. Content is not scanned for secrets.
/// Path and change checks are best effort and not atomic. A running Kodi process is not detected
/// here, and there is no restore.
/// </para>
/// </summary>
public sealed class UserDataBackupWriter
{
    public const string ArchivePrefix = "userdata/";
    public const string ManifestEntryName = "manifest.json";

    /// <summary>Excluded only directly below the userdata directory, compared case-insensitively.</summary>
    public static readonly IReadOnlyList<string> ExcludedTopLevelDirectories =
        Array.AsReadOnly(new[] { "Cache", "Thumbnails" });

    private readonly int _maximumFiles;
    private readonly long _maximumFileBytes;
    private readonly long _maximumTotalBytes;

    public UserDataBackupWriter(int maximumFiles = BackupManifestValidator.MaximumEntries,
        long maximumFileBytes = BackupManifestValidator.MaximumEntryBytes,
        long maximumTotalBytes = BackupManifestValidator.MaximumTotalBytes)
    {
        if (maximumFiles is < 1 or > BackupManifestValidator.MaximumEntries)
            throw new ArgumentOutOfRangeException(nameof(maximumFiles));
        if (maximumFileBytes is < 1 or > BackupManifestValidator.MaximumEntryBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumFileBytes));
        if (maximumTotalBytes is < 1 or > BackupManifestValidator.MaximumTotalBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumTotalBytes));
        _maximumFiles = maximumFiles;
        _maximumFileBytes = maximumFileBytes;
        _maximumTotalBytes = maximumTotalBytes;
    }

    public async Task<UserDataBackupResult> CreateAsync(string userDataDirectory, string destinationPath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userDataDirectory))
            throw new ArgumentException("Ungültiges Benutzerdatenverzeichnis.", nameof(userDataDirectory));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Ungültiger Zielpfad.", nameof(destinationPath));

        var sourceRoot = Path.GetFullPath(userDataDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!Directory.Exists(sourceRoot)) throw new DirectoryNotFoundException("Das Benutzerdatenverzeichnis ist nicht vorhanden.");
        var sourceAttributes = File.GetAttributes(sourceRoot);
        if ((sourceAttributes & FileAttributes.Directory) == 0 || (sourceAttributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Das Benutzerdatenverzeichnis ist kein direkt lesbarer Ordner.");
        CheckDirectoryAncestors(sourceRoot, cancellationToken);

        var target = Path.GetFullPath(destinationPath);
        if (!string.Equals(Path.GetExtension(target), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Zieldatei muss .zip sein.", nameof(destinationPath));
        var directory = Path.GetDirectoryName(target) ?? throw new ArgumentException("Ungültiger Zielordner.", nameof(destinationPath));
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("Der Zielordner ist nicht vorhanden.");
        CheckDirectoryAncestors(directory, cancellationToken);
        if (IsStrictlyWithin(target, sourceRoot))
            throw new ArgumentException("Die Zieldatei darf nicht im gesicherten Verzeichnis liegen.", nameof(destinationPath));
        if (File.Exists(target)) throw new IOException("Zieldatei existiert bereits.");

        var collected = Collect(sourceRoot, cancellationToken);
        if (collected.Items.Count == 0) throw new IOException("Der Sicherungsumfang ist leer.");

        // Reject unsupported file names before the archive is created.
        var proposed = new List<BackupManifestEntry>(collected.Items.Count);
        foreach (var item in collected.Items)
            proposed.Add(new(ArchivePrefix + item.RelativePath, item.Length, new string('0', 64)));
        if (!BackupManifestValidator.Validate(new(BackupManifestValidator.SupportedFormatVersion, proposed)).IsValid)
            throw new IOException("Sicherungsquelle enthält einen nicht unterstützten Dateinamen.");

        // A newly created temporary sibling is published only after the archive closes.
        // File.Move without overwrite preserves an existing destination.
        string temporary = Path.Combine(directory, ".kodiman-userdata-backup-" + Guid.NewGuid().ToString("N") + ".tmp");
        var created = false;
        long total = 0;
        BackupManifest? completedManifest = null;
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 8192, FileOptions.Asynchronous))
            {
                created = true;
                using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
                var entries = new List<BackupManifestEntry>(collected.Items.Count);
                foreach (var item in collected.Items)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var before = new FileInfo(item.FullPath);
                    if (!before.Exists) throw new IOException("Quelldatei wurde während der Sicherung entfernt.");
                    var expectedSize = before.Length;
                    var expectedWrite = before.LastWriteTimeUtc;
                    if (expectedSize > _maximumFileBytes || expectedSize > _maximumTotalBytes - total)
                        throw new IOException("Sicherungsgrößenlimit überschritten.");
                    var archiveName = ArchivePrefix + item.RelativePath;
                    var zipEntry = archive.CreateEntry(archiveName, CompressionLevel.Optimal);
                    // The ZIP DOS timestamp is timezone-less; the exact UTC instant is kept in the manifest.
                    await using var zipStream = zipEntry.Open();
                    await using var input = new FileStream(item.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
                        FileOptions.Asynchronous | FileOptions.SequentialScan);
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer = new byte[8192];
                    long written = 0;
                    while (true)
                    {
                        var read = await input.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                        if (read == 0) break;
                        written += read;
                        if (written > _maximumFileBytes || written > _maximumTotalBytes - total)
                            throw new IOException("Sicherungsgrößenlimit überschritten.");
                        hash.AppendData(buffer, 0, read);
                        await zipStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    }
                    var after = new FileInfo(item.FullPath);
                    if (!after.Exists || written != expectedSize || after.Length != expectedSize || after.LastWriteTimeUtc != expectedWrite)
                        throw new IOException("Quelldatei wurde während der Sicherung verändert.");
                    total += written;
                    entries.Add(new(archiveName, written, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
                        new DateTimeOffset(DateTime.SpecifyKind(expectedWrite, DateTimeKind.Utc))));
                }
                var manifest = new BackupManifest(BackupManifestValidator.SupportedFormatVersion, entries.AsReadOnly());
                if (!BackupManifestValidator.Validate(manifest).IsValid)
                    throw new IOException("Sicherungsmanifest ist ungültig.");
                var manifestEntry = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
                await using (var stream = manifestEntry.Open())
                    await JsonSerializer.SerializeAsync(stream, manifest, cancellationToken: cancellationToken).ConfigureAwait(false);
                completedManifest = manifest;
                cancellationToken.ThrowIfCancellationRequested();
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, target, overwrite: false);
            created = false;
            return new(completedManifest!, completedManifest!.Entries.Count, total, collected.Skipped);
        }
        finally
        {
            if (created) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }

    private static bool IsStrictlyWithin(string candidate, string root) =>
        candidate.Length > root.Length + 1 &&
        (candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
         candidate.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

    private static void CheckDirectoryAncestors(string path, CancellationToken token)
    {
        var ancestors = new Stack<string>();
        for (var item = new DirectoryInfo(path); item is not null; item = item.Parent) ancestors.Push(item.FullName);
        while (ancestors.TryPop(out var ancestor))
        {
            token.ThrowIfCancellationRequested();
            var attributes = File.GetAttributes(ancestor);
            if ((attributes & FileAttributes.Directory) == 0 || (attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Verzeichnispfad enthält einen Verweis oder ist nicht verfügbar.");
        }
    }

    private CollectedFiles Collect(string root, CancellationToken token)
    {
        var items = new List<CollectedFile>();
        var skipped = 0;
        CollectDirectory(new DirectoryInfo(root), string.Empty, items, ref skipped, token);
        return new(items, skipped);
    }

    private void CollectDirectory(DirectoryInfo directory, string relativePath, List<CollectedFile> items,
        ref int skipped, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // Ordinal sorting keeps the archive order stable; enumeration order is not defined.
        foreach (var child in directory.EnumerateFileSystemInfos().OrderBy(item => item.Name, StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            if ((child.Attributes & FileAttributes.ReparsePoint) != 0) { skipped++; continue; }
            if (child is DirectoryInfo subdirectory)
            {
                if (relativePath.Length == 0 &&
                    ExcludedTopLevelDirectories.Contains(subdirectory.Name, StringComparer.OrdinalIgnoreCase)) continue;
                CollectDirectory(subdirectory, Combine(relativePath, subdirectory.Name), items, ref skipped, token);
            }
            else if (child is FileInfo file)
            {
                items.Add(new(file.FullName, Combine(relativePath, file.Name), file.Length));
                if (items.Count > _maximumFiles)
                    throw new IOException("Sicherungsgrenze für die Dateianzahl überschritten.");
            }
        }
    }

    private static string Combine(string parent, string name) =>
        parent.Length == 0 ? name : parent + "/" + name;

    private sealed record CollectedFile(string FullPath, string RelativePath, long Length);
    private sealed record CollectedFiles(List<CollectedFile> Items, int Skipped);
}
