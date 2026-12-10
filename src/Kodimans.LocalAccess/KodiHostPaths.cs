using System.Text;

namespace Kodimans.LocalAccess;

/// <summary>
/// Das Betriebssystem, für das die Kodi-Orte gelten. Wie bei <c>AdbHostPlatform</c> lässt sich ein
/// anderes System damit prüfen, ohne es zu starten.
/// </summary>
public enum KodiHostPlatform { Windows, MacOs, Linux }

/// <summary>
/// Die festen Orte, an denen Kodi auf dem jeweiligen Betriebssystem liegen kann: Programmordner,
/// Benutzerdaten, Store-Paketordner und der Dateiname des Programms.
/// </summary>
/// <remarks>
/// Windows bleibt zeichengleich zum bisherigen Verhalten: <c>Program Files\Kodi</c>,
/// <c>Program Files (x86)\Kodi</c>, <c>%APPDATA%\Kodi</c>, <c>%LOCALAPPDATA%\Packages</c> und
/// <c>kodi.exe</c>. macOS verwendet das App-Bundle (<c>/Applications/Kodi.app/Contents/MacOS</c>,
/// Benutzerdaten in <c>~/Library/Application Support/Kodi</c>), Linux die Verteilungsordner und
/// <c>~/.kodi</c>. Einen Store-Paketordner gibt es nur unter Windows; dort liefert die Quelle
/// <c>null</c>, damit auf einem anderen System keine fremde Paketfamilie geprüft wird. Es wird
/// nichts gesucht, ausgeführt oder angelegt — die Klasse rechnet nur Pfade aus.
/// </remarks>
public sealed class KodiHostPaths
{
    /// <summary>Dateiname des Programms unter Windows.</summary>
    public const string WindowsExecutableName = "kodi.exe";

    /// <summary>Dateiname des Programms im macOS-App-Bundle (dort groß geschrieben).</summary>
    public const string MacOsExecutableName = "Kodi";

    /// <summary>Dateiname des Programms unter Linux.</summary>
    public const string UnixExecutableName = "kodi";

    private KodiHostPaths(KodiHostPlatform platform, string executableName, IReadOnlyList<string> standardRoots,
        string? defaultDataRoot, string? storePackagesRoot)
    {
        Platform = platform;
        ExecutableName = executableName;
        StandardRoots = standardRoots;
        DefaultDataRoot = defaultDataRoot;
        StorePackagesRoot = storePackagesRoot;
    }

    /// <summary>Das Betriebssystem dieses Rechners; die Orte gelten dafür.</summary>
    public static KodiHostPlatform DetectPlatform() =>
        OperatingSystem.IsWindows() ? KodiHostPlatform.Windows :
        OperatingSystem.IsMacOS() ? KodiHostPlatform.MacOs : KodiHostPlatform.Linux;

    /// <summary>Der Dateiname des Kodi-Programms auf dem angegebenen System.</summary>
    public static string ExecutableNameFor(KodiHostPlatform platform) => platform switch
    {
        KodiHostPlatform.Windows => WindowsExecutableName,
        KodiHostPlatform.MacOs => MacOsExecutableName,
        _ => UnixExecutableName
    };

    /// <summary>Die Orte für dieses System; einmal beim ersten Zugriff ermittelt.</summary>
    public static KodiHostPaths Current { get; } = ForPlatform(DetectPlatform());

    public KodiHostPlatform Platform { get; }

    /// <summary>Dateiname des Programms, der in den Standardordnern erwartet wird.</summary>
    public string ExecutableName { get; }

    /// <summary>Feste Programmordner in Prüfreihenfolge; kann leer sein.</summary>
    public IReadOnlyList<string> StandardRoots { get; }

    /// <summary>Benutzerdatenordner (Elternordner von <c>userdata</c>); <c>null</c>, wenn unbekannt.</summary>
    public string? DefaultDataRoot { get; }

