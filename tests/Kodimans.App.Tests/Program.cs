using System.IO;
using System.Net;
using System.Threading.Channels;

using Kodimans.App;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Health;
using Kodimans.Core.Networking;
using Kodimans.Core.RemoteControl;
using Kodimans.LocalAccess;

// Offline test doubles only; no Kodi or application configuration is read or written.
// Ausnahme ist der ausdrücklich angeforderte Live-Nachweis gegen die portable Testinstallation.
if (args.Contains("--live-reconnect")) return await Kodimans.App.Tests.LiveReconnect.RunAsync(args);
if (args.Contains("--live-auth")) return await Kodimans.App.Tests.LiveAuthentication.RunAsync(args);
if (args.Contains("--live-addons")) return await Kodimans.App.Tests.LiveAddons.RunAsync(args);
if (args.Contains("--live-backup")) return await Kodimans.App.Tests.LiveBackup.RunAsync(args);
if (args.Contains("--live-control")) return await Kodimans.App.Tests.LiveControl.RunAsync(args);
if (args.Contains("--live-ui")) return await Kodimans.App.Tests.LiveUiAcceptance.RunAsync(args);

var tests = new List<(string Name, Func<Task> Run)>();
void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
async Task Until(Func<bool> predicate)
{
    var until = DateTime.UtcNow.AddSeconds(5);
    while (!predicate())
    {
        if (DateTime.UtcNow >= until) throw new TimeoutException("Vorgang wurde nicht rechtzeitig abgeschlossen.");
        await Task.Delay(10);
    }
}
async Task UntilStatus(NetworkViewModel network, string expected)
{
    var until = DateTime.UtcNow.AddSeconds(5);
    while (!network.SessionStatus.Contains(expected))
    {
        if (DateTime.UtcNow >= until) throw new TimeoutException("Statustext blieb: [" + network.SessionStatus + "], erwartet: " + expected);
        await Task.Delay(10);
    }
}
var installation = new KodiInstallation(KodiInstallationKind.Portable, @"C:\synthetic\Kodi", @"C:\synthetic\Kodi\portable_data\userdata", "21.3", null, null, null, Array.Empty<string>(), null);
KodiDetectionResult Success() => new(new[] { installation }, Array.Empty<KodiDetectionIssue>());
DirectorySizeResult Size(long bytes) => new(null, DirectorySizeState.Complete, bytes, 1, 0, Array.Empty<string>());
KodiDirectorySizes Sizes(long bytes) => new(Size(bytes), Size(0), Size(0));
KodiLogDiagnosticsResult Diag(LogObservationState state, int lines, int recognized, int warn, int err, int fatal, int skipped = 0, bool limit = false)
    => new(LogObservationRules.Evaluate(new LogObservation(state, lines, recognized, warn, err, fatal)), 0, skipped, limit);
var detector = new Detector();
var sizes = new SizeAnalyzer();
var profiles = new ProfileAnalyzer();
var configuration = new ConfigurationAnalyzer();
var addons = new AddonAnalyzer();
var sources = new SourcesAnalyzer();
var logs = new LogAnalyzer();
ShellViewModel Fresh() => new(detector, sizes, profiles, configuration, addons, sources, logs);

tests.Add(("Scan protokolliert ausschließlich feste Ereignisse für Erfolg und Fehler", async () =>
{
    var events = new DiagnosticEventLog();
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    detector.Run = (_, _) => Task.FromResult(Success());
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    const string secret = "secret-from-exception-and-path";
    detector.Run = (_, _) => Task.FromException<KodiDetectionResult>(new IOException(secret));
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    var snapshot = events.Snapshot();
    Check(snapshot.Select(x => x.Code).SequenceEqual(new[] { DiagnosticEventCode.LocalScanStarted,
        DiagnosticEventCode.LocalScanCompleted, DiagnosticEventCode.LocalScanStarted, DiagnosticEventCode.LocalScanFailed }),
        "Ereignisfolge falsch");
    Check(snapshot.All(x => !x.ToString().Contains(secret)), "Vertraulicher Fehlertext im Ereignisprotokoll");
    Check(!vm.ScanResults.Contains(secret) && !vm.ScanStatus.Contains(secret), "Vertraulicher Fehlertext in der Oberfläche");
    Check(vm.ScanResults.Contains("Zugriffsrechte") && vm.ScanStatus == "Prüfung fehlgeschlagen.", "Verständliche feste Fehlermeldung fehlt");
}
));
tests.Add(("Scanfehler zeigt auch bei unterschiedlichen Ausnahmen keine Geheimnisse", async () =>
{
    const string secret = "SYNTHETIC_SECRET_USER_PATH";
    var events = new DiagnosticEventLog();
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    foreach (var error in new Exception[] { new UnauthorizedAccessException(secret), new ArgumentException(secret), new InvalidOperationException(secret), new Exception(secret) })
    {
        detector.Run = (_, _) => Task.FromException<KodiDetectionResult>(error);
        vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
        Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains(secret) && !vm.ScanStatus.Contains(secret), "Ausnahmeinhalt wurde angezeigt oder Fehlerstatus fehlt");
        Check(!vm.AnalyzeSizesCommand.CanExecute(null), "Folgeaktion nach Scanfehler aktiv");
    }
    Check(events.Snapshot().Count(x => x.Code == DiagnosticEventCode.LocalScanFailed) == 4 &&
        events.Snapshot().All(x => !x.ToString().Contains(secret)), "Ereignisprotokoll oder Geheimnisschutz falsch");
}
));
tests.Add(("Scanabbruch protokolliert festen Abbruchstatus", async () =>
{
    var events = new DiagnosticEventLog(1);
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    detector.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); return Success(); };
    vm.ScanCommand.Execute(null); await started.Task;
    vm.CancelScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(events.Snapshot().Count == 1 && events.Snapshot()[0].Code == DiagnosticEventCode.LocalScanCancelled,
        "Abbruchereignis oder Kapazitätsgrenze falsch");
}
));

