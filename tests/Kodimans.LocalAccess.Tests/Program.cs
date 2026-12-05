using Kodimans.LocalAccess;
using Kodimans.Core;
using System.Security.Cryptography;

// Synthetic data only. Standard system paths may also be read by the detector.
var testRoot = Path.Combine(Path.GetTempPath(), "KodimansLocalTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testRoot);
int failed = 0;
try
{
    async Task Run(string name, Func<Task> test)
    {
        try { await test(); Console.WriteLine($"PASS {name}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
    }
    void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    string Dir(string name) { var p = Path.Combine(testRoot, name); Directory.CreateDirectory(p); return p; }
    void FileAt(string path, string content = "fixture") { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, content); }
    var globalData = Dir("global-data");
    FileAt(Path.Combine(globalData, "userdata", "guisettings.xml"), "<settings />");
    var detector = new KodiInstallationDetector([], globalData);
    var portable = Dir("portable");
    var data = Path.Combine(portable, "portable_data");
    FileAt(Path.Combine(portable, "kodi.exe"));
    var settings = Path.Combine(data, "userdata", "guisettings.xml");
    FileAt(settings, "<settings>synthetic</settings>");
    var expectedModifiedUtc = new DateTime(2020, 3, 4, 12, 30, 0, DateTimeKind.Utc);
    File.SetLastWriteTimeUtc(settings, expectedModifiedUtc);
    FileAt(Path.Combine(data, "kodi.log"), "synthetic log");
    Directory.CreateDirectory(Path.Combine(data, "userdata", "Database"));
    var dataOnly = Dir("user-data");
    FileAt(Path.Combine(dataOnly, "userdata", "profiles.xml"), "<profiles />");
    var executableOnly = Dir("executable-only");
    FileAt(Path.Combine(executableOnly, "kodi.exe"));
    var empty = Dir("empty");
    var absent = Path.Combine(testRoot, "absent");
    var hashBefore = SHA256.HashData(File.ReadAllBytes(settings));

    await Run("Fähigkeiten bleiben pro Gerät unabhängig", () => {
        var first = new KodiCapabilityProfile("first");
        var second = new KodiCapabilityProfile("second");
        first.Record(new(KodiCapability.JsonRpc, CapabilityState.Available, "Antwort erhalten"));
        Check(first.Get(KodiCapability.JsonRpc).State == CapabilityState.Available, "Beobachtung fehlt");
        Check(first.Get(KodiCapability.RemoteFileAccess).State == CapabilityState.NotChecked, "Dateizugriff unzulässig abgeleitet");
        Check(second.Get(KodiCapability.JsonRpc).State == CapabilityState.NotChecked, "Beobachtung auf anderes Gerät übertragen");
        return Task.CompletedTask;
    });
    await Run("Fähigkeit benötigt Begründung", () => {
        try { _ = new CapabilityObservation(KodiCapability.Backup, CapabilityState.Available, " "); throw new InvalidOperationException("Leere Begründung akzeptiert"); }
        catch (ArgumentException) { }
        return Task.CompletedTask;
    });
    await Run("Portable Merkmale und Metadaten", async () => {
        var result = await detector.DetectAsync([portable]);
        var item = result.Installations.Single(x => x.InstallationDirectory == portable);
        Check(item.Kind == KodiInstallationKind.Portable, "Installation nicht als portable erkannt");
        Check(item.UserDataDirectory == Path.Combine(data, "userdata"), "Falscher Userdata-Pfad");
        Check(item.DatabaseDirectory == Path.Combine(data, "userdata", "Database"), "Datenbankverzeichnis fehlt");
        Check(item.LogFiles.Contains(Path.Combine(data, "kodi.log")), "Logdatei fehlt");
    });
    await Run("Manuell gewähltes Benutzerverzeichnis", async () => {
        var result = await detector.DetectAsync([dataOnly]);
        Check(result.Installations.Any(x => x.Kind == KodiInstallationKind.UserDataOnly && x.UserDataDirectory == Path.Combine(dataOnly, "userdata")), "Benutzerverzeichnis nicht erkannt");
    });
    await Run("Direkt gewählter userdata-Ordner", async () => {
        var selected = Path.Combine(dataOnly, "userdata");
        var result = await detector.DetectAsync([selected]);
        var item = result.Installations.Single(x => string.Equals(x.UserDataDirectory, selected, StringComparison.OrdinalIgnoreCase));
        Check(item.Kind == KodiInstallationKind.UserDataOnly, "userdata nicht als Datenprofil erkannt");
        Check(item.InstallationDirectory is null, "Programmverzeichnis ohne Nachweis zugeordnet");
        Check(item.ProcessStatus == KodiProcessStatus.Unknown, "Prozessstatus ohne Programmverzeichnis behauptet");
    });
    await Run("Konfigurationsänderung als Metadatum", async () => {
        var result = await detector.DetectAsync([portable]);
        var item = result.Installations.Single(x => x.InstallationDirectory == portable);
        Check(item.ConfigurationModifiedUtc.TryGetValue("guisettings.xml", out var modified), "Änderungsdatum fehlt");
        Check(modified.UtcDateTime == File.GetLastWriteTimeUtc(settings), "Änderungsdatum stimmt nicht mit Datei überein");
        Check(modified.UtcDateTime == expectedModifiedUtc, "Festgelegtes Änderungsdatum ging verloren");
        Check(!item.ConfigurationModifiedUtc.ContainsKey("passwords.xml"), "Nicht vorhandene Konfiguration aufgeführt");
    });
    await Run("Unpassende und fehlende Verzeichnisse", async () => {
        var result = await detector.DetectAsync([empty, absent]);
        Check(!result.Installations.Any(x => x.InstallationDirectory == empty || x.UserDataDirectory.StartsWith(empty, StringComparison.OrdinalIgnoreCase)), "Leeres Verzeichnis falsch erkannt");
        Check(result.Issues.Any(x => x.Path == empty), "Leeres Verzeichnis nicht gemeldet");
        Check(result.Issues.Any(x => x.Path == absent), "Fehlendes Verzeichnis nicht gemeldet");
    });
    await Run("Manuell gewähltes Programm ohne portable Daten", async () => {
        var result = await detector.DetectAsync([executableOnly]);
        Check(!result.Installations.Any(x => x.InstallationDirectory == executableOnly), "Nicht verifizierte Profilzuordnung");
        Check(result.Issues.Any(x => x.Path == executableOnly), "Fehlende Profilzuordnung nicht gemeldet");
        Check(result.Installations.Any(x => x.Kind == KodiInstallationKind.UserDataOnly && x.UserDataDirectory == Path.Combine(globalData, "userdata")), "Synthetisches globales Profil nicht erkannt");
    });
    await Run("Doppelte Auswahl", async () => {
        var result = await detector.DetectAsync([portable, portable]);
        Check(result.Installations.Count(x => x.InstallationDirectory == portable) == 1, "Installation mehrfach ausgegeben");
    });
    await Run("Vorab abgebrochener Vorgang", async () => {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await detector.DetectAsync([portable], cts.Token); throw new InvalidOperationException("Abbruch nicht beachtet"); }
        catch (OperationCanceledException) { }
    });
    await Run("Testdaten bleiben unverändert", () => {
        Check(hashBefore.SequenceEqual(SHA256.HashData(File.ReadAllBytes(settings))), "Quelldatei verändert");
        return Task.CompletedTask;
    });
}
finally
{
    if (Directory.Exists(testRoot)) Directory.Delete(testRoot, recursive: true);
}
Console.WriteLine(failed == 0 ? "Alle Tests bestanden." : $"{failed} Test(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;



