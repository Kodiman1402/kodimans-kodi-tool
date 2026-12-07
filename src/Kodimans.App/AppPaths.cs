using System.IO;

namespace Kodimans.App;

/// <summary>
/// Einzige Quelle für den Anzeigenamen und die Ablageorte im Benutzerprofil.
/// Der Ordnername hat sich mit der Umbenennung auf "Kodimans Kodi Tool" geändert; der Altbestand
/// aus "Kodimans All In One Tool" wird beim Start einmalig übernommen, damit Einstellungen,
/// Geräteprofile und Protokolle erhalten bleiben.
/// </summary>
internal static class AppPaths
{
    /// <summary>Anzeigename des Produkts: Fenstertitel, Produktinformation und Dokumentation.</summary>
    internal const string ProductName = "Kodimans Kodi Tool";

    /// <summary>Ordnername im Benutzerprofil; bewusst identisch mit dem Anzeigenamen.</summary>
    internal const string LocalDataFolderName = "Kodimans Kodi Tool";

    /// <summary>Früherer Ordnername; wird nur noch für die einmalige Übernahme des Altbestands gelesen.</summary>
    internal const string LegacyLocalDataFolderName = "Kodimans All In One Tool";

    internal const string SettingsFileName = "settings.json";
    internal const string DeviceProfileFileName = "devices.json";
    internal const string LogFolderName = "logs";
    internal const string LogFilePattern = "diagnostics*.log";

    internal static string LocalApplicationDataDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    internal static string LocalDataDirectory =>
        Path.Combine(LocalApplicationDataDirectory, LocalDataFolderName);

    internal static string LegacyLocalDataDirectory =>
        Path.Combine(LocalApplicationDataDirectory, LegacyLocalDataFolderName);

    internal static string SettingsPath => Path.Combine(LocalDataDirectory, SettingsFileName);

    internal static string DeviceProfilePath => Path.Combine(LocalDataDirectory, DeviceProfileFileName);

    internal static string LogDirectory => Path.Combine(LocalDataDirectory, LogFolderName);

    /// <summary>
    /// Legt das Datenverzeichnis an und übernimmt einmalig den Altbestand. Fehler werden nicht
    /// geworfen: die Anwendung startet auch dann, wenn die Übernahme scheitert. In diesem Fall
    /// bleibt der Altbestand unverändert am alten Ort liegen und die Anwendung legt ihre Dateien
    /// im neuen Verzeichnis neu an.
    /// </summary>
    internal static void EnsureLocalDataDirectory()
    {
        MigrateLegacyDirectory(LegacyLocalDataDirectory, LocalDataDirectory);
        TryCreateDirectory(LocalDataDirectory);
    }

    /// <summary>
    /// Verschiebt <paramref name="legacyDirectory"/> nach <paramref name="targetDirectory"/>,
    /// sofern das Ziel fehlt und die Quelle vorhanden ist. Ist das Verschieben nicht möglich
    /// (etwa weil eine Datei geöffnet ist), werden nur die bekannten Dateien kopiert; der
    /// Altbestand bleibt dann unverändert liegen.
    /// </summary>
    /// <returns><c>true</c>, wenn der Altbestand übernommen wurde.</returns>
    internal static bool MigrateLegacyDirectory(string legacyDirectory, string targetDirectory)
    {
        if (Directory.Exists(targetDirectory)) return false;
        if (!Directory.Exists(legacyDirectory)) return false;
        try
        {
            Directory.Move(legacyDirectory, targetDirectory);
            return true;
        }
        catch (IOException)
        {
            // Ziel belegt oder Datei gesperrt: unten einzelne Dateien kopieren.
        }
        catch (UnauthorizedAccessException)
        {
            // Kein Verschieberecht: unten einzelne Dateien kopieren.
        }

        return CopyKnownFiles(legacyDirectory, targetDirectory);
    }

    /// <summary>Kopiert ausschließlich die bekannten Dateien; der Altbestand bleibt unverändert liegen.</summary>
    private static bool CopyKnownFiles(string legacyDirectory, string targetDirectory)
    {
        var copied = TryCopy(
            Path.Combine(legacyDirectory, SettingsFileName),
            Path.Combine(targetDirectory, SettingsFileName));
        copied |= TryCopy(
            Path.Combine(legacyDirectory, DeviceProfileFileName),
            Path.Combine(targetDirectory, DeviceProfileFileName));

        var legacyLogs = Path.Combine(legacyDirectory, LogFolderName);
        try
        {
            if (Directory.Exists(legacyLogs))
            {
                foreach (var logFile in Directory.EnumerateFiles(legacyLogs, LogFilePattern))
                {
                    copied |= TryCopy(logFile, Path.Combine(targetDirectory, LogFolderName, Path.GetFileName(logFile)));
                }
            }
        }
        catch (IOException)
        {
            // Protokolle sind entbehrlich; Einstellungen und Geräteprofile oben sind bereits übernommen.
        }
        catch (UnauthorizedAccessException)
        {
        }

        return copied;
    }

    private static bool TryCopy(string source, string target)
    {
        try
        {
            if (!File.Exists(source)) return false;
            var directory = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(directory)) TryCreateDirectory(directory);
            File.Copy(source, target, overwrite: false);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void TryCreateDirectory(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