tests.Add(("Mehrfachauswahl übergibt beide Pfade und dedupliziert", async () =>
{
    var vm = Fresh();
    var first = Path.GetFullPath(@"C:\synthetic\select-first");
    var second = Path.GetFullPath(@"C:\synthetic\select-second");
    Check(vm.AddSelectedFolder(first) && vm.AddSelectedFolder(second), "Auswahl nicht übernommen");
    Check(!vm.AddSelectedFolder(first.ToUpperInvariant() + "\\") && vm.SelectedFolders.Count == 2, "Gleicher Pfad mehrfach übernommen");
    string[]? captured = null;
    detector.Run = (paths, _) => { captured = paths?.ToArray(); return Task.FromResult(Success()); };
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(captured is not null && captured.Length == 2 && captured.Contains(first) && captured.Contains(second), "Scan erhielt nicht beide ausgewählten Pfade");
    Check(vm.ScanResults.Contains("21.3") && vm.AnalyzeSizesCommand.CanExecute(null), "Scanergebnis fehlt");
}
));
tests.Add(("Entfernen und Leeren invalidiert alte Scanergebnisse", async () =>
{
    var vm = Fresh();
    var first = Path.GetFullPath(@"C:\synthetic\remove-first");
    var second = Path.GetFullPath(@"C:\synthetic\remove-second");
    vm.AddSelectedFolder(first); vm.AddSelectedFolder(second);
    detector.Run = (_, _) => Task.FromResult(Success());
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.SelectedFolder = first;
    Check(vm.RemoveSelectedFolderCommand.CanExecute(null), "Entfernen nicht verfügbar");
    vm.RemoveSelectedFolderCommand.Execute(null);
    Check(vm.SelectedFolders.Count == 1 && vm.SelectedFolders.Contains(second), "Falscher Pfad entfernt");
    Check(!vm.ScanResults.Contains("21.3") && !vm.AnalyzeSizesCommand.CanExecute(null), "Altes Ergebnis nach Entfernen verfügbar");
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ClearSelectedFoldersCommand.CanExecute(null), "Leeren nicht verfügbar");
    vm.ClearSelectedFoldersCommand.Execute(null);
    Check(vm.SelectedFolders.Count == 0 && !vm.ScanResults.Contains("21.3") && !vm.AnalyzeSizesCommand.CanExecute(null), "Leeren behielt Auswahl oder altes Ergebnis");
}
));
tests.Add(("Laufender Scan sperrt Änderungen der Auswahl", async () =>
{
    var vm = Fresh();
    var first = Path.GetFullPath(@"C:\synthetic\busy-first");
    var second = Path.GetFullPath(@"C:\synthetic\busy-second");
    vm.AddSelectedFolder(first); vm.SelectedFolder = first;
    var pending = new TaskCompletionSource<KodiDetectionResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    detector.Run = (_, _) => pending.Task;
    vm.ScanCommand.Execute(null);
    Check(vm.IsScanning && !vm.AddSelectedFolder(second), "Hinzufügen während Scan nicht gesperrt");
    Check(!vm.RemoveSelectedFolderCommand.CanExecute(null) && !vm.ClearSelectedFoldersCommand.CanExecute(null), "Änderungsbefehle während Scan verfügbar");
    pending.SetResult(Success()); await Until(() => !vm.IsScanning);
    Check(vm.SelectedFolders.Count == 1 && vm.SelectedFolders.Contains(first), "Auswahl während Scan verändert");
}
));
tests.Add(("Scan zeigt injiziertes Ergebnis und aktiviert Folgeaktionen", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh();
    Check(!vm.AnalyzeSizesCommand.CanExecute(null), "Größen vor Scan verfügbar");
    vm.ScanCommand.Execute(null);
    await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("1 Ergebnis"), "Scanstatus falsch");
    Check(vm.ScanResults.Contains("21.3") && vm.ScanResults.Contains(@"C:\synthetic\Kodi"), "Ergebnis fehlt");
    Check(vm.AnalyzeSizesCommand.CanExecute(null) && vm.AnalyzeProfilesCommand.CanExecute(null), "Folgeaktionen fehlen");
}
));
tests.Add(("Explorer-Öffnen prüft bekannte Standardorte automatisch", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh();
    Check(!vm.AnalyzeSizesCommand.CanExecute(null), "Größen vor Auto-Scan verfügbar");
    vm.ShowExplorerCommand.Execute(null);
    await Until(() => !vm.IsScanning && vm.AnalyzeSizesCommand.CanExecute(null));
    Check(vm.ScanResults.Contains("21.3"), "Auto-Scan lieferte kein Ergebnis");
    Check(vm.ScanStatus.Contains("1 Ergebnis"), "Auto-Scan-Status falsch");
}
));
tests.Add(("Explorer-Auto-Scan läuft nur einmal und überschreibt keine Auswahl", async () =>
{
    var calls = 0;
    detector.Run = (_, _) => { calls++; return Task.FromResult(Success()); };
    var vm = Fresh();
    vm.ShowExplorerCommand.Execute(null);
    await Until(() => !vm.IsScanning && calls == 1);
    vm.ShowDashboardCommand.Execute(null);
    vm.ShowExplorerCommand.Execute(null);
    await Task.Delay(50);
    Check(calls == 1, "Auto-Scan lief mehrfach");
}
));
tests.Add(("Programm ohne Profil deaktiviert datenabhängige Aktionen", async () =>
{
    var item = new KodiInstallation(KodiInstallationKind.InstallationOnly, @"C:\synthetic\Kodi", null, "21.3", null, null, null, Array.Empty<string>(), "Profil nicht nachgewiesen");
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Benutzerdaten: nicht nachgewiesen"), "Profilstatus fehlt");
    Check(!vm.AnalyzeSizesCommand.CanExecute(null) && !vm.AnalyzeProfilesCommand.CanExecute(null) && !vm.AnalyzeConfigurationCommand.CanExecute(null) && !vm.AnalyzeAddonsCommand.CanExecute(null), "Aktion ohne Datenpfad verfügbar");
}
));
tests.Add(("Unterprofil bietet keine Hauptprofilübersicht", async () =>
{
    var item = new KodiInstallation(KodiInstallationKind.SubProfile, null, @"C:\synthetic\userdata\profiles\Family", null, null, null, null, Array.Empty<string>(), "Registrierung ungeprüft");
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Unterprofil") && !vm.AnalyzeProfilesCommand.CanExecute(null), "Unterprofil oder Profilübersicht falsch behandelt");
    Check(vm.AnalyzeConfigurationCommand.CanExecute(null) && vm.AnalyzeSizesCommand.CanExecute(null), "Lokale Unterprofilaktionen fehlen");
}
));
tests.Add(("Fähigkeiten unterscheiden Metadaten von ungeprüftem Zugriff", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Versionsmetadaten: nachgewiesen") && vm.ScanResults.Contains("Lokaler Profilzugriff: nicht geprüft"), "Lokale Nachweise falsch dargestellt");
    Check(vm.ScanResults.Contains("JSON-RPC: nicht geprüft") && vm.ScanResults.Contains("Sicherung durch diese App: nicht verfügbar"), "Ungeprüfte Funktionen oder Entwicklungsstand falsch dargestellt");
}
));
tests.Add(("Gemeinsame Profile werden bei Folgeanalyse nur einmal gelesen", async () =>
{
    var other = installation with { InstallationDirectory = @"C:\synthetic\other" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { installation, other }, Array.Empty<KodiDetectionIssue>()));
    var calls = 0; sizes.Run = (_, _) => { calls++; return Task.FromResult(Sizes(42)); };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains(@"C:\synthetic\other") && vm.ScanResults.Contains(@"C:\synthetic\Kodi"), "Programme nicht getrennt dargestellt");
    vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(calls == 1 && vm.ScanResults.Contains("Gleiche Verzeichnisse bereits einmal geprüft"), "Gemeinsames Profil mehrfach analysiert");
}
));
tests.Add(("Erneute Größenanalyse ersetzt alte Werte", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    long value = 117; sizes.Run = (_, _) => Task.FromResult(Sizes(value));
    vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("117 Bytes"), "Erster Messwert fehlt");
    value = 239; vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("239 Bytes") && !vm.ScanResults.Contains("117 Bytes"), "Alte Messwerte blieben sichtbar");
}
));
tests.Add(("Analyse-Ergebnis steht sichtbar vor der unveränderten Prüfbasis", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    sizes.Run = (_, _) => Task.FromResult(Sizes(321));
    vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    var resultIndex = vm.ScanResults.IndexOf("321 Bytes", StringComparison.Ordinal);
    var baseIndex = vm.ScanResults.IndexOf("Fähigkeiten dieses Eintrags (Momentaufnahme):", StringComparison.Ordinal);
    Check(resultIndex >= 0 && baseIndex > resultIndex, "Analyse-Ergebnis steht nicht vor der Prüfbasis");
}
));
tests.Add(("Scanfehler entfernt vorherige Ergebnisse", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success()); var vm = Fresh();
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    detector.Run = (_, _) => Task.FromException<KodiDetectionResult>(new IOException("synthetischer Fehler"));
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen"), "Fehlerstatus fehlt");
    Check(!vm.AnalyzeSizesCommand.CanExecute(null) && !vm.ScanResults.Contains("21.3"), "Veraltete Installation blieb verfügbar");
}
));
tests.Add(("Abbruch eines laufenden Scans übernimmt kein Ergebnis", async () =>
{
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    detector.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); return Success(); };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null), "Abbruch während Scan nicht verfügbar");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.AnalyzeSizesCommand.CanExecute(null), "Abbruchstatus oder Zustand falsch");
}
));
tests.Add(("Profilanalyse gibt nur übergebene Profilwerte aus", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    profiles.Run = (_, _) => Task.FromResult(new KodiProfileAnalysis(KodiProfileAnalysisState.Available, new[] { new KodiProfileInfo(3, "Testprofil") }, "Synthetisch"));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeProfilesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("3: Testprofil") && vm.ScanResults.Contains("verfügbar"), "Profil fehlt");
}
));
tests.Add(("Speicherbeobachtung zeigt Grenzen und unbekannte Werte ohne Gesundheitsurteil", async () =>
{
    var low = installation with { FreeSpaceBytes = 0 };
    var unknown = installation with { InstallationDirectory = @"C:\synthetic\other", UserDataDirectory = @"C:\synthetic\other\userdata", FreeSpaceBytes = null };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { low, unknown }, Array.Empty<KodiDetectionIssue>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("unter 1 GiB verfügbar") && vm.ScanResults.Contains("Schwellen 1 und 5 GiB") &&
        vm.ScanResults.Contains("nicht ausgewertet") && vm.ScanResults.Contains("kein Gesundheitsurteil"), "Speichergrenzen oder unbekannter Status fehlen");
}
));
tests.Add(("XML-Beobachtung übernimmt nur feste Dateinamen und Status", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] {
        new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Invalid, "SYNTHETIC_SECRET"),
        new KodiXmlSyntaxResult("SYNTHETIC_SECRET.xml", KodiXmlSyntaxState.Valid, "SYNTHETIC_SECRET"),
        new KodiXmlSyntaxResult("profiles.xml", KodiXmlSyntaxState.Missing, "SYNTHETIC_SECRET") });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("sources.xml: XML ungültig") && vm.ScanResults.Contains("profiles.xml: nicht vorhanden") &&
        vm.ScanResults.Contains("nicht eindeutig zugeordnet") && !vm.ScanResults.Contains("SYNTHETIC_SECRET"), "XML-Status oder Geheimnisschutz falsch");
}
));
tests.Add(("XML-Prüfung zeigt Einzelstatus und ersetzt alte Ergebnisse", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Invalid, "XML ungültig") });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("sources.xml") && vm.ScanResults.Contains("XML ungültig"), "Einzelstatus fehlt");
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Valid, "Syntax gültig") });
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Syntax gültig") && !vm.ScanResults.Contains("XML ungültig"), "Alte Prüfung blieb sichtbar");
}
));
tests.Add(("Add-on-Inventar zeigt begrenzte Metadaten", async () =>
{
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Complete,
        new[] { new KodiAddonInfo("plugin.video.example", "1.0", Array.Empty<KodiAddonDependency>(), "Beispiel-Add-on") }, 0, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("plugin.video.example") && vm.ScanResults.Contains("1.0") && vm.ScanResults.Contains("Beispiel-Add-on"), "Inventar oder Anzeigename fehlt");
}
));
tests.Add(("Add-on-Graph zeigt Inventarlücken und Zyklen mit Einschränkung", async () =>
{
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Partial,
        new[] {
            new KodiAddonInfo("a", "1.0", new[] { new KodiAddonDependency("b", "1.0", false), new KodiAddonDependency("xbmc.python", "3.0", false), new KodiAddonDependency("c", null, true) }),
            new KodiAddonInfo("b", "1.0", new[] { new KodiAddonDependency("a", null, true) })
        }, 1, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("xbmc.python: erforderlich, nicht im Benutzerinventar") &&
          vm.ScanResults.Contains("c: optional, nicht im Benutzerinventar"), "Inventarlücken oder Option fehlt");
    Check(vm.ScanResults.Contains("Zyklische Gruppe: a, b") && vm.ScanResults.Contains("Inventar unvollständig") &&
          vm.ScanResults.Contains("Kodi-System-Add-ons können vorhanden sein"), "Zyklus oder Einschränkung fehlt");
    Check(vm.ScanResults.Contains("Beobachtung im Benutzerinventar (teilweise): 1 erforderliche und 1 optionale") &&
          vm.ScanResults.Contains("kein Gesundheitsurteil"), "Typisierte Graphbeobachtung oder Einschränkung fehlt");
}
));
tests.Add(("Mindestversionen nur bei eindeutiger ID und ohne Kompatibilitätsbehauptung", async () =>
{
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Partial,
        new[] {
            new KodiAddonInfo("a", "1.0", new[] {
                new KodiAddonDependency("b", "1.0.0", false),
                new KodiAddonDependency("c", "2.0", true),
                new KodiAddonDependency("d", "1.0 beta", false),
                new KodiAddonDependency("e", "1.0", false),
                new KodiAddonDependency("absent", "1.0", false) }),
            new KodiAddonInfo("b", "1.0", Array.Empty<KodiAddonDependency>()),
            new KodiAddonInfo("c", "2.1", Array.Empty<KodiAddonDependency>()),
            new KodiAddonInfo("d", "1.0", Array.Empty<KodiAddonDependency>()),
            new KodiAddonInfo("e", "1.0", Array.Empty<KodiAddonDependency>()),
            new KodiAddonInfo("e", "2.0", Array.Empty<KodiAddonDependency>())
        }, 1, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("a → b: erforderlich, unter Mindestversion") &&
          vm.ScanResults.Contains("a → c: optional, Mindestversion erreicht") &&
          vm.ScanResults.Contains("a → d: erforderlich, Mindestversion unbekannt"), "Versionsstände falsch");
    Check(!vm.ScanResults.Contains("a → e: erforderlich, Mindestversion erreicht") &&
          vm.ScanResults.Contains("a → e: erforderlich, ID mehrfach im Inventar") &&
          vm.ScanResults.Contains("a → absent: erforderlich, nicht im Benutzerinventar") &&
          vm.ScanResults.Contains("Keine Aussage über Aktivierung oder Kompatibilität"), "Mehrdeutigkeit oder Grenze fehlt");
}
));
tests.Add(("Laufendes Add-on-Inventar abbrechen verwirft Ergebnisse", async () =>
{
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Complete,
        new[] { new KodiAddonInfo("plugin.video.stale", "1.0", Array.Empty<KodiAddonDependency>()) }, 0, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("plugin.video.stale"), "Vorheriges Inventar fehlt");
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    addons.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new InvalidOperationException("Unerreichbar"); };
    vm.AnalyzeAddonsCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null), "Laufender Abbruch nicht verfügbar");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.ScanResults.Contains("plugin.video.stale"), "Abbruch oder Löschung alter Ergebnisse fehlerhaft");
    Check(vm.AnalyzeAddonsCommand.CanExecute(null) && !vm.CancelScanCommand.CanExecute(null), "Bedienzustand nach Abbruch falsch");
}
));
tests.Add(("Add-on-Inventar meldet Dienstfehler ohne alte Ergebnisse", async () =>
{
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Complete,
        new[] { new KodiAddonInfo("plugin.video.stale", "1.0", Array.Empty<KodiAddonDependency>()) }, 0, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    addons.Run = (_, _) => Task.FromException<KodiAddonInventory>(new IOException("SYNTHETIC_SECRET"));
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains("plugin.video.stale"), "Fehlerstatus oder alte Ergebnisse falsch");
    Check(!vm.ScanResults.Contains("SYNTHETIC_SECRET") && vm.AnalyzeAddonsCommand.CanExecute(null), "Fehlerdetail ausgegeben oder erneuter Versuch nicht verfügbar");
}
));
tests.Add(("Laufende XML-Prüfung abbrechen verwirft Ergebnisse", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Valid, "Syntax gültig") });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("sources.xml: Syntax gültig"), "Vorheriger XML-Status fehlt");
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    configuration.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new InvalidOperationException("Unerreichbar"); };
    vm.AnalyzeConfigurationCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null), "Laufender Abbruch nicht verfügbar");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.ScanResults.Contains("sources.xml: Syntax gültig"), "Abbruch oder Löschung alter Ergebnisse fehlerhaft");
    Check(vm.AnalyzeConfigurationCommand.CanExecute(null) && !vm.CancelScanCommand.CanExecute(null), "Bedienzustand nach Abbruch falsch");
}
));
tests.Add(("XML-Prüfung meldet Dienstfehler ohne alte Ergebnisse", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Valid, "Syntax gültig") });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    configuration.Run = (_, _) => Task.FromException<IReadOnlyList<KodiXmlSyntaxResult>>(new IOException("SYNTHETIC_SECRET"));
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains("sources.xml: Syntax gültig"), "Fehlerstatus oder alte Ergebnisse falsch");
    Check(!vm.ScanResults.Contains("SYNTHETIC_SECRET") && vm.AnalyzeConfigurationCommand.CanExecute(null), "Fehlerdetail ausgegeben oder erneuter Versuch nicht verfügbar");
}
));
tests.Add(("Fähigkeiten bleiben pro Eintrag unabhängig trotz laufendem Prozess", async () =>
{
    var linked = installation with { ProcessStatus = KodiProcessStatus.Running, AddonsDirectory = @"C:\synthetic\addon-a" };
    var programOnly = new KodiInstallation(KodiInstallationKind.InstallationOnly, @"C:\synthetic\program-b", null,
        null, null, null, null, Array.Empty<string>(), "Profil nicht nachgewiesen")
    { ProcessStatus = KodiProcessStatus.Running };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { linked, programOnly }, Array.Empty<KodiDetectionIssue>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    var entries = vm.ScanResults.Split("Fähigkeiten dieses Eintrags (Momentaufnahme):", StringSplitOptions.None);
    Check(entries.Length == 3, "Fähigkeiten nicht je Eintrag dargestellt");
    Check(entries[1].Contains("Versionsmetadaten: nachgewiesen") && entries[1].Contains("Lokaler Profilzugriff: nicht geprüft"), "Erster Eintrag erhält unzutreffende Berechtigungen");
    Check(entries[2].Contains("Versionsmetadaten: nicht geprüft") && entries[2].Contains("Lokaler Profilzugriff: nicht verfügbar"), "Fähigkeiten des zweiten Eintrags wurden übernommen");
    foreach (var entry in entries.Skip(1))
    {
        Check(entry.Contains("JSON-RPC: nicht geprüft") && entry.Contains("Gerät erreichbar: nicht geprüft") && entry.Contains("Entfernter Dateizugriff: nicht geprüft"), "Konnektivität unzulässig aus Pfad oder Prozess abgeleitet");
        Check(entry.Contains("Sicherung durch diese App: nicht verfügbar") && entry.Contains("Wiederherstellung durch diese App: nicht verfügbar"), "Nicht implementierte App-Funktionen falsch dargestellt");
    }
}
));
tests.Add(("Mehrfachanalysen deduplizieren nur identische Datenpfade", async () =>
{
    var first = installation with { AddonsDirectory = @"C:\synthetic\addon-a", ThumbnailsDirectory = @"C:\synthetic\thumb-a" };
    var second = first with { InstallationDirectory = @"C:\synthetic\program-b", AddonsDirectory = @"C:\synthetic\addon-b" };
    var duplicate = first with { InstallationDirectory = @"C:\synthetic\program-c", UserDataDirectory = first.UserDataDirectory!.ToUpperInvariant() + "\\", AddonsDirectory = first.AddonsDirectory!.ToUpperInvariant() + "\\", ThumbnailsDirectory = first.ThumbnailsDirectory!.ToUpperInvariant() + "\\" };
    var distinct = first with { InstallationDirectory = @"C:\synthetic\program-d", UserDataDirectory = @"C:\synthetic\profile-b" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { first, second, duplicate, distinct }, Array.Empty<KodiDetectionIssue>()));
    var addonPaths = new List<string>(); var profilePaths = new List<string>(); var xmlPaths = new List<string>(); var sizeInputs = new List<KodiInstallation>();
    addons.Run = (path, _) => { addonPaths.Add(path); return Task.FromResult(new KodiAddonInventory(AddonInventoryState.Complete, Array.Empty<KodiAddonInfo>(), 0, Array.Empty<string>())); };
    profiles.Run = (path, _) => { profilePaths.Add(path); return Task.FromResult(new KodiProfileAnalysis(KodiProfileAnalysisState.Available, new[] { new KodiProfileInfo(1, "Test") }, "Synthetisch")); };
    configuration.Run = (path, _) => { xmlPaths.Add(path); return Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(Array.Empty<KodiXmlSyntaxResult>()); };
    sizes.Run = (item, _) => { sizeInputs.Add(item); return Task.FromResult(Sizes(42)); };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains(@"C:\synthetic\program-b") && vm.ScanResults.Contains(@"C:\synthetic\program-c") && vm.ScanResults.Contains(@"C:\synthetic\program-d"), "Programme wurden zusammengefasst");
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(addonPaths.Count == 2 && addonPaths.Contains(@"C:\synthetic\addon-a") && addonPaths.Contains(@"C:\synthetic\addon-b"), "Add-on-Pfade falsch dedupliziert");
    vm.AnalyzeProfilesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(profilePaths.Count == 2 && profilePaths.Contains(first.UserDataDirectory!) && profilePaths.Contains(distinct.UserDataDirectory!), "Profilpfade falsch dedupliziert");
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(xmlPaths.Count == 2 && xmlPaths.Contains(first.UserDataDirectory!) && xmlPaths.Contains(distinct.UserDataDirectory!), "XML-Pfade falsch dedupliziert");
    vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(sizeInputs.Count == 3 && sizeInputs.Any(x => x.InstallationDirectory == second.InstallationDirectory) && sizeInputs.Any(x => x.InstallationDirectory == distinct.InstallationDirectory), "Unterschiedliche Größenpfade wurden zusammengefasst");
}
));
tests.Add(("Quellenstruktur dedupliziert Profile und ersetzt alte Ergebnisse", async () =>
{
    var other = installation with { InstallationDirectory = @"C:\synthetic\other", UserDataDirectory = installation.UserDataDirectory!.ToUpperInvariant() + "\\" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { installation, other }, Array.Empty<KodiDetectionIssue>()));
    int calls = 0;
    sources.Run = (_, _) => { calls++; return Task.FromResult(new KodiSourcesAnalysis(KodiSourcesAnalysisState.Available, new[] { new KodiSourceCategory("video", 4), new KodiSourceCategory("SYNTHETIC_SECRET", 1) }, "SYNTHETIC_SECRET")); };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeSourcesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(calls == 1 && vm.ScanResults.Contains("Video: 4") && vm.ScanResults.Contains("Erreichbarkeit sind nicht geprüft"), "Struktur oder Deduplizierung falsch");
    Check(!vm.ScanResults.Contains("SYNTHETIC_SECRET"), "Nicht freigegebene Inhalte angezeigt");
    sources.Run = (_, _) => Task.FromResult(new KodiSourcesAnalysis(KodiSourcesAnalysisState.Missing, Array.Empty<KodiSourceCategory>(), ""));
    vm.AnalyzeSourcesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("nicht vorhanden") && !vm.ScanResults.Contains("Video: 4"), "Alte Ergebnisse oder Fehlstatus falsch");
}
));
tests.Add(("Quellenstruktur verwirft Ergebnisse bei Abbruch und Fehler", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    sources.Run = (_, _) => Task.FromResult(new KodiSourcesAnalysis(KodiSourcesAnalysisState.Available, new[] { new KodiSourceCategory("video", 88) }, ""));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeSourcesCommand.Execute(null); await Until(() => !vm.IsScanning);
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    sources.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new InvalidOperationException(); };
    vm.AnalyzeSourcesCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null) && !vm.AnalyzeSourcesCommand.CanExecute(null), "Abbruch oder Sperre fehlt");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.ScanResults.Contains("Video: 88"), "Abbruch übernimmt alte Ergebnisse");
    sources.Run = (_, _) => Task.FromException<KodiSourcesAnalysis>(new IOException("SYNTHETIC_SECRET"));
    vm.AnalyzeSourcesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains("SYNTHETIC_SECRET") && vm.AnalyzeSourcesCommand.CanExecute(null), "Fehlerbehandlung falsch");
}
));
tests.Add(("Logübersicht dedupliziert, begrenzt Ausgabe und ersetzt Ergebnisse", async () =>
{
    var same = installation with { UserDataDirectory = installation.UserDataDirectory!.ToUpperInvariant() + "\\", InstallationDirectory = @"C:\synthetic\other" };
    var sub = installation with { Kind = KodiInstallationKind.SubProfile, UserDataDirectory = @"C:\synthetic\userdata\profiles\Family" };
    var noProfile = installation with { Kind = KodiInstallationKind.InstallationOnly, UserDataDirectory = null };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { installation, same, sub, noProfile }, Array.Empty<KodiDetectionIssue>()));
    var paths = new List<string>();
    logs.Run = (path, _) =>
    {
        paths.Add(path); return Task.FromResult<IReadOnlyList<KodiLogSummary>>(new[] {
        new KodiLogSummary("kodi.log", KodiLogState.Complete, 20, 1, 2, 3, 4, 5),
        new KodiLogSummary("SYNTHETIC_SECRET", KodiLogState.Complete, 1, 0, 0, 0, 0, 0),
        new KodiLogSummary("kodi.old.log", KodiLogState.Missing, 0, 0, 0, 0, 0, 0) });
    };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeLogsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(paths.Count == 1 && paths[0] == @"C:\synthetic\Kodi\portable_data", "Datenstamm oder Deduplizierung falsch");
    Check(vm.ScanResults.Contains("Fehler: 4") && vm.ScanResults.Contains("kodi.old.log: nicht vorhanden"), "Logstatistik fehlt");
    Check(vm.ScanResults.Contains("Beobachtung: Fehlermarker: 4") && vm.ScanResults.Contains("Beobachtung: Warnungsmarker: 3") && vm.ScanResults.Contains("Beobachtung: Fatalmarker: 5") && vm.ScanResults.Contains("Ursachen- oder Gesundheitsbeurteilung"), "Begrenzte Beobachtungen fehlen");
    Check(!vm.ScanResults.Contains("SYNTHETIC_SECRET") && vm.ScanResults.Contains("keine Logzuordnung"), "Fremddaten oder Unterprofilzuordnung ausgegeben");
    logs.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiLogSummary>>(new[] { new KodiLogSummary("kodi.log", KodiLogState.Partial, 3, 0, 0, 0, 1, 0) });
    vm.AnalyzeLogsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("teilweise gelesen") && vm.ScanResults.Contains("Beobachtung: Fehlermarker: 1") && !vm.ScanResults.Contains("Fehler: 4"), "Teilbefund falsch oder alte Statistik blieb sichtbar");
    logs.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiLogSummary>>(new[] { new KodiLogSummary("kodi.log", KodiLogState.Complete, 3, 0, 3, 0, 0, 0), new KodiLogSummary("kodi.old.log", KodiLogState.Unavailable, 0, 0, 0, 0, 0, 0) });
    vm.AnalyzeLogsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("kein Gesundheitsurteil") && vm.ScanResults.Contains("kodi.old.log: nicht verfügbar") && !vm.ScanResults.Contains("Beobachtung: Fehlermarker"), "Nullbefund oder nicht verfügbare Datei falsch dargestellt");
}
));
tests.Add(("Logübersicht ist für nicht nachgewiesene Datenstämme gesperrt", async () =>
{
    var sub = installation with { Kind = KodiInstallationKind.SubProfile, UserDataDirectory = @"C:\synthetic\userdata\profiles\Family" };
    var invalid = installation with { UserDataDirectory = @"C:\synthetic\other" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { sub, invalid }, Array.Empty<KodiDetectionIssue>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(!vm.AnalyzeLogsCommand.CanExecute(null), "Nicht zugeordnete Logs wurden freigegeben");
}
));
tests.Add(("Logübersicht verwirft Ergebnisse bei Abbruch und Dienstfehler", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    logs.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiLogSummary>>(new[] { new KodiLogSummary("kodi.log", KodiLogState.Complete, 88, 0, 0, 0, 88, 0) });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeLogsCommand.Execute(null); await Until(() => !vm.IsScanning);
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    logs.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new InvalidOperationException(); };
    vm.AnalyzeLogsCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null) && !vm.AnalyzeLogsCommand.CanExecute(null), "Abbruch oder Sperre fehlt");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.ScanResults.Contains("Fehler: 88"), "Alte Ergebnisse bei Abbruch übernommen");
    logs.Run = (_, _) => Task.FromException<IReadOnlyList<KodiLogSummary>>(new IOException("SYNTHETIC_SECRET"));
    vm.AnalyzeLogsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains("SYNTHETIC_SECRET") && vm.AnalyzeLogsCommand.CanExecute(null), "Fehlerbehandlung falsch");
}
));
tests.Add(("Kodi-Log-Diagnose meldet feste Befunde ohne Pfade oder Logzeilen", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var events = new DiagnosticEventLog();
    var diag = new LogDiagnostics();
    string? captured = null;
    diag.Run = (path, _) => { captured = path; return Diag(LogObservationState.Read, 100, 50, 3, 4, 2); };
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events, logDiagnostics: diag);
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.DiagnoseLogCommand.Execute(null); await Until(() => !vm.IsScanning);
    var logPath = Path.Combine(@"C:\synthetic\Kodi\portable_data", "kodi.log");
    Check(captured == logPath, "Diagnose las den falschen Pfad oder keinen Log im Datenstamm");
    Check(vm.ScanResults.Contains("Befund Fatalmarker (Fehler): 2.") &&
        vm.ScanResults.Contains("Befund Fehlermarker (Fehler): 4.") && vm.ScanResults.Contains("Befund Warnungsmarker (Warnung): 3."), "Festes Befundformat fehlt");
    Check(vm.ScanResults.Contains("Kodi-Log 1: vollständig gelesen"), "Zustandszeile fehlt");
    Check(!vm.ScanResults.Contains(logPath), "Protokollpfad wurde ausgegeben");
    Check(vm.ScanStatus.Contains("abgeschlossen"), "Abschlussstatus fehlt");
    var diagnostics = events.Snapshot().Select(x => x.Code).Where(x => x is DiagnosticEventCode.KodiLogDiagnosticsStarted
        or DiagnosticEventCode.KodiLogDiagnosticsCompleted or DiagnosticEventCode.KodiLogDiagnosticsPartial
        or DiagnosticEventCode.KodiLogDiagnosticsFailed).ToArray();
    Check(diagnostics.SequenceEqual(new[] { DiagnosticEventCode.KodiLogDiagnosticsStarted, DiagnosticEventCode.KodiLogDiagnosticsCompleted }), "Journalfolge falsch");
}
));
tests.Add(("Kodi-Log-Diagnose kennzeichnet Teilbefund und journalisiert ihn", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var events = new DiagnosticEventLog();
    var diag = new LogDiagnostics();
    diag.Run = (_, _) => Diag(LogObservationState.PartiallyRead, 100, 50, 0, 0, 1, skipped: 5, limit: true);
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events, logDiagnostics: diag);
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.DiagnoseLogCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Kodi-Log 1: teilweise gelesen") && vm.ScanResults.Contains("Teilbefund: 5 Zeile(n) übersprungen, Lesegrenze erreicht."), "Teilbefundzeile fehlt");
    Check(vm.ScanResults.Contains("Befund Fatalmarker (Fehler): 1."), "Teilbefund wurde nicht gezählt");
    Check(events.Snapshot().Last().Code == DiagnosticEventCode.KodiLogDiagnosticsPartial, "Teilbefund nicht als Teilbefund journalisiert");
}
));
tests.Add(("Kodi-Log-Diagnose meldet fehlende Datei als Fehlschlag", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var events = new DiagnosticEventLog();
    var diag = new LogDiagnostics();
    diag.Run = (_, _) => Diag(LogObservationState.Missing, 0, 0, 0, 0, 0);
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events, logDiagnostics: diag);
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.DiagnoseLogCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Kodi-Log 1: nicht vorhanden; keine Diagnose."), "Fehlende Datei falsch dargestellt");
    Check(!vm.ScanResults.Contains("Befund Fatalmarker") && !vm.ScanResults.Contains("Befund Fehlermarker"), "Fehlende Datei erzeugte erfundene Befunde");
    Check(events.Snapshot().Last().Code == DiagnosticEventCode.KodiLogDiagnosticsFailed, "Fehlende Datei nicht als Fehlschlag journalisiert");
}
));
tests.Add(("Kodi-Log-Diagnose ist während des Laufs gesperrt und abbrechbar", async () =>
{
    detector.Run = (_, _) => Task.FromResult(Success());
    var events = new DiagnosticEventLog();
    var diag = new LogDiagnostics();
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    diag.Run = (_, token) => { started.SetResult(); token.WaitHandle.WaitOne(); token.ThrowIfCancellationRequested(); return Diag(LogObservationState.Read, 10, 5, 0, 0, 0); };
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events, logDiagnostics: diag);
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.DiagnoseLogCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null) && !vm.DiagnoseLogCommand.CanExecute(null) && !vm.AnalyzeLogsCommand.CanExecute(null) && !vm.ScanCommand.CanExecute(null), "Sperre während des Laufs fehlt");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.ScanResults.Contains("Befund Fatalmarker") && !vm.ScanResults.Contains("vollständig gelesen"), "Abbruch übernimmt Befunde");
    Check(events.Snapshot().Any(x => x.Code == DiagnosticEventCode.KodiLogDiagnosticsStarted) &&
        !events.Snapshot().Any(x => x.Code is DiagnosticEventCode.KodiLogDiagnosticsCompleted or DiagnosticEventCode.KodiLogDiagnosticsPartial or DiagnosticEventCode.KodiLogDiagnosticsFailed), "Abbruch wurde als Abschluss journalisiert");
}
));
tests.Add(("Kodi-Log-Diagnose behandelt Dienstfehler ohne Geheimnisse", async () =>
{
    const string secret = "SYNTHETIC_SECRET_LOG";
    detector.Run = (_, _) => Task.FromResult(Success());
    var events = new DiagnosticEventLog();
    var diag = new LogDiagnostics();
    diag.Run = (_, _) => throw new IOException(secret);
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events, logDiagnostics: diag);
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.DiagnoseLogCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen") && !vm.ScanResults.Contains(secret) && !vm.ScanStatus.Contains(secret), "Fehlerbehandlung zeigt Geheimnisse");
    Check(vm.DiagnoseLogCommand.CanExecute(null), "Folgeaktion nach Dienstfehler gesperrt");
    Check(events.Snapshot().Last().Code == DiagnosticEventCode.KodiLogDiagnosticsFailed && events.Snapshot().All(x => !x.ToString().Contains(secret)), "Dienstfehler nicht fest journalisiert");
}
));
tests.Add(("Manueller Verbindungstest validiert Adresse und ersetzt alte Ergebnisse", async () =>
{
    var probe = new ConnectionProbe();
    var calls = 0;
    probe.Run = (endpoint, _) => { calls++; Check(endpoint.JsonRpcUri.AbsoluteUri == "http://127.0.0.1:8080/jsonrpc", "Endpunkt falsch"); return Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)); };
    var vm = new NetworkViewModel(probe) { Address = "http://user:secret@127.0.0.1:8080/" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(calls == 0 && vm.Status.Contains("Ungültige Adresse") && !vm.Status.Contains("secret"), "Ungültige Eingabe oder Geheimnisbehandlung falsch");
    vm.Address = "http://127.0.0.1:8080";
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(calls == 1 && vm.Status.Contains("Identität") && vm.Status.Contains("nicht nachgewiesen"), "Ping-Aussage fehlt");
    vm.Address = "http://127.0.0.1:8081";
    Check(!vm.Status.Contains("Ping"), "Altes Ergebnis nach Adressänderung sichtbar");
    probe.Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.AuthenticationRequired));
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("Authentifizierung erforderlich oder Zugriff verweigert"), "Authentifizierungsstatus fehlt");
}
));
tests.Add(("Verbindungstest nennt fehlendes Anmeldekästchen statt nur Zugriff verweigert", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.AuthenticationRequired)) };
    var vm = new NetworkViewModel(probe) { Address = "http://127.0.0.1:8080", UserName = "user" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(!vm.UseAuthentication && probe.LastCredentials is null, "Ohne Kästchen wurden Zugangsdaten gesendet");
    Check(vm.Status.Contains("Authentifizierung erforderlich oder Zugriff verweigert"), "Authentifizierungsstatus fehlt");
    Check(vm.Status.Contains("„HTTP-Basic-Anmeldung verwenden“ ist nicht angehakt"), "Hinweis auf inaktives Anmeldekästchen fehlt");
    vm.UseAuthentication = true;
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(probe.LastCredentials?.UserName == "user", "Zugangsdaten fehlen trotz aktivem Kästchen");
    Check(vm.Status.Contains("Authentifizierung erforderlich oder Zugriff verweigert") && !vm.Status.Contains("nicht angehakt"), "Hinweis auf inaktives Kästchen trotz aktiver Anmeldung");
    Check(vm.Status.Contains("Passwortfeld leert sich"), "Hinweis auf geleertes Passwortfeld fehlt");
}
));

