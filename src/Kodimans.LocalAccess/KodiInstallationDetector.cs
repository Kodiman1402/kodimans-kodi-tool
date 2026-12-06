using System.Diagnostics;

namespace Kodimans.LocalAccess;

public enum KodiInstallationKind { Standard, Portable, UserDataOnly, MicrosoftStore, InstallationOnly, SubProfile }
public enum KodiProcessStatus { Unknown, NotRunning, Running }

/// <summary>Only file names and metadata are collected; configuration contents are never read.</summary>
public sealed record KodiInstallation(
    KodiInstallationKind Kind,
    string? InstallationDirectory,
    string? UserDataDirectory,
    string? Version,
    string? AddonsDirectory,
    string? DatabaseDirectory,
    string? ThumbnailsDirectory,
    IReadOnlyList<string> LogFiles,
    string? AssociationNote)
{
    /// <summary>File-system markers are evidence, not proof of Kodi's identity or integrity.</summary>
    public string VerificationNote { get; init; } =
        "Anhand von Dateimerkmalen erkannt; Identität und Unversehrtheit sind nicht verifiziert.";
    // The executable path alone cannot establish which Kodi profile a process uses.
    public KodiProcessStatus ProcessStatus { get; init; } = KodiProcessStatus.Unknown;
    public long? FreeSpaceBytes { get; init; }
    public IReadOnlyDictionary<string, DateTimeOffset> ConfigurationModifiedUtc { get; init; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, DateTimeOffset>(new Dictionary<string, DateTimeOffset>());
}

public sealed record KodiDetectionIssue(string Path, string Message);
public sealed record KodiDetectionResult(
    IReadOnlyList<KodiInstallation> Installations,
    IReadOnlyList<KodiDetectionIssue> Issues);

/// <summary>Read-only detection of known locations and explicitly supplied installation roots.</summary>
public sealed class KodiInstallationDetector
{
    private readonly string[] standardRoots;
    private readonly string? defaultKodiDataRoot;
    private readonly string? storePackagesRoot;

    /// <param name="standardRoots">Known standard installation roots; null selects Windows defaults.</param>
    /// <param name="defaultKodiDataRoot">Kodi data root (parent of userdata); null selects %APPDATA%\Kodi.</param>
    /// <param name="storePackagesRoot">Packages root; null uses LocalAppData, an empty string disables Store probing.</param>
    public KodiInstallationDetector(IEnumerable<string>? standardRoots = null, string? defaultKodiDataRoot = null,
        string? storePackagesRoot = null)
    {
        var defaults = new List<string>();
        AddPath(defaults, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Kodi");
        AddPath(defaults, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Kodi");
        this.standardRoots = (standardRoots ?? defaults).ToArray();
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        this.defaultKodiDataRoot = defaultKodiDataRoot ?? (string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, "Kodi"));
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        this.storePackagesRoot = storePackagesRoot ?? (string.IsNullOrEmpty(localAppData) ? null : Path.Combine(localAppData, "Packages"));
    }

    /// <remarks>No drive-wide search is performed. Additional roots are checked only as selected by the caller.</remarks>
    public Task<KodiDetectionResult> DetectAsync(IEnumerable<string>? additionalRoots = null,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => Detect(additionalRoots, cancellationToken), cancellationToken);

    private KodiDetectionResult Detect(IEnumerable<string>? additionalRoots, CancellationToken token)
    {
        var found = new List<KodiInstallation>();
        var issues = new List<KodiDetectionIssue>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<string>(standardRoots);
        var knownStandardRoots = new HashSet<string>(standardRoots.Select(NormalizePath), StringComparer.OrdinalIgnoreCase);
        if (additionalRoots is not null) roots.AddRange(additionalRoots.Where(x => !string.IsNullOrWhiteSpace(x)));
        var defaultUserData = defaultKodiDataRoot is null ? null : NormalizePath(defaultKodiDataRoot);
        var processes = GetKodiProcesses(issues, token);

        foreach (var root in roots)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var full = NormalizePath(root);
                try
                {
                    var issueCount = issues.Count;
                    if (!TryGetSafeAttributes(full, issues, token, out var attributes))
                    {
                        if (issues.Count == issueCount) issues.Add(new(root, "Verzeichnis nicht vorhanden."));
                        continue;
                    }
                    if ((attributes & FileAttributes.Directory) == 0)
                    {
                        if (!string.Equals(Path.GetFileName(full), "kodi.exe", StringComparison.OrdinalIgnoreCase))
                        { issues.Add(new(root, "Der ausgewählte Pfad ist weder ein Verzeichnis noch kodi.exe.")); continue; }
                        full = Path.GetDirectoryName(full)!;
                    }
                }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
                { issues.Add(new(root, "Verzeichnis nicht vorhanden.")); continue; }
                if (IsSubProfilePath(full))
                {
                    var oldIssues = issues.Count;
                    if (IsExplicitSubProfile(full, issues, token))
                        Add(found, seen, new KodiInstallation(KodiInstallationKind.SubProfile, null, full, null,
                            null, null, null, Array.Empty<string>(),
                            "Unterprofil anhand von Dateimerkmalen erkannt; Registrierung, aktives Profil und Programmzuordnung sind nicht geprüft."));
                    else if (oldIssues == issues.Count)
                        issues.Add(new(full, "Unterprofil nicht nachgewiesen; notwendige Dateimerkmale fehlen."));
                    continue;
                }
                var dataRoot = string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(full)), "userdata", StringComparison.OrdinalIgnoreCase)
                    ? Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(full)) ?? full : full;
                var exe = Path.Combine(full, "kodi.exe");
                var portable = Path.Combine(full, "portable_data");
                var previousIssues = issues.Count;
                var hasExecutable = HasEntry(exe, isDirectory: false, issues, token);
                if (hasExecutable && HasUserDataMarkers(portable, issues, token))
                    Add(found, seen, Build(KodiInstallationKind.Portable, full, portable, exe, processes, issues, token));
                else if (hasExecutable && knownStandardRoots.Contains(full) && defaultUserData is not null && HasUserDataMarkers(defaultUserData, issues, token))
                    Add(found, seen, Build(KodiInstallationKind.Standard, full, defaultUserData, exe, processes, issues, token));
                else if (hasExecutable)
                {
                    Add(found, seen, BuildInstallationOnly(full, exe, processes, issues));
                    if (HasUserDataMarkers(dataRoot, issues, token))
                        Add(found, seen, Build(KodiInstallationKind.UserDataOnly, null, dataRoot, null, processes, issues, token));
                    if (issues.Count > previousIssues)
                        issues.Add(new(full, "Die Kodi-Merkmale konnten nicht vollständig geprüft werden."));
                }
                else if (HasUserDataMarkers(dataRoot, issues, token))
                    Add(found, seen, Build(KodiInstallationKind.UserDataOnly, null, dataRoot, null, processes, issues, token));
                else if (issues.Count > previousIssues)
                    issues.Add(new(full, "Die Kodi-Merkmale konnten nicht vollständig geprüft werden."));
                else
                    issues.Add(new(full, "Keine ausreichenden Kodi-Merkmale gefunden."));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            { issues.Add(new(root, "Prüfung nicht möglich. Bitte Pfad und Zugriffsrechte prüfen.")); }
        }
        token.ThrowIfCancellationRequested();
        if (defaultUserData is not null)
        {
            try
            {
                if (HasUserDataMarkers(defaultUserData, issues, token) && !found.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x.UserDataDirectory, Path.Combine(defaultUserData, "userdata"))))
                    Add(found, seen, Build(KodiInstallationKind.UserDataOnly, null, defaultUserData, null, processes, issues, token));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { issues.Add(new(defaultUserData, "Prüfung nicht möglich. Bitte Pfad und Zugriffsrechte prüfen.")); }
        }
        DetectStoreData(found, seen, issues, processes, token);
        foreach (var group in found.Where(x => x.Kind == KodiInstallationKind.Standard && x.UserDataDirectory is not null)
                     .GroupBy(x => Path.TrimEndingDirectorySeparator(x.UserDataDirectory!), StringComparer.OrdinalIgnoreCase)
                     .Where(x => x.Count() > 1))
        {
            issues.Add(new(group.Key, "Mehrere Standardprogramme könnten dasselbe Benutzerprofil verwenden; die Zuordnung ist nicht verifiziert."));
        }
        // A selected data directory can also be found through its program root.
        // Keep distinct program installations, but do not report their same data root twice.
        var associatedData = new HashSet<string>(found
            .Where(x => x.Kind != KodiInstallationKind.UserDataOnly && x.UserDataDirectory is not null)
            .Select(x => Path.TrimEndingDirectorySeparator(x.UserDataDirectory!)), StringComparer.OrdinalIgnoreCase);
        found.RemoveAll(x => x.Kind == KodiInstallationKind.UserDataOnly && x.UserDataDirectory is not null &&
            associatedData.Contains(Path.TrimEndingDirectorySeparator(x.UserDataDirectory)));
        return new(found.AsReadOnly(), issues.AsReadOnly());
    }

    private void DetectStoreData(List<KodiInstallation> found, HashSet<string> seen,
        List<KodiDetectionIssue> issues, ProcessSnapshot processes, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(storePackagesRoot)) return;
        // A Windows package family has one data directory per Windows user. Do not
        // infer other package names, inspect other profiles, or search the whole drive.
        string current;
        try { current = NormalizePath(storePackagesRoot); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        { issues.Add(new(storePackagesRoot, "Store-Pfad nicht prüfbar. Bitte Pfad und Zugriffsrechte prüfen.")); return; }
        if (!TryGetSafeAttributes(current, issues, token, out var safeStoreAttributes) ||
            (safeStoreAttributes & FileAttributes.Directory) == 0) return;
        try
        {
            var rootAttributes = File.GetAttributes(current);
            if ((rootAttributes & FileAttributes.Directory) == 0) return;
            if ((rootAttributes & FileAttributes.ReparsePoint) != 0)
            { issues.Add(new(current, "Store-Paketverzeichnis ist ein Verweis; Prüfung ausgelassen.")); return; }
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { issues.Add(new(current, "Store-Paketverzeichnis nicht prüfbar. Bitte Zugriffsrechte prüfen.")); return; }
        foreach (var component in new[] { "XBMCFoundation.Kodi_4n2hpmxwrvr6p", "LocalCache", "Roaming", "Kodi" })
        {
            token.ThrowIfCancellationRequested();
            current = Path.Combine(current, component);
            try
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.Directory) == 0) return;
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    issues.Add(new(current, "Store-Datenpfad enthält einen Verweis; Prüfung ausgelassen."));
                    return;
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            { issues.Add(new(current, "Store-Datenpfad nicht prüfbar. Bitte Zugriffsrechte prüfen.")); return; }
        }
        token.ThrowIfCancellationRequested();
        if (!HasUserDataMarkers(current, issues, token)) return;
        var installation = Build(KodiInstallationKind.MicrosoftStore, null, current, null, processes, issues, token) with
        {
            VerificationNote = "Store-Datenpfad anhand der Kodi-Paketfamilie und Dateimerkmalen erkannt; installierte App, Identität und Unversehrtheit sind nicht verifiziert."
        };
        // A manually selected data root may already have produced an unclassified result.
        // Replace that weaker observation instead of emitting the same profile twice.
        var existing = found.FindIndex(x => x.Kind == KodiInstallationKind.UserDataOnly &&
            StringComparer.OrdinalIgnoreCase.Equals(x.UserDataDirectory, installation.UserDataDirectory));
        if (existing >= 0) { found[existing] = installation; return; }
        Add(found, seen, installation);
    }

    // Conservative recognition only for an explicitly selected userdata/profiles/<name>.
    // Markers are not proof that Kodi registered or currently uses this profile.
    private static bool IsSubProfilePath(string path)
    {
        var profile = new DirectoryInfo(Path.TrimEndingDirectorySeparator(path));
        var profiles = profile.Parent;
        var userdata = profiles?.Parent;
        return profiles is not null && userdata is not null &&
            string.Equals(profiles.Name, "profiles", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(userdata.Name, "userdata", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExplicitSubProfile(string path, List<KodiDetectionIssue> issues, CancellationToken token)
    {
        var profile = new DirectoryInfo(path);
        var userdata = profile.Parent!.Parent!;
        return HasEntry(Path.Combine(userdata.FullName, "profiles.xml"), false, issues, token) &&
            (HasEntry(Path.Combine(path, "guisettings.xml"), false, issues, token) ||
             HasEntry(Path.Combine(path, "sources.xml"), false, issues, token));
    }

    private static bool HasUserDataMarkers(string root, List<KodiDetectionIssue> issues, CancellationToken token) =>
        HasEntry(root, isDirectory: true, issues, token) &&
        (HasEntry(Path.Combine(root, "userdata", "guisettings.xml"), isDirectory: false, issues, token) ||
         HasEntry(Path.Combine(root, "userdata", "profiles.xml"), isDirectory: false, issues, token) ||
         (HasEntry(Path.Combine(root, "userdata"), isDirectory: true, issues, token) &&
          HasEntry(Path.Combine(root, "addons"), isDirectory: true, issues, token)));

    // Checks each component from the root down before touching its children. These checks
    // are best effort only: concurrent replacement between check and use remains possible.
    private static bool TryGetSafeAttributes(string path, List<KodiDetectionIssue> issues,
        CancellationToken token, out FileAttributes attributes)
    {
        attributes = default;
        try
        {
            var components = new Stack<string>();
            for (var entry = new DirectoryInfo(path); entry is not null; entry = entry.Parent)
                components.Push(entry.FullName);
            while (components.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                var component = components.Pop();
                attributes = File.GetAttributes(component);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    issues.Add(new(path, "Pfad enthält einen Verweis oder Reparse Point; Prüfung ausgelassen."));
                    return false;
                }
            }
            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return false; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            issues.Add(new(path, "Pfad oder Merkmal konnte nicht geprüft werden."));
            return false;
        }
    }

    private static bool HasEntry(string path, bool isDirectory, List<KodiDetectionIssue> issues, CancellationToken token) =>
        TryGetSafeAttributes(path, issues, token, out var attributes) &&
        (((attributes & FileAttributes.Directory) != 0) == isDirectory);

    private static KodiInstallation BuildInstallationOnly(string install, string exe,
        ProcessSnapshot processes, List<KodiDetectionIssue> issues)
    {
        string? version = null;
        try { version = FileVersionInfo.GetVersionInfo(exe).ProductVersion; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        { issues.Add(new(exe, "Version nicht lesbar.")); }
        return new(KodiInstallationKind.InstallationOnly, install, null, version, null, null, null,
            Array.Empty<string>(), "Ein zugehöriges Benutzerprofil wurde nicht nachgewiesen.")
        {
            ProcessStatus = processes.Paths.Contains(exe) ? KodiProcessStatus.Running :
                processes.Incomplete ? KodiProcessStatus.Unknown : KodiProcessStatus.NotRunning
        };
    }

    private static KodiInstallation Build(KodiInstallationKind kind, string? install, string data, string? exe,
        ProcessSnapshot processes, List<KodiDetectionIssue> issues, CancellationToken token)
    {
        var userdata = Path.Combine(data, "userdata");
        string? version = null;
        if (exe is not null)
        {
            try { version = FileVersionInfo.GetVersionInfo(exe).ProductVersion; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            { issues.Add(new(exe, "Version nicht lesbar.")); }
        }
        token.ThrowIfCancellationRequested();
        var modified = new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in new[] { "guisettings.xml", "advancedsettings.xml", "sources.xml", "profiles.xml", "passwords.xml", "favourites.xml" })
        {
            token.ThrowIfCancellationRequested();
            var path = Path.Combine(userdata, name);
            try
            {
                // Read timestamps only, never configuration contents.
                if (HasEntry(path, isDirectory: false, issues, token)) modified[name] = File.GetLastWriteTimeUtc(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { issues.Add(new(path, "Änderungsdatum nicht lesbar.")); }
        }
        long? free = null;
        try
        {
            var root = Path.GetPathRoot(data);
            if (!string.IsNullOrEmpty(root)) free = new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { issues.Add(new(data, "Freier Speicherplatz nicht ermittelbar.")); }
        var logs = new[] { Path.Combine(data, "kodi.log"), Path.Combine(data, "kodi.old.log") }
            .Where(path => HasEntry(path, isDirectory: false, issues, token)).ToArray();
        return new(kind, install, userdata, version,
            Existing(Path.Combine(data, "addons"), issues, token), Existing(Path.Combine(userdata, "Database"), issues, token),
            Existing(Path.Combine(userdata, "Thumbnails"), issues, token), Array.AsReadOnly(logs),
            kind == KodiInstallationKind.Standard ? "Das übliche Benutzerprofil wird angenommen; die Zuordnung ist nicht verifiziert." : null)
        {
            ProcessStatus = exe is null ? KodiProcessStatus.Unknown :
                processes.Paths.Contains(exe) ? KodiProcessStatus.Running :
                processes.Incomplete ? KodiProcessStatus.Unknown : KodiProcessStatus.NotRunning,
            FreeSpaceBytes = free,
            ConfigurationModifiedUtc = new System.Collections.ObjectModel.ReadOnlyDictionary<string, DateTimeOffset>(modified)
        };
    }

    private sealed record ProcessSnapshot(HashSet<string> Paths, bool Incomplete);

    private static ProcessSnapshot GetKodiProcesses(List<KodiDetectionIssue> issues, CancellationToken token)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var incomplete = false;
        Process[] processes;
        try { processes = Process.GetProcessesByName("kodi"); }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            issues.Add(new("Kodi-Prozesse", "Prozessstatus nicht ermittelbar."));
            return new(paths, true);
        }
        try
        {
            foreach (var process in processes)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var path = process.MainModule?.FileName;
                    if (path is null) incomplete = true;
                    else paths.Add(Path.GetFullPath(path));
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or UnauthorizedAccessException or ArgumentException)
                { incomplete = true; }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        if (incomplete) issues.Add(new("Kodi-Prozesse", "Mindestens ein Kodi-Prozess konnte nicht eindeutig zugeordnet werden; unbekannte Prozesszustände bleiben ungeprüft."));
        return new(paths, incomplete);
    }
    private static string? Existing(string path, List<KodiDetectionIssue> issues, CancellationToken token) =>
        HasEntry(path, isDirectory: true, issues, token) ? path : null;
    private static void AddPath(List<string> paths, string root, string child)
    { if (!string.IsNullOrWhiteSpace(root)) paths.Add(Path.Combine(root, child)); }
    // Lexical normalization only: junctions, hard links and other physical aliases remain distinct.
    private static string NormalizePath(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    private static void Add(List<KodiInstallation> found, HashSet<string> seen, KodiInstallation item)
    {
        var key = $"{(item.InstallationDirectory is null ? null : NormalizePath(item.InstallationDirectory))}|{(item.UserDataDirectory is null ? null : NormalizePath(item.UserDataDirectory))}";
        if (seen.Add(key)) found.Add(item);
    }
}



