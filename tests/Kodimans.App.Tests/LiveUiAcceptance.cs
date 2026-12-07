using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Kodimans.App.Tests;

/// <summary>
/// Interaktiver Live-Nachweis der M7-Live-Steuerung über die laufende Oberfläche: Die Anwendung
/// startet als eigener Prozess, wird ausschließlich über UI Automation bedient und steuert eine
/// echte portable Kodi-Instanz. Je Knopfdruck wird genau eine Rückmeldung geprüft; belegt wird sie
/// über das <c>LiveRegionChanged</c>-Ereignis des Statusfelds und über den festen Anzeigetext
/// (M7-4/M7-6). Wiedergabe- und Lautstärkewirkung werden getrennt über JSON-RPC gegengeprüft, also
/// nicht über die Fassade. Nach dem Sitzungsende muss die Steuerung in der Oberfläche gesperrt sein
/// (M7-5). <c>guisettings.xml</c> wird gesichert und bytegenau wiederhergestellt; produktive
/// Kodi-Daten bleiben unberührt.
/// </summary>
internal static class LiveUiAcceptance
{
    private const string KodiHttpAddress = "http://127.0.0.1:8080";
    private const string ExpectedSessionAddress = "ws://127.0.0.1:9090/jsonrpc";

    /// <summary>Kennungen der beiden Statusfelder; sie stehen in <c>MainWindow.xaml</c>.</summary>
    private const string SessionStatusId = "NetworkSessionStatus";
    private const string LiveStatusId = "NetworkLiveControlStatus";

    private const string ReadyText = "Live-Steuerung bereit: je Klick genau eine Anfrage, nur bei aktiver Sitzung und ohne Nachholen.";
    private const string LockedText = "Sitzung beendet. Live-Steuerung gesperrt.";
    private const string ConfirmedText = "Aktion bestätigt.";
    private const string AnsweredText = "Antwort erhalten.";
    private const string NoAnswerText = "keine Antwort.";
    private const string InvalidVolumeText = "Lautstärke muss eine ganze Zahl von 0 bis 100 sein.";
    private const string BusyPrefix = "Aktion wird gesendet";

    public static async Task<int> RunAsync(string[] args)
    {
        var root = LiveKodiEnvironment.FindRepositoryRoot();
        var (kodiDir, kodiExe) = LiveKodiEnvironment.ResolveInstallation(args, root);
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

        var applicationPath = FindApplicationExecutable(root);
        var work = Path.Combine(root, "artifacts", "live-ui");
        Directory.CreateDirectory(work);
        var backup = Path.Combine(work, "guisettings.backup.xml");
        File.Copy(gui, backup, overwrite: true);
        var hashBefore = LiveKodiEnvironment.Hash(gui);
        var journalSince = DateTime.UtcNow.AddSeconds(-1);
        var report = new UiReport();
        Process? kodi = null;
        var success = false;
        try
        {
            LiveKodiEnvironment.EnableLocalServer(gui);
            (kodi, var start) = await LiveKodiEnvironment.StartKodiAsync(kodiExe, kodiDir);
            Console.WriteLine($"Kodi bereit nach {start.TotalSeconds:F1} s (PID {kodi.Id}); WebServer ohne Anmeldung.");
            Console.WriteLine($"Anwendung: {applicationPath} (Stand {File.GetLastWriteTime(applicationPath):yyyy-MM-dd HH:mm:ss})");

            using var rpc = new LiveKodiRpc();
            // Wiedergabequelle der Testvorbereitung: Ein Bild des Testbestands wird geöffnet, damit
            // die Wiedergabebefehle der Oberfläche an einem echten Player wirken. Dieser Zugriff
            // gehört nicht zur App-Fassade; die Anwendung sendet nur freigegebene Methoden.
            // Geöffnet wird unmittelbar vor den Wiedergabeschritten, weil der Bild-Player nach
            // kurzer Zeit von selbst endet.
            var originalVolume = await rpc.VolumeAsync();
            var picture = Path.Combine(kodiDir, "addons", "audioencoder.kodi.builtin.aac", "icon.png");
            if (!File.Exists(picture)) throw new FileNotFoundException("Bild für die Wiedergabevorbereitung fehlt: " + picture);

            var driver = new UiDriver(applicationPath, rpc, picture, report);
            RunOnStaThread(driver.Drive, TimeSpan.FromMinutes(6));

            await rpc.CallAsync("Application.SetVolume", new { volume = originalVolume });
            report.Add($"Lautstärke der Testinstallation auf den Ausgangswert {originalVolume} zurückgesetzt.");
            success = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Interaktiver Live-Nachweis fehlgeschlagen: " + ex.Message);
            return 1;
        }
        finally
        {
            await CleanupAsync(kodi, backup, gui, hashBefore, report, journalSince, work, success);
        }

        return success ? 0 : 1;
    }