tests.Add(("Anmeldung übernimmt Passwort nur für Anfrage und leert Eingabefeld", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.AuthenticationRequired)) };
            var vm = new NetworkViewModel(probe) { Address = "https://example.test", UserName = "user", UseAuthentication = true };
            var password = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            vm.TestCommand.Execute(password);
            Check(password.Password.Length == 0, "Passwortfeld nicht geleert");
            Check(probe.LastCredentials?.UserName == "user", "Zugangsdaten fehlen");
            Check(!vm.Status.Contains("SYNTHETIC_SECRET"), "Passwort in Status");
            vm.UseAuthentication = false;
            vm.TestCommand.Execute(password);
            Check(probe.LastCredentials is null, "Zugangsdaten versehentlich wiederverwendet");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Manueller Verbindungstest behandelt Abbruch und Dienstfehler", async () =>
{
    var probe = new ConnectionProbe();
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    probe.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); return new KodiProbeResult(KodiProbeState.Pong); };
    var vm = new NetworkViewModel(probe) { Address = "http://127.0.0.1:8080" };
    vm.TestCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsTesting && !vm.CanEdit && vm.CancelCommand.CanExecute(null), "Abbruch oder Sperre fehlt");
    vm.CancelCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("abgebrochen"), "Abbruchstatus fehlt");
    probe.Run = (_, _) => Task.FromException<KodiProbeResult>(new IOException("SYNTHETIC_SECRET"));
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("fehlgeschlagen") && !vm.Status.Contains("SYNTHETIC_SECRET"), "Dienstfehler unsicher behandelt");
}
));
tests.Add(("Unerreichbarer Endpunkt im Verbindungstest wird benannt und eingeordnet", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Unreachable)) };
    var vm = new NetworkViewModel(probe) { Address = "http://127.0.0.1:8081" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("Endpunkt nicht erreichbar"), "Unerreichbarer Endpunkt nicht benannt: " + vm.Status);
    Check(vm.Status.Contains("8080") && vm.Status.Contains("9090"), "Port-Hinweis (Webserver 8080 vs JSON-RPC 9090) fehlt: " + vm.Status);
    Check(!vm.DiscoverCommand.CanExecute(null), "Verbindung trotz unerreichbarem Endpunkt freigegeben.");
}
));
tests.Add(("Adressänderung verwirft verzögertes Verbindungsergebnis", async () =>
{
    var probe = new ConnectionProbe();
    var pending = new TaskCompletionSource<KodiProbeResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    probe.Run = (_, _) => pending.Task;
    var vm = new NetworkViewModel(probe) { Address = "http://127.0.0.1:8080" };
    vm.TestCommand.Execute(null);
    vm.Address = "http://127.0.0.1:8081";
    pending.SetResult(new KodiProbeResult(KodiProbeState.Pong));
    await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("Adresse geändert") && !vm.Status.Contains("JSON-RPC-Antwort entspricht"), "Veraltetes Ergebnis übernommen");
}
));
tests.Add(("Navigation benötigt Ping, explizite Abfrage und Aktion pro Gerät", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var navigation = new NavigationService();
    var vm = new NetworkViewModel(probe, navigation) { Address = "http://127.0.0.1:8080" };
    Check(!vm.DiscoverCommand.CanExecute(null) && !vm.UpCommand.CanExecute(null), "Vorherige Freigabe vermutet");
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.DiscoverCommand.CanExecute(null) && !vm.UpCommand.CanExecute(null), "Ping als Navigation missverstanden");
    vm.DiscoverCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.UpCommand.CanExecute(null) && !vm.DownCommand.CanExecute(null), "Methoden nicht einzeln geprüft");
    vm.UpCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(navigation.Sends == 1 && vm.Status.Contains("bestätigt") && vm.Status.Contains("nicht nachgewiesen"), "Bestätigung überbewertet");
    vm.UserName = "anderer Nutzer";
    Check(!vm.UpCommand.CanExecute(null) && !vm.DiscoverCommand.CanExecute(null), "Anmeldungsänderung behielt Freigabe");
}
));
tests.Add(("Navigation verwirft Fähigkeiten bei Fehler und bei Adressänderung", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var navigation = new NavigationService { Result = KodiNavigationState.OutcomeUnknown };
    var vm = new NetworkViewModel(probe, navigation) { Address = "http://127.0.0.1:8080" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.DiscoverCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.UpCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.Status.Contains("ungewiss") && !vm.UpCommand.CanExecute(null), "Ungewisser Befehl als erfolgreich behandelt");
    vm.Address = "http://127.0.0.1:8081";
    Check(!vm.DiscoverCommand.CanExecute(null) && !vm.UpCommand.CanExecute(null), "Anderes Gerät übernahm Freigabe");
}
));
tests.Add(("Navigation fordert Passwort für jeden Aufruf erneut an", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
            var navigation = new NavigationService();
            var vm = new NetworkViewModel(probe, navigation) { Address = "https://example.test", UserName = "user", UseAuthentication = true };
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            vm.TestCommand.Execute(box);
            Check(box.Password == "", "Passwort nach Ping nicht geleert");
            box.Password = "SYNTHETIC_SECRET";
            vm.DiscoverCommand.Execute(box);
            Check(box.Password == "" && navigation.DiscoveryHadCredentials, "Passwort bei Abfrage falsch behandelt");
            box.Password = "SYNTHETIC_SECRET";
            vm.UpCommand.Execute(box);
            Check(box.Password == "" && navigation.ActionHadCredentials && navigation.Sends == 1, "Passwort bei Aktion falsch behandelt");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Geräteprofile speichern, laden und entfernen nur explizit", async () =>
{
    var storage = new ProfileStorage();
    var vm = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage) { Address = "http://localhost:8080", ProfileName = "Testgerät", UserName = "SYNTHETIC_USER", UseAuthentication = true };
    Check(storage.Loads == 0 && storage.Saves == 0, "Profilzugriff beim Start");
    vm.SaveProfileCommand.Execute(null); await Until(() => vm.CanEdit);
    Check(storage.Saves == 1 && storage.Items.Count == 1 && storage.Items[0].Name == "Testgerät" && !storage.Items[0].Endpoint.Contains("SYNTHETIC_USER"), "Profil falsch gespeichert");
    var restarted = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage);
    Check(restarted.Profiles.Count == 0 && !restarted.DiscoverCommand.CanExecute(null), "Profil oder Verbindung automatisch geladen");
    restarted.LoadProfilesCommand.Execute(null); await Until(() => restarted.CanEdit);
    Check(restarted.Profiles.Count == 1 && restarted.Address == "", "Laden verband oder übernahm automatisch");
    Check(restarted.SelectedProfile?.Id == restarted.Profiles[0].Id && restarted.UseProfileCommand.CanExecute(null),
        "Nach dem Laden ist kein Profil ausgewählt - „Profil übernehmen“ bliebe gesperrt");
    restarted.SelectedProfile = restarted.Profiles[0];
    restarted.UseProfileCommand.Execute(null);
    Check(restarted.Address == "http://localhost:8080/jsonrpc" && !restarted.DiscoverCommand.CanExecute(null), "Profilwahl führte zur Verbindung");
    restarted.DeleteProfileCommand.Execute(null); await Until(() => restarted.CanEdit);
    Check(storage.Items.Count == 0 && storage.Saves == 2, "Profilentfernung fehlgeschlagen");
}
));
tests.Add(("Sitzungsadresse lässt sich unmittelbar aus dem Geräteprofil ableiten", async () =>
{
    var storage = new ProfileStorage();
    storage.Items.Add(new KodiDeviceProfile(Guid.NewGuid(), "Wohnzimmer", "https://kodi.example.test:8443/jsonrpc"));
    var vm = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage);
    Check(!vm.DeriveSessionFromProfileCommand.CanExecute(null), "Ableitung ohne Profilwahl freigegeben");
    vm.LoadProfilesCommand.Execute(null); await Until(() => vm.CanEdit);
    vm.SelectedProfile = vm.Profiles[0];
    vm.UserName = "SYNTHETIC_USER"; vm.UseAuthentication = true;
    Check(vm.DeriveSessionFromProfileCommand.CanExecute(null), "Ableitung trotz Profilwahl gesperrt");
    vm.DeriveSessionFromProfileCommand.Execute(null);
    Check(vm.WebSocketAddress == "wss://kodi.example.test:9090/jsonrpc", "Ableitung aus Profil falsch: " + vm.WebSocketAddress);
    Check(vm.Address == "https://kodi.example.test:8443/jsonrpc", "HTTP-Adresse nicht aus dem Profil übernommen: " + vm.Address);
    Check(vm.UserName == "" && !vm.UseAuthentication && !vm.IsSessionActive, "Ableitung übernahm Zugangsdaten oder baute eine Sitzung auf");
    Check(vm.SessionStatus.Contains("Geräteprofil") && !vm.SessionStatus.Contains("SYNTHETIC_USER"), "Status nennt die Herkunft nicht oder verrät Zugangsdaten: " + vm.SessionStatus);
}
));
tests.Add(("Gerätewechsel verwirft Fähigkeiten und Zugangsdaten", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var storage = new ProfileStorage();
            storage.Items.Add(new KodiDeviceProfile(Guid.NewGuid(), "Anderes Gerät", "http://localhost:8081/jsonrpc"));
            var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
            var vm = new NetworkViewModel(probe, new NavigationService(), storage) { Address = "http://localhost:8080" };
            vm.TestCommand.Execute(null); vm.DiscoverCommand.Execute(null);
            Check(vm.UpCommand.CanExecute(null), "Testfähigkeit fehlt");
            vm.LoadProfilesCommand.Execute(null); vm.SelectedProfile = vm.Profiles[0];
            vm.UserName = "SYNTHETIC_USER"; vm.UseAuthentication = true;
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            vm.UseProfileCommand.Execute(box);
            Check(box.Password == "" && vm.UserName == "" && !vm.UseAuthentication && !vm.UpCommand.CanExecute(null) && !vm.DiscoverCommand.CanExecute(null), "Gerätewechsel behielt Freigaben oder Zugangsdaten");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Ungültiges Profil und Speicherfehler geben keine Geheimnisse aus", async () =>
{
    var storage = new ProfileStorage();
    var vm = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage) { Address = "http://user:secret@localhost/", ProfileName = "Test" };
    vm.SaveProfileCommand.Execute(null); await Until(() => vm.CanEdit);
    Check(storage.Saves == 0 && !vm.Status.Contains("secret"), "Ungültiger Endpunkt gespeichert");
    storage.Fail = true;
    vm.LoadProfilesCommand.Execute(null); await Until(() => vm.CanEdit);
    Check(vm.Status.Contains("nicht geladen") && !vm.Status.Contains("SYNTHETIC_SECRET"), "Speicherfehler zeigt Details");
}
));
tests.Add(("Geräteablage schreibt das Geräteformat und übernimmt den Profilbestand einmalig", async () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "kodimans-devices-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try
    {
        var storage = new KodiProfileStorage(directory);
        var local = new KodiDeviceProfile(Guid.NewGuid(), "Wohnzimmer", "http://127.0.0.1:8080/jsonrpc");
        var remote = new KodiDeviceProfile(Guid.NewGuid(), "Arbeitszimmer", "https://kodi.example.test:8443/jsonrpc");
        await storage.SaveAsync([local, remote], CancellationToken.None);
        var file = Path.Combine(directory, "devices.json");
        var written = await File.ReadAllTextAsync(file);
        Check(written.Contains("\"devices\"") && !written.Contains("\"profiles\"") && written.Contains("\"transport\":\"https\""), "Geräteformat wurde nicht geschrieben");
        Check(!written.Contains("\"credentialKey\":\"") && !written.Contains("\"userName\":\""), "Zugangsdaten wurden abgelegt");
        var again = await storage.LoadAsync(CancellationToken.None);
        Check(again.Count == 2 && again.Any(item => item.Id == local.Id && item.Endpoint == "http://127.0.0.1:8080/jsonrpc") &&
              again.Any(item => item.Endpoint == "https://kodi.example.test:8443/jsonrpc"), "Rundlauf verlor Geräte");

        await File.WriteAllTextAsync(file, "{\"version\":1,\"profiles\":[{\"id\":\"" + Guid.NewGuid().ToString("D") + "\",\"name\":\"Altbestand\",\"endpoint\":\"http://127.0.0.1:8090/jsonrpc\"}]}");
        var migrated = await storage.LoadAsync(CancellationToken.None);
        var rewritten = await File.ReadAllTextAsync(file);
        Check(migrated.Count == 1 && migrated[0].Name == "Altbestand" && migrated[0].Endpoint == "http://127.0.0.1:8090/jsonrpc", "Altbestand wurde nicht gelesen");
        Check(rewritten.Contains("\"devices\"") && !rewritten.Contains("\"profiles\""), "Altbestand wurde nicht übernommen");
    }
    finally
    {
        Directory.Delete(directory, true);
    }
}
));
tests.Add(("Ungültige Gerätedatei wird ohne Dateiinhalt abgelehnt", async () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "kodimans-devices-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try
    {
        var file = Path.Combine(directory, "devices.json");
        await File.WriteAllTextAsync(file, "{\"version\":1,\"devices\":[{\"id\":\"SENSIBLE_NOTE\"}]}");
        var storage = new KodiProfileStorage(directory);
        try
        {
            await storage.LoadAsync(CancellationToken.None);
            Check(false, "Ungültige Gerätedatei wurde übernommen");
        }
        catch (InvalidDataException ex)
        {
            Check(!ex.Message.Contains("SENSIBLE_NOTE"), "Fehlermeldung enthält Dateiinhalt");
        }
    }
    finally
    {
        Directory.Delete(directory, true);
    }
}
));
tests.Add(("Wiedergabeabfrage benötigt Ping und verwirft den Status beim Gerätewechsel", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService
    {
        Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.Available,
        [new KodiPlaybackPlayer(1, KodiPlaybackKind.Video, 0, 25.5, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(40))]))
    };
    var vm = new NetworkViewModel(probe, playback: playback) { Address = "http://localhost:8080" };
    Check(!vm.PlaybackCommand.CanExecute(null) && playback.Calls == 0, "Wiedergabe vor Ping freigegeben");
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackCommand.CanExecute(null) && playback.Calls == 0, "Automatische Wiedergabeabfrage");
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("Video") && vm.PlaybackStatus.Contains("pausiert") && playback.Calls == 1, "Wiedergabestatus fehlt");
    vm.Address = "http://localhost:8081";
    Check(!vm.PlaybackCommand.CanExecute(null) && !vm.PlaybackStatus.Contains("Video"), "Veralteter Wiedergabestatus");
}
));
tests.Add(("Wiedergabeabfrage unterscheidet leere, teilweise und fehlgeschlagene Ergebnisse", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService();
    var vm = new NetworkViewModel(probe, playback: playback) { Address = "http://localhost:8080" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    playback.Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.NoActivePlayers, []));
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("Kein aktiver Player"), "Leere Playerliste falsch behandelt");
    playback.Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.Partial, [new KodiPlaybackPlayer(0, KodiPlaybackKind.Audio, null, null, null, null)]));
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("teilweise") && vm.PlaybackStatus.Contains("unbekannt"), "Teilstatus fehlt");
    playback.Run = (_, _, _) => Task.FromException<KodiPlaybackStatus>(new IOException("SYNTHETIC_SECRET"));
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("fehlgeschlagen") && !vm.PlaybackStatus.Contains("SYNTHETIC_SECRET"), "Fehlerinhalt ausgegeben");
}
));
tests.Add(("Wiedergabeabbruch und verspätete Antwort übernehmen keinen alten Status", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService();
    var pending = new TaskCompletionSource<KodiPlaybackStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
    playback.Run = (_, _, _) => pending.Task;
    var vm = new NetworkViewModel(probe, playback: playback) { Address = "http://localhost:8080" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.PlaybackCommand.Execute(null); vm.Address = "http://localhost:8081";
    pending.SetResult(new KodiPlaybackStatus(KodiPlaybackState.NoActivePlayers, []));
    await Until(() => !vm.IsTesting);
    Check(!vm.PlaybackStatus.Contains("Kein aktiver Player") && !vm.PlaybackCommand.CanExecute(null), "Alte Antwort übernommen");
}
));
tests.Add(("Wiedergabe nutzt einmalige Zugangsdaten und leert das Passwortfeld", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
            var playback = new PlaybackService
            {
                Run = (_, credentials, _) =>
                {
                    Check(credentials?.UserName == "user", "Zugangsdaten fehlen");
                    return Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.NoActivePlayers, []));
                }
            };
            var vm = new NetworkViewModel(probe, playback: playback) { Address = "https://example.test", UserName = "user", UseAuthentication = true };
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            vm.TestCommand.Execute(box);
            box.Password = "SYNTHETIC_SECRET";
            vm.PlaybackCommand.Execute(box);
            Check(box.Password == "" && playback.Calls == 1 && !vm.PlaybackStatus.Contains("SYNTHETIC_SECRET"), "Passwort falsch behandelt");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Wiedergabeabfrage kann abgebrochen werden", async () =>
{
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService
    {
        Run = async (_, _, token) =>
        {
            started.SetResult(); await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException();
        }
    };
    var vm = new NetworkViewModel(probe, playback: playback) { Address = "http://localhost:8080" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.PlaybackCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.CancelCommand.CanExecute(null) && !vm.PlaybackCommand.CanExecute(null), "Abbruch oder Sperre fehlt");
    vm.CancelCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("abgebrochen"), "Abbruch nicht angezeigt");
}
));
tests.Add(("Wiedergabesteuerung benötigt eindeutigen Player und verwirft Beobachtung", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService
    {
        Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.Available,
        [new KodiPlaybackPlayer(1, KodiPlaybackKind.Video, 1, 25, TimeSpan.Zero, TimeSpan.FromSeconds(30))]))
    };
    var control = new PlaybackControlService();
    var vm = new NetworkViewModel(probe, playback: playback, playbackControl: control) { Address = "http://localhost:8080" };
    Check(!vm.PlayPauseCommand.CanExecute(null), "Aktion vor Playerprüfung freigegeben");
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlayPauseCommand.CanExecute(null), "Aktion für eindeutigen Player fehlt");
    vm.PlayPauseCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(control.Calls == 1 && control.PlayerId == 1 && vm.PlaybackStatus.Contains("bestätigt"), "Bestätigung fehlt");
    Check(!vm.PlayPauseCommand.CanExecute(null), "Alte Playerbeobachtung blieb aktiv");
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.Address = "http://localhost:8081";
    Check(!vm.StopPlaybackCommand.CanExecute(null), "Aktion nach Gerätewechsel aktiv");
}
));
tests.Add(("Wiedergabesteuerung sperrt mehrdeutige Player und meldet unsicheren Ausgang", async () =>
{
    var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
    var playback = new PlaybackService
    {
        Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.Available,
        [new KodiPlaybackPlayer(0, KodiPlaybackKind.Audio, 1, 0, TimeSpan.Zero, TimeSpan.Zero), new KodiPlaybackPlayer(1, KodiPlaybackKind.Video, 1, 0, TimeSpan.Zero, TimeSpan.Zero)]))
    };
    var control = new PlaybackControlService { Result = KodiPlaybackControlState.OutcomeUnknown };
    var vm = new NetworkViewModel(probe, playback: playback, playbackControl: control) { Address = "http://localhost" };
    vm.TestCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(!vm.StopPlaybackCommand.CanExecute(null) && control.Calls == 0, "Mehrdeutige Player freigegeben");
    playback.Run = (_, _, _) => Task.FromResult(new KodiPlaybackStatus(KodiPlaybackState.Available, [new KodiPlaybackPlayer(0, KodiPlaybackKind.Audio, 1, 0, TimeSpan.Zero, TimeSpan.Zero)]));
    vm.PlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    vm.StopPlaybackCommand.Execute(null); await Until(() => !vm.IsTesting);
    Check(vm.PlaybackStatus.Contains("ungewiss") && !vm.StopPlaybackCommand.CanExecute(null), "Unsicherer Ausgang falsch angezeigt");
}
));
tests.Add(("Netzwerksuche übernimmt nur Adressen, keine Zugangsdaten", async () =>
{
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithAuthentication,
                InstanceName = "Wohnzimmer",
                HostName = "kodi-wohnzimmer.local",
                Port = 8080,
                Addresses = [IPAddress.Parse("fe80::1"), IPAddress.Parse("192.0.2.20")]
            }
        ]))
    });
    network.UserName = "synthetisch";
    network.UseAuthentication = true;
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    Check(network.DiscoveredDevices[0].Address == "http://192.0.2.20:8080/jsonrpc", "IPv4 nicht bevorzugt: " + network.DiscoveredDevices[0].Address);
    Check(network.DiscoveredDevices[0].Display.Contains("Anmeldung"), "Anmeldehinweis fehlt: " + network.DiscoveredDevices[0].Display);
    network.UseDiscoveredDeviceCommand.Execute(null);
    Check(network.UserName.Length == 0 && !network.UseAuthentication, "Anmeldedaten nach Adressübernahme erhalten.");
    Check(network.Status.Contains("Benutzername und Passwort"), "Anmeldehinweis nicht übernommen: " + network.Status);
}
));

