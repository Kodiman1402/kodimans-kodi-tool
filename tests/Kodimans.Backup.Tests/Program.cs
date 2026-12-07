using Kodimans.Core.Backup;
using Kodimans.Core.Diagnostics;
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
void Check(bool condition, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{ if (!condition) throw new Exception($"Assertion failed (Zeile {line})."); }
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

Test("M6-1 Zip-Slip: mindestens vier Varianten werden abgelehnt", () =>
{
    foreach (var path in new[] { "../escape.txt", "userdata/../../escape.txt", "/etc/passwd", "C:/Windows/win.ini", "//host/share/x", "userdata\\..\\escape.txt", "userdata/a/../../../x", "\\\\?\\C:\\x" })
        Check(Validate(Entry(path)).Error == ManifestValidationError.InvalidPath);
    Check(Validate(Entry("userdata/addon_data/plugin.test/settings.xml"), Entry("userdata/Database/MyVideos.db")).IsValid);
});
Test("M6-3 Zeitstempel: nur UTC-Offset wird akzeptiert, Add-on-Format bleibt ohne Feld", () =>
{
    var hash = new string('a', 64);
    var utc = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    Check(Validate(new BackupManifestEntry("userdata/a.xml", 1, hash)).IsValid);
    Check(Validate(new BackupManifestEntry("userdata/a.xml", 1, hash, utc)).IsValid);
    Check(Validate(new BackupManifestEntry("userdata/a.xml", 1, hash, utc.ToOffset(TimeSpan.FromHours(2)))).Error == ManifestValidationError.InvalidTimestamp);
    Check(JsonSerializer.Serialize(new BackupManifestEntry("userdata/a.xml", 1, hash)) == JsonSerializer.Serialize(new { Path = "userdata/a.xml", SizeBytes = 1, Sha256 = hash }));
});

Test("M6-2/M6-3 Userdata-Backup: fester Umfang, UTC je Datei, Quelle unverändert", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, contents, stamps) = PrepareUserData(root);
        var before = Directory.GetFiles(userData, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, path => SHA256.HashData(File.ReadAllBytes(path)));
        var destination = Path.Combine(root, "backup.zip");
        var result = new UserDataBackupWriter().CreateAsync(userData, destination).GetAwaiter().GetResult();

        var expected = new[] { "userdata/Database/MyVideos.db", "userdata/addon_data/plugin.test/Cache/keep.dat", "userdata/addon_data/plugin.test/settings.xml", "userdata/guisettings.xml", "userdata/keymaps/custom.xml" };
        Check(result.Manifest.Entries.Select(entry => entry.Path).SequenceEqual(expected));
        Check(result.FileCount == 5 && result.SkippedEntries == 0);
        Check(result.TotalBytes == contents.Values.Sum(bytes => (long)bytes.Length));
        Check(BackupManifestValidator.Validate(result.Manifest).IsValid);

        foreach (var entry in result.Manifest.Entries)
        {
            var relative = entry.Path[UserDataBackupWriter.ArchivePrefix.Length..];
            var source = Path.Combine(userData, relative.Replace('/', Path.DirectorySeparatorChar));
            Check(File.Exists(source));
            Check(entry.TimestampUtc == new DateTimeOffset(DateTime.SpecifyKind(stamps[relative], DateTimeKind.Utc)));
            Check(entry.TimestampUtc!.Value.Offset == TimeSpan.Zero);
            Check(entry.SizeBytes == contents[relative].Length);
            Check(entry.Sha256 == Convert.ToHexString(SHA256.HashData(contents[relative])).ToLowerInvariant());
        }

        using var zip = ZipFile.OpenRead(destination);
        Check(zip.Entries.Count == 6 && zip.GetEntry("manifest.json") is not null);
        Check(!zip.Entries.Any(item => item.FullName.StartsWith("userdata/Cache", StringComparison.OrdinalIgnoreCase) ||
                                       item.FullName.StartsWith("userdata/Thumbnails", StringComparison.OrdinalIgnoreCase)));
        foreach (var entry in result.Manifest.Entries)
        {
            var relative = entry.Path[UserDataBackupWriter.ArchivePrefix.Length..];
            using var archived = zip.GetEntry(entry.Path)!.Open();
            using var copy = new MemoryStream();
            archived.CopyTo(copy);
            Check(copy.ToArray().SequenceEqual(contents[relative]));
        }
        using var manifestStream = zip.GetEntry("manifest.json")!.Open();
        Check(BackupManifestValidator.Validate(JsonSerializer.Deserialize<BackupManifest>(manifestStream)).IsValid);
        foreach (var (path, hash) in before)
            Check(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(hash));
        Check(!Directory.EnumerateFiles(root, ".kodiman-userdata-backup-*").Any());
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("M6-2 Userdata-Backup bricht bei Grenzen ab und räumt Teilarchive auf", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, contents, _) = PrepareUserData(root);
        try { new UserDataBackupWriter(maximumFiles: 4).CreateAsync(userData, Path.Combine(root, "count.zip")).GetAwaiter().GetResult(); throw new Exception("Dateilimit ignoriert."); }
        catch (IOException ex) { Check(ex.Message == "Sicherungsgrenze für die Dateianzahl überschritten."); }
        var total = contents.Values.Sum(bytes => (long)bytes.Length);
        try { new UserDataBackupWriter(maximumTotalBytes: total - 1).CreateAsync(userData, Path.Combine(root, "size.zip")).GetAwaiter().GetResult(); throw new Exception("Größenlimit ignoriert."); }
        catch (IOException ex) { Check(ex.Message == "Sicherungsgrößenlimit überschritten."); }
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try { new UserDataBackupWriter().CreateAsync(userData, Path.Combine(root, "cancelled.zip"), cancelled.Token).GetAwaiter().GetResult(); throw new Exception("Abbruch ignoriert."); }
        catch (OperationCanceledException) { }
        Check(!File.Exists(Path.Combine(root, "count.zip")) && !File.Exists(Path.Combine(root, "size.zip")) && !File.Exists(Path.Combine(root, "cancelled.zip")));
        Check(!Directory.EnumerateFiles(root, ".kodiman-userdata-backup-*").Any());
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("M6-2 Userdata-Backup lehnt fehlende Quelle, unsichere Ziele und leeren Umfang ab", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, _, _) = PrepareUserData(root);
        var writer = new UserDataBackupWriter();
        void Reject<T>(Action action) where T : Exception
        { try { action(); throw new Exception("Eingabe nicht abgelehnt."); } catch (T) { } }
        Reject<DirectoryNotFoundException>(() => writer.CreateAsync(Path.Combine(root, "missing"), Path.Combine(root, "a.zip")).GetAwaiter().GetResult());
        Reject<ArgumentException>(() => writer.CreateAsync(userData, Path.Combine(root, "backup.txt")).GetAwaiter().GetResult());
        Reject<ArgumentException>(() => writer.CreateAsync(userData, Path.Combine(userData, "inside.zip")).GetAwaiter().GetResult());
        var existing = Path.Combine(root, "existing.zip");
        File.WriteAllText(existing, "existing");
        Reject<IOException>(() => writer.CreateAsync(userData, existing).GetAwaiter().GetResult());
        Check(File.ReadAllText(existing) == "existing");
        var empty = Path.Combine(root, "second", "userdata");
        Directory.CreateDirectory(Path.Combine(empty, "Cache"));
        File.WriteAllText(Path.Combine(empty, "Cache", "cache.db"), "cache");
        Reject<IOException>(() => writer.CreateAsync(empty, Path.Combine(root, "empty.zip")).GetAwaiter().GetResult());
        Check(!File.Exists(Path.Combine(root, "empty.zip")) && !File.Exists(Path.Combine(userData, "inside.zip")));
        Check(!Directory.EnumerateFiles(root, ".kodiman-userdata-backup-*").Any());
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("M6-3/M6-4 Userdata-Verifier: Writer-Backup wird verifiziert, Quellen bleiben unverändert", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, _, _) = PrepareUserData(root);
        var before = Directory.GetFiles(userData, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, path => SHA256.HashData(File.ReadAllBytes(path)));
        var destination = Path.Combine(root, "backup.zip");
        var result = new UserDataBackupWriter().CreateAsync(userData, destination).GetAwaiter().GetResult();
        using var file = File.OpenRead(destination);
        var verification = new UserDataBackupVerifier().VerifyAsync(file).GetAwaiter().GetResult();
        Check(verification.State == UserDataBackupVerificationState.Verified);
        Check(verification.FilesVerified == 5 && result.FileCount == 5);
        foreach (var (path, hash) in before)
            Check(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(hash));
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("M6-4 Userdata-Verifier: Manipulation, fehlende, überzählige und fremde Einträge abgelehnt", () =>
{
    var verifier = new UserDataBackupVerifier();
    var data = Encoding.UTF8.GetBytes("payload");
    var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    byte[] Manifest(string path) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
    {
        FormatVersion = 1,
        Entries = new[] { new { Path = path, SizeBytes = data.Length, Sha256 = hash, TimestampUtc = "2026-12-07T10:00:00+00:00" } }
    }));
    using (var control = CreateArchive(("manifest.json", Manifest("userdata/x.txt")), ("userdata/x.txt", data)))
        Check(verifier.VerifyAsync(control).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Verified);
    var altered = data.ToArray(); altered[0] ^= 1;
    using (var tampered = CreateArchive(("manifest.json", Manifest("userdata/x.txt")), ("userdata/x.txt", altered)))
        Check(verifier.VerifyAsync(tampered).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
    using (var extra = CreateArchive(("manifest.json", Manifest("userdata/x.txt")), ("userdata/x.txt", data), ("userdata/extra.txt", data)))
        Check(verifier.VerifyAsync(extra).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
    using (var missing = CreateArchive(("manifest.json", Manifest("userdata/missing.txt")), ("userdata/present.txt", data)))
        Check(verifier.VerifyAsync(missing).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
    using (var foreign = CreateArchive(("manifest.json", Manifest("addons/x.txt")), ("addons/x.txt", data)))
        Check(verifier.VerifyAsync(foreign).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
    using (var notZip = new MemoryStream(Encoding.UTF8.GetBytes("not a zip")))
        Check(verifier.VerifyAsync(notZip).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
});
Test("M6-3 Userdata-Verifier: strikte Manifestfelder und UTC-Pflicht", () =>
{
    var verifier = new UserDataBackupVerifier();
    var data = new byte[] { 42 };
    var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    string Entry(bool withTimestamp = true, string timestamp = "\"2026-12-07T10:00:00+00:00\"", string extra = "") =>
        "{\"Path\":\"userdata/x\",\"SizeBytes\":1,\"Sha256\":\"" + hash + "\"" +
        (withTimestamp ? ",\"TimestampUtc\":" + timestamp : "") + extra + "}";
    string Root(string entry, string extra = "") => "{\"FormatVersion\":1,\"Entries\":[" + entry + "]" + extra + "}";
    void Reject(string manifest)
    {
        using var archive = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(manifest)), ("userdata/x", data));
        Check(verifier.VerifyAsync(archive).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Invalid);
    }
    using (var ok = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(Root(Entry()))), ("userdata/x", data)))
        Check(verifier.VerifyAsync(ok).GetAwaiter().GetResult().State == UserDataBackupVerificationState.Verified);
    Reject(Root(Entry(), ",\"Extra\":1"));
    Reject("{\"FormatVersion\":1,\"FormatVersion\":1,\"Entries\":[" + Entry() + "]}");
    Reject(Root(Entry(extra: ",\"Extra\":1")));
    Reject(Root(Entry(withTimestamp: false)));
    Reject(Root(Entry(timestamp: "\"2026-12-07T10:00:00+02:00\"")));
    Reject(Root(Entry(timestamp: "123")));
    Reject(Root(Entry(timestamp: "\"2026-12-07T10:00:00\"")));
});
Test("M6-3 Userdata-Verifier: Manifestgrenze und Abbruch", () =>
{
    var verifier = new UserDataBackupVerifier();
    using (var large = CreateArchive(("manifest.json", new byte[UserDataBackupVerifier.MaximumManifestBytes + 1]), ("userdata/x", new byte[1])))
        Check(verifier.VerifyAsync(large).GetAwaiter().GetResult().State == UserDataBackupVerificationState.LimitExceeded);
    var data = new byte[] { 1 };
    var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    var manifest = JsonSerializer.Serialize(new
    {
        FormatVersion = 1,
        Entries = new[] { new { Path = "userdata/x", SizeBytes = 1, Sha256 = hash, TimestampUtc = "2026-12-07T10:00:00+00:00" } }
    });
    using var archive = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(manifest)), ("userdata/x", data));
    using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
    try { verifier.VerifyAsync(archive, cancelled.Token).GetAwaiter().GetResult(); throw new Exception("Abbruch ignoriert."); }
    catch (OperationCanceledException) { }
});
Test("M6-2 Vorprüfung verweigert Start bei laufendem Kodi und gesperrter Datei", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, _, _) = PrepareUserData(root);
        var destination = Path.Combine(root, "backup.zip");
        var journal = new CapturingJournal();
        var log = new DiagnosticEventLog(journal: journal);
        var refused = new UserDataBackupService(preflight: new KodiBackupPreflight(new FakeKodiProcessProbe(true)), log: log)
            .CreateAsync(userData, destination).GetAwaiter().GetResult();
        Check(refused.Status == UserDataBackupOperationStatus.RefusedKodiRunning && refused.Backup is null);
        Check(!File.Exists(destination) && journal.Codes.Contains(DiagnosticEventCode.UserDataBackupRefused));

        var service = new UserDataBackupService(preflight: new KodiBackupPreflight(new FakeKodiProcessProbe(false)), log: log);
        using (new FileStream(Path.Combine(userData, "guisettings.xml"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var busy = service.CreateAsync(userData, destination).GetAwaiter().GetResult();
            Check(busy.Status == UserDataBackupOperationStatus.RefusedSourceBusy && busy.Backup is null);
            Check(!File.Exists(destination));
        }

        var completed = service.CreateAsync(userData, destination).GetAwaiter().GetResult();
        Check(completed.Status == UserDataBackupOperationStatus.Completed && completed.Backup?.FileCount == 5);
        Check(File.Exists(destination) && journal.Codes.Contains(DiagnosticEventCode.UserDataBackupCompleted));
    }
    finally { Directory.Delete(root, recursive: true); }
});

