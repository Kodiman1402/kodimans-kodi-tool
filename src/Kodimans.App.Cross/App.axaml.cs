using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Kodimans.App.Cross;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Das Datenmodell entsteht genau einmal und hängt ausschließlich an Kodimans.Core:
            // keine Windows-API, keine Verbindung beim Start.
            desktop.MainWindow = new MainWindow { DataContext = new VegaPreviewViewModel() };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