tests.Add(("Gemeldete Dienste ergeben nur mit gültiger Adresse eine Auswahl", async () =>
{
    var ipv6 = NetworkDiscoveredDevice.FromService(new KodiDiscoveredService
    {
        ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
        InstanceName = "Schlafzimmer",
        HostName = "kodi.local.",
        Port = 8080,
        Addresses = [IPAddress.Parse("fe80::1")]
    });
    Check(ipv6.Address == "http://[fe80::1]:8080/jsonrpc", "IPv6 nicht genutzt: " + ipv6.Address);
    var hostOnly = NetworkDiscoveredDevice.FromService(new KodiDiscoveredService
    {
        ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
        InstanceName = "Küche",
        HostName = "kodi-kueche.local.",
        Port = 8080
    });
    Check(hostOnly.Address == "http://kodi-kueche.local:8080/jsonrpc", "Hostname nicht genutzt: " + hostOnly.Address);
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.EventServer,
                InstanceName = "Kodi",
                HostName = "kodi host",
                Port = 0
            }
        ]))
    });
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    Check(network.DiscoveredDevices[0].Address.Length == 0, "Ungültige Adresse abgeleitet: " + network.DiscoveredDevices[0].Address);
    Check(network.DiscoveredDevices[0].Display.Contains("keine gültige Adresse"), "Ungültige Adresse nicht benannt: " + network.DiscoveredDevices[0].Display);
    Check(!network.UseDiscoveredDeviceCommand.CanExecute(null), "Unbrauchbare Adresse übernehmbar.");
    Check(!network.SaveDiscoveredAsProfileCommand.CanExecute(null), "Unbrauchbare Adresse als Profil speicherbar.");
}
));

tests.Add(("JSON-RPC-Treffer am TCP-Port wird als kein HTTP-Dienst gekennzeichnet", async () =>
{
    var tcp = NetworkDiscoveredDevice.FromService(new KodiDiscoveredService
    {
        ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
        InstanceName = "Wohnzimmer",
        HostName = "kodi-wohnzimmer.local",
        Port = KodiWebSocketEndpoint.DefaultPort,
        Addresses = [IPAddress.Parse("192.0.2.20")]
    });
    Check(!tcp.IsHttpService, "TCP-Dienst fälschlich als HTTP-Webserver gewertet.");
    Check(tcp.Display.Contains("kein HTTP-Dienst") && tcp.Display.Contains("TCP-/WebSocket"),
        "HTTP-Losigkeit des TCP-Dienstes nicht benannt: " + tcp.Display);
    var http = NetworkDiscoveredDevice.FromService(new KodiDiscoveredService
    {
        ServiceType = KodiDiscoveryServiceType.JsonRpcWithAuthentication,
        InstanceName = "Wohnzimmer",
        HostName = "kodi-wohnzimmer.local",
        Port = 8080,
        Addresses = [IPAddress.Parse("192.0.2.20")]
    });
    Check(http.IsHttpService && http.Display.Contains("Anmeldung"),
        "HTTP-Webserver nicht als solcher benannt: " + http.Display);
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
                InstanceName = "Wohnzimmer",
                HostName = "kodi-wohnzimmer.local",
                Port = KodiWebSocketEndpoint.DefaultPort,
                Addresses = [IPAddress.Parse("192.0.2.20")]
            }
        ]))
    });
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    network.UseDiscoveredDeviceCommand.Execute(null);
    Check(network.Address == "http://192.0.2.20:9090/jsonrpc", "Adresse nicht übernommen: " + network.Address);
    Check(network.Status.Contains("kein Kodi-HTTP-Webserver") && network.Status.Contains("8080"),
        "Hinweis auf Webserver-Eintrag fehlt: " + network.Status);
    Check(network.Status.Contains("WebSocket"), "Hinweis auf WebSocket-Ableitung fehlt: " + network.Status);
}
));

