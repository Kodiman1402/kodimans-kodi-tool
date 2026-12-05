using System.Diagnostics;

namespace Kodimans.LocalAccess;

public enum KodiInstallationKind { Standard, Portable, UserDataOnly }

/// <summary>Only file names and metadata are collected; configuration contents are never read.</summary>
public sealed record KodiInstallation(
    KodiInstallationKind Kind,
    string? InstallationDirectory,
    string UserDataDirectory,
    string? Version,
    string? AddonsDirectory,
    string? DatabaseDirectory,
    string? ThumbnailsDirectory,
    IReadOnlyList<string> LogFiles,
    string? AssociationNote);

public sealed record KodiDetectionIssue(string Path, string Message);
public sealed record KodiDetectionResult(
    IReadOnlyList<KodiInstallation> Installations,
    IReadOnlyList<KodiDetectionIssue> Issues);

/// <summary>Read-only detection of known locations and explicitly supplied installation roots.</summary>
public sealed class KodiInstallationDetector
{
    private readonly string[] standardRoots;
    private readonly string? defaultKodiDataRoot;

    /// <param name="standardRoots">Known standard installation roots; null selects Windows defaults.</param>
    /// <param name="defaultKodiDataRoot">Kodi data root (parent of userdata); null selects %APPDATA%\Kodi.</param>
    public KodiInstallationDetector(IEnumerable<string>? standardRoots = null, string? defaultKodiDataRoot = null)
    {
        var defaults = new List<string>();
        AddPath(defaults, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Kodi");
        AddPath(defaults, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Kodi");
        this.standardRoots = (standardRoots ?? defaults).ToArray();
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        this.defaultKodiDataRoot = defaultKodiDataRoot ?? (string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, "Kodi"));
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
        var knownStandardRoots = new HashSet<string>(standardRoots.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase);
        if (additionalRoots is not null) roots.AddRange(additionalRoots.Where(x => !string.IsNullOrWhiteSpace(x)));
        var defaultUserData = defaultKodiDataRoot is null ? null : Path.GetFullPath(defaultKodiDataRoot);

        foreach (var root in roots)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var full = Path.GetFullPath(root);
                if (!Directory.Exists(full)) { issues.Add(new(root, "Verzeichnis nicht vorhanden oder nicht zugänglich.")); continue; }
                var exe = Path.Combine(full, "kodi.exe");
                var portable = Path.Combine(full, "portable_data");
                if (File.Exists(exe) && HasUserDataMarkers(portable))
                    Add(found, seen, Build(KodiInstallationKind.Portable, full, portable, exe));
                else if (File.Exists(exe) && knownStandardRoots.Contains(full) && defaultUserData is not null && HasUserDataMarkers(defaultUserData))
                    Add(found, seen, Build(KodiInstallationKind.Standard, full, defaultUserData, exe));
                else if (HasUserDataMarkers(full))
                    Add(found, seen, Build(KodiInstallationKind.UserDataOnly, null, full, null));
                else if (File.Exists(exe))
                    issues.Add(new(full, "Kodi-Programm gefunden; ein zugehöriges Benutzerverzeichnis wurde nicht nachgewiesen."));
                else
                    issues.Add(new(full, "Keine ausreichenden Kodi-Merkmale gefunden."));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            { issues.Add(new(root, $"Prüfung nicht möglich: {ex.Message}")); }
        }
        token.ThrowIfCancellationRequested();
        if (defaultUserData is not null)
        {
            try
            {
                if (HasUserDataMarkers(defaultUserData) && !found.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x.UserDataDirectory, Path.Combine(defaultUserData, "userdata"))))
                    Add(found, seen, Build(KodiInstallationKind.UserDataOnly, null, defaultUserData, null));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { issues.Add(new(defaultUserData, $"Prüfung nicht möglich: {ex.Message}")); }
        }
        return new(found.AsReadOnly(), issues.AsReadOnly());
    }

    private static bool HasUserDataMarkers(string root) => Directory.Exists(root) &&
        (File.Exists(Path.Combine(root, "userdata", "guisettings.xml")) ||
         File.Exists(Path.Combine(root, "userdata", "profiles.xml")) ||
         (Directory.Exists(Path.Combine(root, "userdata")) && Directory.Exists(Path.Combine(root, "addons"))));

    private static KodiInstallation Build(KodiInstallationKind kind, string? install, string data, string? exe)
    {
        var userdata = Path.Combine(data, "userdata");
        string? version = null;
        if (exe is not null)
        {
            try { version = FileVersionInfo.GetVersionInfo(exe).ProductVersion; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { }
        }
        var logs = new[] { Path.Combine(data, "kodi.log"), Path.Combine(data, "kodi.old.log") }.Where(File.Exists).ToArray();
        return new(kind, install, userdata, version,
            Existing(Path.Combine(data, "addons")), Existing(Path.Combine(userdata, "Database")),
            Existing(Path.Combine(userdata, "Thumbnails")), Array.AsReadOnly(logs),
            kind == KodiInstallationKind.Standard ? "Das übliche Benutzerprofil wird angenommen; die Zuordnung ist nicht verifiziert." : null);
    }
    private static string? Existing(string path) => Directory.Exists(path) ? path : null;
    private static void AddPath(List<string> paths, string root, string child)
    { if (!string.IsNullOrWhiteSpace(root)) paths.Add(Path.Combine(root, child)); }
    private static void Add(List<KodiInstallation> found, HashSet<string> seen, KodiInstallation item)
    {
        var key = $"{item.InstallationDirectory}|{item.UserDataDirectory}";
        if (seen.Add(key)) found.Add(item);
    }
}


