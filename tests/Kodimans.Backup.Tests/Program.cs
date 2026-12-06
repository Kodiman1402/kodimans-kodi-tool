using Kodimans.Core.Backup;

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
Console.WriteLine(failures == 0 ? "Alle Manifesttests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
