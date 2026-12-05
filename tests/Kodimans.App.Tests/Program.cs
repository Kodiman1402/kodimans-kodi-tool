using System.IO;
using Kodimans.App;
using Kodimans.LocalAccess;

// Offline test doubles only; no Kodi or application configuration is read or written.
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
var installation = new KodiInstallation(KodiInstallationKind.Portable, @"C:\synthetic\Kodi", @"C:\synthetic\Kodi\portable_data\userdata", "21.3", null, null, null, Array.Empty<string>(), null);
KodiDetectionResult Success() => new(new[] { installation }, Array.Empty<KodiDetectionIssue>());
DirectorySizeResult Size(long bytes) => new(null, DirectorySizeState.Complete, bytes, 1, 0, Array.Empty<string>());
KodiDirectorySizes Sizes(long bytes) => new(Size(bytes), Size(0), Size(0));
var detector = new Detector();
var sizes = new SizeAnalyzer();
var profiles = new ProfileAnalyzer();
var configuration = new ConfigurationAnalyzer();
var addons = new AddonAnalyzer();
ShellViewModel Fresh() => new(detector, sizes, profiles, configuration, addons);

 tests.Add(("Scan zeigt injiziertes Ergebnis und aktiviert Folgeaktionen", async () => {
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh();
    Check(!vm.AnalyzeSizesCommand.CanExecute(null), "Größen vor Scan verfügbar");
    vm.ScanCommand.Execute(null);
    await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("1 Ergebnis"), "Scanstatus falsch");
    Check(vm.ScanResults.Contains("21.3") && vm.ScanResults.Contains(@"C:\synthetic\Kodi"), "Ergebnis fehlt");
    Check(vm.AnalyzeSizesCommand.CanExecute(null) && vm.AnalyzeProfilesCommand.CanExecute(null), "Folgeaktionen fehlen");
}));
 tests.Add(("Erneute Größenanalyse ersetzt alte Werte", async () => {
    detector.Run = (_, _) => Task.FromResult(Success());
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    long value = 117; sizes.Run = (_, _) => Task.FromResult(Sizes(value));
    vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("117 Bytes"), "Erster Messwert fehlt");
    value = 239; vm.AnalyzeSizesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("239 Bytes") && !vm.ScanResults.Contains("117 Bytes"), "Alte Messwerte blieben sichtbar");
}));
 tests.Add(("Scanfehler entfernt vorherige Ergebnisse", async () => {
    detector.Run = (_, _) => Task.FromResult(Success()); var vm = Fresh();
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    detector.Run = (_, _) => Task.FromException<KodiDetectionResult>(new IOException("synthetischer Fehler"));
    vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("fehlgeschlagen"), "Fehlerstatus fehlt");
    Check(!vm.AnalyzeSizesCommand.CanExecute(null) && !vm.ScanResults.Contains("21.3"), "Veraltete Installation blieb verfügbar");
}));
 tests.Add(("Abbruch eines laufenden Scans übernimmt kein Ergebnis", async () => {
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    detector.Run = async (_, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); return Success(); };
    var vm = Fresh(); vm.ScanCommand.Execute(null); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(vm.IsScanning && vm.CancelScanCommand.CanExecute(null), "Abbruch während Scan nicht verfügbar");
    vm.CancelScan(); await Until(() => !vm.IsScanning);
    Check(vm.ScanStatus.Contains("abgebrochen") && !vm.AnalyzeSizesCommand.CanExecute(null), "Abbruchstatus oder Zustand falsch");
}));
 tests.Add(("Profilanalyse gibt nur übergebene Profilwerte aus", async () => {
    detector.Run = (_, _) => Task.FromResult(Success());
    profiles.Run = (_, _) => Task.FromResult(new KodiProfileAnalysis(KodiProfileAnalysisState.Available, new[] { new KodiProfileInfo(3, "Testprofil") }, "Synthetisch"));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeProfilesCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("3: Testprofil") && vm.ScanResults.Contains("verfügbar"), "Profil fehlt");
}));
 tests.Add(("XML-Prüfung zeigt Einzelstatus und ersetzt alte Ergebnisse", async () => {
    detector.Run = (_, _) => Task.FromResult(Success());
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Invalid, "XML ungültig") });
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("sources.xml") && vm.ScanResults.Contains("XML ungültig"), "Einzelstatus fehlt");
    configuration.Run = (_, _) => Task.FromResult<IReadOnlyList<KodiXmlSyntaxResult>>(new[] { new KodiXmlSyntaxResult("sources.xml", KodiXmlSyntaxState.Valid, "Syntax gültig") });
    vm.AnalyzeConfigurationCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("Syntax gültig") && !vm.ScanResults.Contains("XML ungültig"), "Alte Prüfung blieb sichtbar");
}));
 tests.Add(("Add-on-Inventar zeigt begrenzte Metadaten", async () => {
    var item = installation with { AddonsDirectory = @"C:\synthetic\addons" };
    detector.Run = (_, _) => Task.FromResult(new KodiDetectionResult(new[] { item }, Array.Empty<KodiDetectionIssue>()));
    addons.Run = (_, _) => Task.FromResult(new KodiAddonInventory(AddonInventoryState.Complete,
        new[] { new KodiAddonInfo("plugin.video.example", "1.0", Array.Empty<KodiAddonDependency>()) }, 0, Array.Empty<string>()));
    var vm = Fresh(); vm.ScanCommand.Execute(null); await Until(() => !vm.IsScanning);
    vm.AnalyzeAddonsCommand.Execute(null); await Until(() => !vm.IsScanning);
    Check(vm.ScanResults.Contains("plugin.video.example") && vm.ScanResults.Contains("1.0"), "Inventar fehlt");
}));
int failed = 0;
foreach (var (name, run) in tests)
{
    try { await run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
Console.WriteLine(failed == 0 ? "Alle App-Diensttests bestanden." : $"{failed} App-Diensttest(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;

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

