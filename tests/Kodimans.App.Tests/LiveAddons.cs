using System.IO;
using System.Security.Cryptography;
using System.Text;

using Kodimans.LocalAccess;

namespace Kodimans.App.Tests;

/// <summary>
/// Live-Nachweis für das Add-on-Inventar (M5-8): liest ausschließlich die Add-on-Verzeichnisse der
/// portablen Testinstallation (<c>test-environment</c>) rein lesend, sammelt ein SHA-256-Aggregat der
/// <c>addon.xml</c>-Dateien vor und nach dem Lauf und meldet Zustand, Anzahl und Auslassungen. Es wird
/// nichts geschrieben, umbenannt oder gelöscht; produktive Kodi-Daten werden nie berührt.
/// </summary>
internal static class LiveAddons
{
    public static async Task<int> RunAsync(string[] args)
    {
        string kodiDir;
        try
        {
            (kodiDir, _) = LiveKodiEnvironment.ResolveInstallation(args, LiveKodiEnvironment.FindRepositoryRoot());
        }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        var addonsDir = Path.Combine(kodiDir, "addons");
        if (!Directory.Exists(addonsDir))
        {
            Console.Error.WriteLine($"Add-on-Verzeichnis fehlt: {addonsDir}");
            return 2;
        }

        var before = Aggregate(addonsDir, out var countBefore);
        var result = await new KodiAddonInventoryAnalyzer().AnalyzeAsync(addonsDir);
        var after = Aggregate(addonsDir, out var countAfter);

        Console.WriteLine($"Add-on-Verzeichnis: {addonsDir}");
        Console.WriteLine($"Manifeste vorher: {countBefore}, nachher: {countAfter}");
        Console.WriteLine($"Zustand: {result.State}; Add-ons: {result.Addons.Count}; ausgelassen: {result.Skipped}");
        foreach (var notice in result.Notices) Console.WriteLine($"Hinweis: {notice}");

        var withoutVersion = result.Addons.Count(a => a.Version is null);
        var dependencies = result.Addons.Sum(a => (long)a.Dependencies.Count);
        Console.WriteLine($"Ohne Versionsangabe: {withoutVersion}; Abhängigkeiten gesamt: {dependencies}");
        foreach (var addon in result.Addons.OrderBy(a => a.Id, StringComparer.Ordinal).Take(10))
        {
            var label = addon.Name is { Length: > 0 } ? $"{addon.Name} ({addon.Id})" : addon.Id;
            Console.WriteLine($"  {label} · Version {addon.Version ?? "unbekannt"} · {addon.Dependencies.Count} Abhängigkeiten");
        }

        var unchanged = before == after && countBefore == countAfter;
        Console.WriteLine(unchanged
            ? "PASS addon.xml bytegenau unverändert (SHA-256-Aggregat gleich)."
            : "FAIL addon.xml hat sich während des Laufs verändert.");
        return unchanged ? 0 : 1;
    }

    private static string Aggregate(string addonsDir, out int count)
    {
        var entries = new List<string>();
        foreach (var child in Directory.EnumerateDirectories(addonsDir, "*", SearchOption.TopDirectoryOnly)
                     .OrderBy(p => p, StringComparer.Ordinal))
        {
            var manifest = Path.Combine(child, "addon.xml");
            if (!File.Exists(manifest)) continue;
            string hash;
            try { hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifest))); }
            catch (IOException) { continue; }
            entries.Add(Path.GetFileName(child) + "|" + hash);
        }

        count = entries.Count;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', entries))));
    }
}
