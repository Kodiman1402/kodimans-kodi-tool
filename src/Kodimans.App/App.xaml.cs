using System.Windows;
using Kodimans.LocalAccess;

namespace Kodimans.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Construct production dependencies once at the application boundary.
        var detector = new LocalKodiDetector(new KodiInstallationDetector());
        var sizes = new LocalKodiSizeAnalyzer(new KodiDirectorySizeAnalyzer());
        var profiles = new LocalKodiProfileAnalyzer(new KodiProfileAnalyzer());
        var viewModel = new ShellViewModel(detector, sizes, profiles);
        var window = new MainWindow(viewModel, new ThemeSettings());
        MainWindow = window;
        window.Show();
    }
}
