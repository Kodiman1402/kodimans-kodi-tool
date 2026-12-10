namespace Kodimans.Infrastructure.Cross;

/// <summary>
/// Ordner und Dateien der Zugangsdatenablage mit möglichst engen Rechten.
/// </summary>
/// <remarks>
/// Auf Unix werden Ordner auf <c>0700</c> und Dateien auf <c>0600</c> gesetzt, damit nur der
/// angemeldete Benutzer lesen kann. Unter Windows bleibt die Zugriffssteuerung des
/// Benutzerprofils maßgeblich; dort werden keine Unix-Rechte gesetzt. Rechte werden beim
/// Anlegen und bei jedem Schreiben erneut gesetzt, weil eine vorhandene Datei ihre Rechte
/// sonst behalten würde.
/// </remarks>
internal static class SecureFileSystem
{
    internal const UnixFileMode DirectoryMode =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    internal const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Legt einen Ordner an und setzt auf Unix die Rechte <c>0700</c>.</summary>
    internal static void EnsureDirectory(string path)
    {
        Directory.CreateDirectory(path);
        RestrictDirectory(path);
    }

    /// <summary>Setzt auf Unix die Ordnerrechte <c>0700</c>.</summary>
    internal static void RestrictDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(path, DirectoryMode);
        }
        catch (Exception ex) when (ex is PlatformNotSupportedException or IOException or UnauthorizedAccessException)
        {
            // Ein Dateisystem ohne Unix-Rechte (etwa ein eingebundenes Netzwerkvolume) darf
            // die Ablage nicht blockieren; die Grenze steht im Klassentext.
        }
    }

    /// <summary>Setzt auf Unix die Dateirechte <c>0600</c>.</summary>
    internal static void RestrictFile(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(path, FileMode);
        }
        catch (Exception ex) when (ex is PlatformNotSupportedException or IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Löscht eine temporäre Datei, ohne einen Fehler zu melden.</summary>
    internal static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }
}
