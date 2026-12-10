namespace Kodimans.App.Cross;

/// <summary>
/// Dach des Fensters: Vega, Fire TV (ADB), die Kodi-Sitzung und die Ablage für Zugangsdaten, jede
/// Seite für sich prüfbar. Es gibt bewusst keinen gemeinsamen Zustand — die Seiten teilen nur die
/// Kernbibliothek; eine Kodi-Adresse steht deshalb in der Sitzung und wird nicht von der Ablage
/// gelesen.
/// </summary>
public sealed class MainViewModel
{
    public MainViewModel(VegaPreviewViewModel? vega = null, AdbViewModel? adb = null,
        KodiSessionViewModel? kodi = null, CredentialStoreViewModel? storage = null)
    {
        Vega = vega ?? new VegaPreviewViewModel();
        Adb = adb ?? new AdbViewModel();
        Kodi = kodi ?? new KodiSessionViewModel();
        Storage = storage ?? CredentialStoreViewModel.ForCurrentPlatform();
    }

    public VegaPreviewViewModel Vega { get; }

    public AdbViewModel Adb { get; }

    public KodiSessionViewModel Kodi { get; }

    public CredentialStoreViewModel Storage { get; }
}