    /// <summary>Store-Paketordner; nur unter Windows belegt, sonst <c>null</c>.</summary>
    public string? StorePackagesRoot { get; }

    /// <param name="platform">Zielsystem der Rechnung.</param>
    /// <param name="homeDirectory">Benutzerverzeichnis für die macOS- und Linux-Orte; ohne Angabe das echte.</param>
    /// <param name="applicationData">Windows-Roamingordner; ohne Angabe der echte.</param>
    /// <param name="localApplicationData">Windows-lokaler Ordner; ohne Angabe der echte.</param>
    /// <param name="programFiles">Windows-Programmordner; ohne Angabe der echte.</param>
    /// <param name="programFilesX86">Windows-Programmordner (x86); ohne Angabe der echte.</param>
    public static KodiHostPaths ForPlatform(KodiHostPlatform platform, string? homeDirectory = null,
        string? applicationData = null, string? localApplicationData = null, string? programFiles = null,
        string? programFilesX86 = null)
    {
        var roots = new List<string>();
        string? dataRoot;
        string? storeRoot;
        switch (platform)
        {
            case KodiHostPlatform.Windows:
                AddRoot(platform, roots, programFiles ?? Folder(Environment.SpecialFolder.ProgramFiles), "Kodi");
                AddRoot(platform, roots, programFilesX86 ?? Folder(Environment.SpecialFolder.ProgramFilesX86), "Kodi");
                dataRoot = Combine(platform, applicationData ?? Folder(Environment.SpecialFolder.ApplicationData), "Kodi");
                storeRoot = Combine(platform, localApplicationData ?? Folder(Environment.SpecialFolder.LocalApplicationData), "Packages");
                break;
            case KodiHostPlatform.MacOs:
                roots.Add("/Applications/Kodi.app/Contents/MacOS");
                var macHome = homeDirectory ?? Folder(Environment.SpecialFolder.UserProfile);
                AddRoot(platform, roots, macHome, "Applications", "Kodi.app", "Contents", "MacOS");
                dataRoot = Combine(platform, macHome, "Library", "Application Support", "Kodi");
                storeRoot = null;
                break;
            default:
                roots.Add("/usr/lib/kodi");
                roots.Add("/usr/share/kodi");
                roots.Add("/usr/bin");
                var linuxHome = homeDirectory ?? Folder(Environment.SpecialFolder.UserProfile);
                dataRoot = Combine(platform, linuxHome, ".kodi");
                storeRoot = null;
                break;
        }

        return new KodiHostPaths(platform, ExecutableNameFor(platform), roots.AsReadOnly(), dataRoot, storeRoot);
    }

    /// <summary>Ein Pfad, der auf dem Zielsystem aus den angegebenen Teilen gebaut wird.</summary>
    /// <remarks>
    /// Unix-Pfade werden mit <c>/</c> gebaut und nicht über <see cref="Path.Combine(string, string)"/>:
    /// unter Windows entstünden sonst Rückwärtsschrägstriche in einem Pfad, den es dort nicht gibt.
    /// </remarks>
    public static string Combine(KodiHostPlatform platform, params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (platform == KodiHostPlatform.Windows)
        {
            return Path.Combine(parts.Where(part => !string.IsNullOrEmpty(part)).ToArray());
        }

        var builder = new StringBuilder();
        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part)) continue;
            if (builder.Length == 0)
            {
                builder.Append(part.TrimEnd('/'));
                continue;
            }

            builder.Append('/').Append(part.Trim('/'));
        }

        return builder.ToString();
    }

    /// <summary>Fügt einen Ordner hinzu, sofern ein Grundordner bekannt ist.</summary>
    private static void AddRoot(KodiHostPlatform platform, List<string> roots, string? baseDirectory,
        params string[] segments)
    {
        if (string.IsNullOrEmpty(baseDirectory)) return;
        var combined = Combine(platform, new[] { baseDirectory }.Concat(segments).ToArray());
        if (combined.Length > 0) roots.Add(combined);
    }

    private static string Folder(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);
}
