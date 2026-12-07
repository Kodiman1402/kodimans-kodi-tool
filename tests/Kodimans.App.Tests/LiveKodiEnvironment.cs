using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Kodimans.App.Tests;

/// <summary>
/// Gemeinsame Abläufe der Live-Nachweise gegen die portable Kodi-Testinstallation: Verzeichnis
/// auflösen, fremde Prozesse und belegte Ports erkennen, Start und hartes Beenden mit Zeitlimit,
/// Warten auf Bedingungen sowie bytegenauer Abgleich über SHA-256.
/// Live-Läufe arbeiten ausschließlich innerhalb von <c>test-environment</c>.
/// </summary>
internal static class LiveKodiEnvironment
{
    private const int SessionPort = 9090;

    public static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "test-environment"))) return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Arbeitsverzeichnis mit test-environment wurde nicht gefunden.");
    }

    /// <summary>
    /// Liefert Verzeichnis und Programm der Testinstallation. Ohne <c>--kodi-dir</c> gilt
    /// <c>test-environment\Kodi</c>; ein angegebenes Verzeichnis muss in <c>test-environment</c> liegen.
    /// </summary>
    public static (string Directory, string Executable) ResolveInstallation(string[] args, string repositoryRoot)
    {
        var testRoot = Path.Combine(repositoryRoot, "test-environment");
        var index = Array.FindIndex(args, argument => string.Equals(argument, "--kodi-dir", StringComparison.OrdinalIgnoreCase));
        string directory;
        if (index >= 0)
        {
            if (index + 1 >= args.Length) throw new ArgumentException("--kodi-dir erwartet einen Pfad.");
            directory = Path.GetFullPath(args[index + 1], repositoryRoot);
        }
        else
        {
            directory = Path.Combine(testRoot, "Kodi");
        }

        var relative = Path.GetRelativePath(testRoot, directory);
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal) || relative.Contains(":", StringComparison.Ordinal))
        {
            throw new ArgumentException("Live-Nachweise laufen ausschließlich gegen eine Installation in test-environment.");
        }

        var executable = Path.Combine(directory, "kodi.exe");
        if (!File.Exists(executable)) throw new FileNotFoundException($"Kodi-Testinstallation fehlt: {executable}");
        return (directory, executable);
    }

    /// <summary>
    /// Bricht ab, wenn ein fremder Kodi-Prozess läuft oder einer der Ports belegt ist: Der Nachweis
    /// beendet niemals fremde Prozesse und startet keine zweite Instanz.
    /// </summary>
    public static async Task EnsureExclusiveAsync()
    {
        var running = Process.GetProcessesByName("kodi");
        try
        {
            if (running.Length > 0)
            {
                throw new InvalidOperationException(
                    "Es läuft bereits ein Kodi-Prozess. Der Live-Test beendet keine fremden Prozesse; bitte Kodi schließen und erneut starten.");
            }
        }
        finally
        {
            foreach (var process in running) process.Dispose();
        }

        if (await IsPortOpenAsync(8080) || await IsPortOpenAsync(SessionPort))
        {
            throw new InvalidOperationException("Port 8080 oder 9090 ist bereits belegt; der Live-Test startet keine zweite Instanz.");
        }
    }

    /// <summary>Startet Kodi portabel und wartet, bis der Sitzungsdienst den Port öffnet.</summary>
    public static async Task<(Process Process, TimeSpan Elapsed)> StartKodiAsync(string executable, string directory)
    {
        var stopwatch = Stopwatch.StartNew();
        var process = Process.Start(new ProcessStartInfo(executable, "-p") { WorkingDirectory = directory, UseShellExecute = false })
            ?? throw new InvalidOperationException("Kodi konnte nicht gestartet werden.");
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(120))
        {
            if (await IsPortOpenAsync(SessionPort)) return (process, stopwatch.Elapsed);
            if (process.HasExited)
            {
                throw new InvalidOperationException($"Kodi wurde vorzeitig beendet (Code {process.ExitCode}).");
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("Kodi hat Port 9090 nicht innerhalb von 120 s geöffnet.");
    }

    public static async Task StopKodiAsync(Process? process)
    {
        if (process is null) return;
        try { if (!process.HasExited) process.Kill(); }
        catch (InvalidOperationException) { }

        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20)); }
        catch (TimeoutException) { }
        process.Dispose();
    }

    public static async Task<bool> IsPortOpenAsync(int port)
    {
        using var client = new TcpClient();
        try
        {
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
            await client.ConnectAsync(IPAddress.Loopback, port, cancellation.Token);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static async Task WaitForAsync(Func<bool> predicate, TimeSpan timeout, string failureMessage)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!predicate())
        {
            if (stopwatch.Elapsed >= timeout) throw new TimeoutException(failureMessage);
            await Task.Delay(200);
        }
    }

    public static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>
    /// Aktiviert den lokalen Webserver der Testinstallation (Port 8080) ohne Anmeldung, damit
    /// Sitzung und Steuerung dieselbe Instanz erreichen. Die Datei wird dabei überschrieben; der
    /// Aufrufer sichert vorher eine Kopie und stellt sie nach dem Lauf bytegenau wieder her.
    /// </summary>
    public static void EnableLocalServer(string guisettingsPath)
    {
        var text = File.ReadAllText(guisettingsPath);
        text = SetSetting(text, "services.webserver", "true");
        text = SetSetting(text, "services.webserverauthentication", "false");
        File.WriteAllText(guisettingsPath, text, new UTF8Encoding(false));
    }

    /// <summary>Ersetzt einen Eintrag oder fügt ihn unmittelbar vor dem Ende der Einstellungen ein.</summary>
    public static string SetSetting(string text, string id, string value)
    {
        var replacement = $"<setting id=\"{id}\">{value}</setting>";
        var pattern = $"(?s)<setting id=\"{Regex.Escape(id)}\"[^>]*>.*?</setting>";
        if (Regex.IsMatch(text, pattern)) return Regex.Replace(text, pattern, replacement);
        var end = text.LastIndexOf("</settings>", StringComparison.Ordinal);
        if (end < 0) throw new InvalidDataException("guisettings.xml enthält kein Ende der Einstellungen.");
        return text.Insert(end, "  " + replacement + Environment.NewLine);
    }
}
