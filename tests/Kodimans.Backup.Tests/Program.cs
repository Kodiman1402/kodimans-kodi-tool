using Kodimans.Core.Backup;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

var failures = 0;
void Test(string name, Action test)
{
    try { test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
BackupManifestEntry Entry(string path, long size = 1, string? hash = null) => new(path, size, hash ?? new string('a', 64));
ManifestValidationResult Validate(params BackupManifestEntry[] entries) => BackupManifestValidator.Validate(new(1, entries));

Test("Version und gültiges v1-Manifest", () => {
    Check(Validate(Entry("userdata/guisettings.xml"), Entry("addons/id/addon.xml", 4096)).IsValid);
    Check(BackupManifestValidator.Validate(null).Error == ManifestValidationError.MissingManifest);
    Check(BackupManifestValidator.Validate(new(2, new[] { Entry("a") })).Error == ManifestValidationError.UnsupportedVersion);
    Check(Validate().Error == ManifestValidationError.InvalidEntryCount);
});
Test("Traversal, absolute Pfade und Windows-Aliase abgelehnt", () => {
    foreach (var path in new[] { "../secret", "a/../secret", "/absolute", "C:/secret", "//host/share", "a\\b", "a//b", "a/./b", "a/", "a:stream", "a /b", "a./b", "CON.txt", "nul", "COM1.log", "COM1 .txt", "lpt²/x", "CONIN$", "a/b?c", "a/\u0001" })
        Check(Validate(Entry(path)).Error == ManifestValidationError.InvalidPath);
});
Test("Normalisierung, Duplikate und Dateiverzeichnis-Kollision", () => {
    Check(Validate(Entry("userdata/a"), Entry("USERDATA/A")).Error == ManifestValidationError.DuplicatePath);
    Check(Validate(Entry("userdata/a"), Entry("userdata/a/b")).Error == ManifestValidationError.ConflictingPath);
    Check(Validate(Entry("userdata/a/b"), Entry("USERDATA/A")).Error == ManifestValidationError.ConflictingPath);
    Check(Validate(Entry("e\u0301.txt")).Error == ManifestValidationError.InvalidPath);
});
Test("Größen und Prüfsummenformat begrenzt", () => {
    Check(Validate(Entry("a", 0)).IsValid);
    Check(Validate(Entry("a", -1)).Error == ManifestValidationError.InvalidSize);
    Check(Validate(Entry("a", BackupManifestValidator.MaximumEntryBytes + 1)).Error == ManifestValidationError.InvalidSize);
    Check(Validate(Entry("a", 1, new string('G', 64))).Error == ManifestValidationError.InvalidChecksum);
    Check(Validate(Entry("a", 1, new string('a', 63))).Error == ManifestValidationError.InvalidChecksum);
    Check(Validate(Entry("a", 1, new string('F', 64))).IsValid);
    var entries = Enumerable.Range(0, 11).Select(i => Entry($"f{i}", BackupManifestValidator.MaximumEntryBytes)).ToArray();
    Check(Validate(entries).Error == ManifestValidationError.TotalSizeExceeded);
});
Test("Ausgewähltes Manifest wird unverändert mit SHA-256 gesichert", () => {
    var root = Path.Combine(Path.GetTempPath(), "kodiman-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try {
        var source = Path.Combine(root, "addon.xml");
        var contents = Encoding.UTF8.GetBytes("<addon id=\"synthetic\"/>");
        File.WriteAllBytes(source, contents);
        var destination = Path.Combine(root, "test.zip");
        var manifest = new AddonManifestBackupWriter().CreateAsync(destination,
            new[] { new AddonManifestBackupFile(source, "plugin.test/addon.xml") }).GetAwaiter().GetResult();
        Check(manifest.Entries.Count == 1 && manifest.Entries[0].SizeBytes == contents.Length);
        Check(manifest.Entries[0].Sha256 == Convert.ToHexString(SHA256.HashData(contents)).ToLowerInvariant());
        using var zip = ZipFile.OpenRead(destination);
        Check(zip.GetEntry("manifest.json") is not null);
        using var archived = zip.GetEntry("files/plugin.test/addon.xml")!.Open();
        using var copy = new MemoryStream(); archived.CopyTo(copy);
        Check(copy.ToArray().SequenceEqual(contents) && File.ReadAllBytes(source).SequenceEqual(contents));
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("Backup überschreibt nicht, lehnt unsichere Auswahl ab und räumt Fehler auf", () => {
    var root = Path.Combine(Path.GetTempPath(), "kodiman-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try {
        var source = Path.Combine(root, "addon.xml"); File.WriteAllText(source, "synthetic");
        var target = Path.Combine(root, "existing.zip"); File.WriteAllText(target, "existing");
        var writer = new AddonManifestBackupWriter();
        try { writer.CreateAsync(target, new[] { new AddonManifestBackupFile(source, "id/addon.xml") }).GetAwaiter().GetResult(); throw new Exception("Überschreiben wurde zugelassen."); }
        catch (IOException) { }
        Check(File.ReadAllText(target) == "existing");
        try { writer.CreateAsync(Path.Combine(root, "unsafe.zip"), new[] { new AddonManifestBackupFile(source, "../addon.xml") }).GetAwaiter().GetResult(); throw new Exception("Traversal wurde zugelassen."); }
        catch (ArgumentException) { }
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try { writer.CreateAsync(Path.Combine(root, "cancelled.zip"), new[] { new AddonManifestBackupFile(source, "id/addon.xml") }, cancelled.Token).GetAwaiter().GetResult(); throw new Exception("Abbruch wurde ignoriert."); }
        catch (OperationCanceledException) { }
        Check(!File.Exists(Path.Combine(root, "unsafe.zip")) && !File.Exists(Path.Combine(root, "cancelled.zip")));
        Check(!Directory.EnumerateFiles(root, ".kodiman-backup-*.tmp").Any());
    }
    finally { Directory.Delete(root, recursive: true); }
});
Console.WriteLine(failures == 0 ? "Alle Manifesttests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
