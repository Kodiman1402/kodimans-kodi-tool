using Kodimans.Core.Networking;
using System.Text;

var failures = 0;
async Task Test(string name, Func<Task> run)
{
    try { await run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool ok) { if (!ok) throw new Exception("Assertion failed."); }
async Task Reject(Func<Task> action)
{
    try { await action(); throw new Exception("Expected rejection."); }
    catch (InvalidDataException) { }
}
var root = Path.Combine(Path.GetTempPath(), "kodiman-profiles-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var file = Path.Combine(root, "profiles.json");
var store = new KodiDeviceProfileStore(file);
var id = Guid.NewGuid();
try
{
    await Test("Fehlende Datei und Neustart laden Profile", async () =>
    {
        Check((await store.LoadAsync()).Count == 0);
        await store.SaveAsync(new[] { new KodiDeviceProfile(id, "Wohnzimmer", "http://localhost:8080") });
        var profiles = await new KodiDeviceProfileStore(file).LoadAsync();
        Check(profiles.Count == 1 && profiles[0].Id == id && profiles[0].Name == "Wohnzimmer" && profiles[0].Endpoint == "http://localhost:8080/jsonrpc");
        Check(string.Equals(profiles[0].ToString(), "Wohnzimmer", StringComparison.Ordinal)
            && !profiles[0].ToString().Contains("localhost", StringComparison.Ordinal)
            && !profiles[0].ToString().Contains(id.ToString("D"), StringComparison.Ordinal));
        Check(!File.ReadAllText(file).Contains("password", StringComparison.OrdinalIgnoreCase));
    });
    await Test("Zugangsdaten, ungültige IDs und Duplikate werden abgelehnt", async () =>
    {
        var previous = await File.ReadAllBytesAsync(file);
        await Reject(() => store.SaveAsync(new[] { new KodiDeviceProfile(id, "Test", "http://user:secret@localhost/") }));
        await Reject(() => store.SaveAsync(new[] { new KodiDeviceProfile(Guid.Empty, "Test", "http://localhost/") }));
        await Reject(() => store.SaveAsync(new[] { new KodiDeviceProfile(id, "A", "http://localhost/"), new KodiDeviceProfile(id, "B", "http://localhost/") }));
        var after = await File.ReadAllBytesAsync(file);
        Check(previous.SequenceEqual(after));
    });
    await Test("Abbruch erhält bestehende Datei", async () =>
    {
        var previous = await File.ReadAllBytesAsync(file);
        using var cts = new CancellationTokenSource(); cts.Cancel();
        try { await store.SaveAsync(Array.Empty<KodiDeviceProfile>(), cts.Token); throw new Exception("Abbruch fehlt."); }
        catch (OperationCanceledException) { }
        var after = await File.ReadAllBytesAsync(file);
        Check(previous.SequenceEqual(after));
    });
    await Test("Unbekannte Felder und doppelte JSON-Felder abgelehnt", async () =>
    {
        await File.WriteAllTextAsync(file, "{\"version\":1,\"profiles\":[],\"password\":\"secret\"}");
        await Reject(() => store.LoadAsync());
        await File.WriteAllTextAsync(file, "{\"version\":1,\"version\":1,\"profiles\":[]}");
        await Reject(() => store.LoadAsync());
    });
    await Test("Größenlimit und beschädigtes JSON", async () =>
    {
        await File.WriteAllTextAsync(file, new string('x', KodiDeviceProfileStore.MaximumBytes + 1), Encoding.UTF8);
        await Reject(() => store.LoadAsync());
        await File.WriteAllTextAsync(file, "{");
        await Reject(() => store.LoadAsync());
    });
}
finally { foreach (var item in Directory.EnumerateFiles(root)) File.Delete(item); Directory.Delete(root); }
Console.WriteLine(failures == 0 ? "Alle Geräteprofiltests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
