using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

using Kodimans.Core.Diagnostics;
using Kodimans.Core.Networking;

namespace Kodimans.App.Tests;

/// <summary>
/// Live-Nachweis für den erfolgreichen Wiederaufbau einer echten WebSocket-Sitzung: Die portable
/// Kodi-Testinstallation wird gestartet, eine Sitzung verbunden und geprüft, Kodi hart beendet und
/// neu gestartet; danach muss die Sitzung ohne Zutun der Anwendung wieder aufgebaut werden und ein
/// Ping über die neue Verbindung beantwortet werden. Vorher werden fremde Kodi-Prozesse erkannt,
/// <c>guisettings.xml</c> gesichert und nach dem Lauf bytegenau wiederhergestellt.
/// Nur die Testinstallation unter <c>test-environment\Kodi</c> wird verändert; produktive
/// Kodi-Daten werden nie angefasst.
/// </summary>
internal static class LiveReconnect
{
    private const string WebServerOff = "<setting id=\"services.webserver\" default=\"true\">false</setting>";
    private const string WebServerOn = "<setting id=\"services.webserver\">true</setting>";
    private const string AuthenticationOn = "<setting id=\"services.webserverauthentication\" default=\"true\">true</setting>";
    private const string AuthenticationOff = "<setting id=\"services.webserverauthentication\" default=\"true\">false</setting>";

    public static async Task<int> RunAsync()
    {
        var root = FindRepositoryRoot();
        var kodiDir = Path.Combine(root, "test-environment", "Kodi");
        var kodiExe = Path.Combine(kodiDir, "kodi.exe");
        if (!File.Exists(kodiExe))
        {
            Console.Error.WriteLine($"Kodi-Testinstallation fehlt: {kodiExe}");
            return 2;
        }

        var running = Process.GetProcessesByName("kodi");
        try
        {
            if (running.Length > 0)
            {
                Console.Error.WriteLine("Es läuft bereits ein Kodi-Prozess. Der Live-Test beendet keine fremden Prozesse; bitte Kodi schließen und erneut starten.");
                return 2;
            }
        }
        finally
        {
            foreach (var process in running) process.Dispose();
        }

        if (await IsPortOpenAsync(8080) || await IsPortOpenAsync(9090))
        {
            Console.Error.WriteLine("Port 8080 oder 9090 ist bereits belegt; der Live-Test startet keine zweite Instanz.");
            return 2;
        }

        var gui = Path.Combine(kodiDir, "portable_data", "userdata", "guisettings.xml");
        var work = Path.Combine(root, "artifacts", "live-reconnect");
        Directory.CreateDirectory(work);
        var backup = Path.Combine(work, "guisettings.backup.xml");
        File.Copy(gui, backup, overwrite: true);
        var hashBefore = Hash(gui);
        var journal = new DiagnosticEventLog();
        Process? kodi = null;
        NetworkViewModel? model = null;
        var success = false;
        try
        {
            EnableSessionService(gui);
            (kodi, var firstStart) = await StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi bereit nach {firstStart.TotalSeconds:F1} s (PID {kodi.Id}); es gelten die Standard-Wiederholungen der Anwendung.");

            model = new NetworkViewModel(new UnusedProbe(), diagnosticLog: journal) { Address = "http://127.0.0.1:8080" };
            model.DeriveSessionAddressCommand.Execute(null);
            Console.WriteLine($"Sitzungsadresse: {model.WebSocketAddress}");
            model.ConnectSessionCommand.Execute(null);
            await WaitForAsync(() => model.IsSessionActive, TimeSpan.FromSeconds(30),
                "Sitzung wurde nicht aufgebaut: " + model.SessionStatus);
            Console.WriteLine("Sitzung verbunden, Ping wird geprüft …");
            model.PingSessionCommand.Execute(null);
            await WaitForAsync(() => model.SessionStatus.Contains("pong"), TimeSpan.FromSeconds(15),
                "Ping über die erste Sitzung ohne Antwort: " + model.SessionStatus);

            kodi.Kill();
            await kodi.WaitForExitAsync();
            await WaitForAsync(() => !model.IsSessionActive, TimeSpan.FromSeconds(20),
                "Sitzung hat das harte Ende von Kodi nicht bemerkt: " + model.SessionStatus);
            Console.WriteLine("Kodi hart beendet; die Sitzung ist ohne Zutun der Anwendung beendet.");

            (kodi, var secondStart) = await StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi erneut bereit nach {secondStart.TotalSeconds:F1} s (PID {kodi.Id}).");

            await WaitForAsync(() => model.SessionStatus.Contains("wieder aufgebaut"), TimeSpan.FromSeconds(90),
                "Kein erfolgreicher Wiederaufbau: " + model.SessionStatus);
            Console.WriteLine("Wiederaufbau bestätigt: " + model.SessionStatus);

            model.PingSessionCommand.Execute(null);
            await WaitForAsync(() => model.SessionStatus.Contains("pong"), TimeSpan.FromSeconds(15),
                "Ping über die wieder aufgebaute Sitzung ohne Antwort: " + model.SessionStatus);
            Console.WriteLine("Ping über die wieder aufgebaute Sitzung beantwortet.");
            success = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Live-Nachweis fehlgeschlagen: " + ex.Message);
            return 1;
        }
        finally
        {
            await CleanupAsync(model, kodi, backup, gui, hashBefore, journal, success);
        }

        return success ? 0 : 1;
    }

