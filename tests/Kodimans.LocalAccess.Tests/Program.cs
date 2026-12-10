using Kodimans.LocalAccess;
using Kodimans.Core;
using System.Security.Cryptography;

// Synthetic file-system fixtures only; system Kodi and Store paths are not probed.
var testRoot = Path.Combine(Path.GetTempPath(), "KodimansLocalTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testRoot);
int failed = 0;
int skipped = 0;
try
{
    async Task Run(string name, Func<Task> test)
    {
        try { await test(); Console.WriteLine($"PASS {name}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
    }
    async Task RunOptional(string name, Func<Task<bool>> test)
    {
        try
        {
            if (await test()) Console.WriteLine($"PASS {name}");
            else { skipped++; Console.WriteLine($"SKIP {name}: Reparse-Punkt konnte in dieser Umgebung nicht erstellt werden (Datei-Symlink benötigt SeCreateSymbolicLinkPrivilege oder Entwicklermodus)."); }
        }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
    }
    void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    string Dir(string name) { var p = Path.GetFullPath(Path.Combine(testRoot, name)); Directory.CreateDirectory(p); return p; }
    void FileAt(string path, string content = "fixture") { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, content); }
    // Ein Junction ist ebenfalls ein Reparse-Punkt (FileAttributes.ReparsePoint), benötigt aber kein
    // SeCreateSymbolicLinkPrivilege/Entwicklermodus. Erst wird ein echter symbolischer Link versucht,
    // sonst eine Junction; damit laufen die Verzeichnis-Reparse-Tests auch ohne Symlink-Recht echt.
    bool TryCreateDirectoryReparseLink(string link, string target)
    {
        try { Directory.CreateSymbolicLink(link, target); return true; }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException or NotSupportedException) { }
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe")
            {
                Arguments = $"/c mklink /J \"{link}\" \"{target}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process is null) return false;
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 && Directory.Exists(link);
        }
        catch { return false; }
    }
    var globalData = Dir("global-data");
    FileAt(Path.Combine(globalData, "userdata", "guisettings.xml"), "<settings />");
    var detector = new KodiInstallationDetector([], globalData, "");
    await Run("Erkennungshinweise enthalten keine Ausnahmeinhalte", async () =>
    {
        const string invalidPath = "SYNTHETIC_SECRET\0invalid";
        var testDetector = new KodiInstallationDetector([], globalData, invalidPath);
        var result = await testDetector.DetectAsync([invalidPath]);
        var matching = result.Issues.Where(x => x.Path == invalidPath).ToArray();
        Check(matching.Any(x => x.Message.StartsWith("Prüfung nicht möglich.")), "Hinweis auf ungültigen Auswahlpfad fehlt");
        Check(matching.Any(x => x.Message.StartsWith("Store-Pfad nicht prüfbar.")), "Hinweis auf ungültigen Store-Pfad fehlt");
        Check(matching.All(x => !x.Message.Contains("SYNTHETIC_SECRET") && !x.Message.Contains('\0')), "Ausnahmeinhalt im Hinweis ausgegeben");
    });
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

    var logAnalyzer = new KodiLogAnalyzer();
    await Run("Logs: beide Dateien und nur eindeutige Präfixe zählen", async () =>
    {
        var root = Dir("logs-count");
        var current = Path.Combine(root, "kodi.log");
        var old = Path.Combine(root, "kodi.old.log");
        FileAt(current, "2026-12-06 12:34:56.123 T:123    error <general>: secret-log-password\n" +
            "2026-12-06 12:34:57.123 T:123 warning <general>: smb://user:password@host/test\n" +
            "2026-12-06 12:34:58.123 T:3 INFO <general>: test\n" +
            "Fortsetzung mit error <general>: darf nicht zählen\n" +
            "2026-12-06 12:34:59.123 T:3 debug <general>: error <general>: nur debug\n");
        FileAt(old, "2026-12-05 12:00:00.001 T:999 fatal <general>: value\n");
        var before = SHA256.HashData(File.ReadAllBytes(current));
        var result = await logAnalyzer.AnalyzeAsync(root);
        Check(result.Count == 2 && result[0].FileName == "kodi.log" && result[1].FileName == "kodi.old.log", "Feste Logdateien fehlen");
        Check(result[0].State == KodiLogState.Complete && result[0].LinesExamined == 5 && result[0].ErrorCount == 1 && result[0].WarningCount == 1 && result[0].InfoCount == 1 && result[0].DebugCount == 1, "Präfixzählung falsch");
        Check(result[1].State == KodiLogState.Complete && result[1].FatalCount == 1, "Altes Log fehlt");
        var text = System.Text.Json.JsonSerializer.Serialize(result);
        Check(!text.Contains("secret-log-password") && !text.Contains("smb:") && !text.Contains("user:password"), "Loginhalt ausgegeben");
        Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(current))), "Logdatei verändert");
    });
    await Run("Logs: fehlende Dateien und ungültiger Datenstamm", async () =>
    {
        var root = Dir("logs-missing");
        var result = await logAnalyzer.AnalyzeAsync(root);
        Check(result.All(x => x.State == KodiLogState.Missing), "Fehlende Logs nicht gemeldet");
        var invalid = await logAnalyzer.AnalyzeAsync("");
        Check(invalid.All(x => x.State == KodiLogState.Unavailable), "Fehlender Datenstamm nicht gemeldet");
    });
    await Run("Logs: Byte- und Zeilenlimit kennzeichnen unvollständiges Ergebnis", async () =>
    {
        var root = Dir("logs-limits");
        FileAt(Path.Combine(root, "kodi.log"), string.Concat(Enumerable.Repeat("2026-12-06 12:00:00.000 T:1 error <general>: x\n", 10001)));
        FileAt(Path.Combine(root, "kodi.old.log"), new string('x', 1024 * 1024 + 1));
        var result = await logAnalyzer.AnalyzeAsync(root);
        Check(result[0].State == KodiLogState.Partial && result[0].LinesExamined == 10000 && result[0].ErrorCount == 10000, "Zeilenlimit falsch");
        Check(result[1].State == KodiLogState.Partial && result[1].LinesExamined == 0, "Byte-Limit oder abgeschnittene Zeile falsch");
    });
    await Run("Logs: Abbruch vor Start", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await logAnalyzer.AnalyzeAsync(Dir("logs-cancel"), cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });

    var addonAnalyzer = new KodiAddonInventoryAnalyzer();
    await Run("Add-ons: Pflicht- und optionale Abhängigkeiten", async () =>
    {
        var root = Dir("addon-valid");
        var path = Path.Combine(root, "plugin.example", "addon.xml");
        FileAt(path, "<addon id=\"plugin.example\" version=\"1.2.3\"><requires><import addon=\"xbmc.python\" version=\"3.0.0\"/><import addon=\"script.optional\" optional=\"true\"/></requires><extension point=\"example\"><import addon=\"not.a.dependency\"/></extension></addon>");
        var before = SHA256.HashData(File.ReadAllBytes(path));
        var result = await addonAnalyzer.AnalyzeAsync(root);
        var addon = result.Addons.Single();
        Check(result.State == AddonInventoryState.Complete && addon.Id == "plugin.example" && addon.Version == "1.2.3", "Add-on-Metadaten falsch");
        Check(addon.Dependencies.Count == 2, "Falsche Anzahl Abhängigkeiten oder Import außerhalb requires erfasst");
        Check(addon.Dependencies.Any(x => x.Id == "xbmc.python" && x.MinimumVersion == "3.0.0" && !x.Optional), "Pflichtabhängigkeit falsch");
        Check(addon.Dependencies.Any(x => x.Id == "script.optional" && x.MinimumVersion is null && x.Optional), "Optionale Abhängigkeit falsch");
        Check(result.Notices.Any(x => x.Contains("Versionsangabe fehlt")), "Fehlende Mindestversion nicht erläutert");
        Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))), "Manifest verändert");
    });
    await Run("Add-ons: Anzeigename gelesen und unzulässige Namen verworfen", async () =>
    {
        var root = Dir("addon-name");
        FileAt(Path.Combine(root, "named", "addon.xml"), "<addon id=\"plugin.named\" name=\"Beispiel Add-on\" version=\"1.0\"><requires /></addon>");
        FileAt(Path.Combine(root, "control", "addon.xml"), "<addon id=\"plugin.control\" name=\"Zeile&#10;Umbruch\" version=\"1.0\"><requires /></addon>");
        var result = await addonAnalyzer.AnalyzeAsync(root);
        Check(result.Addons.Single(a => a.Id == "plugin.named").Name == "Beispiel Add-on", "Anzeigename nicht gelesen");
        Check(result.Addons.Single(a => a.Id == "plugin.control").Name is null, "Steuerzeichen im Anzeigenamen nicht verworfen");
    });

    await Run("Add-ons: fehlende Manifeste und Versionen werden eingeordnet", async () =>
    {
        var root = Dir("addon-missing-metadata");
        Directory.CreateDirectory(Path.Combine(root, "unclassified"));
        FileAt(Path.Combine(root, "valid", "addon.xml"), "<addon id=\"plugin.noversion\"><requires><import addon=\"script.noversion\"/></requires></addon>");
        var result = await addonAnalyzer.AnalyzeAsync(root);
        Check(result.State == AddonInventoryState.Partial && result.Skipped == 1, "Fehlendes Manifest nicht als ungeklärt erfasst");
        Check(result.Addons.Single().Version is null && result.Addons.Single().Dependencies.Single().MinimumVersion is null, "Fehlende Versionen falsch ergänzt");
        Check(result.Notices.Any(x => x.Contains("ohne addon.xml") && x.Contains("nicht eingeordnet")), "Fehlendes Manifest nicht erläutert");
        Check(result.Notices.Any(x => x.Contains("Versionsangabe fehlt") && x.Contains("nicht geprüft")), "Fehlende Version nicht erläutert");
    });
    await Run("Add-ons: fehlerhaftes XML und Geheimnis", async () =>
    {
        var root = Dir("addon-invalid");
        FileAt(Path.Combine(root, "bad", "addon.xml"), "<addon id=\"plugin.bad\"><secret>secret-addon-password</addon>");
        var result = await addonAnalyzer.AnalyzeAsync(root);
        Check(result.State == AddonInventoryState.Partial && result.Skipped > 0 && result.Addons.Count == 0, "Ungültiges Manifest nicht als unvollständig markiert");
        Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("secret-addon-password"), "Geheimnis ausgegeben");
    });
    await Run("Add-ons: DTD und externe Entitäten verboten", async () =>
    {
        var root = Dir("addon-xxe");
        var secretPath = Path.Combine(testRoot, "addon-external-secret.txt");
        FileAt(secretPath, "secret-addon-xxe");
        var uri = new Uri(secretPath).AbsoluteUri;
        FileAt(Path.Combine(root, "bad", "addon.xml"), $"<!DOCTYPE addon [<!ENTITY ext SYSTEM \"{uri}\">]><addon id=\"plugin.bad\">&ext;</addon>");
        var result = await addonAnalyzer.AnalyzeAsync(root);
        var serialized = System.Text.Json.JsonSerializer.Serialize(result);
        Check(result.State == AddonInventoryState.Partial && result.Skipped > 0 && result.Addons.Count == 0, "DTD/XXE akzeptiert");
        Check(!serialized.Contains("secret-addon-xxe") && !serialized.Contains(uri), "Externe Daten oder Pfad ausgegeben");
    });
    await Run("Add-ons: Größenlimit", async () =>
    {
        var root = Dir("addon-large");
        FileAt(Path.Combine(root, "large", "addon.xml"), "<addon id=\"plugin.large\">" + new string('x', 1024 * 1024) + "</addon>");
        var result = await addonAnalyzer.AnalyzeAsync(root);
        Check(result.State == AddonInventoryState.Partial && result.Skipped > 0 && result.Addons.Count == 0, "Überdimensioniertes Manifest akzeptiert");
    });
    await Run("Add-ons: fehlender Pfad", async () =>
    {
        var result = await addonAnalyzer.AnalyzeAsync(Path.Combine(testRoot, "addon-absent"));
        Check(result.State == AddonInventoryState.Unavailable && result.Addons.Count == 0, "Fehlender Pfad falsch bewertet");
    });
    await Run("Add-ons: vorzeitiger Abbruch", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await addonAnalyzer.AnalyzeAsync(Dir("addon-cancel"), cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });

    await Run("Profil und XML: Provider meldet verweigertes Öffnen ohne Fehlerinhalt", async () =>
    {
        var root = Path.Combine(testRoot, "provider-denied", "userdata");
        var profileFs = new SourcesFileSystemDouble(_ => FileAttributes.Normal,
            _ => throw new UnauthorizedAccessException("synthetic-secret"));
        var profile = await new KodiProfileAnalyzer(profileFs).AnalyzeAsync(root);
        Check(profile.State == KodiProfileAnalysisState.Unavailable && profileFs.Opens == 1, "Profilzugriff nicht als nicht verfügbar eingeordnet");
        Check(!profile.Message.Contains("synthetic-secret"), "Profilfehler enthüllt Ausnahmeinhalt");
        var configFs = new SourcesFileSystemDouble(_ => FileAttributes.Normal,
            _ => throw new UnauthorizedAccessException("synthetic-secret"));
        var config = await new KodiConfigurationSyntaxAnalyzer(configFs).AnalyzeAsync(root);
        Check(config.Count == 6 && config.All(x => x.State == KodiXmlSyntaxState.Unavailable) && configFs.Opens == 6, "XML-Zugriff nicht als nicht verfügbar eingeordnet");
        Check(config.All(x => !x.Message.Contains("synthetic-secret")), "XML-Fehler enthüllt Ausnahmeinhalt");
    });
    await Run("Profil und XML: Provider stoppt bei Reparse-Vorfahren vor dem Öffnen", async () =>
    {
        var root = Path.GetFullPath(Path.Combine(testRoot, "provider-link", "userdata"));
        var link = Path.GetDirectoryName(root)!;
        SourcesFileSystemDouble CreateFs() => new(path =>
            string.Equals(path, link, StringComparison.OrdinalIgnoreCase)
                ? FileAttributes.Directory | FileAttributes.ReparsePoint : FileAttributes.Directory);
        var profileFs = CreateFs();
        var profile = await new KodiProfileAnalyzer(profileFs).AnalyzeAsync(root);
        Check(profile.State == KodiProfileAnalysisState.Unavailable && profileFs.Opens == 0, "Profil über Verweis geöffnet");
        Check(profileFs.AttributePaths.Last().Equals(link, StringComparison.OrdinalIgnoreCase) && !profileFs.AttributePaths.Contains(root, StringComparer.OrdinalIgnoreCase), "Profilpfad nicht von Wurzel nach unten geprüft");
        var configFs = CreateFs();
        var config = await new KodiConfigurationSyntaxAnalyzer(configFs).AnalyzeAsync(root);
        Check(config.All(x => x.State == KodiXmlSyntaxState.Unavailable) && configFs.Opens == 0, "XML über Verweis geöffnet");
        Check(!configFs.AttributePaths.Contains(root, StringComparer.OrdinalIgnoreCase), "XML-Kind vor Verweis angefasst");
    });
    await Run("Profil und XML: injizierter Provider liest nur aus übergebenem Stream", async () =>
    {
        var root = Path.Combine(testRoot, "provider-memory", "userdata");
        var fs = new SourcesFileSystemDouble(_ => FileAttributes.Normal, path => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            Path.GetFileName(path) == "profiles.xml" ? "<profiles><profile><id>1</id><name>Test</name></profile></profiles>" : "<settings />")));
        var profile = await new KodiProfileAnalyzer(fs).AnalyzeAsync(root);
        var config = await new KodiConfigurationSyntaxAnalyzer(fs).AnalyzeAsync(root);
        Check(profile.State == KodiProfileAnalysisState.Available && profile.Profiles.Count == 1, "Profil aus Teststream nicht gelesen");
        Check(config.Count == 6 && config.All(x => x.State == KodiXmlSyntaxState.Valid) && fs.Opens == 7, "XML aus Teststreams nicht gelesen");
    });

    var profileAnalyzer = new KodiProfileAnalyzer();
    await Run("Profile: gültige Einträge ohne sensible Felder", async () =>
    {
        var root = Dir("profile-valid");
        var path = Path.Combine(root, "profiles.xml");
        FileAt(path, "<profiles><profile><id>0</id><name>Master</name><directory>secret-test-path</directory><lockcode>secret-test-password</lockcode></profile><profile><id>7</id><name>Familie</name></profile></profiles>");
        var before = SHA256.HashData(File.ReadAllBytes(path));
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiProfileAnalysisState.Available && result.Profiles.Count == 2, "Gültige Profile nicht vollständig erkannt");
        Check(result.Profiles[0].Id == 0 && result.Profiles[0].Name == "Master" && result.Profiles[1].Id == 7, "Profilinformationen falsch");
        var serialized = System.Text.Json.JsonSerializer.Serialize(result);
        Check(!serialized.Contains("secret-test-password") && !serialized.Contains("secret-test-path"), "Sensible Profilinformationen ausgegeben");
        Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))), "Profilquelldatei verändert");
    });
    await Run("Profile: ungültige Einträge bleiben unvollständig", async () =>
    {
        var root = Dir("profile-partial");
        FileAt(Path.Combine(root, "profiles.xml"), "<profiles><profile><id>0</id><name>Master</name></profile><profile><id>0</id><name>Duplikat</name></profile><profile><id>n/a</id><name>Fehler</name></profile></profiles>");
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiProfileAnalysisState.Partial && result.Profiles.Count == 1, "Fehlerhafte Profile nicht als unvollständig behandelt");
    });
    await Run("Profile: verschachtelte Sperrdaten sind kein Profilname", async () =>
    {
        var root = Dir("profile-nested-lock");
        FileAt(Path.Combine(root, "profiles.xml"), "<profiles><profile><id>0</id><name>Master</name></profile><profile><id>1</id><name><lockcode>secret-nested-lock</lockcode></name></profile></profiles>");
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("secret-nested-lock"), "Verschachtelter Sperrcode ausgegeben");
        Check(!result.Profiles.Any(x => x.Id == 1), "Verschachteltes Element als Profilname akzeptiert");
        Check(result.State == KodiProfileAnalysisState.Partial, "Ungültiger Eintrag nicht als teilweise gekennzeichnet");
    });
    await Run("Profile: fehlerhaftes XML wird abgelehnt", async () =>
    {
        var root = Dir("profile-invalid");
        FileAt(Path.Combine(root, "profiles.xml"), "<profiles><profile><id>0</id>");
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiProfileAnalysisState.Invalid && result.Profiles.Count == 0, "Defektes XML nicht abgelehnt");
    });
    await Run("Profile: DTD und externe Entitäten werden abgelehnt", async () =>
    {
        var root = Dir("profile-xxe");
        var secretPath = Path.Combine(root, "synthetic-secret.txt");
        FileAt(secretPath, "secret-test-xxe");
        var secretUri = new Uri(secretPath).AbsoluteUri;
        FileAt(Path.Combine(root, "profiles.xml"), $"<!DOCTYPE profiles [<!ENTITY xxe SYSTEM \"{secretUri}\">]><profiles><profile><id>0</id><name>&xxe;</name></profile></profiles>");
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiProfileAnalysisState.Invalid && result.Profiles.Count == 0, "DTD/XXE nicht abgelehnt");
        Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("secret-test-xxe"), "Externe Testdaten ausgegeben");
    });
    await Run("Profile: fehlende Datei ist nicht verfügbar", async () =>
    {
        var result = await profileAnalyzer.AnalyzeAsync(Dir("profile-missing"));
        Check(result.State == KodiProfileAnalysisState.Unavailable && result.Profiles.Count == 0, "Fehlende Datei falsch bewertet");
    });
    await Run("Profile: Größenlimit wird durchgesetzt", async () =>
    {
        var root = Dir("profile-large");
        FileAt(Path.Combine(root, "profiles.xml"), "<profiles>" + new string('x', 1024 * 1024) + "</profiles>");
        var result = await profileAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiProfileAnalysisState.Invalid && result.Profiles.Count == 0, "Zu große Datei akzeptiert");
    });
    await Run("Profile: vorzeitiger Abbruch", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await profileAnalyzer.AnalyzeAsync(Dir("profile-cancel"), cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });

    var sourcesAnalyzer = new KodiSourcesAnalyzer();
    await Run("Quellen: injizierter Dateisystem-Provider meldet fehlende und gesperrte Datei", async () =>
    {
        var root = Path.Combine(testRoot, "provider-synthetic");
        var missing = new SourcesFileSystemDouble(path =>
            Path.GetFileName(path) == "sources.xml" ? throw new FileNotFoundException("secret-path") : FileAttributes.Directory);
        var missingResult = await new KodiSourcesAnalyzer(missing).AnalyzeAsync(root);
        Check(missingResult.State == KodiSourcesAnalysisState.Missing && missing.Opens == 0, "Fehlende Datei falsch bewertet oder geöffnet");
        var denied = new SourcesFileSystemDouble(path =>
            Path.GetFileName(path) == "sources.xml" ? FileAttributes.Normal : FileAttributes.Directory,
            _ => throw new UnauthorizedAccessException("secret-denied"));
        var deniedResult = await new KodiSourcesAnalyzer(denied).AnalyzeAsync(root);
        Check(deniedResult.State == KodiSourcesAnalysisState.Unavailable && denied.Opens == 1, "Zugriffsfehler falsch bewertet");
        Check(!System.Text.Json.JsonSerializer.Serialize(deniedResult).Contains("secret-denied"), "Fehlerinhalt ausgegeben");
    });
    await Run("Quellen: Provider prüft Vorfahren von Wurzel nach unten vor dem Öffnen", async () =>
    {
        var root = Path.Combine(testRoot, "synthetic-parent", "userdata");
        var link = Path.GetDirectoryName(root)!;
        var fake = new SourcesFileSystemDouble(path =>
            string.Equals(path, link, StringComparison.OrdinalIgnoreCase) ? FileAttributes.Directory | FileAttributes.ReparsePoint : FileAttributes.Directory);
        var result = await new KodiSourcesAnalyzer(fake).AnalyzeAsync(root);
        Check(result.State == KodiSourcesAnalysisState.Unavailable && fake.Opens == 0, "Reparse-Vorfahre nicht verweigert");
        Check(fake.AttributePaths.Count >= 2 && fake.AttributePaths.Last().Equals(link, StringComparison.OrdinalIgnoreCase), "Abbruch nicht beim Vorfahren");
        Check(!fake.AttributePaths.Contains(root, StringComparer.OrdinalIgnoreCase), "Kind vor geprüftem Vorfahren angefasst");
    });
    await Run("Quellen: Kategorien und direkte Einträge ohne Inhalte", async () =>
    {
        var root = Dir("sources-valid");
        var path = Path.Combine(root, "sources.xml");
        FileAt(path, "<sources><video><default pathversion=\"1\">secret-default</default><source><name>secret-name</name><path>smb://user:secret-password@host/share</path><path>second-secret-path</path><other><source/></other></source><source/></video><music><source/></music><pictures/></sources>");
        var before = SHA256.HashData(File.ReadAllBytes(path));
        var result = await sourcesAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiSourcesAnalysisState.Available, "Gültige Struktur nicht erkannt");
        Check(result.Categories.Single(x => x.Category == "video").Count == 2 && result.Categories.Single(x => x.Category == "music").Count == 1 && result.Categories.Single(x => x.Category == "pictures").Count == 0, "Direkte Quellen falsch gezählt");
        Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("secret"), "Vertraulicher Quelleninhalt ausgegeben");
        Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))), "sources.xml verändert");
    });
    await Run("Quellen: unbekannte und doppelte Kategorien unvollständig", async () =>
    {
        var root = Dir("sources-partial");
        FileAt(Path.Combine(root, "sources.xml"), "<sources><video><source/></video><video><source/></video><secret-category><source/></secret-category><music><unexpected/></music></sources>");
        var result = await sourcesAnalyzer.AnalyzeAsync(root);
        Check(result.State == KodiSourcesAnalysisState.Partial && result.Categories.Single(x => x.Category == "video").Count == 2, "Abweichende Struktur falsch bewertet");
        Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("secret-category"), "Unbekannter Name ausgegeben");
    });
    await Run("Quellen: fehlerhaftes XML und DTD ohne Inhaltsausgabe", async () =>
    {
        var root = Dir("sources-invalid");
        var path = Path.Combine(root, "sources.xml");
        foreach (var xml in new[] { "<sources><video><source>secret</video>", "<!DOCTYPE sources [<!ENTITY x SYSTEM 'file:///secret'>]><sources>&x;</sources>", "<wrong/>" })
        {
            FileAt(path, xml);
            var result = await sourcesAnalyzer.AnalyzeAsync(root);
            Check(result.State == KodiSourcesAnalysisState.Invalid && result.Categories.Count == 0 && !System.Text.Json.JsonSerializer.Serialize(result).Contains("secret"), "Unsicheres oder falsches XML akzeptiert");
        }
    });
    await Run("Quellen: fehlend, Größenlimit und Abbruch", async () =>
    {
        var root = Dir("sources-limits");
        Check((await sourcesAnalyzer.AnalyzeAsync(root)).State == KodiSourcesAnalysisState.Missing, "Fehlende Datei falsch bewertet");
        FileAt(Path.Combine(root, "sources.xml"), "<sources>" + new string('x', 4 * 1024 * 1024) + "</sources>");
        Check((await sourcesAnalyzer.AnalyzeAsync(root)).State == KodiSourcesAnalysisState.TooLarge, "Größenlimit nicht eingehalten");
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await sourcesAnalyzer.AnalyzeAsync(root, cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });

    var configAnalyzer = new KodiConfigurationSyntaxAnalyzer();
    await Run("Konfiguration: gültige und fehlende XML-Dateien", async () =>
    {
        var root = Dir("config-valid");
        var path = Path.Combine(root, "guisettings.xml");
        FileAt(path, "<settings><value>secret-config-value</value></settings>");
        var before = SHA256.HashData(File.ReadAllBytes(path));
        var results = await configAnalyzer.AnalyzeAsync(root);
        Check(results.Count == 6, "Unerwartete Anzahl geprüfter Dateinamen");
        Check(results.Single(x => x.FileName == "guisettings.xml").State == KodiXmlSyntaxState.Valid, "Gültiges XML nicht erkannt");
        Check(results.Single(x => x.FileName == "sources.xml").State == KodiXmlSyntaxState.Missing, "Fehlende Datei falsch bewertet");
        Check(!System.Text.Json.JsonSerializer.Serialize(results).Contains("secret-config-value"), "Konfigurationsinhalt ausgegeben");
        Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))), "Konfigurationsquelle verändert");
    });
    await Run("Konfiguration: fehlerhaftes XML ohne Geheimnisausgabe", async () =>
    {
        var root = Dir("config-malformed");
        FileAt(Path.Combine(root, "passwords.xml"), "<passwords><secret>secret-malformed-password</passwords>");
        var results = await configAnalyzer.AnalyzeAsync(root);
        Check(results.Single(x => x.FileName == "passwords.xml").State == KodiXmlSyntaxState.Invalid, "Fehlerhaftes XML akzeptiert");
        Check(!System.Text.Json.JsonSerializer.Serialize(results).Contains("secret-malformed-password"), "Geheimnis in Diagnose ausgegeben");
    });
    await Run("Konfiguration: DTD und externe Entitäten abgelehnt", async () =>
    {
        var root = Dir("config-xxe");
        var secretPath = Path.Combine(root, "external-secret.txt");
        FileAt(secretPath, "secret-config-xxe");
        var uri = new Uri(secretPath).AbsoluteUri;
        FileAt(Path.Combine(root, "sources.xml"), $"<!DOCTYPE sources [<!ENTITY ext SYSTEM \"{uri}\">]><sources>&ext;</sources>");
        var results = await configAnalyzer.AnalyzeAsync(root);
        Check(results.Single(x => x.FileName == "sources.xml").State == KodiXmlSyntaxState.Invalid, "DTD/XXE akzeptiert");
        var text = System.Text.Json.JsonSerializer.Serialize(results);
        Check(!text.Contains("secret-config-xxe") && !text.Contains(uri), "Externe Testdaten oder Pfad ausgegeben");
    });
    await Run("Konfiguration: Größenlimit und Abbruch", async () =>
    {
        var root = Dir("config-large");
        FileAt(Path.Combine(root, "advancedsettings.xml"), "<settings>" + new string('x', 4 * 1024 * 1024) + "</settings>");
        var results = await configAnalyzer.AnalyzeAsync(root);
        Check(results.Single(x => x.FileName == "advancedsettings.xml").State == KodiXmlSyntaxState.TooLarge, "Zu große Datei nicht abgelehnt");
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await configAnalyzer.AnalyzeAsync(root, cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });

    await Run("Fähigkeiten bleiben pro Gerät unabhängig", () =>
    {
        var first = new KodiCapabilityProfile("first");
        var second = new KodiCapabilityProfile("second");
        first.Record(new(KodiCapability.JsonRpc, CapabilityState.Available, "Antwort erhalten"));
        Check(first.Get(KodiCapability.JsonRpc).State == CapabilityState.Available, "Beobachtung fehlt");
        Check(first.Get(KodiCapability.RemoteFileAccess).State == CapabilityState.NotChecked, "Dateizugriff unzulässig abgeleitet");
        Check(second.Get(KodiCapability.JsonRpc).State == CapabilityState.NotChecked, "Beobachtung auf anderes Gerät übertragen");
        return Task.CompletedTask;
    });
    await Run("Fähigkeit benötigt Begründung", () =>
    {
        try { _ = new CapabilityObservation(KodiCapability.Backup, CapabilityState.Available, " "); throw new InvalidOperationException("Leere Begründung akzeptiert"); }
        catch (ArgumentException) { }
        return Task.CompletedTask;
    });
    await Run("Portable Merkmale und Metadaten", async () =>
    {
        var result = await detector.DetectAsync([portable]);
        var item = result.Installations.Single(x => x.InstallationDirectory == portable);
        Check(item.Kind == KodiInstallationKind.Portable, "Installation nicht als portable erkannt");
        Check(item.UserDataDirectory == Path.Combine(data, "userdata"), "Falscher Userdata-Pfad");
        Check(item.DatabaseDirectory == Path.Combine(data, "userdata", "Database"), "Datenbankverzeichnis fehlt");
        Check(item.LogFiles.Contains(Path.Combine(data, "kodi.log")), "Logdatei fehlt");
    });
    await Run("Manuell gewähltes Benutzerverzeichnis", async () =>
    {
        var result = await detector.DetectAsync([dataOnly]);
        Check(result.Installations.Any(x => x.Kind == KodiInstallationKind.UserDataOnly && x.UserDataDirectory == Path.Combine(dataOnly, "userdata")), "Benutzerverzeichnis nicht erkannt");
    });
    await Run("Direkt gewählter userdata-Ordner", async () =>
    {
        var selected = Path.Combine(dataOnly, "userdata");
        var result = await detector.DetectAsync([selected]);
        var item = result.Installations.Single(x => string.Equals(x.UserDataDirectory, selected, StringComparison.OrdinalIgnoreCase));
        Check(item.Kind == KodiInstallationKind.UserDataOnly, "userdata nicht als Datenprofil erkannt");
        Check(item.InstallationDirectory is null, "Programmverzeichnis ohne Nachweis zugeordnet");
        Check(item.ProcessStatus == KodiProcessStatus.Unknown, "Prozessstatus ohne Programmverzeichnis behauptet");
    });
    await Run("Konfigurationsänderung als Metadatum", async () =>
    {
        var result = await detector.DetectAsync([portable]);
        var item = result.Installations.Single(x => x.InstallationDirectory == portable);
        Check(item.ConfigurationModifiedUtc.TryGetValue("guisettings.xml", out var modified), "Änderungsdatum fehlt");
        Check(modified.UtcDateTime == File.GetLastWriteTimeUtc(settings), "Änderungsdatum stimmt nicht mit Datei überein");
        Check(modified.UtcDateTime == expectedModifiedUtc, "Festgelegtes Änderungsdatum ging verloren");
        Check(!item.ConfigurationModifiedUtc.ContainsKey("passwords.xml"), "Nicht vorhandene Konfiguration aufgeführt");
    });
    await Run("Unpassende und fehlende Verzeichnisse", async () =>
    {
        var result = await detector.DetectAsync([empty, absent]);
        Check(!result.Installations.Any(x => x.InstallationDirectory == empty || x.UserDataDirectory?.StartsWith(empty, StringComparison.OrdinalIgnoreCase) == true), "Leeres Verzeichnis falsch erkannt");
        Check(result.Issues.Any(x => x.Path == empty), "Leeres Verzeichnis nicht gemeldet");
        Check(result.Issues.Any(x => x.Path == absent), "Fehlendes Verzeichnis nicht gemeldet");
    });
    await Run("Manuell gewähltes Programm ohne portable Daten", async () =>
    {
        var result = await detector.DetectAsync([executableOnly]);
        var program = result.Installations.Single(x => x.InstallationDirectory == executableOnly);
        Check(program.Kind == KodiInstallationKind.InstallationOnly && program.UserDataDirectory is null, "Programm oder Profilzuordnung falsch erkannt");
        Check(program.AddonsDirectory is null && program.DatabaseDirectory is null && program.ThumbnailsDirectory is null && program.LogFiles.Count == 0, "Nicht nachgewiesene Datenpfade zugeordnet");
        Check(!string.IsNullOrWhiteSpace(program.AssociationNote), "Fehlende Profilzuordnung nicht erläutert");
        var profile = result.Installations.Single(x => x.Kind == KodiInstallationKind.UserDataOnly && x.UserDataDirectory == Path.Combine(globalData, "userdata"));
        Check(profile.InstallationDirectory is null, "Globalem Profil ohne Nachweis ein Programm zugeordnet");
    });
    await Run("Direkt gewählte kodi.exe wird dedupliziert", async () =>
    {
        var result = await detector.DetectAsync([Path.Combine(executableOnly, "kodi.exe"), executableOnly]);
        var matches = result.Installations.Where(x => x.InstallationDirectory == executableOnly).ToList();
        Check(matches.Count == 1 && matches[0].Kind == KodiInstallationKind.InstallationOnly, "Direkt gewählte Programmdatei fehlt oder wurde doppelt erfasst");
        Check(matches[0].UserDataDirectory is null, "Programmdatei fälschlich einem Profil zugeordnet");
        Check(result.Installations.Any(x => x.Kind == KodiInstallationKind.UserDataOnly && x.InstallationDirectory is null && x.UserDataDirectory == Path.Combine(globalData, "userdata")), "Globales Profil nicht getrennt aufgeführt");
    });
    await Run("Doppelte Auswahl", async () =>
    {
        var result = await detector.DetectAsync([portable, portable]);
        Check(result.Installations.Count(x => x.InstallationDirectory == portable) == 1, "Installation mehrfach ausgegeben");
    });
    await Run("Programmverzeichnisse mit und ohne Separator deduplizieren", async () =>
    {
        var standard = Dir("separator-standard");
        FileAt(Path.Combine(standard, "kodi.exe"));
        var standardDetector = new KodiInstallationDetector([standard], globalData, "");
        foreach (var choices in new[] { new[] { standard, standard + Path.DirectorySeparatorChar }, new[] { standard + Path.DirectorySeparatorChar, standard } })
        {
            var result = await standardDetector.DetectAsync(choices);
            var matches = result.Installations.Where(x => string.Equals(x.InstallationDirectory?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), standard, StringComparison.OrdinalIgnoreCase)).ToList();
            Check(matches.Count == 1 && matches[0].Kind == KodiInstallationKind.Standard, "Standardpfad mit Separator mehrfach oder falsch erkannt");
        }
        foreach (var choices in new[] { new[] { portable, portable + Path.DirectorySeparatorChar }, new[] { portable + Path.DirectorySeparatorChar, portable } })
        {
            var result = await detector.DetectAsync(choices);
            var matches = result.Installations.Where(x => string.Equals(x.InstallationDirectory?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), portable, StringComparison.OrdinalIgnoreCase)).ToList();
            Check(matches.Count == 1 && matches[0].Kind == KodiInstallationKind.Portable, "Portabler Pfad mit Separator mehrfach oder falsch erkannt");
        }
    });
    await Run("Direkt gewähltes Unterprofil nur anhand von Merkmalen", async () =>
    {
        var userdata = Dir("subprofile-fixture/userdata");
        FileAt(Path.Combine(userdata, "profiles.xml"), "<profiles><profile><id>1</id><name>Synthetic</name></profile></profiles>");
        var sub = Path.Combine(userdata, "profiles", "Family");
        FileAt(Path.Combine(sub, "guisettings.xml"), "<settings />");
        var result = await detector.DetectAsync([sub, sub + Path.DirectorySeparatorChar]);
        var matches = result.Installations.Where(x => string.Equals(x.UserDataDirectory, sub, StringComparison.OrdinalIgnoreCase)).ToList();
        Check(matches.Count == 1 && matches[0].Kind == KodiInstallationKind.SubProfile, "Unterprofil nicht erkannt oder doppelt ausgegeben");
        var item = matches[0];
        Check(item.InstallationDirectory is null && item.AddonsDirectory is null && item.DatabaseDirectory is null && item.ProcessStatus == KodiProcessStatus.Unknown, "Programm, Rechte oder weitere Pfade ohne Nachweis zugeordnet");
        Check(item.AssociationNote is not null && item.AssociationNote.Contains("nicht geprüft"), "Ungeprüfte Registrierung nicht erläutert");
    });
    await Run("Unvollständige und unpassende Unterprofilstruktur", async () =>
    {
        var userdata = Dir("subprofile-invalid/userdata");
        var noMarker = Dir("subprofile-invalid/userdata/profiles/no-marker");
        var noRegistry = Dir("subprofile-no-registry/userdata/profiles/no-registry");
        FileAt(Path.Combine(noRegistry, "sources.xml"), "<sources />");
        FileAt(Path.Combine(userdata, "profiles.xml"), "<profiles />");
        var wrong = Dir("subprofile-invalid/wrong/profiles/wrong");
        FileAt(Path.Combine(wrong, "guisettings.xml"), "<settings />");
        var result = await detector.DetectAsync([noMarker, noRegistry, wrong]);
        Check(!result.Installations.Any(x => x.Kind == KodiInstallationKind.SubProfile && (x.UserDataDirectory == noMarker || x.UserDataDirectory == noRegistry || x.UserDataDirectory == wrong)), "Unvollständige oder unpassende Struktur als Unterprofil erkannt");
        Check(result.Issues.Any(x => x.Path == noMarker) && result.Issues.Any(x => x.Path == noRegistry) && result.Issues.Any(x => x.Path == wrong), "Nicht erkannte Struktur nicht gemeldet");
    });
    await Run("Unterprofil: vorab abgebrochene Erkennung", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        var sub = Path.Combine(testRoot, "subprofile-fixture", "userdata", "profiles", "Family");
        try { await detector.DetectAsync([sub], cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });
    await Run("Mehrere portable Installationen bleiben getrennt", async () =>
    {
        var second = Dir("portable-second");
        var secondData = Path.Combine(second, "portable_data", "userdata");
        FileAt(Path.Combine(second, "kodi.exe"));
        FileAt(Path.Combine(secondData, "profiles.xml"), "<profiles />");
        var result = await detector.DetectAsync([portable, second]);
        var firstItem = result.Installations.Single(x => x.InstallationDirectory == portable);
        var secondItem = result.Installations.Single(x => x.InstallationDirectory == second);
        Check(firstItem.Kind == KodiInstallationKind.Portable && secondItem.Kind == KodiInstallationKind.Portable, "Portable Installationen nicht erkannt");
        Check(firstItem.UserDataDirectory == Path.Combine(data, "userdata") && secondItem.UserDataDirectory == secondData,
            "Portable Profile verwechselt oder zusammengeführt");
        Check(!string.Equals(firstItem.UserDataDirectory, secondItem.UserDataDirectory, StringComparison.OrdinalIgnoreCase), "Getrennte Profile identisch");
    });
    await Run("Zwei Standardprogramme mit demselben Profil bleiben getrennt", async () =>
    {
        var standardOne = Dir("standard-program-one");
        var standardTwo = Dir("standard-program-two");
        FileAt(Path.Combine(standardOne, "kodi.exe"));
        FileAt(Path.Combine(standardTwo, "kodi.exe"));
        var standardDetector = new KodiInstallationDetector([standardOne, standardTwo], globalData, "");
        var result = await standardDetector.DetectAsync();
        var profile = Path.Combine(globalData, "userdata");
        var programs = result.Installations.Where(x => x.Kind == KodiInstallationKind.Standard &&
            string.Equals(x.UserDataDirectory, profile, StringComparison.OrdinalIgnoreCase)).ToList();
        Check(programs.Count == 2 && programs.Any(x => x.InstallationDirectory == standardOne) &&
            programs.Any(x => x.InstallationDirectory == standardTwo), "Standardprogramme wurden zusammengeführt oder verloren");
        Check(programs.All(x => !string.IsNullOrWhiteSpace(x.AssociationNote) && x.AssociationNote.Contains("nicht verifiziert")),
            "Unbestätigte Profilzuordnung nicht bei beiden Programmen erläutert");
        Check(result.Issues.Any(x => string.Equals(x.Path, profile, StringComparison.OrdinalIgnoreCase) &&
            x.Message.Contains("Mehrere Standardprogramme") && x.Message.Contains("nicht verifiziert")),
            "Mehrdeutige Zuordnung nicht gemeldet");
    });
    await Run("Gemeinsames Profil bei Mehrfachauswahl bleibt einem Paar von Programmen zugeordnet", async () =>
    {
        var first = Dir("shared-profile-first");
        var second = Dir("shared-profile-second");
        FileAt(Path.Combine(first, "kodi.exe"));
        FileAt(Path.Combine(second, "kodi.exe"));
        var sharedDetector = new KodiInstallationDetector([first, second], globalData, "");
        var result = await sharedDetector.DetectAsync([globalData, Path.Combine(globalData, "userdata"), first, second]);
        var profile = Path.Combine(globalData, "userdata");
        var matching = result.Installations.Where(x => string.Equals(x.UserDataDirectory, profile, StringComparison.OrdinalIgnoreCase)).ToList();
        Check(matching.Count == 2 && matching.All(x => x.Kind == KodiInstallationKind.Standard), "Gemeinsames Profil dupliziert oder Programm verloren");
        Check(matching.Select(x => x.InstallationDirectory).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals([first, second]), "Programmzuordnung verwechselt");
        Check(matching.All(x => x.AssociationNote?.Contains("nicht verifiziert") == true) && result.Issues.Any(x => x.Message.Contains("Mehrere Standardprogramme")), "Mehrdeutigkeit nicht gekennzeichnet");
    });
    await Run("Fehlende und gültige Wurzeln gemeinsam verarbeiten", async () =>
    {
        var missingBefore = Path.Combine(testRoot, "multi-missing-before");
        var missingAfter = Path.Combine(testRoot, "multi-missing-after");
        var second = Dir("multi-valid-second");
        FileAt(Path.Combine(second, "kodi.exe"));
        FileAt(Path.Combine(second, "portable_data", "userdata", "guisettings.xml"), "<settings />");
        var result = await detector.DetectAsync([missingBefore, portable, missingAfter, second]);
        Check(result.Issues.Any(x => x.Path == missingBefore) && result.Issues.Any(x => x.Path == missingAfter), "Fehlende Pfade nicht beide gemeldet");
        Check(result.Installations.Count(x => x.Kind == KodiInstallationKind.Portable && (x.InstallationDirectory == portable || x.InstallationDirectory == second)) == 2,
            "Gültige Installationen durch fehlerhafte Pfade unterdrückt");
    });
    await Run("Abbruch bei Übernahme mehrerer Auswahlpfade", async () =>
    {
        using var cts = new CancellationTokenSource();
        IEnumerable<string> Selection()
        {
            yield return portable;
            cts.Cancel();
            yield return executableOnly;
        }
        try { await detector.DetectAsync(Selection(), cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });
    await Run("Gleiches Datenprofil über mehrere Pfade nur einmal", async () =>
    {
        var result = await detector.DetectAsync([dataOnly, Path.Combine(dataOnly, "userdata"), dataOnly]);
        var matches = result.Installations.Where(x => string.Equals(x.UserDataDirectory, Path.Combine(dataOnly, "userdata"), StringComparison.OrdinalIgnoreCase)).ToList();
        Check(matches.Count == 1 && matches[0].Kind == KodiInstallationKind.UserDataOnly, "Gleiches Profil mehrfach oder falsch ausgewiesen");
        Check(matches[0].InstallationDirectory is null && matches[0].ProcessStatus == KodiProcessStatus.Unknown, "Nicht nachgewiesene Zuordnung oder Prozessstatus behauptet");
    });
    await Run("Portables Profil und Programm in beiden Reihenfolgen dedupliziert", async () =>
    {
        foreach (var selection in new[] {
            new[] { portable, data, Path.Combine(data, "userdata") },
            new[] { Path.Combine(data, "userdata"), data, portable }
        })
        {
            var result = await detector.DetectAsync(selection);
            var matches = result.Installations.Where(x => string.Equals(x.UserDataDirectory, Path.Combine(data, "userdata"), StringComparison.OrdinalIgnoreCase)).ToList();
            Check(matches.Count == 1, "Portables Profil bei gemischter Auswahl mehrfach ausgegeben");
            Check(matches[0].Kind == KodiInstallationKind.Portable && matches[0].InstallationDirectory == portable,
                "Spezifischer Portable-Nachweis nicht beibehalten");
        }
    });
    await Run("Fehlende portable Profildaten bleiben unbekannt", async () =>
    {
        var incomplete = Dir("portable-without-profile");
        FileAt(Path.Combine(incomplete, "kodi.exe"));
        Directory.CreateDirectory(Path.Combine(incomplete, "portable_data"));
        var result = await detector.DetectAsync([incomplete]);
        var item = result.Installations.Single(x => x.InstallationDirectory == incomplete);
        Check(item.Kind == KodiInstallationKind.InstallationOnly && item.UserDataDirectory is null, "Leeres portable_data als Profil behauptet");
        Check(item.AddonsDirectory is null && item.DatabaseDirectory is null && item.ThumbnailsDirectory is null && item.LogFiles.Count == 0, "Nicht belegte Datenpfade ausgegeben");
        Check(!string.IsNullOrWhiteSpace(item.AssociationNote), "Unbekanntes Profil nicht erläutert");
        Check(result.Installations.Any(x => x.Kind == KodiInstallationKind.UserDataOnly && x.InstallationDirectory is null && x.UserDataDirectory == Path.Combine(globalData, "userdata")), "Separates Standardprofil nicht getrennt ausgewiesen");
    });
    await Run("Keine rekursive Suche außerhalb ausgewählter Verzeichnisse", async () =>
    {
        var parent = Dir("unselected-parent");
        var nested = Path.Combine(parent, "nested-kodi");
        FileAt(Path.Combine(nested, "kodi.exe"));
        FileAt(Path.Combine(nested, "portable_data", "userdata", "guisettings.xml"), "<settings />");
        var result = await detector.DetectAsync([parent]);
        Check(!result.Installations.Any(x => string.Equals(x.InstallationDirectory, nested, StringComparison.OrdinalIgnoreCase)), "Nicht ausgewähltes Unterverzeichnis rekursiv durchsucht");
        Check(result.Issues.Any(x => x.Path == parent), "Nicht erkannter Auswahlpfad nicht gemeldet");
    });
    var packageName = "XBMCFoundation.Kodi_4n2hpmxwrvr6p";
    string StoreData(string packages, string name) => Path.Combine(packages, name, "LocalCache", "Roaming", "Kodi");
    var storePackages = Dir("store-packages");
    var storeData = StoreData(storePackages, packageName);
    FileAt(Path.Combine(storeData, "userdata", "guisettings.xml"), "<settings />");
    var storeDetector = new KodiInstallationDetector([], globalData, storePackages);
    await Run("Store-Paketfamilie mit Kodi-Daten erkennen", async () =>
    {
        var result = await storeDetector.DetectAsync();
        var item = result.Installations.Single(x => x.UserDataDirectory == Path.Combine(storeData, "userdata"));
        Check(item.Kind == KodiInstallationKind.MicrosoftStore, "Store-Daten nicht als solche erkannt");
        Check(item.InstallationDirectory is null && item.Version is null, "Store-Programm oder Version ohne Nachweis behauptet");
        Check(item.ProcessStatus == KodiProcessStatus.Unknown, "Store-Prozess ohne Nachweis behauptet");
    });
    await Run("Ähnlich benannter Fremdordner ist kein Store-Paket", async () =>
    {
        var packages = Dir("store-other");
        var otherData = StoreData(packages, packageName + "-other");
        FileAt(Path.Combine(otherData, "userdata", "guisettings.xml"), "<settings />");
        var result = await new KodiInstallationDetector([], globalData, packages).DetectAsync();
        Check(!result.Installations.Any(x => x.Kind == KodiInstallationKind.MicrosoftStore), "Ähnlicher Fremdordner als Kodi-Store-Paket erkannt");
    });
    await Run("Leerer Store-Datenordner ist kein Nachweis", async () =>
    {
        var packages = Dir("store-empty");
        Directory.CreateDirectory(StoreData(packages, packageName));
        var result = await new KodiInstallationDetector([], globalData, packages).DetectAsync();
        Check(!result.Installations.Any(x => x.Kind == KodiInstallationKind.MicrosoftStore), "Leerer Store-Datenordner als Kodi erkannt");
    });
    await Run("Manuell gewähltes Store-Profil wird dedupliziert", async () =>
    {
        var result = await storeDetector.DetectAsync([storeData, Path.Combine(storeData, "userdata")]);
        var matches = result.Installations.Where(x => string.Equals(x.UserDataDirectory, Path.Combine(storeData, "userdata"), StringComparison.OrdinalIgnoreCase)).ToList();
        Check(matches.Count == 1, "Store-Profil mehrfach ausgegeben");
        Check(matches[0].Kind == KodiInstallationKind.MicrosoftStore, "Spezifischer Store-Nachweis nicht beibehalten");
    });
    await Run("Vorab abgebrochener Vorgang", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await detector.DetectAsync([portable], cts.Token); throw new InvalidOperationException("Abbruch nicht beachtet"); }
        catch (OperationCanceledException) { }
    });
    KodiInstallation SizeFixture(string userData, string? addons = null, string? thumbnails = null) =>
        new(KodiInstallationKind.UserDataOnly, null, userData, null, addons, null, thumbnails, Array.Empty<string>(), null);
    var sizeAnalyzer = new KodiDirectorySizeAnalyzer();
    var sizeUser = Dir("size-fixture/userdata");
    var sizeAddons = Dir("size-fixture/addons");
    var sizeThumbs = Dir("size-fixture/userdata/Thumbnails");
    File.WriteAllBytes(Path.Combine(sizeUser, "config.bin"), new byte[7]);
    File.WriteAllBytes(Path.Combine(sizeThumbs, "thumb.bin"), new byte[11]);
    File.WriteAllBytes(Path.Combine(sizeAddons, "addon.bin"), new byte[13]);
    var sizeFixture = SizeFixture(sizeUser, sizeAddons, sizeThumbs);

    await Run("Größenanalyse zählt logische Dateigrößen je Kategorie", async () =>
    {
        var result = await sizeAnalyzer.AnalyzeAsync(sizeFixture);
        Check(result.UserData.State == DirectorySizeState.Complete && result.UserData.Bytes == 18 && result.UserData.FilesCounted == 2, "Userdata-Größe oder Dateianzahl inkorrekt");
        Check(result.Addons.State == DirectorySizeState.Complete && result.Addons.Bytes == 13 && result.Addons.FilesCounted == 1, "Add-on-Größe inkorrekt");
        Check(result.Thumbnails.State == DirectorySizeState.Complete && result.Thumbnails.Bytes == 11 && result.Thumbnails.FilesCounted == 1, "Thumbnail-Größe inkorrekt");
    });
    await Run("Größenanalyse meldet fehlende Verzeichnisse", async () =>
    {
        var result = await sizeAnalyzer.AnalyzeAsync(SizeFixture(Path.Combine(testRoot, "missing-size")));
        Check(result.UserData.State == DirectorySizeState.Unavailable && result.UserData.Bytes is null, "Fehlendes Verzeichnis als messbar gemeldet");
        Check(result.Addons.State == DirectorySizeState.Unavailable && result.Addons.Bytes is null, "Nicht nachgewiesenes Add-on-Verzeichnis als messbar gemeldet");
    });
    await Run("Größenanalyse respektiert vorzeitigen Abbruch", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await sizeAnalyzer.AnalyzeAsync(sizeFixture, cts.Token); throw new InvalidOperationException("Abbruch ignoriert"); }
        catch (OperationCanceledException) { }
    });
    await RunOptional("Erkennung verweigert ausgewählte Reparse-Programm- und Datenwurzeln", async () =>
    {
        var target = Dir("detection-link-target");
        FileAt(Path.Combine(target, "kodi.exe"));
        FileAt(Path.Combine(target, "portable_data", "userdata", "guisettings.xml"), "<settings />");
        var programLink = Path.Combine(testRoot, "detection-program-link");
        var dataLink = Path.Combine(testRoot, "detection-data-link");
        try
        {
            if (!TryCreateDirectoryReparseLink(programLink, target) ||
                !TryCreateDirectoryReparseLink(dataLink, Path.Combine(target, "portable_data"))) return false;
            var result = await detector.DetectAsync([programLink, dataLink]);
            Check(!result.Installations.Any(x => x.InstallationDirectory == programLink || x.UserDataDirectory?.StartsWith(dataLink, StringComparison.OrdinalIgnoreCase) == true), "Reparse-Auswahl als Installation oder Profil erkannt");
            Check(result.Issues.Any(x => x.Path == programLink) && result.Issues.Any(x => x.Path == dataLink), "Ausgelassene Reparse-Auswahl nicht gemeldet");
            Check(File.Exists(Path.Combine(target, "kodi.exe")), "Testziel verändert");
            return true;
        }
        finally
        {
            if (Directory.Exists(programLink)) Directory.Delete(programLink);
            if (Directory.Exists(dataLink)) Directory.Delete(dataLink);
        }
    });
    await RunOptional("Profil- und XML-Prüfung verweigern Reparse-Vorfahren", async () =>
    {
        var target = Dir("analyzer-link-target");
        FileAt(Path.Combine(target, "profiles.xml"), "<profiles><profile><id>1</id><name>Synthetic</name></profile></profiles>");
        FileAt(Path.Combine(target, "guisettings.xml"), "<settings />");
        var link = Path.Combine(testRoot, "analyzer-directory-link");
        try
        {
            if (!TryCreateDirectoryReparseLink(link, target)) return false;
            var profile = await profileAnalyzer.AnalyzeAsync(link);
            var config = await configAnalyzer.AnalyzeAsync(link);
            Check(profile.State == KodiProfileAnalysisState.Unavailable && profile.Profiles.Count == 0, "Profil über Reparse-Verzeichnis gelesen");
            Check(config.All(x => x.State == KodiXmlSyntaxState.Unavailable), "XML über Reparse-Verzeichnis gelesen");
            return true;
        }
        finally { if (Directory.Exists(link)) Directory.Delete(link); }
    });
    await RunOptional("Profil- und XML-Prüfung verweigern Reparse-Dateien", async () =>
    {
        var root = Dir("analyzer-file-link-root");
        var target = Path.Combine(testRoot, "analyzer-file-link-target.xml");
        FileAt(target, "<profiles><profile><id>1</id><name>Synthetic</name></profile></profiles>");
        var profileLink = Path.Combine(root, "profiles.xml");
        var settingsLink = Path.Combine(root, "guisettings.xml");
        try
        {
            try { File.CreateSymbolicLink(profileLink, target); File.CreateSymbolicLink(settingsLink, target); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException or NotSupportedException) { return false; }
            var profile = await profileAnalyzer.AnalyzeAsync(root);
            var config = await configAnalyzer.AnalyzeAsync(root);
            Check(profile.State == KodiProfileAnalysisState.Unavailable && profile.Profiles.Count == 0, "Profil über Reparse-Datei gelesen");
            Check(config.Single(x => x.FileName == "profiles.xml").State == KodiXmlSyntaxState.Unavailable && config.Single(x => x.FileName == "guisettings.xml").State == KodiXmlSyntaxState.Unavailable, "XML über Reparse-Datei gelesen");
            Check(File.Exists(target), "Testziel verändert");
            return true;
        }
        finally
        {
            if (File.Exists(profileLink)) File.Delete(profileLink);
            if (File.Exists(settingsLink)) File.Delete(settingsLink);
        }
    });
    await RunOptional("Größenanalyse überspringt Reparse-Kind", async () =>
    {
        var target = Dir("reparse-target");
        File.WriteAllBytes(Path.Combine(target, "outside.bin"), new byte[97]);
        var link = Path.Combine(sizeUser, "linked-child");
        try
        {
            if (!TryCreateDirectoryReparseLink(link, target)) return false;
            var result = await sizeAnalyzer.AnalyzeAsync(sizeFixture);
            Check(result.UserData.State == DirectorySizeState.Partial, "Ausgelassener Verweis nicht als teilweise markiert");
            Check(result.UserData.Bytes == 18 && result.UserData.SkippedEntries > 0, "Verweis verfolgt oder Auslassung nicht gemeldet");
            return true;
        }
        finally { if (Directory.Exists(link)) Directory.Delete(link); }
    });
    await RunOptional("Größenanalyse verweigert Reparse-Wurzel und Vorfahren", async () =>
    {
        var target = Dir("reparse-root-target");
        Directory.CreateDirectory(Path.Combine(target, "nested"));
        var link = Path.Combine(testRoot, "reparse-root-link");
        try
        {
            if (!TryCreateDirectoryReparseLink(link, target)) return false;
            var rootResult = await sizeAnalyzer.AnalyzeAsync(SizeFixture(link));
            var childResult = await sizeAnalyzer.AnalyzeAsync(SizeFixture(Path.Combine(link, "nested")));
            Check(rootResult.UserData.State == DirectorySizeState.Unavailable && rootResult.UserData.Bytes is null, "Reparse-Wurzel akzeptiert");
            Check(childResult.UserData.State == DirectorySizeState.Unavailable && childResult.UserData.Bytes is null, "Reparse-Vorfahre akzeptiert");
            return true;
        }
        finally { if (Directory.Exists(link)) Directory.Delete(link); }
    });
    await Run("Kodi-Orte bleiben unter Windows zeichengleich", () =>
    {
        var paths = KodiHostPaths.ForPlatform(KodiHostPlatform.Windows,
            programFiles: @"C:\Program Files", programFilesX86: @"C:\Program Files (x86)",
            applicationData: @"C:\Users\test\AppData\Roaming",
            localApplicationData: @"C:\Users\test\AppData\Local");
        Check(paths.ExecutableName == "kodi.exe", "Dateiname weicht ab: " + paths.ExecutableName);
        Check(paths.StandardRoots.SequenceEqual([@"C:\Program Files\Kodi", @"C:\Program Files (x86)\Kodi"]),
            "Programmordner weichen ab: " + string.Join(" | ", paths.StandardRoots));
        Check(paths.DefaultDataRoot == @"C:\Users\test\AppData\Roaming\Kodi", "Datenordner weicht ab: " + paths.DefaultDataRoot);
        Check(paths.StorePackagesRoot == @"C:\Users\test\AppData\Local\Packages", "Store-Ordner weicht ab: " + paths.StorePackagesRoot);
        Check(KodiHostPaths.ExecutableNameFor(KodiHostPlatform.Windows) == "kodi.exe", "Name je System weicht ab.");
        return Task.CompletedTask;
    });
    await Run("Kodi-Orte für macOS sind Unix-Pfade ohne Store-Prüfung", () =>
    {
        var paths = KodiHostPaths.ForPlatform(KodiHostPlatform.MacOs, homeDirectory: "/Users/test");
        Check(paths.ExecutableName == "Kodi", "Dateiname weicht ab: " + paths.ExecutableName);
        Check(paths.StandardRoots.SequenceEqual(["/Applications/Kodi.app/Contents/MacOS",
            "/Users/test/Applications/Kodi.app/Contents/MacOS"]),
            "Programmordner weichen ab: " + string.Join(" | ", paths.StandardRoots));
        Check(paths.DefaultDataRoot == "/Users/test/Library/Application Support/Kodi",
            "Datenordner weicht ab: " + paths.DefaultDataRoot);
        Check(paths.StorePackagesRoot is null, "Store-Ordner darf auf macOS nicht belegt sein.");
        Check(paths.StandardRoots.All(root => !root.Contains('\\')), "macOS-Pfad enthält einen Rückwärtsschrägstrich.");
        return Task.CompletedTask;
    });
    await Run("Kodi-Orte für Linux nennen die Verteilungsordner", () =>
    {
        var paths = KodiHostPaths.ForPlatform(KodiHostPlatform.Linux, homeDirectory: "/home/test");
        Check(paths.ExecutableName == "kodi", "Dateiname weicht ab: " + paths.ExecutableName);
        Check(paths.StandardRoots.SequenceEqual(["/usr/lib/kodi", "/usr/share/kodi", "/usr/bin"]),
            "Programmordner weichen ab: " + string.Join(" | ", paths.StandardRoots));
        Check(paths.DefaultDataRoot == "/home/test/.kodi", "Datenordner weicht ab: " + paths.DefaultDataRoot);
        Check(paths.StorePackagesRoot is null, "Store-Ordner darf auf Linux nicht belegt sein.");
        return Task.CompletedTask;
    });
    await Run("Detektor erkennt ein macOS-App-Bundle über den Namen Kodi", async () =>
    {
        var macRoots = Path.Combine(testRoot, "mac", "Kodi.app", "Contents", "MacOS");
        FileAt(Path.Combine(macRoots, "Kodi"));
        var macData = Dir("mac-data");
        FileAt(Path.Combine(macData, "userdata", "guisettings.xml"), "<settings />");
        var hostPaths = KodiHostPaths.ForPlatform(KodiHostPlatform.MacOs, homeDirectory: "/Users/test");
        var macDetector = new KodiInstallationDetector([macRoots], macData, "", hostPaths);
        var result = await macDetector.DetectAsync();
        Check(result.Installations.Count == 1, "App-Bundle wurde nicht als Installation erkannt: " + result.Installations.Count);
        Check(result.Installations[0].Kind == KodiInstallationKind.Standard, "Art weicht ab: " + result.Installations[0].Kind);
        Check(result.Installations[0].InstallationDirectory == Path.GetFullPath(macRoots), "Installationsordner weicht ab.");
        var direct = await macDetector.DetectAsync([Path.Combine(macRoots, "Kodi")]);
        Check(direct.Installations.Count == 1, "Direkt gewähltes Kodi-Binary wurde nicht erkannt.");
        Check(direct.Issues.All(issue => !issue.Message.Contains("kodi.exe", StringComparison.Ordinal)),
            "Meldung nennt weiterhin kodi.exe auf macOS.");
        var windowsPaths = KodiHostPaths.ForPlatform(KodiHostPlatform.Windows,
            programFiles: @"C:\Program Files", programFilesX86: @"C:\Program Files (x86)",
            applicationData: @"C:\Users\test\AppData\Roaming",
            localApplicationData: @"C:\Users\test\AppData\Local");
        var windowsDetector = new KodiInstallationDetector([macRoots], macData, "", windowsPaths);
        var windowsResult = await windowsDetector.DetectAsync();
        Check(windowsResult.Installations.All(installation => installation.Kind != KodiInstallationKind.Standard),
            "Windows-Regeln akzeptierten ein Kodi-Binary ohne kodi.exe als Programm.");
    });
    await Run("Testdaten bleiben unverändert", () =>
    {
        Check(hashBefore.SequenceEqual(SHA256.HashData(File.ReadAllBytes(settings))), "Quelldatei verändert");
        return Task.CompletedTask;
    });
}
finally
{
    if (Directory.Exists(testRoot)) Directory.Delete(testRoot, recursive: true);
}
Console.WriteLine(failed == 0 ? $"Alle ausgeführten Tests bestanden; {skipped} übersprungen." : $"{failed} Test(s) fehlgeschlagen; {skipped} übersprungen.");
return failed == 0 ? 0 : 1;

sealed class SourcesFileSystemDouble(Func<string, FileAttributes> attributes, Func<string, Stream>? open = null) : IKodiFileSystem
{
    public List<string> AttributePaths { get; } = new();
    public int Opens { get; private set; }
    public FileAttributes GetAttributes(string path) { AttributePaths.Add(path); return attributes(path); }
    public Stream OpenRead(string path) { Opens++; return open?.Invoke(path) ?? new MemoryStream(); }
}




