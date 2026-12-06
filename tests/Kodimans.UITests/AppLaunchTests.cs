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

        app.Close();
    }

    private static string FindAppExecutable()
    {
        var solutionRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var appBinDebug = Path.Combine(solutionRoot, "src", "Kodimans.App", "bin", "Debug");

        if (!Directory.Exists(appBinDebug))
        {
            throw new DirectoryNotFoundException($"Build-Verzeichnis nicht gefunden: {appBinDebug}. Bitte zuerst die Solution bauen.");
        }

        var exeFiles = Directory.GetFiles(appBinDebug, "Kodimans.App.exe", SearchOption.AllDirectories);
        var exePath = exeFiles.FirstOrDefault();

        if (string.IsNullOrEmpty(exePath))
        {
            throw new FileNotFoundException($"Kodimans.App.exe wurde in '{appBinDebug}' nicht gefunden.");
        }

        return exePath;
    }
}
