using System.Diagnostics;
using System.IO;
using System.Windows.Input;

using Kodimans.Core.Diagnostics;
using Kodimans.Core.Networking;

namespace Kodimans.App.Tests;

/// <summary>
/// Live-Nachweis der dreizehn freigegebenen Live-Control-Kommandos gegen die portable
/// Kodi-Testinstallation: Es wird genau eine WebSocket-Sitzung aufgebaut und anschließend jedes
/// Kommando ausgelöst. Angezeigt wird ausschließlich der feste Anzeigetext der Anwendung
/// (M7-4/M7-6); die beobachtete Wirkung wird über eine getrennte Testvorbereitung gegengeprüft,
/// nicht über die Fassade. Nach dem Sitzungsende muss die Steuerung gesperrt sein (M7-5).
/// <c>guisettings.xml</c> wird vorher gesichert und nach dem Lauf bytegenau wiederhergestellt;
/// produktive Kodi-Daten werden nie angefasst.
/// </summary>
internal static class LiveControl
{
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

        var work = Path.Combine(LiveKodiEnvironment.FindRepositoryRoot(), "artifacts", "live-control");
        Directory.CreateDirectory(work);
        var backup = Path.Combine(work, "guisettings.backup.xml");
        File.Copy(gui, backup, overwrite: true);
        var hashBefore = LiveKodiEnvironment.Hash(gui);
        var journal = new DiagnosticEventLog();
        Process? kodi = null;
        NetworkViewModel? model = null;
        var success = false;
        var sent = 0;
        try
        {
            LiveKodiEnvironment.EnableLocalServer(gui);
            (kodi, var start) = await LiveKodiEnvironment.StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi bereit nach {start.TotalSeconds:F1} s (PID {kodi.Id}); WebServer ohne Anmeldung.");

            model = new NetworkViewModel(new UnusedProbe(), sessionReconnectDelays: Array.Empty<TimeSpan>(),
                diagnosticLog: journal)
            { Address = "http://127.0.0.1:8080" };
            model.DeriveSessionAddressCommand.Execute(null);
            Console.WriteLine($"Sitzungsadresse: {model.WebSocketAddress}");
            model.ConnectSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.IsSessionActive, TimeSpan.FromSeconds(30),
                "Sitzung wurde nicht aufgebaut: " + model.SessionStatus);
            await LiveKodiEnvironment.WaitForAsync(() => model.LiveControlAvailable, TimeSpan.FromSeconds(10),
                "Live-Steuerung wurde nicht an die Sitzung gebunden: " + model.LiveControlStatus);
            Console.WriteLine("Sitzung verbunden, Live-Steuerung gebunden: " + model.LiveControlStatus);
            if (model.SessionStatus.Contains("8080", StringComparison.Ordinal) is false)
            {
                Console.WriteLine("Hinweis: Der Sitzungsstatus nennt die Steueradresse nicht; sie wird aus dem Sitzungsziel abgeleitet.");
            }

            foreach (var (label, command, allowed) in Steps(model))
            {
                await ExpectAsync(model, command, label, allowed);
                sent++;
            }

            // Wiedergabequelle vorbereiten: Ein Bild wird über die Testvorbereitung geöffnet, damit
            // die Wiedergabebefehle der App an einem echten Player wirken. Dieser Zugriff gehört
            // nicht zur App-Fassade; die Anwendung selbst sendet nur freigegebene Methoden.
            using var rpc = new LiveKodiRpc();
            var originalVolume = await rpc.VolumeAsync();
            var picture = Path.Combine(kodiDir, "addons", "audioencoder.kodi.builtin.aac", "icon.png");
            if (!File.Exists(picture)) throw new FileNotFoundException("Bild für die Wiedergabevorbereitung fehlt: " + picture);
            await rpc.CallAsync("Player.Open", new { item = new { file = picture } });
            var prepare = Stopwatch.StartNew();
            var players = 0;
            while (prepare.Elapsed < TimeSpan.FromSeconds(20))
            {
                players = await rpc.ActivePlayerCountAsync();
                if (players > 0) break;
                await Task.Delay(200);
            }

            if (players == 0) throw new InvalidOperationException("Die Wiedergabequelle ließ sich nicht öffnen.");
            Console.WriteLine("Wiedergabequelle über die Testvorbereitung geöffnet; die App sendet im Folgenden nur die freigegebenen Methoden.");

            await ExpectAsync(model, model.LiveActivePlayersCommand, "Aktive Player (Player.GetActivePlayers)", ["Antwort erhalten."]);
            sent++;
            await ExpectAsync(model, model.LivePlayPauseCommand, "Pause (Player.PlayPause)", ["Aktion bestätigt."]);
            sent++;
            await ExpectAsync(model, model.LivePlayPauseCommand, "Weiter (Player.PlayPause)", ["Aktion bestätigt."]);
            sent++;
            await ExpectAsync(model, model.LiveStopCommand, "Stopp (Player.Stop)", ["Aktion bestätigt."]);
            sent++;
            if (await rpc.ActivePlayerCountAsync() != 0)
                throw new InvalidOperationException("Nach dem Stopp meldet die Testinstallation weiterhin einen aktiven Player.");
            Console.WriteLine("Wirkung belegt: Nach dem Stopp meldet die Testinstallation keinen aktiven Player mehr.");

            await ExpectAsync(model, model.LiveGetVolumeCommand, "Lautstärke abfragen (Application.GetVolume)",
                ["Antwort erhalten.", "keine Antwort."]);
            sent++;
            if (model.LiveControlStatus != "Antwort erhalten.")
            {
                Console.WriteLine("Hinweis: Die Testinstallation (Kodi 21.3, JSON-RPC 13.5) kennt Application.GetVolume nicht; die App meldet " +
                    "\"keine Antwort.\" ohne Servertext. Die Wirkung des Setzens wird unten gegengeprüft.");
            }

