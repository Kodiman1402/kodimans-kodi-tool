namespace Kodimans.Core.FireTv;

public enum AdbToolState { Found, NotConfigured, NotFound, InvalidPath }

/// <summary>Das Betriebssystem, für das die Suchorte gelten; prüfbar ohne das System zu wechseln.</summary>
public enum AdbHostPlatform { Windows, MacOs, Linux }

/// <summary>Fixed state of the ADB executable lookup; <c>ExecutablePath</c> is only set for <see cref="AdbToolState.Found"/>.</summary>
public sealed record AdbToolLocation(AdbToolState State, string? ExecutablePath);

/// <summary>
/// Locates the ADB executable — <c>adb.exe</c> on Windows, <c>adb</c> on macOS and Linux — by fixed
/// rules: an explicitly configured path wins and is validated strictly, otherwise a copy shipped
/// next to the program (<c>platform-tools</c> beside the executable, if the installer was built with
/// one), known Android SDK locations (including the Homebrew and Android Studio folders on macOS and
/// the distribution folders on Linux) and the PATH variable are probed. Only real executables are
/// accepted; batch files and relative paths are rejected so that no shell is involved. Nothing is
/// executed, downloaded or installed here.
/// </summary>
public static class AdbToolLocator
{
    public const string WindowsExecutableName = "adb.exe";

    public const string UnixExecutableName = "adb";

    /// <summary>Folder beside the program that an installer may fill with platform-tools.</summary>
    public const string BundledDirectoryName = "platform-tools";

    /// <summary>Das Betriebssystem dieses Rechners; die Suche gilt dafür, sofern kein anderes angegeben wird.</summary>
    public static AdbHostPlatform DetectPlatform() =>
        OperatingSystem.IsWindows() ? AdbHostPlatform.Windows :
        OperatingSystem.IsMacOS() ? AdbHostPlatform.MacOs : AdbHostPlatform.Linux;

    public static string ExecutableNameFor(AdbHostPlatform platform) =>
        platform == AdbHostPlatform.Windows ? WindowsExecutableName : UnixExecutableName;

    /// <summary>Der Dateiname des Werkzeugs auf diesem Rechner.</summary>
    public static string ExecutableName => ExecutableNameFor(DetectPlatform());

    /// <param name="platform">Zielsystem der Suche; ohne Angabe das laufende System. Ein anderes System
    /// lässt sich damit prüfen, ohne es zu starten — der gefundene Pfad wird dann nicht normalisiert.</param>
    /// <param name="homeDirectory">Benutzerverzeichnis für die SDK-Orte; ohne Angabe das echte.</param>
    public static AdbToolLocation Locate(string? configuredPath = null, string? localApplicationData = null,
        string? pathVariable = null, Func<string, bool>? fileExists = null, string? applicationDirectory = null,
        AdbHostPlatform? platform = null, string? homeDirectory = null)
    {
        var target = platform ?? DetectPlatform();
        var name = ExecutableNameFor(target);
        var exists = fileExists ?? File.Exists;
        if (configuredPath is not null)
        {
            var candidate = configuredPath.Trim().Trim('"');
            if (!IsAcceptableExecutable(candidate, target) || !exists(candidate)) return new(AdbToolState.InvalidPath, null);
            return new(AdbToolState.Found, Normalize(candidate, target));
        }

        foreach (var directory in CandidateDirectories(localApplicationData, applicationDirectory, target, homeDirectory))
        {
            var candidate = CombineFor(directory, name, target);
            if (IsAcceptableExecutable(candidate, target) && exists(candidate)) return new(AdbToolState.Found, Normalize(candidate, target));
        }

        foreach (var directory in SplitPathVariable(pathVariable, target))
        {
            var candidate = CombineFor(directory, name, target);
            if (IsAcceptableExecutable(candidate, target) && exists(candidate)) return new(AdbToolState.Found, Normalize(candidate, target));
        }

        return new(AdbToolState.NotFound, null);
    }

