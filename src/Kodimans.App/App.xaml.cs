using System.Windows;
using Kodimans.Core.Diagnostics;
using Kodimans.LocalAccess;

namespace Kodimans.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var diagnosticLog = new DiagnosticEventLog();
        diagnosticLog.Record(DiagnosticEventCode.ApplicationStarted);
        // Construct production dependencies once at the application boundary.
        var detector = new LocalKodiDetector(new KodiInstallationDetector());
        var sizes = new LocalKodiSizeAnalyzer(new KodiDirectorySizeAnalyzer());
        var profiles = new LocalKodiProfileAnalyzer(new KodiProfileAnalyzer());
        var config = new LocalKodiConfigurationAnalyzer(new KodiConfigurationSyntaxAnalyzer());
        var addons = new LocalKodiAddonInventoryAnalyzer(new KodiAddonInventoryAnalyzer());
        var sources = new LocalKodiSourcesAnalyzer(new KodiSourcesAnalyzer());
        var logs = new LocalKodiLogAnalyzer(new KodiLogAnalyzer());
        var viewModel = new ShellViewModel(detector, sizes, profiles, config, addons, sources, logs, diagnosticLog);
        var window = new MainWindow(viewModel, new ThemeSettings());
        MainWindow = window;
        window.Show();
    }
}
