using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Kodimans.Core.Backup;

/// <summary>One explicitly selected local add-on manifest and its relative archive name.</summary>
public sealed record AddonManifestBackupFile(string SourcePath, string ArchivePath);

/// <summary>
/// Restricted unencrypted backup of explicitly selected addon.xml files. This is not a full
/// Kodi backup: userdata, databases, logs and other files are refused. Content is not scanned
/// for secrets. Path/reparse and change checks are best effort and are not atomic.
/// </summary>
public sealed class AddonManifestBackupWriter
{
    public const int MaximumFiles = 1024;
    public const long MaximumFileBytes = 32L * 1024 * 1024;
    public const long MaximumTotalBytes = 128L * 1024 * 1024;

    public async Task<BackupManifest> CreateAsync(string destinationPath,
        IReadOnlyList<AddonManifestBackupFile> files, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count is < 1 or > MaximumFiles) throw new ArgumentException("Ungültige Dateiauswahl.", nameof(files));
        var target = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(target) ?? throw new ArgumentException("Ungültiger Zielordner.", nameof(destinationPath));
        if (!string.Equals(Path.GetExtension(target), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Zieldatei muss .zip sein.", nameof(destinationPath));
        CheckDirectoryAncestors(directory, cancellationToken);

        var selections = new List<(string Source, string Archive)>(files.Count);
        var proposedEntries = new List<BackupManifestEntry>(files.Count);
        foreach (var item in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item is null || string.IsNullOrWhiteSpace(item.SourcePath) || string.IsNullOrWhiteSpace(item.ArchivePath))
                throw new ArgumentException("Ungültige Dateiauswahl.", nameof(files));
            var source = Path.GetFullPath(item.SourcePath);
            if (!string.Equals(Path.GetFileName(source), "addon.xml", StringComparison.OrdinalIgnoreCase) ||
                source.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p.Equals("userdata", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Nur addon.xml außerhalb von userdata ist zulässig.", nameof(files));
            var archive = "files/" + item.ArchivePath;
            if (!string.Equals(Path.GetFileName(item.ArchivePath), "addon.xml", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nur addon.xml ist zulässig.", nameof(files));
            proposedEntries.Add(new(archive, 0, new string('0', 64)));
            selections.Add((source, archive));
        }
        if (!BackupManifestValidator.Validate(new(1, proposedEntries)).IsValid)
            throw new ArgumentException("Ungültige oder doppelte Archivpfade.", nameof(files));

        // A newly created temporary sibling is published only after the archive closes.
        // File.Move without overwrite preserves an existing destination.
        string temporary = Path.Combine(directory, ".kodiman-backup-" + Guid.NewGuid().ToString("N") + ".tmp");
        var created = false;
        BackupManifest? completedManifest = null;
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 8192, FileOptions.Asynchronous))
            {
                created = true;
                using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
                var entries = new List<BackupManifestEntry>(selections.Count);
                long total = 0;
                foreach (var item in selections)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var parent = Path.GetDirectoryName(item.Source) ?? throw new IOException("Quelldatei nicht zugänglich.");
                    CheckDirectoryAncestors(parent, cancellationToken);
                    var attributes = File.GetAttributes(item.Source);
                    if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                        throw new IOException("Quelldatei ist kein direkt lesbarer regulärer Eintrag.");
                    var before = new FileInfo(item.Source);
                    var expectedSize = before.Length;
                    var expectedWrite = before.LastWriteTimeUtc;
                    if (expectedSize > MaximumFileBytes || expectedSize > MaximumTotalBytes - total)
                        throw new IOException("Sicherungsgrößenlimit überschritten.");
                    await using var input = new FileStream(item.Source, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    var zipEntry = archive.CreateEntry(item.Archive, CompressionLevel.Optimal);
                    await using var zipStream = zipEntry.Open();
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer = new byte[8192];
                    long written = 0;
                    while (true)
                    {
                        var read = await input.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                        if (read == 0) break;
                        written += read;
                        if (written > MaximumFileBytes || written > MaximumTotalBytes - total)
                            throw new IOException("Sicherungsgrößenlimit überschritten.");
                        hash.AppendData(buffer, 0, read);
                        await zipStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    }
                    var after = new FileInfo(item.Source);
                    if (!after.Exists || written != expectedSize || after.Length != expectedSize || after.LastWriteTimeUtc != expectedWrite)
                        throw new IOException("Quelldatei wurde während der Sicherung verändert.");
                    total += written;
                    entries.Add(new(item.Archive, written, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()));
                }
                var manifest = new BackupManifest(1, entries.AsReadOnly());
                var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
                await using (var stream = manifestEntry.Open())
                    await JsonSerializer.SerializeAsync(stream, manifest, cancellationToken: cancellationToken).ConfigureAwait(false);
                completedManifest = manifest;
                cancellationToken.ThrowIfCancellationRequested();
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, target, overwrite: false);
            created = false;
            return completedManifest!;
        }
        finally
        {
            if (created) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }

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
}