Test("M6-4/M6-5 Restore: Trockenlauf, Konfliktbestätigung je Datei, identische Dateien bleiben", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, contents, _) = PrepareUserData(root);
        var archive = Path.Combine(root, "backup.zip");
        new UserDataBackupWriter().CreateAsync(userData, archive).GetAwaiter().GetResult();
        var destination = Path.Combine(root, "restore");
        Directory.CreateDirectory(destination);
        var service = new UserDataRestoreService(preflight: new KodiBackupPreflight(new FakeKodiProcessProbe(false)));
        UserDataRestoreInspection Inspect()
        { using var stream = File.OpenRead(archive); return service.InspectAsync(stream, destination).GetAwaiter().GetResult(); }
        UserDataRestoreResult Restore(int conflicts, bool accept)
        { using var stream = File.OpenRead(archive); return service.RestoreAsync(stream, destination, new(conflicts, accept)).GetAwaiter().GetResult(); }

        var plan = Inspect();
        Check(plan.Status == UserDataRestoreInspectionStatus.Ready);
        Check(plan.Plan is { EntryCount: 5, NewFiles: 5, IdenticalFiles: 0, ConflictingFiles: 0 });
        var restored = Restore(0, false);
        Check(restored.Status == UserDataRestoreStatus.Completed && restored.FilesWritten == 5 && restored.FilesSkipped == 0);
        foreach (var (relative, bytes) in contents)
            Check(File.ReadAllBytes(Path.Combine(destination, relative.Replace('/', Path.DirectorySeparatorChar))).SequenceEqual(bytes));
        Check(!Directory.EnumerateFiles(destination, "*.tmp", SearchOption.AllDirectories).Any());

        var identical = Inspect();
        Check(identical.Plan is { NewFiles: 0, IdenticalFiles: 5, ConflictingFiles: 0 });

        var changed = Path.Combine(destination, "guisettings.xml");
        File.WriteAllText(changed, "changed");
        File.SetLastWriteTimeUtc(changed, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        var untouched = Path.Combine(destination, "keymaps", "custom.xml");
        var untouchedStamp = new DateTime(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(untouched, untouchedStamp);

        var conflicts = Inspect();
        Check(conflicts.Plan is { ConflictingFiles: 1, IdenticalFiles: 4 });
        Check(conflicts.Plan!.Conflicts.Count == 1 && conflicts.Plan.Conflicts[0] == "userdata/guisettings.xml");
        Check(!conflicts.Plan.ConflictsTruncated);

        Check(Restore(0, false).Status == UserDataRestoreStatus.RefusedConflicts);
        Check(Restore(1, false).Status == UserDataRestoreStatus.RefusedConflicts);
        Check(Restore(2, true).Status == UserDataRestoreStatus.RefusedConflicts);
        Check(File.ReadAllText(changed) == "changed");

        var overwritten = Restore(1, true);
        Check(overwritten.Status == UserDataRestoreStatus.Completed && overwritten.FilesWritten == 1 &&
              overwritten.FilesSkipped == 4 && overwritten.ConflictsObserved == 1);
        Check(File.ReadAllBytes(changed).SequenceEqual(contents["guisettings.xml"]));
        Check(File.GetLastWriteTimeUtc(untouched) == untouchedStamp);
    }
    finally { Directory.Delete(root, recursive: true); }
});

