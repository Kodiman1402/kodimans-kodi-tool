namespace Kodimans.Infrastructure.Cross;

/// <summary>System, für das die Ablageorte berechnet werden.</summary>
public enum CrossHostPlatform { Windows, MacOs, Linux }

/// <summary>
/// Ablageorte im Benutzerprofil für die plattformübergreifende Fassung.
/// </summary>
/// <remarks>
/// Die Windows-Orte bleiben zeichengleich zu <c>AppPaths</c> in <c>Kodimans.App</c>
/// (<c>%LOCALAPPDATA%\Kodimans Kodi Tool</c>): Einstellungen, Geräteprofile und Protokolle
/// liegen auf beiden Fassungen am selben Ort. macOS legt sie nach
/// <c>~/Library/Application Support</c>, Linux nach <c>$XDG_DATA_HOME</c> beziehungsweise
/// <c>~/.local/share</c>.
/// </remarks>
public sealed class CrossAppPaths
{
    /// <summary>Anzeigename und Ordnername im Benutzerprofil.</summary>
    public const string ProductName = "Kodimans Kodi Tool";

    /// <summary>Dateiname der Einstellungen.</summary>
    public const string SettingsFileName = "settings.json";

    /// <summary>Dateiname der Geräteprofile.</summary>
    public const string DeviceProfileFileName = "devices.json";

    /// <summary>Ordner der Protokolle.</summary>
    public const string LogFolderName = "logs";

    /// <summary>Ordner der Zugangsdaten.</summary>
    public const string CredentialsFolderName = "credentials";

    private CrossAppPaths(CrossHostPlatform platform, string dataDirectory)
    {
        Platform = platform;
        DataDirectory = dataDirectory;
    }

    /// <summary>Orte des laufenden Systems.</summary>
    public static CrossAppPaths Current { get; } = ForPlatform(DetectPlatform());

    /// <summary>System, für das die Orte berechnet wurden.</summary>
    public CrossHostPlatform Platform { get; }

    /// <summary>Datenordner der Anwendung.</summary>
    public string DataDirectory { get; }

    /// <summary>Einstellungen der Anwendung.</summary>
    public string SettingsPath => Join(DataDirectory, SettingsFileName);

    /// <summary>Geräteprofile der Anwendung.</summary>
    public string DeviceProfilePath => Join(DataDirectory, DeviceProfileFileName);

    /// <summary>Protokollordner.</summary>
    public string LogDirectory => Join(DataDirectory, LogFolderName);

    /// <summary>Ablage der Zugangsdaten.</summary>
    public string CredentialsDirectory => Join(DataDirectory, CredentialsFolderName);

    /// <summary>Erkennt das laufende System.</summary>
    public static CrossHostPlatform DetectPlatform()
    {
        if (OperatingSystem.IsWindows()) return CrossHostPlatform.Windows;
        return OperatingSystem.IsMacOS() ? CrossHostPlatform.MacOs : CrossHostPlatform.Linux;
    }

    /// <summary>Berechnet die Orte eines Systems.</summary>
    /// <param name="platform">Zielsystem der Rechnung.</param>
    /// <param name="homeDirectory">Benutzerverzeichnis für macOS und Linux; ohne Angabe das echte.</param>
    /// <param name="localApplicationData">Windows-lokaler Ordner; ohne Angabe der echte.</param>
    /// <param name="xdgDataHome">Wert von <c>XDG_DATA_HOME</c>; ohne Angabe die echte Umgebungsvariable.</param>
    public static CrossAppPaths ForPlatform(CrossHostPlatform platform, string? homeDirectory = null,
        string? localApplicationData = null, string? xdgDataHome = null)
    {
        var baseDirectory = platform switch
        {
            CrossHostPlatform.Windows => localApplicationData ??
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            CrossHostPlatform.MacOs => Combine(platform, homeDirectory ??
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support"),
            _ => XdgDataHome(platform, homeDirectory, xdgDataHome),
        };

        if (string.IsNullOrEmpty(baseDirectory))
        {
            throw new InvalidOperationException("Der Ablageort im Benutzerprofil ist nicht bekannt.");
        }

        return new CrossAppPaths(platform, Combine(platform, baseDirectory, ProductName));
    }

    /// <summary>Legt den Datenordner an, sofern er fehlt.</summary>
    /// <returns>Der Datenordner.</returns>
    public string EnsureDataDirectory()
    {
        Directory.CreateDirectory(DataDirectory);
        return DataDirectory;
    }

    /// <summary>Ein Pfad unterhalb des Datenordners, im Stil des laufenden Systems.</summary>
    private string Join(params string[] parts) => Combine(Platform, parts);

    private static string XdgDataHome(CrossHostPlatform platform, string? homeDirectory, string? xdgDataHome)
    {
        var configured = xdgDataHome ?? Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (!string.IsNullOrWhiteSpace(configured) && configured.StartsWith('/'))
        {
            return configured;
        }

        var home = homeDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Combine(platform, home, ".local", "share");
    }

    /// <summary>Ein Pfad, der auf dem Zielsystem aus den angegebenen Teilen gebaut wird.</summary>
    /// <remarks>
    /// Unix-Pfade werden mit <c>/</c> gebaut und nicht über <see cref="Path.Combine(string, string)"/>:
    /// unter Windows entstünden sonst Rückwärtsschrägstriche in einem Pfad, den es dort nicht gibt.
    /// </remarks>
    public static string Combine(CrossHostPlatform platform, params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (platform == CrossHostPlatform.Windows)
        {
            return Path.Combine(parts.Where(part => !string.IsNullOrEmpty(part)).ToArray());
        }

        var builder = new System.Text.StringBuilder();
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
}
