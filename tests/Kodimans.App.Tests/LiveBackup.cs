using System.IO;
using System.Security.Cryptography;

using Kodimans.Core.Backup;
using Kodimans.Core.Diagnostics;

namespace Kodimans.App.Tests;

/// <summary>
/// Live-Nachweis M6-8: kopiert den Benutzerdatenordner der portablen Testinstallation in einen
/// Wegwerfordner unter <c>test-environment</c>, sichert, verifiziert und stellt wieder her. Danach
/// werden SHA-256-Aggregate verglichen und der Wegwerfordner entfernt. Die Quelle wird nur gelesen;
/// es wird kein fremder Prozess beendet und keine produktive Kodi-Installation berührt.
/// </summary>
internal static class LiveBackup
{
    public static async Task<int> RunAsync(string[] args)
    {
        var repositoryRoot = LiveKodiEnvironment.FindRepositoryRoot();
        string kodiDir;
        try { (kodiDir, _) = LiveKodiEnvironment.ResolveInstallation(args, repositoryRoot); }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        var sourceUserData = Path.Combine(kodiDir, "portable_data", "userdata");
        if (!Directory.Exists(sourceUserData)) sourceUserData = Path.Combine(kodiDir, "userdata");
        if (!Directory.Exists(sourceUserData))
        {
            Console.Error.WriteLine("Benutzerdatenordner fehlt in der Testinstallation.");
            return 2;
        }

        try { await LiveKodiEnvironment.EnsureExclusiveAsync(); }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        var scratch = Path.Combine(repositoryRoot, "test-environment", ".live-backup-" + Guid.NewGuid().ToString("N"));
        var copy = Path.Combine(scratch, "userdata");
        var restore = Path.Combine(scratch, "restore");
        try
        {
            var sourceBefore = Aggregate(sourceUserData, excludeBackupExcluded: false);
            CopyTree(sourceUserData, copy);
            Directory.CreateDirectory(restore);
            var expected = Aggregate(copy, excludeBackupExcluded: true);
            var journal = new CollectingJournal();
            var log = new DiagnosticEventLog(journal: journal);

            var archive = Path.Combine(scratch, "backup.zip");
            var backup = await new UserDataBackupService(log: log).CreateAsync(copy, archive);
            Console.WriteLine($"Sicherung: {backup.Status}; Dateien: {backup.Backup?.FileCount ?? 0}; Bytes: {backup.Backup?.TotalBytes ?? 0}; ausgelassen: {backup.Backup?.SkippedEntries ?? 0}");
            if (backup.Status != UserDataBackupOperationStatus.Completed) return 1;

            using (var stream = File.OpenRead(archive))
            {
                var verification = await new UserDataBackupVerifier().VerifyAsync(stream);
                Console.WriteLine($"Verifier: {verification.State}; Dateien: {verification.FilesVerified}");
                if (verification.State != UserDataBackupVerificationState.Verified) return 1;
            }

            var service = new UserDataRestoreService(log: log);
            using (var stream = File.OpenRead(archive))
            {
                var inspection = await service.InspectAsync(stream, restore);
                Console.WriteLine($"Trockenlauf: {inspection.Status}; neu: {inspection.Plan?.NewFiles ?? -1}; identisch: {inspection.Plan?.IdenticalFiles ?? -1}; Konflikte: {inspection.Plan?.ConflictingFiles ?? -1}");
                if (inspection.Status != UserDataRestoreInspectionStatus.Ready) return 1;
            }

            using (var stream = File.OpenRead(archive))
            {
                var result = await service.RestoreAsync(stream, restore, new(0, true));
                Console.WriteLine($"Wiederherstellung: {result.Status}; geschrieben: {result.FilesWritten}; übersprungen: {result.FilesSkipped}; Bytes: {result.BytesWritten}");
                if (result.Status != UserDataRestoreStatus.Completed) return 1;
            }

            using (var stream = File.OpenRead(archive))
            {
                var again = await service.RestoreAsync(stream, restore, new(0, true));
                Console.WriteLine($"Zweiter Lauf: {again.Status}; geschrieben: {again.FilesWritten}; identisch übersprungen: {again.FilesSkipped}");
                if (again.Status != UserDataRestoreStatus.Completed || again.FilesWritten != 0) return 1;
            }

            var actual = Aggregate(restore, excludeBackupExcluded: false);
            var sourceAfter = Aggregate(sourceUserData, excludeBackupExcluded: false);
            var restoredMatches = actual == expected;
            var sourceUntouched = sourceAfter == sourceBefore;
            var leftovers = Directory.EnumerateFiles(restore, "*.tmp", SearchOption.AllDirectories).Any();
            Console.WriteLine($"{restoredMatches switch { true => "PASS", false => "FAIL" }} wiederhergestellte Dateien entsprechen der Sicherung (SHA-256-Aggregat).");
            Console.WriteLine($"{sourceUntouched switch { true => "PASS", false => "FAIL" }} Wegwerfquelle bytegenau unverändert.");
            Console.WriteLine($"{leftovers switch { true => "FAIL", false => "PASS" }} keine temporären Dateien im Ziel.");
            Console.WriteLine($"Journalcodes: {string.Join(", ", journal.Codes.Distinct())}");
            return restoredMatches && sourceUntouched && !leftovers ? 0 : 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException)
        {
            Console.Error.WriteLine("Live-Sicherung fehlgeschlagen: " + ex.GetType().Name);
            return 1;
        }
        finally
        {
            try { if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static void CopyTree(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            var attributes = File.GetAttributes(directory);
            if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
            Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            var target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    /// <summary>SHA-256-Aggregat über relative Pfade und Dateiinhalte; optional ohne Cache und Thumbnails.</summary>
    private static string Aggregate(string root, bool excludeBackupExcluded)
    {
        var entries = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            if (excludeBackupExcluded)
            {
                var top = relative.Split('/')[0];
                if (relative.Contains('/') &&
                    (string.Equals(top, "Cache", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(top, "Thumbnails", StringComparison.OrdinalIgnoreCase))) continue;
            }
            entries.Add(relative + "|" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))));
        }
        entries.Sort(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join('\n', entries))));
    }
}

/// <summary>Sammelt die festen Journalcodes des Live-Laufs ohne Freitext.</summary>
internal sealed class CollectingJournal : IDiagnosticJournal
{
    public List<DiagnosticEventCode> Codes { get; } = new();

    public void Write(DiagnosticEvent entry) => Codes.Add(entry.Code);
}