Test("M6-4 Restore verweigert manipuliertes Archiv und Abbruch ohne Schreibaktion", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, _, _) = PrepareUserData(root);
        var backupPath = Path.Combine(root, "valid.zip");
        new UserDataBackupWriter().CreateAsync(userData, backupPath).GetAwaiter().GetResult();
        var destination = Path.Combine(root, "restore");
        Directory.CreateDirectory(destination);
        var service = new UserDataRestoreService(preflight: new KodiBackupPreflight(new FakeKodiProcessProbe(false)));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        using (var stream = File.OpenRead(backupPath))
        {
            try { service.RestoreAsync(stream, destination, new(0, true), cancelled.Token).GetAwaiter().GetResult(); throw new Exception("Abbruch ignoriert."); }
            catch (OperationCanceledException) { }
        }
        Check(!Directory.EnumerateFileSystemEntries(destination).Any());

        var body = Encoding.UTF8.GetBytes("<settings/>");
        var manifest = JsonSerializer.Serialize(new BackupManifest(1, new[]
        {
            new BackupManifestEntry("userdata/guisettings.xml", body.Length, new string('b', 64),
                new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero))
        }));
        using var archive = CreateArchive(("manifest.json", Encoding.UTF8.GetBytes(manifest)), ("userdata/guisettings.xml", body));
        var inspection = service.InspectAsync(archive, destination).GetAwaiter().GetResult();
        Check(inspection.Status == UserDataRestoreInspectionStatus.RefusedIntegrity && inspection.Plan is null);
        archive.Position = 0;
        var refused = service.RestoreAsync(archive, destination, new(0, true)).GetAwaiter().GetResult();
        Check(refused.Status == UserDataRestoreStatus.RefusedIntegrity && refused.FilesWritten == 0);
        Check(!Directory.EnumerateFileSystemEntries(destination).Any());
    }
    finally { Directory.Delete(root, recursive: true); }
});
Test("M6-3 ZIP64: mehr als 65 535 Einträge werden gelesen und als Grenzüberschreitung gemeldet", () =>
{
    var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        for (var index = 0; index < 65_600; index++)
        {
            using var entry = zip.CreateEntry("userdata/f" + index.ToString("D5"), CompressionLevel.NoCompression).Open();
            entry.WriteByte((byte)(index % 251));
        }
    var bytes = stream.ToArray();
    var zip64 = false;
    for (var index = 0; index + 4 <= bytes.Length && !zip64; index++)
        zip64 = bytes[index] == 0x50 && bytes[index + 1] == 0x4B && bytes[index + 2] == 0x06 && bytes[index + 3] == 0x06;
    Check(zip64);
    using var verifyStream = new MemoryStream(bytes);
    var verification = new UserDataBackupVerifier().VerifyAsync(verifyStream).GetAwaiter().GetResult();
    Check(verification.State == UserDataBackupVerificationState.LimitExceeded);
});

