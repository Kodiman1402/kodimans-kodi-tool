using System.IO;
using System.Text.Json;
using Kodimans.App;
using System.Text.RegularExpressions;
using System.Windows.Media;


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
    static Dictionary<string, Color> PaletteMap(AppTheme theme) =>
        ThemePalette.For(theme).ToDictionary(entry => entry.Key, entry => entry.Color);
    static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "KodimansAllInOne.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName;
    }

    // Textkontrast nach WCAG 2.1 AA: mindestens 4,5 zu 1 für normalen Text.
    var textPairs = new (string Foreground, string Background, string Purpose)[]
    {
        ("TextBrush", "PageBrush", "Fließtext auf Seitenfläche"),
        ("TextBrush", "SidebarBrush", "Navigationstext in Seitenleiste"),
        ("TextBrush", "ButtonBrush", "Beschriftung auf Schaltfläche"),
        ("TextBrush", "CardBrush", "Fließtext auf Karte"),
        ("MutedBrush", "PageBrush", "Hinweistext auf Seitenfläche"),
        ("MutedBrush", "SidebarBrush", "Statustext in Seitenleiste"),
        ("MutedBrush", "CardBrush", "Deaktivierte Schaltfläche"),
        ("AccentBrush", "PageBrush", "Akzenttext auf Seitenfläche"),
        ("AccentBrush", "SidebarBrush", "KODIMANS-Titel in Seitenleiste"),
        ("AccentBrush", "CardBrush", "Abschnittstitel auf Karte"),
        ("DetailBrush", "CardBrush", "Detailtext auf Karte")
    };
    // Nicht-Textkontrast nach WCAG 2.1: mindestens 3,0 zu 1 für Rahmen von Bedienelementen.
    var boundaryPairs = new (string Foreground, string Background, string Purpose)[]
    {
        ("AccentBrush", "ButtonBrush", "Fokus- und Hoverrahmen auf Schaltfläche"),
        ("AccentBrush", "PageBrush", "Fokusrahmen auf Seitenfläche"),
        ("AccentBrush", "CardBrush", "Fokusrahmen auf Karte"),
        ("BorderBrush", "PageBrush", "Rahmen auf Seitenfläche"),
        ("BorderBrush", "ButtonBrush", "Rahmen auf Schaltfläche"),
        ("BorderBrush", "CardBrush", "Rahmen auf Karte"),
        ("BorderBrush", "SidebarBrush", "Rahmen in Seitenleiste")
    };

    await Run("Kontrastrechnung entspricht den WCAG-Referenzwerten", async () =>
    {
        Check(Math.Abs(ContrastRatio.Between(Colors.White, Colors.Black) - 21.0) < 0.01, "Schwarz/Weiß muss 21 zu 1 ergeben");
        Check(Math.Abs(ContrastRatio.Between(Colors.Black, Colors.White) - 21.0) < 0.01, "Die Reihenfolge darf das Ergebnis nicht verändern");
        Check(Math.Abs(ContrastRatio.Between(Colors.Black, Colors.Black) - 1.0) < 0.0001, "Gleiche Farbe muss 1 zu 1 ergeben");
        await Task.CompletedTask;
    });
    await Run("Beide Designs führen dieselben neun Farbschlüssel", async () =>
    {
        var darkKeys = ThemePalette.Dark.Select(entry => entry.Key).ToArray();
        var lightKeys = ThemePalette.Light.Select(entry => entry.Key).ToArray();
        Check(darkKeys.Length == 9, "Dunkles Design führt " + darkKeys.Length + " statt 9 Schlüssel");
        Check(lightKeys.Length == 9, "Helles Design führt " + lightKeys.Length + " statt 9 Schlüssel");
        Check(lightKeys.SequenceEqual(darkKeys), "Die Schlüsselreihenfolge weicht zwischen den Designs ab");
        Check(darkKeys.Distinct().Count() == darkKeys.Length, "Doppelte Farbschlüssel");
        Check(ReferenceEquals(ThemePalette.For(AppTheme.Light), ThemePalette.Light), "For(Light) liefert die falsche Palette");
        Check(ReferenceEquals(ThemePalette.For(AppTheme.Dark), ThemePalette.Dark), "For(Dark) liefert die falsche Palette");
        foreach (var entry in ThemePalette.Dark.Concat(ThemePalette.Light))
        {
            Check(entry.Hex.Length == 7 && entry.Hex[0] == '#', "Ungültiger Hexwert für " + entry.Key + ": " + entry.Hex);
            _ = entry.Color;
        }
        await Task.CompletedTask;
    });
    await Run("Textkontrast erreicht in beiden Designs mindestens 4,5 zu 1", async () =>
    {
        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
        {
            var palette = PaletteMap(theme);
            foreach (var pair in textPairs)
            {
                var ratio = ContrastRatio.Between(palette[pair.Foreground], palette[pair.Background]);
                Check(ratio >= 4.5, theme + ": " + pair.Purpose + " (" + pair.Foreground + " auf " + pair.Background + ") erreicht nur " + ratio.ToString("F2") + " zu 1");
            }
        }
        await Task.CompletedTask;
    });
    await Run("Rahmenkontrast erreicht in beiden Designs mindestens 3,0 zu 1", async () =>
    {
        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
        {
            var palette = PaletteMap(theme);
            foreach (var pair in boundaryPairs)
            {
                var ratio = ContrastRatio.Between(palette[pair.Foreground], palette[pair.Background]);
                Check(ratio >= 3.0, theme + ": " + pair.Purpose + " (" + pair.Foreground + " auf " + pair.Background + ") erreicht nur " + ratio.ToString("F2") + " zu 1");
            }
        }
        await Task.CompletedTask;
    });
    await Run("XAML-Standardpinsel entsprechen dem dunklen Design", async () =>
    {
        var repositoryRoot = FindRepositoryRoot()
            ?? throw new InvalidOperationException("Repository-Wurzel mit KodimansAllInOne.sln nicht gefunden.");
        var xaml = await File.ReadAllTextAsync(Path.Combine(repositoryRoot, "src", "Kodimans.App", "MainWindow.xaml"));
        var defaults = Regex.Matches(xaml, "<SolidColorBrush x:Key=\"(?<key>[A-Za-z]+)\" Color=\"(?<hex>#[0-9A-Fa-f]{6})\"")
            .ToDictionary(match => match.Groups["key"].Value, match => match.Groups["hex"].Value);
        var dark = ThemePalette.Dark.ToDictionary(entry => entry.Key, entry => entry.Hex);
        Check(defaults.Count == dark.Count, "XAML führt " + defaults.Count + " Standardpinsel statt " + dark.Count);
        foreach (var entry in dark)
        {
            Check(defaults.TryGetValue(entry.Key, out var xamlHex), "XAML-Standardpinsel fehlt: " + entry.Key);
            Check(string.Equals(xamlHex, entry.Value, StringComparison.OrdinalIgnoreCase), "XAML-Wert für " + entry.Key + " lautet " + xamlHex + " statt " + entry.Value);
        }
    });

}
finally
{
    Directory.Delete(root, recursive: true);
}
Console.WriteLine(failed == 0 ? "Alle Theme-Tests bestanden." : $"{failed} Theme-Test(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;
