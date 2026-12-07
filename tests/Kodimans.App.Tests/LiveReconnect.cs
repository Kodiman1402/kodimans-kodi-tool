using System.Diagnostics;
using System.IO;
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

    public static async Task<int> RunAsync(string[] args)
    {
        var (kodiDir, kodiExe) = LiveKodiEnvironment.ResolveInstallation(args, LiveKodiEnvironment.FindRepositoryRoot());
        try
        {
            await LiveKodiEnvironment.EnsureExclusiveAsync();
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        var gui = Path.Combine(kodiDir, "portable_data", "userdata", "guisettings.xml");
        if (!File.Exists(gui))
        {
            Console.Error.WriteLine($"guisettings.xml fehlt: {gui}. Die Testinstallation muss einmal gestartet worden sein.");
            return 2;
        }
        var work = Path.Combine(LiveKodiEnvironment.FindRepositoryRoot(), "artifacts", "live-reconnect");
        Directory.CreateDirectory(work);
        var backup = Path.Combine(work, "guisettings.backup.xml");
        File.Copy(gui, backup, overwrite: true);
        var hashBefore = LiveKodiEnvironment.Hash(gui);
        var journal = new DiagnosticEventLog();
        Process? kodi = null;
        NetworkViewModel? model = null;
        var success = false;
        try
        {
            EnableSessionService(gui);
            (kodi, var firstStart) = await LiveKodiEnvironment.StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi bereit nach {firstStart.TotalSeconds:F1} s (PID {kodi.Id}); es gelten die Standard-Wiederholungen der Anwendung.");

            model = new NetworkViewModel(new UnusedProbe(), diagnosticLog: journal) { Address = "http://127.0.0.1:8080" };
            model.DeriveSessionAddressCommand.Execute(null);
            Console.WriteLine($"Sitzungsadresse: {model.WebSocketAddress}");
            model.ConnectSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.IsSessionActive, TimeSpan.FromSeconds(30),
                "Sitzung wurde nicht aufgebaut: " + model.SessionStatus);
            Console.WriteLine("Sitzung verbunden, Ping wird geprüft …");
            model.PingSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.SessionStatus.Contains("pong"), TimeSpan.FromSeconds(15),
                "Ping über die erste Sitzung ohne Antwort: " + model.SessionStatus);

            kodi.Kill();
            await kodi.WaitForExitAsync();
            await LiveKodiEnvironment.WaitForAsync(() => !model.IsSessionActive, TimeSpan.FromSeconds(20),
                "Sitzung hat das harte Ende von Kodi nicht bemerkt: " + model.SessionStatus);
            Console.WriteLine("Kodi hart beendet; die Sitzung ist ohne Zutun der Anwendung beendet.");

            (kodi, var secondStart) = await LiveKodiEnvironment.StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi erneut bereit nach {secondStart.TotalSeconds:F1} s (PID {kodi.Id}).");

            await LiveKodiEnvironment.WaitForAsync(() => model.SessionStatus.Contains("wieder aufgebaut"), TimeSpan.FromSeconds(90),
                "Kein erfolgreicher Wiederaufbau: " + model.SessionStatus);
            Console.WriteLine("Wiederaufbau bestätigt: " + model.SessionStatus);

            model.PingSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.SessionStatus.Contains("pong"), TimeSpan.FromSeconds(15),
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

        await LiveKodiEnvironment.StopKodiAsync(kodi);
        File.Copy(backup, gui, overwrite: true);
        var hashAfter = LiveKodiEnvironment.Hash(gui);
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

    /// <summary>Der Verbindungstest wird im Live-Nachweis nicht benutzt; die Sitzung prüft sich selbst.</summary>
    private sealed class UnusedProbe : IKodiConnectionProbe
    {
        public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token) =>
            Task.FromResult(new KodiProbeResult(KodiProbeState.Unreachable));
    }
}
