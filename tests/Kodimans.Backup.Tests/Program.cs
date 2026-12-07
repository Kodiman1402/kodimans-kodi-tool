using Kodimans.Core.Backup;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var failures = 0;
void Test(string name, Action test)
{
    try { test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
BackupManifestEntry Entry(string path, long size = 1, string? hash = null) => new(path, size, hash ?? new string('a', 64));
ManifestValidationResult Validate(params BackupManifestEntry[] entries) => BackupManifestValidator.Validate(new(1, entries));

Test("Version und gültiges v1-Manifest", () =>
{
    Check(Validate(Entry("userdata/guisettings.xml"), Entry("addons/id/addon.xml", 4096)).IsValid);
    Check(BackupManifestValidator.Validate(null).Error == ManifestValidationError.MissingManifest);
    Check(BackupManifestValidator.Validate(new(2, new[] { Entry("a") })).Error == ManifestValidationError.UnsupportedVersion);
    Check(Validate().Error == ManifestValidationError.InvalidEntryCount);
});
Test("Traversal, absolute Pfade und Windows-Aliase abgelehnt", () =>
{
    foreach (var path in new[] { "../secret", "a/../secret", "/absolute", "C:/secret", "//host/share", "a\\b", "a//b", "a/./b", "a/", "a:stream", "a /b", "a./b", "CON.txt", "nul", "COM1.log", "COM1 .txt", "lpt²/x", "CONIN$", "a/b?c", "a/\u0001" })
        Check(Validate(Entry(path)).Error == ManifestValidationError.InvalidPath);
});
Test("Normalisierung, Duplikate und Dateiverzeichnis-Kollision", () =>
{
    Check(Validate(Entry("userdata/a"), Entry("USERDATA/A")).Error == ManifestValidationError.DuplicatePath);
    Check(Validate(Entry("userdata/a"), Entry("userdata/a/b")).Error == ManifestValidationError.ConflictingPath);
    Check(Validate(Entry("userdata/a/b"), Entry("USERDATA/A")).Error == ManifestValidationError.ConflictingPath);
    Check(Validate(Entry("e\u0301.txt")).Error == ManifestValidationError.InvalidPath);
});
Test("Größen und Prüfsummenformat begrenzt", () =>
{
    Check(Validate(Entry("a", 0)).IsValid);
    Check(Validate(Entry("a", -1)).Error == ManifestValidationError.InvalidSize);
    Check(Validate(Entry("a", BackupManifestValidator.MaximumEntryBytes + 1)).Error == ManifestValidationError.InvalidSize);
    Check(Validate(Entry("a", 1, new string('G', 64))).Error == ManifestValidationError.InvalidChecksum);
    Check(Validate(Entry("a", 1, new string('a', 63))).Error == ManifestValidationError.InvalidChecksum);
    Check(Validate(Entry("a", 1, new string('F', 64))).IsValid);
    var entries = Enumerable.Range(0, 11).Select(i => Entry($"f{i}", BackupManifestValidator.MaximumEntryBytes)).ToArray();
    Check(Validate(entries).Error == ManifestValidationError.TotalSizeExceeded);
});
Test("Ausgewähltes Manifest wird unverändert mit SHA-256 gesichert", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "kodiman-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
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
Test("Backup überschreibt nicht, lehnt unsichere Auswahl ab und räumt Fehler auf", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "kodiman-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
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
Test("Archivprüfung erkennt gültiges Backup und manipulierten Inhalt", () =>
{
    var verifier = new AddonManifestBackupVerifier();
    var data = Encoding.UTF8.GetBytes("synthetic addon content");
    var checksum = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    var manifest = JsonSerializer.Serialize(new BackupManifest(1, new[] { new BackupManifestEntry("files/id/addon.xml", data.Length, checksum) }));
    using var valid = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(manifest)), ("files/id/addon.xml", data));
    Check(verifier.VerifyAsync(valid).GetAwaiter().GetResult().State == AddonBackupVerificationState.Verified);
    var altered = data.ToArray(); altered[0] ^= 1;
    using var tampered = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(manifest)), ("files/id/addon.xml", altered));
    Check(verifier.VerifyAsync(tampered).GetAwaiter().GetResult().State == AddonBackupVerificationState.Invalid);
});
Test("Archivprüfung verwirft doppelte, unbekannte und unsichere Einträge", () =>
{
    var verifier = new AddonManifestBackupVerifier();
    var data = Encoding.UTF8.GetBytes("x");
    var hash = Convert.ToHexString(SHA256.HashData(data));
    var manifest = JsonSerializer.Serialize(new BackupManifest(1, new[] { new BackupManifestEntry("files/id/addon.xml", 1, hash) }));
    var header = ("manifest.json", Encoding.UTF8.GetBytes(manifest));
    var content = ("files/id/addon.xml", data);
    using var duplicate = CreateArchive(header, content, ("FILES/ID/ADDON.XML", data));
    Check(verifier.VerifyAsync(duplicate).GetAwaiter().GetResult().State == AddonBackupVerificationState.Invalid);
    using var extra = CreateArchive(header, content, ("extra", data));
    Check(verifier.VerifyAsync(extra).GetAwaiter().GetResult().State == AddonBackupVerificationState.Invalid);
    var unsafeManifest = JsonSerializer.Serialize(new BackupManifest(1, new[] { new BackupManifestEntry("files/../addon.xml", 1, hash) }));
    using var unsafeZip = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(unsafeManifest)), ("files/../addon.xml", data));
    Check(verifier.VerifyAsync(unsafeZip).GetAwaiter().GetResult().State == AddonBackupVerificationState.Invalid);
});
Test("Archivprüfung begrenzt Manifest, weist mehrdeutiges JSON ab und respektiert Abbruch", () =>
{
    var verifier = new AddonManifestBackupVerifier();
    using var large = CreateArchive(("manifest.json", new byte[AddonManifestBackupVerifier.MaximumManifestBytes + 1]), ("files/id/addon.xml", new byte[1]));
    Check(verifier.VerifyAsync(large).GetAwaiter().GetResult().State == AddonBackupVerificationState.LimitExceeded);
    using var ambiguous = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes("{\"FormatVersion\":1,\"FormatVersion\":1,\"Entries\":[]}")), ("files/id/addon.xml", new byte[1]));
    Check(verifier.VerifyAsync(ambiguous).GetAwaiter().GetResult().State == AddonBackupVerificationState.Invalid);
    using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
    try { verifier.VerifyAsync(ambiguous, cancellation.Token).GetAwaiter().GetResult(); throw new Exception("Abbruch ignoriert."); }
    catch (OperationCanceledException) { }
});
Test("Restore-Vorschau aggregiert nur übergebene Kategorien und Beobachtungen", () =>
{
    var preview = RestorePreview.Create(new[] {
        new RestorePreviewItem(RestorePreviewCategory.Profile, 7, RestoreCollisionObservation.CollisionObserved),
        new RestorePreviewItem(RestorePreviewCategory.Profile, 0, RestoreCollisionObservation.Unknown),
        new RestorePreviewItem(RestorePreviewCategory.AddonFiles, 4, RestoreCollisionObservation.NoCollisionObserved)
    }, RestoreCompatibilityObservation.IncompatibleObserved, RestoreIntegrityObservation.HashMismatchObserved);
    Check(preview.EntryCount == 3 && preview.TotalBytes == 11);
    Check(preview.Compatibility == RestoreCompatibilityObservation.IncompatibleObserved && preview.Integrity == RestoreIntegrityObservation.HashMismatchObserved);
    var profile = preview.Categories.Single(x => x.Category == RestorePreviewCategory.Profile);
    Check(profile.EntryCount == 2 && profile.TotalBytes == 7 && profile.CollisionsObserved == 1 && profile.CollisionsUnknown == 1);
    Check(preview.Categories.Single(x => x.Category == RestorePreviewCategory.AddonFiles).NoCollisionsObserved == 1);
});
Test("Restore-Vorschau bleibt bei fehlender Evidenz unbekannt", () =>
{
    var preview = RestorePreview.Create(new[] { new RestorePreviewItem(RestorePreviewCategory.Unknown, 0, RestoreCollisionObservation.Unknown) });
    Check(preview.Compatibility == RestoreCompatibilityObservation.Unknown && preview.Integrity == RestoreIntegrityObservation.Unknown);
    Check(preview.Categories.Single().CollisionsUnknown == 1);
});
Test("Restore-Vorschau lehnt ungültige und übergroße Angaben ab", () =>
{
    void Reject(Action action) { try { action(); throw new InvalidOperationException("Eingabe nicht abgelehnt."); } catch (ArgumentException) { } }
    Reject(() => RestorePreview.Create(Array.Empty<RestorePreviewItem>()));
    Reject(() => RestorePreview.Create(new[] { new RestorePreviewItem((RestorePreviewCategory)99, 1, RestoreCollisionObservation.Unknown) }));
    Reject(() => RestorePreview.Create(new[] { new RestorePreviewItem(RestorePreviewCategory.Profile, -1, RestoreCollisionObservation.Unknown) }));
    Reject(() => RestorePreview.Create(new[] { new RestorePreviewItem(RestorePreviewCategory.Profile, 1, (RestoreCollisionObservation)99) }));
    Reject(() => RestorePreview.Create(new[] { new RestorePreviewItem(RestorePreviewCategory.Profile, 1, RestoreCollisionObservation.Unknown) }, (RestoreCompatibilityObservation)99));
    Reject(() => RestorePreview.Create(Enumerable.Range(0, 11).Select(_ => new RestorePreviewItem(RestorePreviewCategory.Profile, RestorePreview.MaximumEntryBytes, RestoreCollisionObservation.Unknown)).ToArray()));
});
Test("M6-3 Manifest-Grenzen: 50 000 Einträge, 2 GiB je Datei, 20 GiB gesamt", () =>
{
    const long twoGiB = 2L * 1024 * 1024 * 1024;
    Check(BackupManifestValidator.MaximumEntries == 50_000);
    Check(BackupManifestValidator.MaximumEntryBytes == twoGiB);
    Check(Validate(Entry("a", twoGiB)).IsValid);
    Check(Validate(Entry("a", twoGiB + 1)).Error == ManifestValidationError.InvalidSize);
    var tooMany = Enumerable.Range(0, 50_001).Select(i => Entry($"f{i:D5}", 0)).ToArray();
    Check(Validate(tooMany).Error == ManifestValidationError.InvalidEntryCount);
    var tooBig = Enumerable.Range(0, 11).Select(i => Entry($"g{i}", twoGiB)).ToArray();
    Check(Validate(tooBig).Error == ManifestValidationError.TotalSizeExceeded);
});

Console.WriteLine(failures == 0 ? "Alle Manifesttests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

static MemoryStream CreateArchive(params (string Name, byte[] Contents)[] files)
{
    var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        foreach (var (name, contents) in files)
        {
            var entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
            using var target = entry.Open();
            target.Write(contents);
        }
    stream.Position = 0;
    return stream;
}
