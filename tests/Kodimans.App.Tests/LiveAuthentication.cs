using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls;

using Kodimans.Core.Networking;

namespace Kodimans.App.Tests;

/// <summary>
/// Live-Nachweis zur Anmeldung über die WebSocket-Sitzung: In der portablen Testinstallation
/// werden Benutzername und Passwort gesetzt; danach werden drei Aufbauten geprüft — ohne
/// Zugangsdaten, mit falschem und mit richtigem Passwort — und über jede angenommene Sitzung ein
/// Ping gesendet. Vorher werden fremde Kodi-Prozesse erkannt, <c>guisettings.xml</c> gesichert und
/// nach dem Lauf bytegenau wiederhergestellt. Nur die Testinstallation unter
/// <c>test-environment</c> wird verändert; produktive Kodi-Daten werden nie angefasst.
/// </summary>
internal static class LiveAuthentication
{
    private const string UserName = "SYNTHETIC_KODI_USER";
    private const string Password = "SYNTHETIC_KODI_SECRET";
    private const string WrongPassword = "SYNTHETIC_WRONG_SECRET";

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

        var work = Path.Combine(LiveKodiEnvironment.FindRepositoryRoot(), "artifacts", "live-auth");
        Directory.CreateDirectory(work);
        var backup = Path.Combine(work, "guisettings.backup.xml");
        File.Copy(gui, backup, overwrite: true);
        var hashBefore = LiveKodiEnvironment.Hash(gui);
        Process? kodi = null;
        var success = false;
        try
        {
            ConfigureAuthentication(gui);
            (kodi, var start) = await LiveKodiEnvironment.StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi bereit nach {start.TotalSeconds:F1} s (PID {kodi.Id}); Anmeldedaten gesetzt.");
            await ReportHttpAuthenticationAsync();

            var anonymous = await TryConnectAsync(null, "Aufbau ohne Zugangsdaten");
            var wrong = await TryConnectAsync((UserName, WrongPassword), "Aufbau mit falschem Passwort");
            var right = await TryConnectAsync((UserName, Password), "Aufbau mit gültigem Passwort");

            if (!right.Connected)
            {
                Console.Error.WriteLine("Mit gültigen Zugangsdaten war kein Aufbau möglich; der Nachweis gilt als nicht bestanden.");
                return 1;
            }

            var verdict = !anonymous.Connected && !wrong.Connected
                ? "Kodi prüft die Basic-Anmeldung auch beim WebSocket-Aufbau auf Port 9090; die App meldet sich mit gültigen Zugangsdaten an, ohne und mit falschem Passwort wird sie verweigert."
                : "Der HTTP-Dienst auf Port 8080 verlangt die gesetzte Anmeldung, der WebSocket-Dienst auf Port 9090 prüft sie nicht: Aufbauten ohne und mit falschem Passwort werden angenommen. Die App kann Zugangsdaten übergeben, der Dienst auf Port 9090 unterscheidet die Fälle aber nicht.";
            Console.WriteLine("Urteil: " + verdict);
            success = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Live-Nachweis fehlgeschlagen: " + ex.Message);
            return 1;
        }
        finally
        {
            await LiveKodiEnvironment.StopKodiAsync(kodi);
            File.Copy(backup, gui, overwrite: true);
            var hashAfter = LiveKodiEnvironment.Hash(gui);
            var restored = hashBefore == hashAfter;
            if (!restored) success = false;
            Console.WriteLine($"guisettings.xml wiederhergestellt: {(restored ? "bytegenau" : "abweichend")}.");
            Console.WriteLine(success ? "Live-Nachweis erfolgreich abgeschlossen." : "Live-Nachweis nicht bestanden.");
        }