tests.Add(("Treffer als Profil speichert nur Name und Adresse und keine Duplikate", async () =>
{
    var storage = new ProfileStorage();
    var network = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage, networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithAuthentication,
                InstanceName = "Wohnzimmer\u0007" + new string('A', 200),
                HostName = "kodi-wohnzimmer.local",
                Port = 8080,
                Addresses = [IPAddress.Parse("192.0.2.20")]
            }
        ]))
    });
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(!network.SaveDiscoveredAsProfileCommand.CanExecute(null), "Speichern ohne Auswahl freigegeben.");
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    network.UserName = "synthetisch";
    network.UseAuthentication = true;
    network.SaveDiscoveredAsProfileCommand.Execute(null);
    await Until(() => storage.Saves == 1);
    await Until(() => network.CanEdit);
    var saved = storage.Items.Single();
    Check(saved.Name.Length <= 128 && !saved.Name.Any(char.IsControl), "Profilname ungültig: " + saved.Name.Length);
    Check(saved.Endpoint == "http://192.0.2.20:8080/jsonrpc", "Adresse nicht gespeichert: " + saved.Endpoint);
    Check(network.Address.Length == 0, "Adresse ohne ausdrückliche Übernahme gesetzt.");
    Check(network.Status.Contains("keine Zugangsdaten"), "Hinweis auf nicht gespeicherte Zugangsdaten fehlt: " + network.Status);
    Check(network.Profiles.Count == 1, "Gespeichertes Profil fehlt in der Liste.");
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    network.SaveDiscoveredAsProfileCommand.Execute(null);
    await Until(() => network.Status.Contains("bereits"));
    Check(storage.Saves == 1 && network.Profiles.Count == 1, "Doppeltes Profil gespeichert.");
}
));

tests.Add(("Treffer ohne brauchbaren Namen erhält den Host als Profilnamen", async () =>
{
    var storage = new ProfileStorage();
    var network = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage, networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
                InstanceName = "   ",
                HostName = "kodi-arbeitszimmer.local",
                Port = 8080,
                Addresses = [IPAddress.Parse("192.0.2.22")]
            }
        ]))
    });
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    network.SaveDiscoveredAsProfileCommand.Execute(null);
    await Until(() => storage.Saves == 1);
    Check(storage.Items.Single().Name == "192.0.2.22", "Rückfall auf Host fehlt: " + storage.Items.Single().Name);
}
));

tests.Add(("Trefferprofilspeicher meldet Fehler ohne Details", async () =>
{
    var storage = new ProfileStorage { Fail = true };
    var network = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage, networkDiscovery: new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
                InstanceName = "Arbeitszimmer",
                HostName = "kodi-arbeitszimmer.local",
                Port = 8080,
                Addresses = [IPAddress.Parse("192.0.2.23")]
            }
        ]))
    });
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    network.SaveDiscoveredAsProfileCommand.Execute(null);
    await Until(() => network.Status.Contains("nicht als Profil gespeichert"));
    Check(!network.Status.Contains("SYNTHETIC") && network.Profiles.Count == 0,
        "Fehlerdetails angezeigt oder Profil trotz Fehler gelistet: " + network.Status);
}
));

tests.Add(("Netzwerksuche meldet leeren Fund und Fehler ohne Details", async () =>
{
    var discovery = new NetworkDiscovery { Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed, [])) };
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: discovery);
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(network.DiscoveredDevices.Count == 0 && network.DiscoveryStatus.Contains("kein Kodi-Dienst"), "Leerer Fund nicht gemeldet: " + network.DiscoveryStatus);
    discovery.Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Unreachable, []));
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(network.DiscoveryStatus.Contains("keine Anfrage senden"), "Sendefehler nicht gemeldet: " + network.DiscoveryStatus);
    discovery.Run = _ => Task.FromException<KodiDiscoveryResult>(new IOException("SYNTHETIC_DISCOVERY_FAILURE"));
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(network.DiscoveryStatus.Contains("fehlgeschlagen") && !network.DiscoveryStatus.Contains("SYNTHETIC"), "Fehler mit Details gemeldet: " + network.DiscoveryStatus);
}
));

tests.Add(("Netzwerksuche startet nur auf Befehl und setzt keine Adresse", async () =>
{
    var discovery = new NetworkDiscovery
    {
        Run = _ => Task.FromResult(new KodiDiscoveryResult(KodiDiscoveryState.Completed,
        [
            new KodiDiscoveredService
            {
                ServiceType = KodiDiscoveryServiceType.JsonRpcWithoutAuthentication,
                InstanceName = "Wohnzimmer",
                HostName = "kodi-wohnzimmer.local",
                Port = 8080,
                Addresses = [IPAddress.Parse("192.0.2.20")]
            }
        ]))
    };
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: discovery);
    Check(discovery.Calls == 0 && network.DiscoveredDevices.Count == 0, "Netzwerksuche ohne Befehl gestartet.");
    Check(!network.UseDiscoveredDeviceCommand.CanExecute(null), "Adressübernahme ohne Auswahl freigegeben.");
    network.SearchNetworkCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(discovery.Calls == 1 && network.DiscoveredDevices.Count == 1, "Treffer der Netzwerksuche fehlt.");
    Check(network.Address.Length == 0, "Adresse ohne ausdrückliche Übernahme gesetzt.");
    Check(network.DiscoveryStatus.Contains("weder Erreichbarkeit"), "Grenze der Suche nicht benannt: " + network.DiscoveryStatus);
    network.SelectedDiscoveredDevice = network.DiscoveredDevices[0];
    Check(network.UseDiscoveredDeviceCommand.CanExecute(null), "Übernahme nach Auswahl gesperrt.");
    network.UseDiscoveredDeviceCommand.Execute(null);
    Check(network.Address == "http://192.0.2.20:8080/jsonrpc", "Adresse nicht übernommen: " + network.Address);
    Check(network.Status.Contains("Verbindungstest starten"), "Hinweis zum Verbindungstest fehlt: " + network.Status);
}
));

tests.Add(("Netzwerksuche sperrt andere Aktionen und meldet Abbruch", async () =>
{
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var discovery = new NetworkDiscovery
    {
        Run = async token =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return new KodiDiscoveryResult(KodiDiscoveryState.Completed, []);
        }
    };
    var network = new NetworkViewModel(new ConnectionProbe(), networkDiscovery: discovery);
    network.SearchNetworkCommand.Execute(null);
    await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(!network.CanEdit && !network.SearchNetworkCommand.CanExecute(null) && !network.TestCommand.CanExecute(null), "Suche sperrt andere Aktionen nicht.");
    Check(network.CancelCommand.CanExecute(null), "Abbruch der Suche nicht verfügbar.");
    network.CancelCommand.Execute(null);
    await Until(() => !network.IsTesting);
    Check(network.DiscoveryStatus.Contains("abgebrochen"), "Abbruch nicht gemeldet: " + network.DiscoveryStatus);
}
));

tests.Add(("WebSocket-Adresse wird nur aus gültiger HTTP-Adresse abgeleitet", async () =>
{
    var network = new NetworkViewModel(new ConnectionProbe());
    network.Address = "http://user:secret@192.0.2.20:8080";
    network.DeriveSessionAddressCommand.Execute(null);
    Check(network.WebSocketAddress.Length == 0 && !network.SessionStatus.Contains("secret"), "Ungültige Adresse abgeleitet oder Geheimnis angezeigt: " + network.SessionStatus);
    network.Address = "http://192.0.2.20:8080";
    network.DeriveSessionAddressCommand.Execute(null);
    Check(network.WebSocketAddress == "ws://192.0.2.20:9090/jsonrpc", "Ableitung über HTTP falsch: " + network.WebSocketAddress);
    network.Address = "https://kodi.example.test";
    network.DeriveSessionAddressCommand.Execute(null);
    Check(network.WebSocketAddress == "wss://kodi.example.test:9090/jsonrpc", "Ableitung über HTTPS falsch: " + network.WebSocketAddress);
    network.Address = "ftp://kodi.example.test";
    network.DeriveSessionAddressCommand.Execute(null);
    Check(network.WebSocketAddress == "wss://kodi.example.test:9090/jsonrpc" && network.SessionStatus.Contains("HTTP(S)-Adresse"), "Ableitung ohne gültige HTTP-Adresse überschrieb die Adresse");
    await Task.CompletedTask;
}
));
tests.Add(("WebSocket-Sitzung verbindet nur mit gültiger Adresse und übersetzt Aufbauergebnisse", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session)
    { WebSocketAddress = "http://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Task.CompletedTask;
    Check(session.LastEndpoint is null && network.SessionStatus.Contains("Ungültige WebSocket-Adresse"), "Ungültige Adresse verbunden: " + network.SessionStatus);

    foreach (var (outcome, expected) in new (KodiWebSocketConnectOutcome Outcome, string Expected)[]
    {
        (KodiWebSocketConnectOutcome.AuthenticationRequired, "Anmeldung erforderlich"),
        (KodiWebSocketConnectOutcome.RejectedByServer, "abgelehnt"),
        (KodiWebSocketConnectOutcome.Timeout, "Zeitüberschreitung"),
        (KodiWebSocketConnectOutcome.Unreachable, "nicht erreichbar"),
    })
    {
        var failed = new NotificationSession { ConnectOutcome = outcome };
        var candidate = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => failed)
        { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
        candidate.ConnectSessionCommand.Execute(null);
        await Until(() => !candidate.IsSessionActive && candidate.SessionStatus.Contains("nicht aufgebaut"));
        Check(candidate.SessionStatus.Contains(expected), "Aufbauergebnis nicht übersetzt: " + candidate.SessionStatus);
        Check(failed.Closed && candidate.ConnectSessionCommand.CanExecute(null) && !candidate.DisconnectSessionCommand.CanExecute(null), "Sitzung nach Fehlschlag nicht aufgeräumt");
    }
}
));
tests.Add(("Netzwerksitzung zeigt nur Methodennamen, begrenzt die Liste und meldet Sitzungsende", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session,
        sessionReconnectDelays: Array.Empty<TimeSpan>())
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    Check(session.LastEndpoint?.Uri.AbsoluteUri == "ws://127.0.0.1:9090/jsonrpc", "Endpunkt falsch: " + session.LastEndpoint?.Uri);
    Check(network.SessionStatus.Contains("nicht als Kodi authentifiziert"), "Grenzhinweis fehlt: " + network.SessionStatus);
    Check(!network.ConnectSessionCommand.CanExecute(null) && network.DisconnectSessionCommand.CanExecute(null), "Befehlszustände während der Sitzung falsch");

    for (int i = 1; i <= 25; i++) session.Push("Other.Meldung" + i);
    await Until(() => network.SessionNotificationCount == 25);
    Check(network.SessionNotifications.Count == 20, "Meldungsliste nicht begrenzt: " + network.SessionNotifications.Count);
    Check(network.SessionNotifications[0] == "25: Other.Meldung25" && network.SessionNotifications[^1] == "6: Other.Meldung6", "Reihenfolge oder Begrenzung falsch");
    Check(network.SessionStatus == "Meldung 25 empfangen: Other.Meldung25.", "Live-Statustext fehlt: " + network.SessionStatus);

    session.Close(KodiNotificationReadOutcome.ClosedByServer);
    await Until(() => !network.IsSessionActive);
    await Until(() => session.Closed);
    await Until(() => network.SessionStatus.Contains("nicht aktiviert"));
    Check(network.SessionStatus.Contains("Der Server hat die Sitzung beendet"), "Sitzungsende nicht gemeldet: " + network.SessionStatus);
    Check(network.SessionStatus.Contains("Automatischer Wiederaufbau ist nicht aktiviert"), "Wiederaufbauhinweis fehlt: " + network.SessionStatus);
    Check(session.Connects == 1, "Ohne konfigurierte Versuche wurde erneut aufgebaut: " + session.Connects);
    Check(session.Closed, "Sitzung nicht geschlossen");
    Check(network.ConnectSessionCommand.CanExecute(null) && !network.DisconnectSessionCommand.CanExecute(null), "Befehlszustände nach Sitzungsende falsch");
}
));
tests.Add(("Netzwerksitzung meldet Transportfehler und lässt sich erneut aufbauen und trennen", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session,
        sessionReconnectDelays: Array.Empty<TimeSpan>())
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    session.Close(KodiNotificationReadOutcome.TransportError);
    await Until(() => !network.IsSessionActive);
    await Until(() => session.Closed);
    Check(network.SessionStatus.Contains("Transportfehler"), "Transportfehler nicht gemeldet: " + network.SessionStatus);
    Check(session.Closed, "Sitzung nach Transportfehler nicht geschlossen");

    var second = new NotificationSession();
    var reopened = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => second)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    reopened.ConnectSessionCommand.Execute(null);
    await Until(() => reopened.IsSessionActive);
    Check(second.LastEndpoint is not null, "Zweiter Aufbau fehlgeschlagen");
    reopened.DisconnectSessionCommand.Execute(null);
    await Until(() => !reopened.IsSessionActive);
    await Until(() => second.Closed);
    Check(reopened.SessionStatus.Contains("Sitzung getrennt"), "Trennung nicht gemeldet: [" + reopened.SessionStatus + "] aktiv=" + reopened.IsSessionActive + " closed=" + second.Closed);
    Check(second.Closed && !reopened.DisconnectSessionCommand.CanExecute(null), "Trennung nicht aufgeräumt");
}
));
tests.Add(("Netzwerksitzung nutzt Zugangsdaten einmalig und leert das Passwortfeld", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var session = new NotificationSession();
            var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session)
            { WebSocketAddress = "wss://kodi.example.test:9090/jsonrpc", UserName = "user", UseAuthentication = true };
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            network.ConnectSessionCommand.Execute(box);
            Check(box.Password.Length == 0, "Passwortfeld nicht geleert");
            Check(session.LastCredentials?.UserName == "user", "Zugangsdaten fehlen");
            Check(!network.SessionStatus.Contains("SYNTHETIC_SECRET"), "Passwort im Status");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Adapter meldet einen geschlossenen WebSocket-Port ohne Ausnahme", async () =>
{
    var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    var endpoint = KodiWebSocketEndpoint.FromHost("127.0.0.1", port, secure: false);
    await using var session = new KodiNotificationSession();
    var result = await session.ConnectAsync(endpoint, null, CancellationToken.None);
    Check(result.Outcome is KodiWebSocketConnectOutcome.Unreachable or KodiWebSocketConnectOutcome.Timeout, "Ergebnis für geschlossenen Port falsch: " + result.Outcome);
    Check(!session.IsConnected, "Sitzung meldet Verbindung ohne Server");
}
));
tests.Add(("Adresswechsel trennt eine laufende Netzwerksitzung", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc", Address = "http://192.0.2.20:8080" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    network.Address = "http://192.0.2.21:8080";
    await Until(() => !network.IsSessionActive);
    await Until(() => session.Closed);
    Check(network.SessionStatus.Contains("Sitzung getrennt"), "Adresswechsel trennte die Sitzung nicht: " + network.SessionStatus);
    Check(network.ConnectSessionCommand.CanExecute(null), "Neuer Aufbau nach Adresswechsel nicht möglich");
}
));
tests.Add(("Ping über die WebSocket-Sitzung meldet feste Ergebnisse ohne Servertexte", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session,
        sessionReconnectDelays: Array.Empty<TimeSpan>())
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    Check(!network.PingSessionCommand.CanExecute(null), "Ping ohne Sitzung freigegeben.");
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    Check(network.PingSessionCommand.CanExecute(null), "Ping bei aktiver Sitzung gesperrt.");

    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("pong"));
    Check(session.Requests.Count == 1 && session.Requests[0] == "JSONRPC.Ping", "Ping nicht über die Sitzung gesendet: " + string.Join(",", session.Requests));
    Check(network.SessionStatus.Contains("nicht Identität oder Echtheit"), "Grenzhinweis des Pings fehlt: " + network.SessionStatus);

    session.RequestResult = _ => new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.Result, null, "anders");
    await Until(() => network.PingSessionCommand.CanExecute(null));
    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("nicht mit dem erwarteten"));
    Check(session.Requests.Count == 2, "Zweiter Ping nicht gesendet.");

    session.RequestResult = _ => new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.ErrorResponse, -32601);
    await Until(() => network.PingSessionCommand.CanExecute(null));
    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("Fehlercode -32601"));
    Check(network.SessionStatus.Contains("lehnt die Anfrage ab"), "Ablehnung des Pings nicht benannt: " + network.SessionStatus);

    session.RequestResult = _ => new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.InvalidResponse);
    await Until(() => network.PingSessionCommand.CanExecute(null));
    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("ohne auswertbare Antwort"));

    session.RequestResult = _ => new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.NotConnected);
    await Until(() => network.PingSessionCommand.CanExecute(null));
    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("nicht mehr verbunden"));
    Check(network.IsSessionActive, "Ping ohne Verbindung beendete die Sitzung.");
    network.DisconnectSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);
    await Until(() => !network.PingSessionCommand.CanExecute(null));
}
));
tests.Add(("Ping ohne Antwort beendet die Sitzung und benennt das ungewisse Ergebnis", async () =>
{
    var session = new NotificationSession();
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => session,
        sessionReconnectDelays: Array.Empty<TimeSpan>())
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    session.RequestResult = _ =>
    {
        session.Close(KodiNotificationReadOutcome.TransportError);
        return new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.Timeout);
    };
    network.PingSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);
    await Until(() => network.SessionStatus.Contains("Zeitüberschreitung"));
    Check(network.SessionStatus.Contains("ungewissem Ergebnis"), "Ungewissheit des Pings nicht benannt: " + network.SessionStatus);
    Check(!network.PingSessionCommand.CanExecute(null), "Ping nach Sitzungsende freigegeben.");
}
));

