using System.IO;
using Kodimans.App;
using System.Text.RegularExpressions;

// Every migration test runs inside an isolated temporary directory; the real
// %LOCALAPPDATA% directory of the machine is never touched.
var root = Path.Combine(Path.GetTempPath(), "KodimansAppPathsTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var failed = 0;
try
{
    void Run(string name, Action test)
    {
        try { test(); Console.WriteLine($"PASS {name}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
    }
    void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    string NewDirectory(string name)
    {
        var path = Path.Combine(root, name);
        Directory.CreateDirectory(path);
        return path;
    }

    Run("Anzeigename und Ablageorte tragen den neuen Namen", () =>
    {
        Check(AppPaths.ProductName == "Kodimans Kodi Tool", "Produktname lautet " + AppPaths.ProductName);
        Check(AppPaths.LocalDataFolderName == "Kodimans Kodi Tool", "Ordnername lautet " + AppPaths.LocalDataFolderName);
        Check(AppPaths.LocalDataDirectory == Path.Combine(AppPaths.LocalApplicationDataDirectory, "Kodimans Kodi Tool"),
            "Datenverzeichnis zeigt nicht auf den neuen Ordner");
        Check(AppPaths.LegacyLocalDataDirectory == Path.Combine(AppPaths.LocalApplicationDataDirectory, "Kodimans All In One Tool"),
            "Alter Ordnerpfad wird nicht mehr aufgelöst");
        Check(AppPaths.SettingsPath == Path.Combine(AppPaths.LocalDataDirectory, "settings.json"), "Einstellungspfad ist falsch");
        Check(AppPaths.DeviceProfilePath == Path.Combine(AppPaths.LocalDataDirectory, "devices.json"), "Geräteprofilpfad ist falsch");
        Check(AppPaths.LogDirectory == Path.Combine(AppPaths.LocalDataDirectory, "logs"), "Protokollverzeichnis ist falsch");
        foreach (var path in new[] { AppPaths.LocalDataDirectory, AppPaths.SettingsPath, AppPaths.DeviceProfilePath, AppPaths.LogDirectory })
        {
            Check(!path.Contains("All In One", StringComparison.OrdinalIgnoreCase), "Alter Name steckt noch in " + path);
        }
    });

    Run("Altbestand wird vollständig übernommen", () =>
    {
        var legacy = NewDirectory("move-legacy");
        var target = Path.Combine(root, "move-target");
        Directory.CreateDirectory(Path.Combine(legacy, "logs"));
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "{\"theme\":\"light\"}");
        File.WriteAllText(Path.Combine(legacy, "devices.json"), "[]");
        File.WriteAllText(Path.Combine(legacy, "logs", "diagnostics.log"), "2026-12-07T00:00:00.000Z INFORMATION ApplicationStarted");

        Check(AppPaths.MigrateLegacyDirectory(legacy, target), "Übernahme wurde nicht gemeldet");
        Check(!Directory.Exists(legacy), "Altbestand liegt noch am alten Ort");
        Check(File.ReadAllText(Path.Combine(target, "settings.json")) == "{\"theme\":\"light\"}", "Einstellung fehlt oder ist verändert");
        Check(File.ReadAllText(Path.Combine(target, "devices.json")) == "[]", "Geräteprofile fehlen");
        Check(File.Exists(Path.Combine(target, "logs", "diagnostics.log")), "Protokoll fehlt");
    });

    Run("Vorhandenes Ziel verhindert eine zweite Übernahme", () =>
    {
        var legacy = NewDirectory("twice-legacy");
        var target = NewDirectory("twice-target");
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "{\"theme\":\"dark\"}");
        File.WriteAllText(Path.Combine(target, "settings.json"), "{\"theme\":\"light\"}");

        Check(!AppPaths.MigrateLegacyDirectory(legacy, target), "Zweite Übernahme wurde gemeldet");
        Check(Directory.Exists(legacy), "Altbestand wurde trotz vorhandenem Ziel verändert");
        Check(File.ReadAllText(Path.Combine(target, "settings.json")) == "{\"theme\":\"light\"}", "Vorhandene Einstellung wurde überschrieben");
    });

    Run("Fehlender Altbestand bleibt folgenlos", () =>
    {
        var legacy = Path.Combine(root, "missing-legacy");
        var target = Path.Combine(root, "missing-target");

        Check(!AppPaths.MigrateLegacyDirectory(legacy, target), "Übernahme ohne Quelle wurde gemeldet");
        Check(!Directory.Exists(target), "Ziel wurde ohne Quelle angelegt");
    });

    Run("Gesperrte Dateien führen nicht zu Datenverlust", () =>
    {
        var legacy = NewDirectory("locked-legacy");
        var target = Path.Combine(root, "locked-target");
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "{\"theme\":\"dark\"}");

        using (new FileStream(Path.Combine(legacy, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Check(AppPaths.MigrateLegacyDirectory(legacy, target), "Übernahme wurde bei gesperrter Datei nicht gemeldet");
        }

        Check(File.ReadAllText(Path.Combine(target, "settings.json")) == "{\"theme\":\"dark\"}", "Einstellung ging bei gesperrter Datei verloren");
    });

    Run("Bestandsverzeichnis ist nach der Übernahme benutzbar", () =>
    {
        var legacy = NewDirectory("usable-legacy");
        var target = Path.Combine(root, "usable-target");
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "{\"theme\":\"light\"}");

        AppPaths.MigrateLegacyDirectory(legacy, target);
        Directory.CreateDirectory(Path.Combine(target, "logs"));
        File.WriteAllText(Path.Combine(target, "logs", "diagnostics.log"), "neu");

        Check(File.ReadAllText(Path.Combine(target, "settings.json")) == "{\"theme\":\"light\"}", "Einstellung fehlt nach der Übernahme");
        Check(File.ReadAllText(Path.Combine(target, "logs", "diagnostics.log")) == "neu", "Neue Protokolldatei nicht schreibbar");
    });

    Run("Start übernimmt den Altbestand vor dem ersten Dateizugriff", () =>
    {
        var app = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Kodimans.App", "App.xaml.cs"));
        var migration = app.IndexOf("AppPaths.EnsureLocalDataDirectory();", StringComparison.Ordinal);
        var firstFileAccess = app.IndexOf("var log = CreateDiagnosticLog();", StringComparison.Ordinal);
        Check(migration >= 0, "App.OnStartup ruft die Übernahme nicht auf");
        Check(firstFileAccess >= 0, "CreateDiagnosticLog wurde im Startpfad nicht gefunden");
        Check(migration < firstFileAccess, "Die Übernahme läuft erst nach dem ersten Dateizugriff");
    });

    Run("Quellen und Projektdateien enthalten keinen alten Namen mehr", () =>
    {
        var sourceRoot = Path.Combine(RepositoryRoot(), "src");
        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)) continue;
            if (Path.GetFileName(file) == "AppPaths.cs") continue;
            Check(!File.ReadAllText(file).Contains("Kodimans All In One Tool", StringComparison.Ordinal), "Alter Produktname in " + file);
        }

        var props = File.ReadAllText(Path.Combine(RepositoryRoot(), "Directory.Build.props"));
        Check(props.Contains("<Product>Kodimans Kodi Tool</Product>", StringComparison.Ordinal), "Produktname in Directory.Build.props fehlt");

        var xaml = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Kodimans.App", "MainWindow.xaml"));
        Check(xaml.Contains("Title=\"Kodimans Kodi Tool", StringComparison.Ordinal), "Fenstertitel trägt nicht den neuen Namen");
        Check(xaml.Contains("Text=\"Kodi Tool\"", StringComparison.Ordinal), "Seitenleiste trägt nicht den neuen Namen");

        var shell = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Kodimans.App", "ShellViewModel.cs"));
        Check(shell.Contains("\"about\" => \"Kodimans Kodi Tool\"", StringComparison.Ordinal), "Über-Seite trägt nicht den neuen Namen");
    });

    Run("Anzeigename enthält keine doppelten Leerzeichen oder Reste", () =>
    {
        Check(!Regex.IsMatch(AppPaths.ProductName, @"\s{2,}"), "Produktname enthält doppelte Leerzeichen");
        Check(AppPaths.ProductName.Trim() == AppPaths.ProductName, "Produktname hat führende oder folgende Leerzeichen");
        Check(AppPaths.LocalDataFolderName == AppPaths.ProductName, "Ordnername weicht vom Produktnamen ab");
    });

}
finally
{
    Directory.Delete(root, recursive: true);
}
Console.WriteLine(failed == 0 ? "Alle AppPaths-Tests bestanden." : $"{failed} AppPaths-Test(s) fehlgeschlagen.");
return failed == 0 ? 0 : 1;

static string RepositoryRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "KodimansAllInOne.sln"))) return directory.FullName;
        directory = directory.Parent;
    }
    throw new DirectoryNotFoundException("Das Projektverzeichnis mit 'KodimansAllInOne.sln' wurde oberhalb von '" +
        AppContext.BaseDirectory + "' nicht gefunden.");
}