    /// <summary>Fixed search order without directory walking: bounded and predictable.</summary>
    public static IReadOnlyList<string> CandidateDirectories(string? localApplicationData = null,
        string? applicationDirectory = null, AdbHostPlatform? platform = null, string? homeDirectory = null)
    {
        var target = platform ?? DetectPlatform();
        var local = string.IsNullOrWhiteSpace(localApplicationData)
            ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            : localApplicationData;
        var home = string.IsNullOrWhiteSpace(homeDirectory)
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            : homeDirectory!;
        var directories = new List<string>(10);
        if (!string.IsNullOrWhiteSpace(applicationDirectory))
            directories.Add(Path.Combine(applicationDirectory, BundledDirectoryName));
        // Der SDK-Ort im Anwendungsdatenverzeichnis gilt auf allen Systemen: Er ist der
        // Windows-Standard und wird auf macOS/Linux weiterhin geprüft, ohne zu schaden.
        if (!string.IsNullOrWhiteSpace(local)) directories.Add(Path.Combine(local, "Android", "Sdk", "platform-tools"));
        if (target == AdbHostPlatform.Windows)
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrWhiteSpace(programFiles)) directories.Add(Path.Combine(programFiles, "Android", "platform-tools"));
            if (!string.IsNullOrWhiteSpace(programFilesX86)) directories.Add(Path.Combine(programFilesX86, "Android", "platform-tools"));
            return directories.AsReadOnly();
        }

        if (!string.IsNullOrWhiteSpace(home))
        {
            // Android Studio legt das SDK auf macOS unter ~/Library ab, auf Linux unter ~/Android.
            if (target == AdbHostPlatform.MacOs)
                directories.Add(Path.Combine(home, "Library", "Android", "sdk", "platform-tools"));
            directories.Add(Path.Combine(home, "Android", "Sdk", "platform-tools"));
        }

        // Feste Systemorte; Homebrew liefert adb auf Apple Silicon unter /opt/homebrew, auf Intel
        // unter /usr/local. Absolute Unix-Pfade werden unverändert angehängt.
        if (target == AdbHostPlatform.MacOs)
        {
            directories.Add("/opt/homebrew/bin");
            directories.Add("/usr/local/bin");
            directories.Add("/opt/homebrew/share/android-commandlinetools/platform-tools");
            directories.Add("/usr/local/share/android-commandlinetools/platform-tools");
        }
        else
        {
            directories.Add("/usr/lib/android-sdk/platform-tools");
            directories.Add("/opt/android-sdk/platform-tools");
        }

        return directories.AsReadOnly();
    }

    /// <param name="platform">System, dessen Dateiname und Pfadregeln gelten; ohne Angabe das laufende.</param>
    public static bool IsAcceptableExecutable(string? path, AdbHostPlatform? platform = null)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var target = platform ?? DetectPlatform();
        var name = ExecutableNameFor(target);
        if (target == AdbHostPlatform.Windows)
        {
            if (!Path.IsPathFullyQualified(path)) return false;
            if (!string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase)) return false;
        }
        else
        {
            // Unix: nur absolute Pfade; der Dateiname wird exakt verglichen (Groß-/Kleinschreibung zählt).
            if (!path.StartsWith('/')) return false;
            if (path.EndsWith('/')) return false;
            var separator = path.LastIndexOf('/');
            if (!string.Equals(path[(separator + 1)..], name, StringComparison.Ordinal)) return false;
        }

        return !path.Contains('\r') && !path.Contains('\n') && !path.Contains('\0');
    }

    private static string CombineFor(string directory, string fileName, AdbHostPlatform platform) =>
        platform == AdbHostPlatform.Windows ? Path.Combine(directory, fileName) : directory.TrimEnd('/') + "/" + fileName;

    /// <summary>Nur für das laufende System wird der Pfad vereinheitlicht; ein nachgebildetes System bleibt wörtlich.</summary>
    private static string Normalize(string path, AdbHostPlatform platform) =>
        platform == DetectPlatform() ? Path.GetFullPath(path) : path;

    private static IEnumerable<string> SplitPathVariable(string? pathVariable, AdbHostPlatform platform)
    {
        var value = pathVariable ?? Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(value)) yield break;
        var separator = platform == AdbHostPlatform.Windows ? ';' : ':';
        foreach (var entry in value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var trimmed = entry.Trim('"');
            if (platform == AdbHostPlatform.Windows)
            {
                if (!Path.IsPathFullyQualified(trimmed)) continue;
            }
            else if (!trimmed.StartsWith('/') || trimmed.EndsWith('/')) continue;
            yield return trimmed;
        }
    }
}