tests.Add(("Unerwartetes Sitzungsende wird ohne Anmeldung begrenzt wieder aufgebaut", async () =>
{
    var first = new NotificationSession();
    var second = new NotificationSession();
    var queue = new Queue<NotificationSession>([first, second]);
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => queue.Dequeue(),
        sessionReconnectDelays: [TimeSpan.Zero])
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    first.Close(KodiNotificationReadOutcome.TransportError);
    await UntilStatus(network, "wieder aufgebaut");
    Check(network.IsSessionActive, "Sitzung nach Wiederaufbau nicht aktiv: " + network.SessionStatus);
    Check(second.Connects == 1, "Wiederaufbau fand nicht statt.");
    Check(second.LastCredentials is null, "Wiederaufbau nutzte Zugangsdaten.");
    Check(network.DisconnectSessionCommand.CanExecute(null) && network.PingSessionCommand.CanExecute(null),
        "Befehlszustände nach Wiederaufbau falsch");

    second.Push("Other.NachAufbau");
    await Until(() => network.SessionNotificationCount == 1);
    Check(network.SessionNotifications[0] == "1: Other.NachAufbau", "Meldung nach Wiederaufbau fehlt.");
    network.DisconnectSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);
    await Until(() => network.SessionStatus.Contains("Sitzung getrennt"));
    await Until(() => second.Closed);
    Check(!network.PingSessionCommand.CanExecute(null), "Ping nach Trennung freigegeben.");
}
));
tests.Add(("Sitzung mit Anmeldung wird nach einem Ende nicht automatisch wieder aufgebaut", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var session = new NotificationSession();
            int factoryCalls = 0;
            var network = new NetworkViewModel(new ConnectionProbe(),
                notificationSessionFactory: () => { factoryCalls++; return session; },
                sessionReconnectDelays: [TimeSpan.Zero])
            { WebSocketAddress = "wss://kodi.example.test:9090/jsonrpc", UserName = "user", UseAuthentication = true };
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            network.ConnectSessionCommand.Execute(box);
            var until = DateTime.UtcNow.AddSeconds(5);
            while (!network.IsSessionActive && DateTime.UtcNow < until) Thread.Sleep(10);
            Check(network.IsSessionActive, "Sitzung mit Anmeldung nicht aufgebaut.");
            session.Close(KodiNotificationReadOutcome.ClosedByServer);
            until = DateTime.UtcNow.AddSeconds(5);
            while (!network.SessionStatus.Contains("Zugangsdaten") && DateTime.UtcNow < until) Thread.Sleep(10);
            Check(network.SessionStatus.Contains("Zugangsdaten gelten nur für den ersten Aufbau"), "Hinweis auf Anmeldung fehlt: " + network.SessionStatus);
            Check(factoryCalls == 1, "Wiederaufbau trotz Anmeldung: " + factoryCalls);
            Check(network.ConnectSessionCommand.CanExecute(null), "Neuer Aufbau nach Ende gesperrt.");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));
tests.Add(("Wiederaufbau endet nach der konfigurierten Anzahl erfolgloser Versuche", async () =>
{
    var first = new NotificationSession();
    var failedSessions = new List<NotificationSession>();
    var initialUsed = false;
    var network = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () =>
    {
        if (!initialUsed) { initialUsed = true; return first; }
        var session = new NotificationSession { ConnectOutcome = KodiWebSocketConnectOutcome.Unreachable };
        failedSessions.Add(session);
        return session;
    }, sessionReconnectDelays: [TimeSpan.Zero, TimeSpan.Zero])
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    first.Close(KodiNotificationReadOutcome.ClosedByServer);
    await UntilStatus(network, "ohne Erfolg");
    Check(failedSessions.Count == 2, "Anzahl der Versuche falsch: " + failedSessions.Count);
    Check(failedSessions.All(x => x.Connects == 1 && x.Closed), "Versuche wurden nicht abgeschlossen oder nicht aufgeräumt.");
    Check(network.SessionStatus.Contains("nach 2 Versuchen"), "Anzahl der Versuche nicht benannt: " + network.SessionStatus);
    Check(network.SessionStatus.Contains("Endpunkt nicht erreichbar"), "Letzter Fehler nicht benannt: " + network.SessionStatus);
    Check(network.ConnectSessionCommand.CanExecute(null) && !network.DisconnectSessionCommand.CanExecute(null),
        "Befehlszustände nach erfolglosem Wiederaufbau falsch");
}
));
tests.Add(("Trennen während des Wiederaufbaus bricht den Versuch ab", async () =>
{
    var first = new NotificationSession();
    int factoryCalls = 0;
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () =>
        {
            factoryCalls++;
            return factoryCalls == 1 ? first : new NotificationSession();
        },
        sessionReconnectDelays: [TimeSpan.FromSeconds(30)])
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    first.Close(KodiNotificationReadOutcome.ClosedByServer);
    await UntilStatus(network, "Wiederaufbauversuch 1 von 1");
    Check(network.DisconnectSessionCommand.CanExecute(null), "Trennen während des Wiederaufbaus gesperrt.");
    network.DisconnectSessionCommand.Execute(null);
    await UntilStatus(network, "Wiederaufbau abgebrochen");
    Check(factoryCalls == 1, "Wiederaufbau wurde nicht abgebrochen: " + factoryCalls);
    Check(network.ConnectSessionCommand.CanExecute(null) && !network.DisconnectSessionCommand.CanExecute(null),
        "Befehlszustände nach Abbruch falsch");
}
));
tests.Add(("Fehlerhafte Nachrichten lösen keinen Wiederaufbau aus", async () =>
{
    var session = new NotificationSession();
    int factoryCalls = 0;
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => { factoryCalls++; return session; },
        sessionReconnectDelays: [TimeSpan.Zero])
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    session.Close(KodiNotificationReadOutcome.InvalidMessage);
    await Until(() => !network.IsSessionActive);
    await UntilStatus(network, "Kein Wiederaufbau");
    Check(factoryCalls == 1, "Wiederaufbau trotz fehlerhafter Nachricht: " + factoryCalls);
    Check(!network.SessionStatus.Contains("Wiederaufbauversuch"), "Wiederaufbau angekündigt: " + network.SessionStatus);
    Check(network.ConnectSessionCommand.CanExecute(null), "Neuer Aufbau nach Protokollfehler gesperrt.");
}
));

tests.Add(("Sitzungscodes protokollieren Aufbau, Ping, Ende, Wiederaufbau und Trennung", async () =>
{
    var first = new NotificationSession();
    var log = new DiagnosticEventLog();
    int factoryCalls = 0;
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => { factoryCalls++; return factoryCalls == 1 ? first : new NotificationSession(); },
        sessionReconnectDelays: [TimeSpan.Zero],
        diagnosticLog: log)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    network.PingSessionCommand.Execute(null);
    await Until(() => network.SessionStatus.Contains("pong"));
    first.Close(KodiNotificationReadOutcome.TransportError);
    await Until(() => factoryCalls == 2 && network.IsSessionActive);
    network.DisconnectSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);

    var codes = log.Snapshot().Select(x => x.Code).ToArray();
    Check(codes.SequenceEqual(new[]
    {
        DiagnosticEventCode.NetworkSessionConnected,
        DiagnosticEventCode.NetworkSessionPingAnswered,
        DiagnosticEventCode.NetworkSessionEnded,
        DiagnosticEventCode.NetworkSessionReconnectSucceeded,
        DiagnosticEventCode.NetworkSessionDisconnected
    }), "Sitzungscodes falsch: " + string.Join(", ", codes));
    Check(log.Snapshot().All(x => x.Severity is DiagnosticSeverity.Information or DiagnosticSeverity.Warning),
        "Sitzungscodes mit unerwartetem Schweregrad.");
}
));
tests.Add(("Fehlgeschlagener Aufbau und Protokollfehler werden mit festen Codes protokolliert", async () =>
{
    var failedLog = new DiagnosticEventLog();
    var failedNetwork = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => new NotificationSession { ConnectOutcome = KodiWebSocketConnectOutcome.Unreachable },
        sessionReconnectDelays: Array.Empty<TimeSpan>(),
        diagnosticLog: failedLog)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    failedNetwork.ConnectSessionCommand.Execute(null);
    await Until(() => failedLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionConnectFailed));
    Check(failedLog.Snapshot().All(x => x.Severity == DiagnosticSeverity.Warning),
        "Fehlgeschlagener Aufbau nicht als Warnung vermerkt.");

    var protocolLog = new DiagnosticEventLog();
    var protocolSession = new NotificationSession();
    int factoryCalls = 0;
    var protocolNetwork = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => { factoryCalls++; return protocolSession; },
        sessionReconnectDelays: [TimeSpan.Zero],
        diagnosticLog: protocolLog)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    protocolNetwork.ConnectSessionCommand.Execute(null);
    await Until(() => protocolNetwork.IsSessionActive);
    protocolSession.Close(KodiNotificationReadOutcome.InvalidMessage);
    await Until(() => protocolLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionProtocolFailure));
    Check(protocolLog.Snapshot().Any(x => x.Severity == DiagnosticSeverity.Error),
        "Protokollfehler nicht als Fehler vermerkt.");
    Check(factoryCalls == 1, "Wiederaufbau nach Protokollfehler erfolgt: " + factoryCalls);
    Check(protocolLog.Snapshot().All(x => x.Code != DiagnosticEventCode.NetworkSessionReconnectSucceeded),
        "Wiederaufbau nach Protokollfehler protokolliert.");
}
));

tests.Add(("Erfolgloser Wiederaufbau und unbeantworteter Ping erscheinen als Warnungen", async () =>
{
    var first = new NotificationSession();
    var initialUsed = false;
    var reconnectLog = new DiagnosticEventLog();
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () =>
        {
            if (!initialUsed) { initialUsed = true; return first; }
            return new NotificationSession { ConnectOutcome = KodiWebSocketConnectOutcome.Unreachable };
        },
        sessionReconnectDelays: [TimeSpan.Zero],
        diagnosticLog: reconnectLog)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    first.Close(KodiNotificationReadOutcome.ClosedByServer);
    await Until(() => reconnectLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionReconnectFailed));
    var failure = reconnectLog.Snapshot().First(x => x.Code == DiagnosticEventCode.NetworkSessionReconnectFailed);
    Check(failure.Severity == DiagnosticSeverity.Warning, "Erfolgloser Wiederaufbau nicht als Warnung vermerkt.");
    Check(reconnectLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionEnded),
        "Ende vor dem Wiederaufbau nicht protokolliert.");

    var pingLog = new DiagnosticEventLog();
    var pingSession = new NotificationSession();
    var pingNetwork = new NetworkViewModel(new ConnectionProbe(), notificationSessionFactory: () => pingSession,
        sessionReconnectDelays: Array.Empty<TimeSpan>(), diagnosticLog: pingLog)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    pingNetwork.ConnectSessionCommand.Execute(null);
    await Until(() => pingNetwork.IsSessionActive);
    pingSession.RequestResult = _ =>
    {
        pingSession.Close(KodiNotificationReadOutcome.TransportError);
        return new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.Timeout);
    };
    pingNetwork.PingSessionCommand.Execute(null);
    await Until(() => !pingNetwork.IsSessionActive);
    await Until(() => pingLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionPingEnded));
    Check(pingLog.Snapshot().First(x => x.Code == DiagnosticEventCode.NetworkSessionPingEnded).Severity == DiagnosticSeverity.Warning,
        "Unbeantworteter Ping nicht als Warnung vermerkt.");
    Check(pingLog.Snapshot().Any(x => x.Code == DiagnosticEventCode.NetworkSessionEnded),
        "Ende der Sitzung nach Ping-Timeout nicht protokolliert.");
}
));
tests.Add(("Genau eine Sitzung je Fenster: weiterer Aufbau ist währenddessen gesperrt", async () =>
{
    var sessions = new List<NotificationSession>();
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => { var session = new NotificationSession(); sessions.Add(session); return session; },
        sessionReconnectDelays: Array.Empty<TimeSpan>())
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive);
    network.ConnectSessionCommand.Execute(null);
    network.DeriveSessionAddressCommand.Execute(null);
    Check(sessions.Count == 1, "Zweite Sitzung wurde aufgebaut: " + sessions.Count);
    Check(sessions[0].Connects == 1, "Sitzung wurde mehrfach verbunden: " + sessions[0].Connects);
    Check(!network.ConnectSessionCommand.CanExecute(null) && !network.DeriveSessionAddressCommand.CanExecute(null) &&
        !network.DeriveSessionFromProfileCommand.CanExecute(null),
        "Weiterer Aufbau während der Sitzung freigegeben.");
    network.DisconnectSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);
    // Das Schliessen folgt im Produkt NACH dem Setzen von IsSessionActive
    // (NetworkViewModel.RunSessionLoopAsync setzt zuerst das Flag, ruft dann DisposeSessionAsync).
    // Die frueher sofortige Pruefung von Closed lief deshalb in einen Wettlauf und schlug
    // gelegentlich fehl (Befund 10.12.2026); geprueft wird weiterhin, dass geschlossen wird.
    await Until(() => sessions[0].Closed);
    Check(sessions[0].Closed, "Erste Sitzung wurde nicht geschlossen.");
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive && sessions.Count == 2);
    Check(network.SessionStatus.Contains("verbunden") && !network.SessionStatus.Contains("Wiederaufbau"),
        "Neuer Aufbau nach Trennung nicht als reguläre Sitzung behandelt: " + network.SessionStatus);
}
));

tests.Add(("Diagnosejournal rotiert begrenzt und schreibt ausschließlich feste Codes", async () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "kodimans-journal-" + Guid.NewGuid().ToString("N"));
    try
    {
        var journal = new Kodimans.Infrastructure.Diagnostics.RollingFileDiagnosticJournal(directory, maximumFileBytes: 1024, maximumFiles: 3);
        var start = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        for (var index = 0; index < 200; index++)
        {
            journal.Write(new DiagnosticEvent(start.AddSeconds(index), DiagnosticEventCode.NetworkSessionEnded, DiagnosticSeverity.Warning));
        }

        var files = Directory.GetFiles(directory).OrderBy(path => path, StringComparer.Ordinal).ToList();
        Check(files.Count == 3, "Rotation hielt nicht genau drei Dateien: " + files.Count);
        Check(files.All(path => new FileInfo(path).Length <= 1024), "Rotierte Datei überschreitet das Größenlimit.");
        var format = new System.Text.RegularExpressions.Regex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z (INFORMATION|WARNING|ERROR) +[A-Za-z]+$");
        var written = 0;
        foreach (var file in files)
        {
            foreach (var text in File.ReadAllLines(file))
            {
                Check(format.IsMatch(text), "Journalzeile weicht vom festen Format ab: " + text);
                written++;
            }
        }

        Check(written is > 0 and < 200, "Rotation behielt unerwartet alle oder keine Einträge: " + written);
        Check(File.ReadAllLines(Path.Combine(directory, "diagnostics.log")).LastOrDefault()?.StartsWith("2026-12-07T12:03:19.000Z", StringComparison.Ordinal) == true,
            "Jüngster Eintrag fehlt in der aktiven Datei.");
        Check(files.SelectMany(File.ReadAllLines).All(text => text.EndsWith(" NetworkSessionEnded", StringComparison.Ordinal)),
            "Journal enthält einen anderen als den geschriebenen Code.");
        var rejected = false;
        try { _ = new Kodimans.Infrastructure.Diagnostics.RollingFileDiagnosticJournal(directory, maximumFileBytes: 512); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Check(rejected, "Ungültiges Größenlimit wurde angenommen.");
    }
    finally
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }

    await Task.CompletedTask;
}
));