            model.LiveVolumeValue = "50";
            await ExpectAsync(model, model.LiveSetVolumeCommand, "Lautstärke 50 setzen (Application.SetVolume)", ["Aktion bestätigt."]);
            sent++;
            var setVolume = await rpc.VolumeAsync();
            if (setVolume != 50) throw new InvalidOperationException($"SetVolume 50 wurde nicht wirksam (gemeldet: {setVolume}).");
            Console.WriteLine("Wirkung belegt: Die Testinstallation meldet nach dem Setzen die Lautstärke 50.");
            await ExpectAsync(model, model.LiveVolumeUpCommand, "Lauter (Application.SetVolume increment)", ["Aktion bestätigt."]);
            sent++;
            await ExpectAsync(model, model.LiveVolumeDownCommand, "Leiser (Application.SetVolume decrement)", ["Aktion bestätigt."]);
            sent++;
            Console.WriteLine($"Nach Schritt auf und ab meldet die Testinstallation die Lautstärke {await rpc.VolumeAsync()}.");
            await rpc.CallAsync("Application.SetVolume", new { volume = originalVolume });

            model.LiveVolumeValue = "101";
            model.LiveSetVolumeCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => model.LiveControlStatus.Contains("0 bis 100", StringComparison.Ordinal),
                TimeSpan.FromSeconds(5), "Ungültige Lautstärke wurde nicht abgewiesen: " + model.LiveControlStatus);
            Console.WriteLine("Ungültige Lautstärke 101 wurde ohne Anfrage abgewiesen: " + model.LiveControlStatus);

            model.DisconnectSessionCommand.Execute(null);
            await LiveKodiEnvironment.WaitForAsync(() => !model.IsSessionActive, TimeSpan.FromSeconds(15),
                "Sitzung ließ sich nicht trennen: " + model.SessionStatus);
            if (model.LiveControlAvailable || model.LiveUpCommand.CanExecute(null) || !model.LiveControlStatus.Contains("gesperrt", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Live-Steuerung blieb nach dem Sitzungsende freigegeben: " + model.LiveControlStatus);
            }

            Console.WriteLine($"Nach dem Sitzungsende gesperrt: {model.LiveControlStatus}");
            Console.WriteLine($"{sent} Kommandos ausgelöst; jedes Ergebnis ist ein fester Anzeigetext.");
            success = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Live-Nachweis fehlgeschlagen: " + ex.Message);
            return 1;
        }
        finally
        {
            await CleanupAsync(model, kodi, backup, gui, hashBefore, journal, success, sent);
        }

        return success ? 0 : 1;
    }

    /// <summary>
    /// Die acht Navigationskommandos in einer Reihenfolge, die auf dem Startbildschirm endet.
    /// Wiedergabe und Lautstärke folgen nach der Vorbereitung einer Wiedergabequelle.
    /// </summary>
    private static (string Label, ICommand Command, string[] Allowed)[] Steps(NetworkViewModel model) =>
    [
        ("Hoch (Input.Up)", model.LiveUpCommand, ["Aktion bestätigt."]),
        ("Runter (Input.Down)", model.LiveDownCommand, ["Aktion bestätigt."]),
        ("Links (Input.Left)", model.LiveLeftCommand, ["Aktion bestätigt."]),
        ("Rechts (Input.Right)", model.LiveRightCommand, ["Aktion bestätigt."]),
        ("OK (Input.Select)", model.LiveSelectCommand, ["Aktion bestätigt."]),
        ("Zurück (Input.Back)", model.LiveBackCommand, ["Aktion bestätigt."]),
        ("Kontextmenü (Input.ContextMenu)", model.LiveContextMenuCommand, ["Aktion bestätigt."]),
        ("Home (Input.Home)", model.LiveHomeCommand, ["Aktion bestätigt."]),
    ];

    /// <summary>
    /// Löst genau ein Kommando aus und wartet auf eine Rückmeldung. Verglichen wird ausschließlich
    /// mit den festen Anzeigetexten; es wird nichts wiederholt.
    /// </summary>
    private static async Task ExpectAsync(NetworkViewModel model, ICommand command, string label, string[] allowed)
    {
        if (!command.CanExecute(null))
            throw new InvalidOperationException($"{label}: Kommando war gesperrt (Status: {model.LiveControlStatus}).");
        command.Execute(null);
        await LiveKodiEnvironment.WaitForAsync(
            () => !model.IsLiveControlBusy && !model.LiveControlStatus.StartsWith("Aktion wird gesendet", StringComparison.Ordinal),
            TimeSpan.FromSeconds(30), $"{label}: keine Rückmeldung (Status: {model.LiveControlStatus}).");
        if (!allowed.Contains(model.LiveControlStatus, StringComparer.Ordinal))
            throw new InvalidOperationException($"{label}: unerwartete Rückmeldung '{model.LiveControlStatus}'.");
        Console.WriteLine($"{label}: {model.LiveControlStatus}");
    }

    private static async Task CleanupAsync(NetworkViewModel? model, Process? kodi, string backup, string gui,
        string hashBefore, DiagnosticEventLog journal, bool success, int sent)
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
        Console.WriteLine(success
            ? $"Live-Nachweis erfolgreich abgeschlossen ({sent} Kommandos)."
            : "Live-Nachweis nicht bestanden.");
    }

    /// <summary>Der Verbindungstest wird im Live-Nachweis nicht benutzt; die Sitzung prüft sich selbst.</summary>
    private sealed class UnusedProbe : IKodiConnectionProbe
    {
        public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token) =>
            Task.FromResult(new KodiProbeResult(KodiProbeState.Unreachable));
    }
}
