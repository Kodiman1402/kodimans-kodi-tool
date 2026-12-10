using Avalonia;

namespace Kodimans.App.Cross;

/// <summary>
/// Einstiegspunkt der plattformübergreifenden Oberfläche. Es gibt keinen Windows-spezifischen
/// Aufruf: Avalonia wählt das Fenstersystem des laufenden Betriebssystems.
/// </summary>
internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>Wird auch von Werkzeugen und Tests verwendet; deshalb öffentlich und parameterlos.</summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