        return success ? 0 : 1;
    }

    /// <summary>
    /// Belegt mit einer Gegenprobe, dass die gesetzten Zugangsdaten am HTTP-Dienst (Port 8080)
    /// wirken. Nur dann ist der Befund aussagekräftig, dass der WebSocket-Dienst auf Port 9090 sie
    /// nicht prüft.
    /// </summary>
    private static async Task ReportHttpAuthenticationAsync()
    {
        if (!KodiHttpEndpoint.TryCreate("http://127.0.0.1:8080", out var endpoint) || endpoint is null)
        {
            throw new InvalidOperationException("HTTP-Adresse für die Gegenprobe ist ungültig.");
        }

        using var probe = new KodiJsonRpcProbe();
        var anonymous = await probe.ProbeAsync(endpoint, null, CancellationToken.None);
        var authenticated = await probe.ProbeAsync(endpoint, new KodiBasicCredentials(UserName, Password), CancellationToken.None);
        Console.WriteLine($"Gegenprobe HTTP-Anmeldung (Port 8080): ohne Zugangsdaten {anonymous.State}, mit gültigen {authenticated.State}.");
        if (anonymous.State != KodiProbeState.AuthenticationRequired || authenticated.State != KodiProbeState.Pong)
        {
            throw new InvalidOperationException(
                "Die Zugangsdaten wirken am HTTP-Dienst nicht wie erwartet; der Befund zum WebSocket-Dienst ist damit nicht belegt.");
        }
    }

    /// <summary>
    /// Baut genau eine Sitzung auf, prüft bei Erfolg einen Ping und trennt sie wieder. Das
    /// Passwort wird wie in der Oberfläche ausschließlich über eine <see cref="PasswordBox"/>
    /// übergeben und danach nicht erneut verwendet.
    /// </summary>
    private static async Task<(bool Connected, string Status)> TryConnectAsync(
        (string UserName, string Password)? credentials, string label)
    {
        var result = await OnStaAsync(async () =>
        {
            var model = new NetworkViewModel(new UnusedProbe(), sessionReconnectDelays: Array.Empty<TimeSpan>())
            {
                WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc",
            };
            PasswordBox? box = null;
            if (credentials is { } value)
            {
                model.UserName = value.UserName;
                model.UseAuthentication = true;
                box = new PasswordBox { Password = value.Password };
            }

            model.ConnectSessionCommand.Execute(box);
            await LiveKodiEnvironment.WaitForAsync(
                () => model.IsSessionActive || model.SessionStatus.Contains("nicht aufgebaut", StringComparison.Ordinal),
                TimeSpan.FromSeconds(20),
                "Aufbau blieb ohne Ergebnis: " + model.SessionStatus);
            if (!model.IsSessionActive) return (Connected: false, Status: model.SessionStatus);

            if (model.SessionStatus.Contains(Password, StringComparison.Ordinal) ||
                model.SessionStatus.Contains(WrongPassword, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Der Sitzungsstatus enthält ein Passwort.");
            }

            model.PingSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.SessionStatus.Contains("pong", StringComparison.Ordinal),
                TimeSpan.FromSeconds(15), "Ping ohne Antwort: " + model.SessionStatus);
            var status = model.SessionStatus;
            model.DisconnectSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => !model.IsSessionActive, TimeSpan.FromSeconds(10),
                "Sitzung ließ sich nicht trennen.");
            return (Connected: true, Status: status);
        });
        Console.WriteLine($"{label}: {(result.Connected ? "angenommen" : "verweigert")} — {result.Status}");
        return result;
    }

    /// <summary>
    /// Führt den Aufbau in einem STA-Thread aus, weil die Passwortübergabe der Oberfläche eine
    /// <see cref="PasswordBox"/> verwendet.
    /// </summary>
    private static async Task<T> OnStaAsync<T>(Func<Task<T>> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action().GetAwaiter().GetResult()); }
            catch (Exception ex) { completion.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return await completion.Task;
    }

    private static void ConfigureAuthentication(string gui)
    {
        var text = File.ReadAllText(gui);
        text = SetSetting(text, "services.webserver", "true");
        text = SetSetting(text, "services.webserverauthentication", "true");
        text = SetSetting(text, "services.webserverusername", UserName);
        text = SetSetting(text, "services.webserverpassword", Password);
        File.WriteAllText(gui, text, new UTF8Encoding(false));
    }

    /// <summary>Ersetzt einen Eintrag oder fügt ihn unmittelbar vor dem Ende der Einstellungen ein.</summary>
    private static string SetSetting(string text, string id, string value)
    {
        var replacement = $"<setting id=\"{id}\">{value}</setting>";
        var pattern = $"(?s)<setting id=\"{Regex.Escape(id)}\"[^>]*>.*?</setting>";
        if (Regex.IsMatch(text, pattern)) return Regex.Replace(text, pattern, replacement);
        var end = text.LastIndexOf("</settings>", StringComparison.Ordinal);
        if (end < 0) throw new InvalidDataException("guisettings.xml enthält kein Ende der Einstellungen.");
        return text.Insert(end, "  " + replacement + Environment.NewLine);
    }

    /// <summary>Der Verbindungstest wird im Live-Nachweis nicht benutzt; die Sitzung prüft sich selbst.</summary>
    private sealed class UnusedProbe : IKodiConnectionProbe
    {
        public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token) =>
            Task.FromResult(new KodiProbeResult(KodiProbeState.Unreachable));
    }
}
