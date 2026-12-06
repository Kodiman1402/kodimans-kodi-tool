using System.IO;
using System.Text.Json;
using Kodimans.App;

// Always use a new isolated temporary directory; never use the application's settings path.
var root = Path.Combine(Path.GetTempPath(), "KodimansThemeTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var path = Path.Combine(root, "settings.json");
var settings = new ThemeSettings(path);
var failed = 0;
try
{
    async Task Run(string name, Func<Task> test)
    {
        try { await test(); Console.WriteLine($"PASS {name}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
    }
    void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    async Task Expect<T>(Func<Task> test) where T : Exception
    {
        try { await test(); }
        catch (T) { return; }
        throw new InvalidOperationException($"{typeof(T).Name} wurde nicht ausgelöst.");
    }

    await Run("Fehlende Einstellung ergibt dunkles Design", async () =>
    {
        Check(await settings.LoadAsync() == AppTheme.Dark, "Unerwarteter Standardwert");
        Check(!File.Exists(path), "Lesen hat eine Einstellung angelegt");
    });
    await Run("Abgebrochenes Laden einer fehlenden Einstellung", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        await Expect<OperationCanceledException>(async () => { await settings.LoadAsync(cts.Token); });
        Check(!File.Exists(path), "Abbruch hat eine Einstellung angelegt");
    });
    await Run("Helles und dunkles Design werden gespeichert und neu geladen", async () =>
    {
        await settings.SaveAsync(AppTheme.Light);
        Check(await new ThemeSettings(path).LoadAsync() == AppTheme.Light, "Hell nicht gespeichert");
        await settings.SaveAsync(AppTheme.Dark);
        Check(await new ThemeSettings(path).LoadAsync() == AppTheme.Dark, "Dunkel nicht gespeichert");
        Check(!Directory.EnumerateFiles(root, ".settings-*.tmp").Any(), "Temporäre Datei verblieben");
    });
    await Run("Beschädigtes JSON wird abgelehnt", async () =>
    {
        await File.WriteAllTextAsync(path, "{\"theme\":");
        await Expect<JsonException>(async () => { await settings.LoadAsync(); });
    });
    await Run("Ungültiger oder fehlender Theme-Wert wird abgelehnt", async () =>
    {
        foreach (var json in new[] { "{}", "{\"theme\":42}", "{\"theme\":\"unknown\"}", "[]" })
        {
            await File.WriteAllTextAsync(path, json);
            await Expect<InvalidDataException>(async () => { await settings.LoadAsync(); });
        }
    });
    await Run("Zu große Einstellungen werden abgelehnt", async () =>
    {
        await File.WriteAllTextAsync(path, new string('x', 4097));
        await Expect<InvalidDataException>(async () => { await settings.LoadAsync(); });
    });
    await Run("Abgebrochener Schreibvorgang erhält bestehende Einstellung", async () =>
    {
        await settings.SaveAsync(AppTheme.Dark);
        using var cts = new CancellationTokenSource(); cts.Cancel();
        await Expect<OperationCanceledException>(() => settings.SaveAsync(AppTheme.Light, cts.Token));
        Check(await settings.LoadAsync() == AppTheme.Dark, "Bestehende Einstellung wurde verändert");
        Check(!Directory.EnumerateFiles(root, ".settings-*.tmp").Any(), "Temporäre Datei verblieben");
    });
    await Run("Abgebrochenes Laden einer existierenden Einstellung", async () =>
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        await Expect<OperationCanceledException>(async () => { await settings.LoadAsync(cts.Token); });
    });
}
finally
{
    Directory.Delete(root, recursive: true);
}
Console.WriteLine(failed == 0 ? "Alle Theme-Tests bestanden." : $"{failed} Theme-Test(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;