    private static async Task CleanupAsync(NetworkViewModel? model, Process? kodi, string backup, string gui,
        string hashBefore, DiagnosticEventLog journal, bool success)
    {
        if (model is not null && model.IsSessionActive)
        {
            model.DisconnectSessionCommand.Execute(null);
            await Task.Delay(500);
        }

        await StopKodiAsync(kodi);
        File.Copy(backup, gui, overwrite: true);
        var hashAfter = Hash(gui);
        Console.WriteLine($"guisettings.xml wiederhergestellt: {(hashBefore == hashAfter ? "bytegenau" : "abweichend")}.");
        Console.WriteLine("Sitzungscodes im Journal: " + string.Join(", ", journal.Snapshot().Select(x => x.Code)));
        Console.WriteLine(success ? "Live-Nachweis erfolgreich abgeschlossen." : "Live-Nachweis nicht bestanden.");
    }

    private static void EnableSessionService(string gui)
    {
        var text = File.ReadAllText(gui);
        if (!text.Contains(WebServerOff, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("guisettings.xml enthält nicht den erwarteten Aus-Zustand von services.webserver; der Live-Test ändert nichts.");
        }

        text = text.Replace(WebServerOff, WebServerOn, StringComparison.Ordinal);
        if (text.Contains(AuthenticationOn, StringComparison.Ordinal))
        {
            // Ohne Anmeldung bleibt der Aufbau ohne Zugangsdaten möglich; die Testinstallation ist lokal.
            text = text.Replace(AuthenticationOn, AuthenticationOff, StringComparison.Ordinal);
        }

        File.WriteAllText(gui, text, new UTF8Encoding(false));
    }

    private static async Task<(Process Process, TimeSpan Elapsed)> StartKodiAsync(string exe, string directory)
    {
        var stopwatch = Stopwatch.StartNew();
        var process = Process.Start(new ProcessStartInfo(exe, "-p") { WorkingDirectory = directory, UseShellExecute = false })
            ?? throw new InvalidOperationException("Kodi konnte nicht gestartet werden.");
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(120))
        {
            if (await IsPortOpenAsync(9090)) return (process, stopwatch.Elapsed);
            if (process.HasExited)
            {
                throw new InvalidOperationException($"Kodi wurde vorzeitig beendet (Code {process.ExitCode}).");
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("Kodi hat Port 9090 nicht innerhalb von 120 s geöffnet.");
    }

    private static async Task StopKodiAsync(Process? process)
    {
        if (process is null) return;
        try { if (!process.HasExited) process.Kill(); }
        catch (InvalidOperationException) { }

        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20)); }
        catch (TimeoutException) { }
        process.Dispose();
    }

    private static async Task<bool> IsPortOpenAsync(int port)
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

    private static async Task WaitForAsync(Func<bool> predicate, TimeSpan timeout, string failureMessage)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!predicate())
        {
            if (stopwatch.Elapsed >= timeout) throw new TimeoutException(failureMessage);
            await Task.Delay(200);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "test-environment"))) return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Arbeitsverzeichnis mit test-environment wurde nicht gefunden.");
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Der Verbindungstest wird im Live-Nachweis nicht benutzt; die Sitzung prüft sich selbst.</summary>
    private sealed class UnusedProbe : IKodiConnectionProbe
    {
        public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token) =>
            Task.FromResult(new KodiProbeResult(KodiProbeState.Unreachable));
    }
}
