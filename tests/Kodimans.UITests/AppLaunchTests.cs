using System;
using System.IO;
using System.Linq;
using FlaUI.Core;
using FlaUI.UIA3;
using Xunit;

namespace Kodimans.UITests;

public class AppLaunchTests
{
    [Fact]
    public void App_Startet_Und_Zeigt_Hauptfenster()
    {
        var exePath = FindAppExecutable();
        Assert.True(File.Exists(exePath), $"Die Anwendung wurde unter '{exePath}' nicht gefunden. Bitte zuerst 'dotnet build' ausführen.");

        using var app = Application.Launch(exePath);
        using var automation = new UIA3Automation();

        var mainWindow = app.GetMainWindow(automation, TimeSpan.FromSeconds(15));

        Assert.NotNull(mainWindow);
        Assert.False(string.IsNullOrWhiteSpace(mainWindow.Title), "Der Fenstertitel des Hauptfensters ist leer.");
        Assert.Contains("Kodimans Kodi Tool", mainWindow.Title);

        app.Close();
    }

    [Fact]
    public void Startseite_Zeigt_Die_Vier_Linkknoepfe()
    {
        var exePath = FindAppExecutable();
        Assert.True(File.Exists(exePath), $"Die Anwendung wurde unter '{exePath}' nicht gefunden. Bitte zuerst 'dotnet build' ausführen.");

        using var app = Application.Launch(exePath);
        using var automation = new UIA3Automation();
        var mainWindow = app.GetMainWindow(automation, TimeSpan.FromSeconds(15));
        Assert.NotNull(mainWindow);

        foreach (var id in new[] { "DashboardSupportButton", "DashboardWebsiteButton", "DashboardGitHubButton", "DashboardTelegramButton" })
        {
            var button = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId(id));
            Assert.True(button is not null, $"Linkknopf '{id}' fehlt auf der Startseite.");
            Assert.True(button!.IsEnabled, $"Linkknopf '{id}' ist nicht bedienbar.");
        }

        var status = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("DashboardLinkStatus"));
        Assert.True(status is not null, "Statusfeld der Startseiten-Links fehlt.");
        app.Close();
    }

    [Fact]
    public void Startseite_Zeigt_Das_Markenzeichen()
    {
        var exePath = FindAppExecutable();
        Assert.True(File.Exists(exePath), $"Die Anwendung wurde unter '{exePath}' nicht gefunden. Bitte zuerst 'dotnet build' ausführen.");

        using var app = Application.Launch(exePath);
        using var automation = new UIA3Automation();
        var mainWindow = app.GetMainWindow(automation, TimeSpan.FromSeconds(15));
        Assert.NotNull(mainWindow);

        var mark = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("AppBrandMark"));
        Assert.True(mark is not null, "Das Markenzeichen im Fensterinhalt fehlt (AutomationId 'AppBrandMark').");
        Assert.False(mark!.IsOffscreen, "Das Markenzeichen im Fensterinhalt ist nicht sichtbar.");
        Assert.True(mark.BoundingRectangle.Width >= 48, "Das Markenzeichen wird kleiner als 48 Pixel dargestellt.");

        app.Close();
    }

    /// <summary>
    /// Build-Ausgabeordner der Anwendung, relativ zum Projektverzeichnis:
    /// Debug, Release und isolierter Artefaktordner aus <c>scripts/test.ps1</c>.
    /// Geprüft wird immer der jüngste dieser Builds, damit eine ältere Ausgabe
    /// nicht stillschweigend veralteten Code testet.
    /// </summary>
    private static readonly string[] AppBinarySearchPaths =
    [
        Path.Combine("src", "Kodimans.App", "bin", "Debug"),
        Path.Combine("src", "Kodimans.App", "bin", "Release"),
        Path.Combine("artifacts", "test-run", "bin", "Kodimans.App"),
    ];

    private static string FindAppExecutable()
    {
        var solutionRoot = FindSolutionRoot();

        var existingSearchRoots = AppBinarySearchPaths
            .Select(relativePath => Path.Combine(solutionRoot, relativePath))
            .Where(Directory.Exists)
            .ToArray();

        if (existingSearchRoots.Length == 0)
        {
            var searchedPaths = string.Join(", ", AppBinarySearchPaths.Select(relativePath => Path.Combine(solutionRoot, relativePath)));

            throw new DirectoryNotFoundException(
                $"Build-Verzeichnis nicht gefunden. Gesucht wurde in: {searchedPaths}. Bitte zuerst die Solution bauen.");
        }

        var exePath = existingSearchRoots
            .SelectMany(searchRoot => Directory.GetFiles(searchRoot, "Kodimans.App.exe", SearchOption.AllDirectories))
            .OrderByDescending(path => File.GetLastWriteTimeUtc(path))
            .FirstOrDefault();

        if (string.IsNullOrEmpty(exePath))
        {
            throw new FileNotFoundException(
                $"Kodimans.App.exe wurde in keinem dieser Verzeichnisse gefunden: {string.Join(", ", existingSearchRoots)}.");
        }

        return exePath;
    }

    private static string FindSolutionRoot()
    {
        var candidate = new DirectoryInfo(AppContext.BaseDirectory);

        while (candidate is not null)
        {
            if (File.Exists(Path.Combine(candidate.FullName, "KodimansAllInOne.sln")))
            {
                return candidate.FullName;
            }

            candidate = candidate.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Das Projektverzeichnis mit 'KodimansAllInOne.sln' wurde oberhalb von '{AppContext.BaseDirectory}' nicht gefunden.");
    }
}