namespace Kodimans.App.Cross;

/// <summary>
/// Dach des Fensters: die Vega-Seite und die ADB-Seite, jede für sich prüfbar. Es gibt bewusst
/// keinen gemeinsamen Zustand — die Seiten teilen nur die Kernbibliothek.
/// </summary>
public sealed class MainViewModel
{
    public MainViewModel(VegaPreviewViewModel? vega = null, AdbViewModel? adb = null)
    {
        Vega = vega ?? new VegaPreviewViewModel();
        Adb = adb ?? new AdbViewModel();
    }

    public VegaPreviewViewModel Vega { get; }

    public AdbViewModel Adb { get; }
}