tests.Add(("Live-Steuerung ist ohne Sitzung gesperrt und wird mit festen Ergebnissen an sie gebunden", async () =>
{
    var transports = new List<FakeLiveControlTransport>();
    var endpoints = new List<KodiHttpEndpoint>();
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => new NotificationSession(),
        sessionReconnectDelays: Array.Empty<TimeSpan>(),
        liveControlTransportFactory: (endpoint, _) =>
        {
            endpoints.Add(endpoint);
            var transport = new FakeLiveControlTransport();
            transports.Add(transport);
            return transport;
        })
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };

    Check(!network.LiveControlAvailable && !network.LiveUpCommand.CanExecute(null) && !network.LiveSetVolumeCommand.CanExecute(null),
        "Live-Steuerung war ohne Sitzung freigegeben.");
    network.LiveUpCommand.Execute(null);
    Check(transports.Count == 0 && network.LiveControlStatus == "Live-Steuerung nicht verbunden.",
        "Aktion ohne Sitzung wurde gesendet oder falsch gemeldet: " + network.LiveControlStatus);

    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.IsSessionActive && network.LiveControlAvailable);
    Check(transports.Count == 1, "Transport wurde nicht genau einmal gebunden: " + transports.Count);
    Check(endpoints[0].JsonRpcUri.AbsoluteUri == "http://127.0.0.1:8080/jsonrpc",
        "Steueradresse falsch abgeleitet: " + endpoints[0].JsonRpcUri);
    Check(network.LiveUpCommand.CanExecute(null), "Kommandos blieben nach dem Aufbau gesperrt.");

    network.LiveUpCommand.Execute(null);
    await Until(() => network.LiveControlStatus == "Aktion bestätigt.");
    Check(transports[0].Calls == 1 && transports[0].Last == KodiLiveControlCommand.InputUp && transports[0].LastVolume is null,
        "Falsches Kommando gesendet: " + transports[0].Last);

    transports[0].Result = KodiLiveControlTransportResult.NoActivePlayer;
    network.LivePlayPauseCommand.Execute(null);
    await Until(() => network.LiveControlStatus == "Kein aktiver Player.");

    network.LiveVolumeValue = "101";
    network.LiveSetVolumeCommand.Execute(null);
    await Task.CompletedTask;
    Check(transports[0].Calls == 2 && network.LiveControlStatus.Contains("0 bis 100"),
        "Ungültige Lautstärke wurde gesendet: " + network.LiveControlStatus);

    transports[0].Result = KodiLiveControlTransportResult.Accepted;
    network.LiveVolumeValue = " 42 ";
    network.LiveSetVolumeCommand.Execute(null);
    await Until(() => transports[0].Calls == 3);
    Check(transports[0].Last == KodiLiveControlCommand.ApplicationSetVolume &&
        transports[0].LastVolume == KodiVolumeArgument.Absolute(42),
        "Lautstärkeziel wurde nicht exakt übertragen.");

    network.DisconnectSessionCommand.Execute(null);
    await Until(() => !network.IsSessionActive);
    Check(!network.LiveControlAvailable && !network.LiveUpCommand.CanExecute(null) && network.LiveControlStatus.Contains("gesperrt"),
        "Live-Steuerung blieb nach Sitzungsende freigegeben: " + network.LiveControlStatus);
    network.LiveUpCommand.Execute(null);
    Check(transports[0].Calls == 3, "Aktion wurde nach Sitzungsende gesendet.");
}
));

tests.Add(("Live-Steuerung sendet nie zwei Aktionen gleichzeitig", async () =>
{
    var pending = new TaskCompletionSource<KodiLiveControlTransportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    var transport = new FakeLiveControlTransport { OnSend = (_, _, _) => pending.Task };
    var network = new NetworkViewModel(new ConnectionProbe(),
        notificationSessionFactory: () => new NotificationSession(),
        sessionReconnectDelays: Array.Empty<TimeSpan>(),
        liveControlTransportFactory: (_, _) => transport)
    { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };
    network.ConnectSessionCommand.Execute(null);
    await Until(() => network.LiveControlAvailable);

    network.LiveUpCommand.Execute(null);
    await Until(() => transport.Calls == 1);
    Check(!network.LiveUpCommand.CanExecute(null) && !network.LiveSetVolumeCommand.CanExecute(null),
        "Weitere Aktion war während der laufenden freigegeben.");
    network.LiveDownCommand.Execute(null);
    Check(transport.Calls == 1 && network.LiveControlStatus.StartsWith("Aktion wird gesendet", StringComparison.Ordinal),
        "Zweite Aktion wurde gesendet oder falsch gemeldet: " + network.LiveControlStatus);

    pending.SetResult(KodiLiveControlTransportResult.Accepted);
    await Until(() => network.LiveControlStatus == "Aktion bestätigt.");
    Check(network.LiveUpCommand.CanExecute(null) && transport.Calls == 1,
        "Kommandos blieben nach dem Abschluss gesperrt oder wurden wiederholt.");
}
));

tests.Add(("Live-Steuerung überträgt bei aktivierter Anmeldung je Aktion eigene Zugangsdaten", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var scoped = new List<(KodiHttpEndpoint Endpoint, KodiBasicCredentials Credentials, FakeLiveControlTransport Transport)>();
            var bound = new FakeLiveControlTransport();
            var network = new NetworkViewModel(new ConnectionProbe(),
                notificationSessionFactory: () => new NotificationSession(),
                sessionReconnectDelays: Array.Empty<TimeSpan>(),
                liveControlTransportFactory: (endpoint, credentials) =>
                {
                    if (credentials is null) return bound;
                    var transport = new FakeLiveControlTransport();
                    scoped.Add((endpoint, credentials, transport));
                    return transport;
                })
            { WebSocketAddress = "ws://127.0.0.1:9090/jsonrpc" };

            void WaitFor(Func<bool> condition, string message)
            {
                var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
                while (!condition() && DateTime.UtcNow < deadline) Thread.Sleep(20);
                Check(condition(), message);
            }

            network.UseAuthentication = true;
            network.UserName = "kodi";
            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            network.ConnectSessionCommand.Execute(box);
            Check(box.Password.Length == 0, "Passwortfeld des Sitzungsaufbaus wurde nicht geleert.");
            WaitFor(() => network.LiveControlAvailable, "Sitzung wurde nicht gebunden: " + network.SessionStatus);

            box.Password = "SYNTHETIC_SECRET";
            network.LiveUpCommand.Execute(box);
            WaitFor(() => scoped.Count == 1, "Kein Transport mit Zugangsdaten erzeugt: " + network.LiveControlStatus);
            Check(scoped[0].Credentials.UserName == "kodi" && !scoped[0].Credentials.ToString().Contains("SYNTHETIC_SECRET"),
                "Zugangsdaten wurden nicht übergeben oder das Passwort ist lesbar.");
            Check(scoped[0].Endpoint.JsonRpcUri.AbsoluteUri == "http://127.0.0.1:8080/jsonrpc",
                "Steueradresse falsch abgeleitet: " + scoped[0].Endpoint.JsonRpcUri);
            Check(scoped[0].Transport.Calls == 1 && scoped[0].Transport.Last == KodiLiveControlCommand.InputUp,
                "Kommando lief nicht über den angemeldeten Transport.");
            Check(bound.Calls == 0, "Transport ohne Anmeldung wurde trotz Anmeldung verwendet.");
            Check(box.Password == "SYNTHETIC_SECRET", "Passwortfeld der Live-Steuerung wurde geleert.");
            WaitFor(() => network.LiveControlStatus == "Aktion bestätigt.", "Status nicht fest: " + network.LiveControlStatus);
            Check(!network.LiveControlStatus.Contains("SYNTHETIC_SECRET"), "Passwort im Status sichtbar.");

            network.LiveDownCommand.Execute(box);
            WaitFor(() => scoped.Count == 2, "Zweite Aktion lief nicht über einen eigenen angemeldeten Transport.");
            Check(scoped[1].Transport.Last == KodiLiveControlCommand.InputDown && bound.Calls == 0,
                "Zweite Aktion wurde ohne Anmeldung oder mit falschem Kommando gesendet.");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));

tests.Add(("Profil speichert Zugangsdaten verschlüsselt und übernimmt sie beim Profilwechsel", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var storage = new ProfileStorage();
            var credentials = new FakeCredentialStore();
            var network = new NetworkViewModel(new ConnectionProbe(), profileStorage: storage, credentialStore: credentials)
            {
                Address = "http://127.0.0.1:8080",
                ProfileName = "Wohnzimmer",
                UserName = "kodi",
                UseAuthentication = true,
                RememberPassword = true,
            };
            Check(network.CanRememberPassword, "Zugangsdatenablage wurde nicht eingebunden.");

            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            network.SaveProfileCommand.Execute(box);
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!network.Status.Contains("verschlüsselt", StringComparison.Ordinal) && DateTime.UtcNow < deadline) Thread.Sleep(20);

            Check(credentials.Stored.Count == 1, "Zugangsdaten wurden nicht am Profil abgelegt: " + network.Status);
            var profile = storage.Items[0];
            Check(credentials.Stored[0].Key == ProfileCredentialStore.KeyFor(profile.Id),
                "Ablageschlüssel ist nicht an die Profilkennung gebunden.");
            Check(storage.Items.All(x => !x.ToString().Contains("SYNTHETIC_SECRET", StringComparison.Ordinal)),
                "Die Gerätedatei enthält das Passwort.");
            Check(!network.Status.Contains("SYNTHETIC_SECRET", StringComparison.Ordinal), "Status verrät das Passwort.");

            network.Address = "";
            network.UserName = "";
            network.UseAuthentication = false;
            network.RememberPassword = false;
            network.SelectedProfile = network.Profiles[0];
            var reuse = new System.Windows.Controls.PasswordBox();
            network.UseProfileCommand.Execute(reuse);
            deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!network.Status.Contains("gespeicherte Anmeldung übernommen", StringComparison.Ordinal) && DateTime.UtcNow < deadline) Thread.Sleep(20);

            Check(reuse.Password == "SYNTHETIC_SECRET", "Gespeichertes Passwort wurde nicht ins Feld übernommen: " + network.Status);
            Check(network.UserName == "kodi" && network.UseAuthentication && network.RememberPassword,
                "Anmeldung wurde beim Profilwechsel nicht übernommen.");
            Check(network.Address == "http://127.0.0.1:8080/jsonrpc", "Adresse des Profils wurde nicht übernommen: " + network.Address);
            Check(!network.Status.Contains("SYNTHETIC_SECRET", StringComparison.Ordinal), "Status verrät das Passwort nach dem Profilwechsel.");

            network.SelectedProfile = network.Profiles[0];
            network.DeleteProfileCommand.Execute(null);
            deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!network.CanEdit && DateTime.UtcNow < deadline) Thread.Sleep(20);
            Check(credentials.Stored.Count == 0, "Zugangsdaten wurden beim Entfernen des Profils nicht gelöscht.");
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));

tests.Add(("Live-Steuerung arbeitet nach dem Verbindungstest ohne WebSocket-Sitzung", () =>
{
    Exception? failure = null;
    var thread = new Thread(() =>
    {
        try
        {
            var scoped = new List<(KodiHttpEndpoint Endpoint, KodiBasicCredentials Credentials, FakeLiveControlTransport Transport)>();
            var probe = new ConnectionProbe { Run = (_, _) => Task.FromResult(new KodiProbeResult(KodiProbeState.Pong)) };
            var network = new NetworkViewModel(probe,
                liveControlTransportFactory: (endpoint, credentials) =>
                {
                    var transport = new FakeLiveControlTransport();
                    if (credentials is not null) scoped.Add((endpoint, credentials, transport));
                    return transport;
                })
            {
                Address = "http://127.0.0.1:8080",
                UserName = "kodi",
                UseAuthentication = true,
            };

            Check(!network.LiveControlAvailable && !network.LiveUpCommand.CanExecute(null),
                "Steuerung war vor dem Verbindungstest verfügbar.");

            var box = new System.Windows.Controls.PasswordBox { Password = "SYNTHETIC_SECRET" };
            network.TestCommand.Execute(box);
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!network.LiveControlAvailable && DateTime.UtcNow < deadline) Thread.Sleep(20);

            Check(network.LiveControlAvailable, "Steuerung wurde nach dem Verbindungstest nicht gebunden: " + network.Status);
            Check(!network.IsSessionActive, "Steuerung ist weiterhin an eine WebSocket-Sitzung gebunden.");
            Check(network.LiveUpCommand.CanExecute(box), "Live-Befehl ist ohne Sitzung gesperrt.");

            var empty = new System.Windows.Controls.PasswordBox();
            network.LiveDownCommand.Execute(empty);
            Check(network.LiveControlStatus.Contains("Passwortfeld ist leer", StringComparison.Ordinal),
                "Leeres Passwort wurde nicht ausdrücklich gemeldet: " + network.LiveControlStatus);

            box.Password = "SYNTHETIC_SECRET";
            network.LiveUpCommand.Execute(box);
            deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (scoped.Count == 0 && DateTime.UtcNow < deadline) Thread.Sleep(20);
            Check(scoped.Count == 1 && scoped[0].Transport.Last == KodiLiveControlCommand.InputUp && scoped[0].Transport.Calls == 1,
                "Befehl lief nicht über den angemeldeten Transport: " + network.LiveControlStatus);
            Check(scoped[0].Endpoint.JsonRpcUri.AbsoluteUri == "http://127.0.0.1:8080/jsonrpc",
                "Steueradresse falsch: " + scoped[0].Endpoint.JsonRpcUri);
        }
        catch (Exception ex) { failure = ex; }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (failure is not null) throw failure;
    return Task.CompletedTask;
}
));

async Task CheckFireTvPage()
{
    var events = new DiagnosticEventLog();
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    Check(!vm.IsFireTv && vm.FireTv.Devices.Count == 0, "Fire-TV-Seite unerwartet aktiv oder Geräteliste nicht leer");
    vm.ShowFireTvCommand.Execute(null);
    Check(vm.IsFireTv && vm.PageTitle == "Fire TV (ADB)", "Fire-TV-Seite nicht erreichbar");
    Check(!vm.FireTv.ListDevicesCommand.CanExecute(null) && !vm.FireTv.InstallCommand.CanExecute(null) &&
        !vm.FireTv.CreateBackupCommand.CanExecute(null) && !vm.FireTv.RestoreCommand.CanExecute(null) &&
        !vm.FireTv.EnableTcpIpCommand.CanExecute(null),
        "Geräteaktionen ohne gefundenes adb.exe aktiv");
    Check(!vm.FireTv.ConnectWirelessCommand.CanExecute(null) && !vm.FireTv.PairWirelessCommand.CanExecute(null) &&
        !vm.FireTv.DisconnectWirelessCommand.CanExecute(null),
        "Kabellose Aktionen ohne Adresse aktiv");
    Check(vm.FireTv.RemoteKeys.Count == 14 && vm.FireTv.RemoteKeys.All(key => !key.SendCommand.CanExecute(null)) &&
        !vm.FireTv.SendRemoteTextCommand.CanExecute(null),
        "Fernbedienung ohne Werkzeug oder Gerät aktiv");
    Check(vm.FireTv.RemoteKeys.All(key => key.Label.Length > 0 && key.AccessibleName.Length > 0) &&
        vm.FireTv.RemoteKeys.Select(key => key.Label).Distinct(StringComparer.Ordinal).Count() == 14,
        "Taste ohne eigene Beschriftung oder ohne zugänglichen Namen");
    Check(vm.FireTv.RemoteKeys.All(key => string.Equals(key.ToString(), key.Label, StringComparison.Ordinal)),
        "Eintragsname der Fernbedienung ist nicht die Beschriftung und würde technisch vorgelesen");
    vm.FireTv.RemoteText = "100%";
    vm.FireTv.SendRemoteTextCommand.Execute(null);
    Check(vm.FireTv.RemoteText == "100%" && !vm.FireTv.IsBusy,
        "Gesperrte Texteingabe wurde ausgeführt oder das Feld verändert");
    vm.FireTv.WirelessHost = "192.0.2.7";
    vm.FireTv.WirelessPort = "5555";
    vm.FireTv.PairingPort = "41234";
    vm.FireTv.PairingCode = "123456";
    Check(vm.FireTv.ConnectWirelessCommand.CanExecute(null) && vm.FireTv.PairWirelessCommand.CanExecute(null),
        "Kabellose Aktionen nach vollständiger Eingabe gesperrt");
    vm.FireTv.AdbPath = "relativ/adb.exe";
    vm.FireTv.LocateToolCommand.Execute(null);
    await Until(() => !vm.FireTv.IsBusy);
    Check(vm.FireTv.ToolStatus.Contains("keine gültige adb.exe", StringComparison.Ordinal),
        $"Ungültiger Pfad nicht gemeldet: {vm.FireTv.ToolStatus}");
    Check(!vm.FireTv.HasSession && events.Snapshot().Count == 0, "Ungültiger Pfad wurde übernommen oder protokolliert");
    var item = new FireTvDeviceItem("SYNTHETIC-SERIAL-1234", Kodimans.Core.FireTv.AdbDeviceState.Device, "AFTMM");
    Check(!item.Display.Contains("SYNTHETIC", StringComparison.Ordinal) && item.Display.Contains("AFTMM", StringComparison.Ordinal) && item.Usable,
        "Seriennummer wird vollständig angezeigt oder Zustand ist falsch");
}

async Task CheckVegaPage()
{
    var events = new DiagnosticEventLog();
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    Check(!vm.IsVega && vm.Vega.Status == "Noch nicht geprüft.", "Vega-Seite unerwartet aktiv oder Status schon gesetzt");
    vm.ShowVegaCommand.Execute(null);
    Check(vm.IsVega && vm.PageTitle == "Vega OS (Diagnose)", "Vega-Seite nicht erreichbar");
    Check(vm.Vega.Capabilities.Count == 5 && vm.Vega.Capabilities.Count(item => item.IsAvailable) == 1 &&
        vm.Vega.Capabilities.Single(item => item.IsAvailable).Capability == Kodimans.Core.Vega.VegaCapability.Diagnosis,
        "Die Fähigkeitsliste gibt mehr als die Diagnose frei");
    Check(vm.Vega.Capabilities.All(item => item.Reason.Length > 0 && item.ToString() == item.Display &&
        !string.Equals(item.ToString(), item.Capability.ToString(), StringComparison.Ordinal)),
        "Gesperrte Fähigkeit ohne Grund oder Listeneintrag mit technischem Namen");
    Check(vm.Vega.DiagnoseCommand.CanExecute(null) && !vm.Vega.CancelCommand.CanExecute(null),
        "Diagnose ohne laufende Aktion gesperrt oder Abbruch bereits aktiv");
    vm.Vega.DiagnoseCommand.Execute(null);
    await Until(() => !vm.Vega.IsBusy);
    Check(vm.Vega.Status.Contains("Bitte die Adresse", StringComparison.Ordinal),
        "Fehlende Adresse nicht gemeldet: " + vm.Vega.Status);
    Check(events.Snapshot().Count == 1, "Ungültige Eingabe wurde nicht genau einmal journalisiert");

    var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
    listener.Start();
    var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    var accept = Task.Run(async () =>
    {
        using var client = await listener.AcceptTcpClientAsync();
        await client.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes("CNXN"));
    });
    vm.Vega.Host = "127.0.0.1";
    vm.Vega.Port = port.ToString(System.Globalization.CultureInfo.InvariantCulture);
    vm.Vega.DiagnoseCommand.Execute(null);
    await Until(() => !vm.Vega.IsBusy);
    await accept;
    listener.Stop();
    Check(vm.Vega.Status.Contains("Antwort mit ADB-Kennung", StringComparison.Ordinal),
        "ADB-Antwort wurde nicht bis in die Oberfläche gemeldet: " + vm.Vega.Status);
    Check(!vm.Vega.Status.Contains("127.0.0.1", StringComparison.Ordinal) &&
        !vm.Vega.Status.Contains(port.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal),
        "Der Statustext wiederholt Adresse oder Port");
    Check(events.Snapshot().Count == 3, "Geprüfte Adresse wurde nicht als Start und Ergebnis journalisiert");
}

