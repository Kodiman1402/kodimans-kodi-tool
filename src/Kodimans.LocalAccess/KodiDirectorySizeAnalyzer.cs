using System.Security;

namespace Kodimans.LocalAccess;

public enum DirectorySizeState { Complete, Partial, Unavailable }

/// <summary>Logical file sizes in bytes, not allocated disk space. Categories may overlap.</summary>
public sealed record DirectorySizeResult(string? Path, DirectorySizeState State, long? Bytes,
    long FilesCounted, int SkippedEntries, IReadOnlyList<string> Notices);

public sealed record KodiDirectorySizes(DirectorySizeResult UserData, DirectorySizeResult Addons,
    DirectorySizeResult Thumbnails);

/// <summary>Explicit, read-only and cancellable directory size analysis; never follows known reparse points.</summary>
public sealed class KodiDirectorySizeAnalyzer
{
    public Task<KodiDirectorySizes> AnalyzeAsync(KodiInstallation installation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(installation);
        return Task.Run(() => new KodiDirectorySizes(
            Measure(installation.UserDataDirectory, cancellationToken),
            Measure(installation.AddonsDirectory, cancellationToken),
            Measure(installation.ThumbnailsDirectory, cancellationToken)), cancellationToken);
    }

    private static DirectorySizeResult Measure(string? path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(path))
            return new(path, DirectorySizeState.Unavailable, null, 0, 0, new[] { "Verzeichnis nicht verfügbar oder nicht nachgewiesen." });

        var notices = new List<string>();
        long bytes = 0, files = 0;
        int skipped = 0;
        void Skip(string reason)
        {
            if (skipped < int.MaxValue) skipped++;
            // Avoid unbounded memory and do not expose arbitrary filenames in messages.
            if (notices.Count < 8 && !notices.Contains(reason)) notices.Add(reason);
        }
        try
        {
            string full = System.IO.Path.GetFullPath(path);
            // Root-first checks avoid touching a child through a known link. The checks are
            // best effort: a component can still be replaced between inspection and use.
            var ancestors = new Stack<string>();
            for (var current = new DirectoryInfo(full); current is not null; current = current.Parent)
                ancestors.Push(current.FullName);
            while (ancestors.TryPop(out var ancestor))
            {
                token.ThrowIfCancellationRequested();
                if ((File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                    return new(path, DirectorySizeState.Unavailable, null, 0, 1, new[] { "Pfad enthält einen Verweis oder Reparse Point und wurde nicht ausgewertet." });
            }
            if ((File.GetAttributes(full) & FileAttributes.Directory) == 0)
                return new(path, DirectorySizeState.Unavailable, null, 0, 0, new[] { "Pfad ist kein Verzeichnis." });

            var pending = new Stack<string>();
            pending.Push(full);
            while (pending.TryPop(out var directory))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    // Recheck because an entry may have changed since it was queued.
                    if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                    { Skip("Verweise oder Reparse Points wurden ausgelassen."); continue; }
                    foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            var attributes = File.GetAttributes(entry);
                            if ((attributes & FileAttributes.ReparsePoint) != 0)
                            { Skip("Verweise oder Reparse Points wurden ausgelassen."); continue; }
                            if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry);
                            else
                            {
                                var length = new FileInfo(entry).Length;
                                if (long.MaxValue - bytes < length)
                                { Skip("Die Größenübersumme überschreitet den darstellbaren Bereich."); continue; }
                                bytes += length;
                                files++;
                            }
                        }
                        catch (Exception ex) when (IsFileAccessError(ex))
                        { Skip("Einige Einträge konnten nicht gelesen werden oder wurden während der Prüfung verändert."); }
                    }
                }
                catch (Exception ex) when (IsFileAccessError(ex))
                { Skip("Einige Verzeichnisse konnten nicht vollständig gelesen werden oder wurden während der Prüfung verändert."); }
            }
            return new(path, skipped == 0 ? DirectorySizeState.Complete : DirectorySizeState.Partial,
                bytes, files, skipped, notices.AsReadOnly());
        }
        catch (Exception ex) when (IsFileAccessError(ex) || ex is ArgumentException or NotSupportedException)
        {
            return new(path, DirectorySizeState.Unavailable, null, 0, 0,
                new[] { "Verzeichnis nicht vorhanden oder nicht zugänglich." });
        }
    }

    private static bool IsFileAccessError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or SecurityException;
}