    /// <summary>
    /// Führt die Bedienung auf einem STA-Thread mit eigener Nachrichtenschleife aus: UIA-Ereignisse
    /// und Eigenschaftsabfragen eines Clients brauchen diese Schleife.
    /// </summary>
    private static void RunOnStaThread(Action work, TimeSpan timeout)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
        })
        {
            IsBackground = true,
            Name = "Live-UI-Automation",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!thread.Join(timeout))
        {
            throw new TimeoutException($"Die Oberflächenbedienung überschritt das Zeitlimit von {timeout.TotalMinutes:F0} Minuten.");
        }

        failure?.Throw();
    }

    /// <summary>
    /// Build-Ausgabeordner der Anwendung, relativ zum Projektverzeichnis: Debug, Release und der
    /// isolierte Artefaktordner aus <c>scripts/test.ps1</c>. Geprüft wird immer der jüngste dieser
    /// Builds, damit keine veraltete Ausgabe stillschweigend getestet wird.
    /// </summary>
    private static readonly string[] ApplicationSearchPaths =
    [
        Path.Combine("src", "Kodimans.App", "bin", "Debug"),
        Path.Combine("src", "Kodimans.App", "bin", "Release"),
        Path.Combine("artifacts", "test-run", "bin", "Kodimans.App"),
    ];

    private static string FindApplicationExecutable(string repositoryRoot)
    {
        var existing = ApplicationSearchPaths
            .Select(path => Path.Combine(repositoryRoot, path))
            .Where(Directory.Exists)
            .ToArray();
        if (existing.Length == 0)
        {
            throw new DirectoryNotFoundException(
                "Build-Verzeichnis der Anwendung fehlt: " + string.Join(", ", ApplicationSearchPaths) + ". Bitte zuerst bauen.");
        }

        var executable = existing
            .SelectMany(path => Directory.GetFiles(path, "Kodimans.App.exe", SearchOption.AllDirectories))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        if (string.IsNullOrEmpty(executable))
        {
            throw new FileNotFoundException("Kodimans.App.exe wurde in keinem Build-Verzeichnis gefunden; bitte zuerst bauen.");
        }

        return executable;
    }

    /// <summary>
    /// Beendet Kodi, stellt die Einstellungen bytegenau wieder her, sammelt die Journalcodes der
    /// Anwendung und schreibt den Bericht.
    /// </summary>
    private static async Task CleanupAsync(Process? kodi, string backup, string gui, string hashBefore,
        UiReport report, DateTime journalSince, string workDirectory, bool success)
    {
        await LiveKodiEnvironment.StopKodiAsync(kodi);
        File.Copy(backup, gui, overwrite: true);
        var hashAfter = LiveKodiEnvironment.Hash(gui);
        report.Add($"guisettings.xml wiederhergestellt: {(hashBefore == hashAfter ? "bytegenau" : "abweichend")}.");
        var codes = ReadJournalCodesSince(journalSince);
        report.Add("Journalcodes der Anwendung: " + (codes.Count == 0 ? "keine" : string.Join(", ", codes)) + ".");
        if (!codes.Contains("ApplicationStarted", StringComparer.Ordinal))
        {
            report.Add("Hinweis: Der Programmeintrag ApplicationStarted fehlt; es wurde keine Anwendung dieses Laufs beobachtet.");
        }

        var path = Path.Combine(workDirectory, "acceptance.txt");
        report.Write(path);
        Console.WriteLine("Bericht: " + path);
        Console.WriteLine(success
            ? $"Interaktiver Live-Nachweis erfolgreich abgeschlossen ({report.EventProven} Knopfdrücke über Ereignis, {report.TextProven} über Textabgleich)."
            : "Interaktiver Live-Nachweis nicht bestanden.");
    }

    /// <summary>
    /// Liest die Journalcodes der Anwendung seit dem Start des Laufs. Gelesen wird ausschließlich das
    /// eigene Protokollverzeichnis im Benutzerprofil; es enthält nur Zeitstempel, Schweregrad und Code.
    /// </summary>
    private static List<string> ReadJournalCodesSince(DateTime since)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kodimans Kodi Tool", "logs");
        if (!Directory.Exists(directory)) return [];
        var codes = new List<string>();
        var utcSince = since.ToUniversalTime();
        foreach (var file in Directory.GetFiles(directory, "diagnostics*.log"))
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(file);
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var line in lines)
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3) continue;
                if (!DateTime.TryParse(parts[0], CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var stamp)) continue;
                if (stamp < utcSince) continue;
                if (!codes.Contains(parts[2], StringComparer.Ordinal)) codes.Add(parts[2]);
            }
        }

        return codes;
    }

    /// <summary>
    /// Sammelt die Beobachtungen des Laufs. Je Knopfdruck wird festgehalten, ob die Rückmeldung über
    /// ein Ereignis oder nur über den Text belegt ist, damit der Bericht nichts vortäuscht.
    /// </summary>
    private sealed class UiReport
    {
        public List<string> Lines { get; } = [];

        /// <summary>Knopfdrücke, deren Rückmeldung über ein <c>LiveRegionChanged</c>-Ereignis ankam.</summary>
        public int EventProven { get; set; }

        /// <summary>Knopfdrücke, deren Rückmeldung nur über den abgefragten Text belegt ist.</summary>
        public int TextProven { get; set; }

        public void Add(string line)
        {
            Lines.Add(line);
            Console.WriteLine(line);
        }

        public void Write(string path)
        {
            var content = new StringBuilder();
            foreach (var line in Lines) content.AppendLine(line);
            content.AppendLine($"Belegt über LiveRegionChanged-Ereignis: {EventProven} Knopfdrücke");
            content.AppendLine($"Belegt über Textabgleich ohne Ereignis: {TextProven} Knopfdrücke");
            File.WriteAllText(path, content.ToString(), new UTF8Encoding(false));
        }
    }

    /// <summary>
    /// Bedient die laufende Anwendung über UI Automation. Alle Schritte laufen auf dem STA-Thread des
    /// Aufrufers; jede Rückmeldung wird über das <c>LiveRegionChanged</c>-Ereignis des Statusfelds
    /// belegt. Kommt kein Ereignis an, wird der feste Anzeigetext nach einer Beruhigungszeit
    /// verglichen und das im Bericht ausdrücklich vermerkt.
    /// </summary>
    private sealed class UiDriver
    {
        private readonly string applicationPath;
        private readonly LiveKodiRpc rpc;
        private readonly string picture;
        private readonly UiReport report;
        private readonly List<string> statusEvents = [];

        private Process? application;
        private AutomationElement? window;
        private AutomationElement? sessionStatus;
        private AutomationElement? liveStatus;
        private AutomationElement? liveUp;
        private AutomationEventHandler? handler;

        public UiDriver(string applicationPath, LiveKodiRpc rpc, string picture, UiReport report)
        {
            this.applicationPath = applicationPath;
            this.rpc = rpc;
            this.picture = picture;
            this.report = report;
        }

        public void Drive()
        {
            application = Process.Start(new ProcessStartInfo(applicationPath)
            {
                WorkingDirectory = Path.GetDirectoryName(applicationPath)!,
                UseShellExecute = false,
            }) ?? throw new InvalidOperationException("Die Anwendung konnte nicht gestartet werden.");
            try
            {
                window = WaitForMainWindow(application, TimeSpan.FromSeconds(60));
                // Das Abonnement entsteht vor der ersten Bedienung, damit jede Rückmeldung ankommt.
                handler = OnLiveRegionChanged;
                Automation.AddAutomationEventHandler(
                    AutomationElementIdentifiers.LiveRegionChangedEvent, window, TreeScope.Subtree, handler);
                report.Add("Hauptfenster gefunden: " + window.Current.Name);
                Maximize(window);

                ConnectToKodi();
                ExerciseControls();
                ReconnectSession();
                DisconnectSession();
                CloseApplication();
            }
            finally
            {
                if (handler is not null && window is not null)
                {
                    try
                    {
                        Automation.RemoveAutomationEventHandler(
                            AutomationElementIdentifiers.LiveRegionChangedEvent, window, handler);
                    }
                    catch (ElementNotAvailableException)
                    {
                        // Das Fenster ist bereits geschlossen; das Abonnement endet mit dem Prozess.
                    }
                }

                if (application is not null)
                {
                    try
                    {
                        if (!application.HasExited) application.Kill();
                    }
                    catch (InvalidOperationException)
                    {
                        // Bereits beendet.
                    }

                    application.Dispose();
                }
            }
        }

        /// <summary>
        /// Verbindet über die Oberfläche: Netzwerkseite öffnen, HTTP-Adresse eingeben, abgeleitete
        /// WebSocket-Adresse prüfen, Sitzung ausdrücklich verbinden und auf die Freigabe der
        /// Live-Steuerung warten.
        /// </summary>
        private void ConnectToKodi()
        {
            Invoke(FindButton(window!, "Kodi-Verbindung", TimeSpan.FromSeconds(20)), "Kodi-Verbindung");
            var http = FindEdit(window!, "Kodi HTTP-Adresse", TimeSpan.FromSeconds(20));
            SetValue(http, KodiHttpAddress, "Kodi HTTP-Adresse");
            if (ReadValue(http) != KodiHttpAddress)
            {
                throw new InvalidOperationException($"Die HTTP-Adresse ließ sich nicht setzen (Feld zeigt „{ReadValue(http)}“).");
            }

            Invoke(FindButton(window!, "WebSocket-Adresse aus HTTP-Adresse ableiten", TimeSpan.FromSeconds(10)), "Adresse ableiten");
            var socket = FindEdit(window!, "Kodi WebSocket-Adresse", TimeSpan.FromSeconds(10));
            WaitUntil(() => ReadValue(socket) == ExpectedSessionAddress, TimeSpan.FromSeconds(15),
                $"Die abgeleitete WebSocket-Adresse blieb „{ReadValue(socket)}“.");
            report.Add("Abgeleitete WebSocket-Adresse: " + ReadValue(socket));

            sessionStatus = FindByAutomationId(window!, SessionStatusId, TimeSpan.FromSeconds(10));
            liveStatus = FindByAutomationId(window!, LiveStatusId, TimeSpan.FromSeconds(10));

            Invoke(FindButton(window!, "WebSocket-Sitzung verbinden", TimeSpan.FromSeconds(10)), "Sitzung verbinden");
            WaitUntil(() => ReadStatus(liveStatus!) == ReadyText, TimeSpan.FromSeconds(60),
                "Die Live-Steuerung wurde nicht bereit: " + CurrentStatus());
            liveUp = FindButton(window!, "Live-Steuerung: Hoch", TimeSpan.FromSeconds(10));
            WaitUntil(() => IsEnabled(liveUp), TimeSpan.FromSeconds(20), "Der Knopf „Hoch“ blieb gesperrt.");
            report.Add("Sitzungsstatus: " + ReadStatus(sessionStatus!));
            report.Add("Live-Steuerung: " + ReadStatus(liveStatus!));
        }

        /// <summary>
        /// Löst jeden Live-Knopf genau einmal über die Oberfläche aus und prüft je Knopf die erwartete
        /// Rückmeldung (M7-4/M7-6). Wiedergabe- und Lautstärkewirkung werden anschließend über
        /// JSON-RPC gegengeprüft, damit die Prüfung nicht von der Anwendung selbst abhängt.
        /// </summary>
        private void ExerciseControls()
        {
            string[] navigation =
            [
                "Live-Steuerung: Hoch",
                "Live-Steuerung: Runter",
                "Live-Steuerung: Links",
                "Live-Steuerung: Rechts",
                "Live-Steuerung: OK",
                "Live-Steuerung: Zurück",
                "Live-Steuerung: Kontextmenü",
                "Live-Steuerung: Home",
            ];
            foreach (var name in navigation) ClickAndExpect(name, ConfirmedText);

            // Die Wiedergabequelle ist ein Bild: Wiedergabe/Pause lassen sich umschalten, Stoppen
            // beendet den Player. Jeder Klick muss genau eine Bestätigung melden. Die Quelle wird
            // unmittelbar davor über die Testvorbereitung geöffnet und bei Bedarf erneuert, weil der
            // Bild-Player nach kurzer Zeit von selbst endet; die Anwendung selbst sieht nur genau
            // einen aktiven Player.
            EnsurePlayer("vor „Wiedergabe oder Pause“");
            ClickAndExpect("Live-Steuerung: Wiedergabe oder Pause", ConfirmedText);
            var paused = PlaybackSpeed();
            EnsurePlayer("vor dem Weiterlaufen");
            ClickAndExpect("Live-Steuerung: Wiedergabe oder Pause", ConfirmedText);
            var resumed = PlaybackSpeed();
            if (paused == 0 && resumed == 1)
            {
                report.Add("Wirkung belegt: Nach dem ersten Klick meldete die Testinstallation die Geschwindigkeit 0 (pausiert), nach dem zweiten 1 (läuft).");
            }
            else
            {
                report.Add($"Grenze: Der Bild-Player der Testvorbereitung meldete die Geschwindigkeit {paused?.ToString(CultureInfo.InvariantCulture) ?? "keine"} bzw. {resumed?.ToString(CultureInfo.InvariantCulture) ?? "keine"}; "
                    + "damit ist kein Pause-/Weiterlauf-Schluss möglich, und ein pausierbarer Player steht im Testbestand nicht bereit. "
                    + "Belegt sind die festen Anzeigetexte beider Klicks und die Wirkung des Stopps.");
            }

            EnsurePlayer("vor „Wiedergabe stoppen“");
            ClickAndExpect("Live-Steuerung: Wiedergabe stoppen", ConfirmedText);
            var remaining = Sync(() => rpc.ActivePlayerCountAsync());
            if (remaining != 0)
            {
                throw new InvalidOperationException(
                    $"Nach dem Stopp über die Oberfläche meldet die Testinstallation weiterhin {remaining} aktive Player.");
            }

            report.Add("Wirkung belegt: Nach dem Stopp über die Oberfläche meldet die Testinstallation keinen aktiven Player mehr.");

            ClickAndExpect("Live-Steuerung: aktive Player abfragen", AnsweredText);
            ClickAndExpect("Live-Steuerung: Lautstärke abfragen", AnsweredText, NoAnswerText);

            var target = FindEdit(window!, "Zielwert der Lautstärke", TimeSpan.FromSeconds(10));
            SetValue(target, "37", "Zielwert der Lautstärke");
            ClickAndExpect("Live-Steuerung: Lautstärke auf Zielwert setzen", ConfirmedText);
            CheckVolume("nach dem Setzen auf 37 über die Oberfläche", volume => volume == 37, "37");

            ClickAndExpect("Live-Steuerung: Lautstärke erhöhen", ConfirmedText);
            var louder = Sync(() => rpc.VolumeAsync());
            if (louder <= 37)
            {
                throw new InvalidOperationException(
                    $"Nach „Lauter“ meldet die Testinstallation die Lautstärke {louder} statt eines höheren Werts.");
            }

            report.Add($"Wirkung belegt: Nach „Lauter“ meldet die Testinstallation die Lautstärke {louder}.");
            ClickAndExpect("Live-Steuerung: Lautstärke verringern", ConfirmedText);
            var lower = Sync(() => rpc.VolumeAsync());
            if (lower >= louder)
            {
                throw new InvalidOperationException(
                    $"Nach „Leiser“ meldet die Testinstallation die Lautstärke {lower} statt eines niedrigeren Werts als {louder}.");
            }

            report.Add($"Wirkung belegt: Nach „Leiser“ meldet die Testinstallation die Lautstärke {lower}.");
            // Ungültige Eingabe: genau eine Rückmeldung, keine Anfrage, keine Lautstärkeänderung.
            SetValue(target, "101", "Zielwert der Lautstärke");
            ClickAndExpect("Live-Steuerung: Lautstärke auf Zielwert setzen", InvalidVolumeText);
            CheckVolume("Nach der ohne Anfrage abgewiesenen Eingabe 101", volume => volume == lower, lower.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Wiederaufbau über die Oberfläche: Sitzung trennen und erneut verbinden. Dieselbe Instanz
        /// wird vor und nach dem Wiederaufbau über feste JSON-RPC-Abfragen gekennzeichnet; danach
        /// muss derselbe Knopf wieder eine Wirkung melden (M7-5/M7-8). Eine kryptografische
        /// Gerätekennung bietet JSON-RPC nicht, deshalb wird die Antwort der Instanz verglichen.
        /// </summary>
        private void ReconnectSession()
        {
            var addressBefore = ReadValue(FindEdit(window!, "Kodi HTTP-Adresse", TimeSpan.FromSeconds(10)));
            var identityBefore = Sync(() => rpc.IdentityAsync());
            ClickAndExpect("WebSocket-Sitzung trennen", LockedText);
            WaitUntil(() => !IsEnabled(liveUp!), TimeSpan.FromSeconds(20),
                "Die Live-Steuerung blieb für den Wiederaufbau freigegeben.");

            Invoke(FindButton(window!, "WebSocket-Sitzung verbinden", TimeSpan.FromSeconds(10)), "Sitzung erneut verbinden");
            WaitUntil(() => ReadStatus(liveStatus!) == ReadyText, TimeSpan.FromSeconds(60),
                "Die Live-Steuerung wurde nach dem Wiederaufbau nicht bereit: " + CurrentStatus());
            WaitUntil(() => IsEnabled(liveUp!), TimeSpan.FromSeconds(20),
                "Der Knopf „Hoch“ blieb nach dem Wiederaufbau gesperrt.");

            var addressAfter = ReadValue(FindEdit(window!, "Kodi HTTP-Adresse", TimeSpan.FromSeconds(10)));
            var identityAfter = Sync(() => rpc.IdentityAsync());
            if (addressAfter != addressBefore || identityAfter != identityBefore)
            {
                throw new InvalidOperationException(
                    $"Der Wiederaufbau erreichte nicht dieselbe Geräteidentität ({addressBefore} → {addressAfter}).");
            }

            report.Add($"Wiederaufbau über die Oberfläche: Adresse unverändert „{addressAfter}“, Instanzantwort vor und nach dem Wiederaufbau identisch.");
            report.Add("Belegte Geräteidentität nach dem Wiederaufbau: " + identityAfter);
            ClickAndExpect("Live-Steuerung: Hoch", ConfirmedText);
            report.Add("Wiederaufbau über die Oberfläche: derselbe Knopf „Hoch“ meldete danach erneut „Aktion bestätigt.“");
        }

        /// <summary>
        /// Trennt die Sitzung über die Oberfläche und prüft, dass die Steuerung danach gesperrt ist
        /// (M7-5): Der Status meldet den festen Sperrtext, und die Knöpfe sind nicht mehr bedienbar.
        /// </summary>
        private void DisconnectSession()
        {
            ClickAndExpect("WebSocket-Sitzung trennen", LockedText);
            WaitUntil(() => !IsEnabled(liveUp!), TimeSpan.FromSeconds(20),
                "Der Knopf „Hoch“ blieb nach dem Sitzungsende freigegeben.");
            var sessionText = ReadStatus(sessionStatus!);
            if (!sessionText.Contains("getrennt", StringComparison.Ordinal) ||
                sessionText.StartsWith("Sitzung wird getrennt", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Unerwarteter Sitzungsstatus nach dem Trennen: " + sessionText);
            }

            report.Add("Sitzungsstatus nach dem Trennen: " + sessionText);
            report.Add("Nach dem Sitzungsende gesperrt: " + CurrentStatus());
            report.Add("Grenze dieses Laufs: Verglichen wird die Antwort derselben Instanz am selben Endpunkt; "
                + "eine kryptografische Gerätekennung oder ein Zertifikatsnachweis wird von der Anwendung nicht geprüft.");
        }

        /// <summary>Schließt das Hauptfenster und wartet auf das reguläre Ende des Prozesses.</summary>
        private void CloseApplication()
        {
            CloseWindow(window!);
            WaitUntil(() => application!.HasExited, TimeSpan.FromSeconds(30),
                "Die Anwendung wurde nach dem Schließen nicht beendet.");
            report.Add($"Anwendung regulär beendet (ExitCode {application!.ExitCode}).");
        }

        /// <summary>
        /// Löst genau einen Knopf aus und wartet auf eine erlaubte Rückmeldung. Belegt wird sie über
        /// das <c>LiveRegionChanged</c>-Ereignis des Statusfelds; kommt keines an, wird der feste
        /// Anzeigetext nach einer Beruhigungszeit verglichen und das im Bericht vermerkt.
        /// </summary>
        private void ClickAndExpect(string buttonName, params string[] allowed)
        {
            var button = FindButton(window!, buttonName, TimeSpan.FromSeconds(15));
            WaitUntil(() => IsEnabled(button), TimeSpan.FromSeconds(20),
                $"{buttonName}: Der Knopf blieb gesperrt (Status: {CurrentStatus()}).");
            var from = EventCount();
            Invoke(button, buttonName);

            var observed = string.Empty;
            var byEvent = false;
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < TimeSpan.FromSeconds(30))
            {
                var hit = Snapshot(from).FirstOrDefault(text => Array.Exists(allowed, expected => expected == text));
                if (hit is not null)
                {
                    observed = hit;
                    byEvent = true;
                    break;
                }

                Pump(TimeSpan.FromMilliseconds(50));
            }

            if (!byEvent)
            {
                WaitUntil(() => Array.Exists(allowed, expected => ReadStatus(liveStatus!) == expected),
                    TimeSpan.FromSeconds(10),
                    $"{buttonName}: Die erwartete Rückmeldung „{string.Join("“ oder „", allowed)}“ blieb aus (Status: {CurrentStatus()}).");
                observed = ReadStatus(liveStatus!);
                report.TextProven++;
                report.Add($"{buttonName}: „{observed}“ — kein Ereignis empfangen, über Textabgleich belegt.");
                return;
            }

            var busy = Snapshot(from).Any(text => text.StartsWith(BusyPrefix, StringComparison.Ordinal));
            report.EventProven++;
            report.Add($"{buttonName}: „{observed}“ — über LiveRegionChanged belegt"
                + (busy ? $", Zwischenschritt „{BusyPrefix} …“ beobachtet." : " ohne Zwischenschritt."));
            WaitUntil(() => ReadStatus(liveStatus!) == observed, TimeSpan.FromSeconds(5),
                $"{buttonName}: Das Statusfeld zeigt „{CurrentStatus()}“ statt „{observed}“.");
        }

        private static AutomationElement FindButton(AutomationElement root, string name, TimeSpan timeout) =>
            WaitFor(root, timeout, $"Der Knopf „{name}“", new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, name)));

        private static AutomationElement FindEdit(AutomationElement root, string name, TimeSpan timeout) =>
            WaitFor(root, timeout, $"Das Eingabefeld „{name}“", new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                new PropertyCondition(AutomationElement.NameProperty, name)));

        /// <summary>
        /// Sucht ein Element über seine Kennung. Zuerst in der Steuerelementansicht, dann in der
        /// Rohansicht: Textblöcke sind dort je nach Ansicht nicht immer enthalten.
        /// </summary>
        private static AutomationElement FindByAutomationId(AutomationElement root, string id, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < timeout)
            {
                var found = root.FindFirst(TreeScope.Subtree,
                                new PropertyCondition(AutomationElement.AutomationIdProperty, id))
                            ?? FindInRawView(root, id);
                if (found is not null) return found;
                Pump(TimeSpan.FromMilliseconds(100));
            }

            throw new TimeoutException($"Das Element mit der Kennung „{id}“ wurde nicht gefunden.");
        }

        private static AutomationElement WaitFor(AutomationElement root, TimeSpan timeout, string description, Condition condition)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < timeout)
            {
                var found = root.FindFirst(TreeScope.Subtree, condition);
                if (found is not null) return found;
                Pump(TimeSpan.FromMilliseconds(100));
            }

            throw new TimeoutException($"{description} wurde nicht gefunden.");
        }

        /// <summary>
        /// Durchsucht die Rohansicht von oben nach unten nach einer Kennung. Die Knotenzahl ist begrenzt,
        /// damit ein sich ändernder Baum die Suche nicht endlos werden lässt.
        /// </summary>
        private static AutomationElement? FindInRawView(AutomationElement root, string id)
        {
            var walker = TreeWalker.RawViewWalker;
            var pending = new Stack<AutomationElement>();
            pending.Push(root);
            var visited = 0;
            while (pending.Count > 0 && visited++ < 20000)
            {
                var current = pending.Pop();
                try
                {
                    if (current.Current.AutomationId == id) return current;
                }
                catch (ElementNotAvailableException)
                {
                    continue;
                }

                AutomationElement? child;
                try
                {
                    child = walker.GetFirstChild(current);
                }
                catch (ElementNotAvailableException)
                {
                    continue;
                }

                while (child is not null)
                {
                    pending.Push(child);
                    try
                    {
                        child = walker.GetNextSibling(child);
                    }
                    catch (ElementNotAvailableException)
                    {
                        child = null;
                    }
                }
            }

            return null;
        }

        private static void Invoke(AutomationElement element, string label)
        {
            if (element.GetCurrentPattern(InvokePattern.Pattern) is not InvokePattern pattern)
            {
                throw new InvalidOperationException($"„{label}“ unterstützt kein Auslöse-Muster.");
            }

            pattern.Invoke();
        }

        private static void SetValue(AutomationElement element, string value, string label)
        {
            if (element.GetCurrentPattern(ValuePattern.Pattern) is not ValuePattern pattern)
            {
                throw new InvalidOperationException($"Das Feld „{label}“ unterstützt kein Wert-Muster.");
            }

            pattern.SetValue(value);
        }

        private static string ReadValue(AutomationElement element)
        {
            try
            {
                return element.GetCurrentPattern(ValuePattern.Pattern) is ValuePattern pattern
                    ? pattern.Current.Value
                    : string.Empty;
            }
            catch (ElementNotAvailableException)
            {
                return string.Empty;
            }
        }

        private static string ReadStatus(AutomationElement element)
        {
            try
            {
                return element.Current.Name;
            }
            catch (ElementNotAvailableException)
            {
                return string.Empty;
            }
        }

        private static bool IsEnabled(AutomationElement element)
        {
            try
            {
                return element.Current.IsEnabled;
            }
            catch (ElementNotAvailableException)
            {
                return false;
            }
        }

        private string CurrentStatus() => liveStatus is null ? "unbekannt" : ReadStatus(liveStatus);

        private static void Maximize(AutomationElement element)
        {
            try
            {
                if (element.GetCurrentPattern(WindowPattern.Pattern) is WindowPattern windowPattern)
                {
                    windowPattern.SetWindowVisualState(WindowVisualState.Maximized);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or ElementNotAvailableException)
            {
                // Ohne Fenstermuster bleibt die Größe unverändert; die Bedienung über Muster braucht sie nicht.
            }
        }

        private static void CloseWindow(AutomationElement element)
        {
            if (element.GetCurrentPattern(WindowPattern.Pattern) is not WindowPattern windowPattern)
            {
                throw new InvalidOperationException("Das Hauptfenster unterstützt kein Fenstermuster und lässt sich so nicht schließen.");
            }

            windowPattern.Close();
        }

        /// <summary>Wartet auf eine Bedingung und lässt dabei die Nachrichtenschleife arbeiten.</summary>
        private static void WaitUntil(Func<bool> condition, TimeSpan timeout, string message)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed >= timeout) throw new TimeoutException(message);
                Pump(TimeSpan.FromMilliseconds(50));
            }
        }

        /// <summary>
        /// Lässt die Nachrichtenschleife dieses Threads arbeiten: UIA-Ereignisse eines Clients werden
        /// über sie zugestellt; ohne sie bliebe der Ereignisempfang aus.
        /// </summary>
        private static void Pump(TimeSpan duration)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = duration };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        /// <summary>
        /// Wartet auf einen JSON-RPC-Aufruf der Gegenprobe. Der Aufruf läuft auf dem Threadpool, weil
        /// dieser Thread die Nachrichtenschleife führt; ein Warten auf eine Fortsetzung im selben
        /// Kontext würde sich selbst blockieren.
        /// </summary>
        private static T Sync<T>(Func<Task<T>> work) => Task.Run(work).GetAwaiter().GetResult();

        /// <summary>
        /// Öffnet die Wiedergabequelle der Testvorbereitung, wenn kein Player aktiv ist, und wartet,
        /// bis genau ein Player erreichbar ist. Der Bild-Player endet nach kurzer Zeit von selbst;
        /// deshalb wird er unmittelbar vor jedem Wiedergabeschritt aufgefrischt.
        /// </summary>
        private void EnsurePlayer(string label)
        {
            if (Sync(() => rpc.ActivePlayerCountAsync()) == 1) return;
            Sync(() => rpc.CallAsync("Player.Open", new { item = new { file = picture } }));
            WaitUntil(() => Sync(() => rpc.ActivePlayerCountAsync()) > 0, TimeSpan.FromSeconds(20),
                $"{label}: Die Wiedergabequelle der Testvorbereitung ließ sich nicht öffnen.");
            report.Add($"{label}: Wiedergabequelle der Testvorbereitung neu geöffnet; die Anwendung sieht genau einen aktiven Player.");
        }

        /// <summary>
        /// Liest die Wiedergabegeschwindigkeit des einzigen aktiven Players über JSON-RPC für die
        /// Gegenprobe (0 = pausiert, 1 = läuft). Liefert <c>null</c>, wenn kein Player aktiv ist oder
        /// die Eigenschaft nicht abfragbar ist; das wird im Bericht als Grenze vermerkt.
        /// </summary>
        private int? PlaybackSpeed() => Sync(() => rpc.PlaybackSpeedAsync());

        private void CheckVolume(string label, Func<int, bool> acceptable, string expected)
        {
            var observed = Sync(() => rpc.VolumeAsync());
            if (!acceptable(observed))
            {
                throw new InvalidOperationException(
                    $"Die Testinstallation meldet {label} die Lautstärke {observed} statt {expected}.");
            }

            report.Add($"Wirkung belegt: {label} meldet die Testinstallation die Lautstärke {observed}.");
        }

        private int EventCount()
        {
            lock (statusEvents) return statusEvents.Count;
        }

        private List<string> Snapshot(int from)
        {
            lock (statusEvents) return statusEvents.Skip(from).ToList();
        }

        /// <summary>
        /// Nimmt die Rückmeldungen des Statusfelds entgegen. Gefiltert wird über die Kennung; kommt ein
        /// Ereignis ohne Kennung an, entscheidet der bekannte feste Text.
        /// </summary>
        private void OnLiveRegionChanged(object sender, AutomationEventArgs e)
        {
            if (sender is not AutomationElement element) return;
            string id;
            string text;
            try
            {
                id = element.Current.AutomationId;
                text = element.Current.Name;
            }
            catch (ElementNotAvailableException)
            {
                return;
            }

            if (id.Length > 0 ? id != LiveStatusId : !IsLiveControlText(text)) return;
            lock (statusEvents) statusEvents.Add(text);
        }

        private static bool IsLiveControlText(string text) =>
            text == ReadyText || text == LockedText || text == ConfirmedText || text == AnsweredText ||
            text == NoAnswerText || text == InvalidVolumeText || text.StartsWith(BusyPrefix, StringComparison.Ordinal);

        /// <summary>
        /// Wartet auf das Hauptfenster des gestarteten Prozesses. Gewartet wird über das Fensterhandle,
        /// damit die Anwendung nicht durch eine Suche über den gesamten Schreibtisch gefunden wird.
        /// </summary>
        private static AutomationElement WaitForMainWindow(Process process, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < timeout)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException($"Die Anwendung wurde vorzeitig beendet (Code {process.ExitCode}).");
                }

                var handle = process.MainWindowHandle;
                if (handle != IntPtr.Zero)
                {
                    try
                    {
                        var element = AutomationElement.FromHandle(handle);
                        if (element is not null) return element;
                    }
                    catch (ElementNotAvailableException)
                    {
                        // Fenster noch im Aufbau.
                    }
                }

                Pump(TimeSpan.FromMilliseconds(200));
            }

            throw new TimeoutException($"Das Hauptfenster erschien nicht innerhalb von {timeout.TotalSeconds:F0} s.");
        }
    }
}
