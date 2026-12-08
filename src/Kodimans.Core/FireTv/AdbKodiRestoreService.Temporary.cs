using System.IO.Compression;
using Kodimans.Core.Backup;

namespace Kodimans.Core.FireTv;

/// <summary>Extraction and temporary folders for the device restore; every path stays inside the temporary root.</summary>
public sealed partial class AdbKodiRestoreService
{
    private static Task<int> ExtractAsync(string archivePath, string root, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            var prefix = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
            using var zip = ZipFile.OpenRead(archivePath);
            var count = 0;
            long total = 0;
            foreach (var entry in zip.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (entry.FullName == UserDataBackupWriter.ManifestEntryName) continue;
                if (!entry.FullName.StartsWith(UserDataBackupWriter.ArchivePrefix, StringComparison.Ordinal))
                    throw new InvalidDataException("Unerwarteter Archiveintrag.");
                var relative = entry.FullName[UserDataBackupWriter.ArchivePrefix.Length..];
                if (relative.Length == 0) continue;
                total += entry.Length;
                if (total > BackupManifestValidator.MaximumTotalBytes) throw new InvalidDataException("Archiv zu groß.");
                var destination = Path.GetFullPath(Path.Combine(root, "userdata", relative.Replace('/', Path.DirectorySeparatorChar)));
                if (!destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unerwarteter Archiveintrag.");
                var directory = Path.GetDirectoryName(destination);
                if (directory is not null) Directory.CreateDirectory(directory);
                entry.ExtractToFile(destination, overwrite: false);
                count++;
            }
            return count;
        }, cancellationToken);

    private string? CreateTemporaryDirectory()
    {
        try
        {
            var root = Path.GetFullPath(_temporaryRoot());
            var candidate = Path.Combine(root, "kodimans-adb-restore-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(candidate);
            return candidate;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static void DeleteTemporary(string directory)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Leftover holds only restored Kodi data inside the temporary folder; the result stands.
        }
    }
}