Test("M6-6 Restore verweigert gesperrte Zieldatei ohne Schreibaktion", () =>
{
    var root = NewRoot();
    try
    {
        var (userData, _, _) = PrepareUserData(root);
        var backupPath = Path.Combine(root, "backup.zip");
        new UserDataBackupWriter().CreateAsync(userData, backupPath).GetAwaiter().GetResult();
        var destination = Path.Combine(root, "restore");
        Directory.CreateDirectory(destination);
        var target = Path.Combine(destination, "guisettings.xml");
        File.WriteAllText(target, "fremd");
        var journal = new CapturingJournal();
        var service = new UserDataRestoreService(preflight: new KodiBackupPreflight(new FakeKodiProcessProbe(false)),
            log: new DiagnosticEventLog(journal: journal));
        using (new FileStream(target, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            using var stream = File.OpenRead(backupPath);
            var result = service.RestoreAsync(stream, destination, new(1, true)).GetAwaiter().GetResult();
            Check(result.Status == UserDataRestoreStatus.RefusedDestination && result.FilesWritten == 0);
        }
        Check(File.ReadAllText(target) == "fremd");
        Check(!Directory.EnumerateFileSystemEntries(destination).Any(item => Path.GetFileName(item) != "guisettings.xml"));
        Check(journal.Codes.Contains(DiagnosticEventCode.UserDataRestoreRefused));
    }
    finally { Directory.Delete(root, recursive: true); }
});

Console.WriteLine(failures == 0 ? "Alle Manifesttests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

static (string UserData, Dictionary<string, byte[]> Contents, Dictionary<string, DateTime> Stamps) PrepareUserData(string root)
{
    var userData = Path.Combine(root, "portable_data", "userdata");
    var contents = new Dictionary<string, byte[]>
    {
        ["Database/MyVideos.db"] = new byte[] { 1, 2, 3, 4, 5, 6, 7 },
        ["addon_data/plugin.test/settings.xml"] = Encoding.UTF8.GetBytes("<settings><setting id=\"x\"/></settings>"),
        ["addon_data/plugin.test/Cache/keep.dat"] = Encoding.UTF8.GetBytes("kept"),
        ["guisettings.xml"] = Encoding.UTF8.GetBytes("<settings/>"),
        ["keymaps/custom.xml"] = Encoding.UTF8.GetBytes("<keymap/>")
    };
    var stamps = new Dictionary<string, DateTime>();
    var index = 0;
    foreach (var (relative, bytes) in contents)
    {
        var path = Path.Combine(userData, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        var stamp = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc).AddMinutes(index++);
        File.SetLastWriteTimeUtc(path, stamp);
        stamps[relative] = stamp;
    }
    Directory.CreateDirectory(Path.Combine(userData, "Cache"));
    File.WriteAllText(Path.Combine(userData, "Cache", "cache.db"), "cache");
    Directory.CreateDirectory(Path.Combine(userData, "Thumbnails", "3"));
    File.WriteAllText(Path.Combine(userData, "Thumbnails", "3", "abc.jpg"), "thumbnail");
    return (userData, contents, stamps);
}

static string NewRoot()
{
    var root = Path.Combine(Path.GetTempPath(), "kodiman-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    return root;
}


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

sealed class FakeKodiProcessProbe(bool running) : IKodiProcessProbe
{
    public bool IsKodiRunning() => running;
}

sealed class CapturingJournal : IDiagnosticJournal
{
    public List<DiagnosticEventCode> Codes { get; } = new();

    public void Write(DiagnosticEvent entry) => Codes.Add(entry.Code);
}