async Task CheckDashboard()
{
    var events = new DiagnosticEventLog();
    var vm = new ShellViewModel(detector, sizes, profiles, configuration, addons, sources, logs, events);
    Check(vm.IsDashboard && vm.PageTitle == "Willkommen", "Startseite ist nicht die Übersicht");
    Check(vm.DashboardItems.Count == 7, $"Erwartet werden 7 Übersichtseinträge, gefunden wurden {vm.DashboardItems.Count}");
    foreach (var entry in vm.DashboardItems)
    {
        Check(entry.Title.Length > 0 && entry.Status.Length > 0 && entry.Hint.Length > 0,
            $"Eintrag unvollständig: {entry.Title}");
        Check(entry.OpenCommand.CanExecute(null), $"Eintrag ohne ausführbaren Befehl: {entry.Title}");
    }
    Check(vm.DashboardItems.Any(x => x.Title.Contains("Fire TV", StringComparison.Ordinal) &&
                                     x.Status.Contains("Noch nicht gesucht", StringComparison.Ordinal)),
        "Fire-TV-Zeile zeigt den Werkzeugstatus nicht");
    Check(vm.DashboardItems.Any(x => x.Title.Contains("Vega", StringComparison.Ordinal) &&
                                     x.Status.Contains("Noch nicht geprüft", StringComparison.Ordinal)),
        "Vega-Zeile zeigt den Diagnosestatus nicht");
    Check(vm.DashboardItems.Any(x => x.Status.Contains(ShellViewModel.ProductVersion, StringComparison.Ordinal)),
        "Versionszeile fehlt in der Übersicht");
    Check(events.Snapshot().Count == 0, "Die Übersicht hat Ereignisse erzeugt oder Aktionen ausgelöst");

    var fireTvEntry = vm.DashboardItems.First(x => x.Title.Contains("Fire TV", StringComparison.Ordinal));
    fireTvEntry.OpenCommand.Execute(null);
    Check(vm.IsFireTv && !vm.IsDashboard, "Übersichtseintrag hat die Fire-TV-Seite nicht geöffnet");
    var notified = new List<string>();
    vm.PropertyChanged += (_, args) => notified.Add(args.PropertyName ?? "");
    vm.ShowDashboardCommand.Execute(null);
    await Until(() => vm.IsDashboard);
    Check(!vm.IsFireTv, "Fire-TV-Seite bleibt nach dem Wechsel zur Übersicht sichtbar");
    Check(notified.Contains(nameof(vm.IsFireTv)) && notified.Contains(nameof(vm.IsDashboard)),
        "Seitenwechsel meldet die Sichtbarkeit der Bereiche nicht");
    Check(vm.DashboardItems.Count == 7 && events.Snapshot().Count == 0,
        "Status aktualisieren hat die Übersicht verändert oder Ereignisse erzeugt");
}
tests.Add(("Startseite zeigt den Stand aller Module ohne eigene Aktion", CheckDashboard));
tests.Add(("Fire-TV-Seite ist ohne Werkzeug gesperrt und zeigt keine vollständigen Seriennummern", CheckFireTvPage));
tests.Add(("Vega-Seite prüft genau eine Adresse und nennt jede Sperre mit Grund", CheckVegaPage));


async Task CheckAboutPage()
{
    var vm = Fresh();
    Check(!vm.IsAbout && vm.LinkStatus.Length == 0, "Über-Seite oder Linkstatus ist vor dem Öffnen bereits gesetzt");
    var notified = new List<string>();
    vm.PropertyChanged += (_, args) => notified.Add(args.PropertyName ?? "");
    vm.ShowAboutCommand.Execute(null);
    Check(vm.IsAbout && !vm.IsDashboard, "Über-Seite wurde nicht geöffnet");
    Check(notified.Contains(nameof(vm.IsAbout)) && notified.Contains(nameof(vm.DetailText)),
        "Seitenwechsel meldet die Über-Seite nicht");
    Check(vm.PageSubtitle == "Kodimans Kodi Tool", "Untertitel nennt nicht den Produktnamen: " + vm.PageSubtitle);

    var expected = new (string Address, string Actual)[]
    {
        ("https://ko-fi.com/kodimanhimself", vm.SupportLink),
        ("https://website.kodiman.uk/", vm.WebsiteLink),
        ("https://kodiman1402.github.io/", vm.GitHubLink),
        ("https://t.me/Kodiman", vm.TelegramLink)
    };
    foreach (var (address, actual) in expected)
    {
        Check(actual == address, $"Adresse weicht ab: erwartet {address}, angezeigt {actual}");
        Check(Uri.TryCreate(actual, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.Host.Length > 0,
            "Link ist keine vollständige https-Adresse: " + actual);
    }

    Check(vm.OpenSupportCommand.CanExecute(null) && vm.OpenWebsiteCommand.CanExecute(null) &&
        vm.OpenGitHubCommand.CanExecute(null) && vm.OpenTelegramCommand.CanExecute(null),
        "Mindestens ein Linkbefehl ist nicht ausführbar");
    Check(vm.DetailText.Contains("Standardbrowser", StringComparison.Ordinal) &&
        !vm.DetailText.Contains("ko-fi", StringComparison.OrdinalIgnoreCase),
        "Detailtext verweist nicht auf die Knöpfe oder wiederholt die Adressen");
    Check(vm.LinkStatus.Length == 0, "Ein Test hat ohne Klick einen Browserstart ausgelöst");
    await Task.CompletedTask;
}
tests.Add(("Über-Seite bietet feste https-Links ohne automatisches Öffnen", CheckAboutPage));


int failed = 0;

foreach (var (name, run) in tests)
{
    try { await run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
Console.WriteLine(failed == 0 ? "Alle App-Diensttests bestanden." : $"{failed} App-Diensttest(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;

/// <summary>Ersatzablage für Zugangsdaten; hält die Einträge nur im Arbeitsspeicher.</summary>
sealed class FakeCredentialStore : Kodimans.Core.Security.ICredentialStore
{
    public List<(string Key, string Secret)> Stored { get; } = new();

    public Task StoreAsync(string key, string secret, CancellationToken cancellationToken = default)
    {
        Stored.RemoveAll(x => x.Key == key);
        Stored.Add((key, secret));
        return Task.CompletedTask;
    }

    public Task<string?> RetrieveAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(Stored.Where(x => x.Key == key).Select(x => (string?)x.Secret).LastOrDefault());

    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(Stored.RemoveAll(x => x.Key == key) > 0);

    public Task<IReadOnlyList<string>> ListKeysAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Stored.Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList());
}

sealed class ProfileStorage : IKodiProfileStorage
{
    public List<KodiDeviceProfile> Items { get; set; } = new();
    public int Loads { get; private set; }
    public int Saves { get; private set; }
    public bool Fail { get; set; }
    public Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken token)
    {
        Loads++;
        if (Fail) throw new IOException("SYNTHETIC_SECRET");
        return Task.FromResult<IReadOnlyList<KodiDeviceProfile>>(Items.ToArray());
    }
    public Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken token)
    {
        Saves++;
        if (Fail) throw new IOException("SYNTHETIC_SECRET");
        Items = profiles.ToList();
        return Task.CompletedTask;
    }
}

sealed class Detector : ILocalKodiDetector
{
    public Func<IEnumerable<string>?, CancellationToken, Task<KodiDetectionResult>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<KodiDetectionResult> DetectAsync(IEnumerable<string>? roots, CancellationToken token) => Run(roots, token);
}
sealed class SizeAnalyzer : ILocalKodiSizeAnalyzer
{
    public Func<KodiInstallation, CancellationToken, Task<KodiDirectorySizes>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<KodiDirectorySizes> AnalyzeAsync(KodiInstallation installation, CancellationToken token) => Run(installation, token);
}
sealed class ProfileAnalyzer : ILocalKodiProfileAnalyzer
{
    public Func<string, CancellationToken, Task<KodiProfileAnalysis>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<KodiProfileAnalysis> AnalyzeAsync(string directory, CancellationToken token) => Run(directory, token);
}
sealed class ConfigurationAnalyzer : ILocalKodiConfigurationAnalyzer
{
    public Func<string, CancellationToken, Task<IReadOnlyList<KodiXmlSyntaxResult>>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<IReadOnlyList<KodiXmlSyntaxResult>> AnalyzeAsync(string directory, CancellationToken token) => Run(directory, token);
}
sealed class AddonAnalyzer : ILocalKodiAddonInventoryAnalyzer
{
    public Func<string, CancellationToken, Task<KodiAddonInventory>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<KodiAddonInventory> AnalyzeAsync(string directory, CancellationToken token) => Run(directory, token);
}

sealed class SourcesAnalyzer : ILocalKodiSourcesAnalyzer
{
    public Func<string, CancellationToken, Task<KodiSourcesAnalysis>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<KodiSourcesAnalysis> AnalyzeAsync(string directory, CancellationToken token) => Run(directory, token);
}

sealed class LogAnalyzer : ILocalKodiLogAnalyzer
{
    public Func<string, CancellationToken, Task<IReadOnlyList<KodiLogSummary>>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public Task<IReadOnlyList<KodiLogSummary>> AnalyzeAsync(string directory, CancellationToken token) => Run(directory, token);
}

sealed class LogDiagnostics : IKodiLogDiagnostics
{
    public Func<string, CancellationToken, KodiLogDiagnosticsResult> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public KodiLogDiagnosticsResult Read(string path, CancellationToken token) => Run(path, token);
}

sealed class ConnectionProbe : IKodiConnectionProbe
{
    public Func<KodiHttpEndpoint, CancellationToken, Task<KodiProbeResult>> Run { get; set; } = (_, _) => throw new InvalidOperationException();
    public KodiBasicCredentials? LastCredentials { get; private set; }
    public Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token) { LastCredentials = credentials; return Run(endpoint, token); }
}

sealed class NavigationService : IKodiNavigationService
{
    public int Sends { get; private set; }
    public KodiNavigationState Result { get; set; } = KodiNavigationState.Accepted;
    public bool DiscoveryHadCredentials { get; private set; }
    public bool ActionHadCredentials { get; private set; }
    public Task<KodiNavigationDiscovery> DiscoverAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token)
    {
        DiscoveryHadCredentials = credentials is not null;
        var methods = new Dictionary<KodiNavigationAction, KodiNavigationMethodState>
        {
            [KodiNavigationAction.Up] = KodiNavigationMethodState.Described,
            [KodiNavigationAction.Down] = KodiNavigationMethodState.NotDescribed
        };
        return Task.FromResult(new KodiNavigationDiscovery(KodiNavigationPermission.Granted, methods,
            new KodiNavigationCapabilities(endpoint.JsonRpcUri.AbsoluteUri, [KodiNavigationAction.Up])));
    }
    public Task<KodiNavigationState> NavigateAsync(KodiHttpEndpoint endpoint, KodiNavigationCapabilities capabilities,
        KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken token)
    { Sends++; ActionHadCredentials = credentials is not null; return Task.FromResult(Result); }
}

sealed class PlaybackService : IKodiPlaybackService
{
    public int Calls { get; private set; }
    public Func<KodiHttpEndpoint, KodiBasicCredentials?, CancellationToken, Task<KodiPlaybackStatus>> Run { get; set; } = (_, _, _) => throw new InvalidOperationException();
    public Task<KodiPlaybackStatus> ReadAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token)
    { Calls++; return Run(endpoint, credentials, token); }
}

sealed class FakeLiveControlTransport : IKodiLiveControlTransport
{
    public string DeviceId => "synthetic-live-device";
    public int Calls { get; private set; }
    public KodiLiveControlCommand? Last { get; private set; }
    public KodiVolumeArgument? LastVolume { get; private set; }
    public KodiLiveControlTransportResult Result { get; set; } = KodiLiveControlTransportResult.Accepted;
    public Func<KodiLiveControlCommand, KodiVolumeArgument?, CancellationToken, Task<KodiLiveControlTransportResult>>? OnSend { get; set; }
    public Task<KodiLiveControlTransportResult> SendAsync(KodiLiveControlCommand command, KodiVolumeArgument? volume, CancellationToken cancellationToken)
    {
        Calls++;
        Last = command;
        LastVolume = volume;
        return OnSend is null ? Task.FromResult(Result) : OnSend(command, volume, cancellationToken);
    }
}

sealed class PlaybackControlService : IKodiPlaybackControlService
{
    public int Calls { get; private set; }
    public int PlayerId { get; private set; }
    public KodiPlaybackControlState Result { get; set; } = KodiPlaybackControlState.Accepted;
    public Task<KodiPlaybackControlState> ExecuteAsync(KodiHttpEndpoint endpoint, KodiPlaybackAction action, int playerId, KodiBasicCredentials? credentials, CancellationToken token)
    { Calls++; PlayerId = playerId; return Task.FromResult(Result); }
}

sealed class NotificationSession : IKodiNotificationSession
{
    private readonly Channel<KodiNotificationReadResult> messages = Channel.CreateUnbounded<KodiNotificationReadResult>();
    public KodiWebSocketConnectOutcome ConnectOutcome { get; set; } = KodiWebSocketConnectOutcome.Connected;
    public KodiWebSocketEndpoint? LastEndpoint { get; private set; }
    public KodiBasicCredentials? LastCredentials { get; private set; }
    public bool Closed { get; private set; }
    public bool IsConnected { get; private set; }
    public int Connects { get; private set; }
    public List<string> Requests { get; } = new();
    public Func<string, KodiJsonRpcCallResult> RequestResult { get; set; } =
        _ => new KodiJsonRpcCallResult(KodiJsonRpcCallOutcome.Result, null, "pong");
    public void Push(string method) => messages.Writer.TryWrite(KodiNotificationReadResult.FromNotification(new KodiNotification(method)));
    public void Close(KodiNotificationReadOutcome outcome) => messages.Writer.TryWrite(new KodiNotificationReadResult(outcome, null));
    public Task<KodiWebSocketConnectResult> ConnectAsync(KodiWebSocketEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken cancellationToken)
    {
        Connects++;
        LastEndpoint = endpoint;
        LastCredentials = credentials;
        IsConnected = ConnectOutcome == KodiWebSocketConnectOutcome.Connected;
        return Task.FromResult(new KodiWebSocketConnectResult(ConnectOutcome));
    }
    public async Task<KodiNotificationReadResult> ReceiveAsync(CancellationToken cancellationToken) => await messages.Reader.ReadAsync(cancellationToken);
    public Task<KodiJsonRpcCallResult> SendRequestAsync(string method, CancellationToken cancellationToken)
    {
        Requests.Add(method);
        return Task.FromResult(RequestResult(method));
    }
    public Task CloseAsync(CancellationToken cancellationToken)
    {
        Closed = true;
        IsConnected = false;
        messages.Writer.TryComplete();
        return Task.CompletedTask;
    }
    public ValueTask DisposeAsync() { IsConnected = false; return ValueTask.CompletedTask; }
}

sealed class NetworkDiscovery : IKodiNetworkDiscovery
{
    public int Calls { get; private set; }
    public Func<CancellationToken, Task<KodiDiscoveryResult>> Run { get; set; } = _ => throw new InvalidOperationException();
    public Task<KodiDiscoveryResult> SearchAsync(CancellationToken token) { Calls++; return Run(token); }
}


