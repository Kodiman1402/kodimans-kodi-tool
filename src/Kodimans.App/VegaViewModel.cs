using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Vega;

namespace Kodimans.App;

/// <summary>
/// Eine Zeile der Fähigkeitsliste. Der Titel ist die verständliche Bezeichnung, der Zustand sagt
/// „verfügbar“ oder „gesperrt“, und der Grund stammt unverändert aus <see cref="VegaCapabilities"/>.
/// </summary>
public sealed record VegaCapabilityItem(VegaCapability Capability, string Title, bool IsAvailable, string Reason)
{
    public string StateText => IsAvailable ? "verfügbar" : "gesperrt";

    public string Display => Title + " · " + StateText;

    /// <summary>Der Container der Liste liest sonst den technischen Datensatz vor.</summary>
    public override string ToString() => Display;
}

/// <summary>
/// Bedienoberfläche für die Vega-Diagnose nach Entscheidung E1(a): geprüft wird ausschließlich die
/// eingegebene Adresse, je Aktion genau ein Verbindungsversuch. VDA, VPKG, Debug-Protokolle und
/// Kodi-Aktionen sind gesperrt und werden hier mit ihrem Grund genannt statt still zu scheitern.
/// </summary>
public sealed class VegaViewModel : INotifyPropertyChanged
{
    private readonly VegaDiagnosisService _service;
    private CancellationTokenSource? _cancellation;
    private bool _isBusy;
    private string _host = "";
    private string _port = "";
    private string _status = VegaDiagnosisText.NotProbed;

    public VegaViewModel(IVegaProbe? probe = null, DiagnosticEventLog? diagnostics = null, DeviceDiscoveryViewModel? discovery = null)
    {
        var log = diagnostics ?? new DiagnosticEventLog();
        _service = new VegaDiagnosisService(probe ?? new TcpVegaProbe(), log);
        Discovery = discovery ?? new DeviceDiscoveryViewModel(diagnostics: log);
        Capabilities = VegaCapabilities.DescribeAll(VegaCapabilities.DetectPlatform())
            .Select(status => new VegaCapabilityItem(status.Capability, TitleOf(status.Capability),
                status.IsAvailable, status.Reason))
            .ToArray();
        DiagnoseCommand = new Command(async () => await DiagnoseAsync(), () => !IsBusy);
        UseDiscoveredHostCommand = new Command(UseDiscoveredHost, () => !IsBusy && Discovery.SelectedCandidate is not null);
        CancelCommand = new Command(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
    }

    public IReadOnlyList<VegaCapabilityItem> Capabilities { get; }

    public ICommand DiagnoseCommand { get; }

    /// <summary>
    /// Übernimmt nur die Adresse eines in der Geräteliste gewählten Kandidaten. Es wird kein Port
    /// gesetzt und nichts geprüft: ein Kandidat ist ein Verdacht, keine bestätigte Vega-Instanz.
    /// </summary>
    public ICommand UseDiscoveredHostCommand { get; }

    public DeviceDiscoveryViewModel Discovery { get; }

    public ICommand CancelCommand { get; }

    public bool IsBusy { get => _isBusy; private set { _isBusy = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }

    /// <summary>Die eingegebene Adresse; sie wird nirgends gespeichert und nie in einen Satz übernommen.</summary>
    public string Host { get => _host; set { _host = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }

    /// <summary>Der eingegebene Port; es gibt keinen stillen Standardport.</summary>
    public string Port { get => _port; set { _port = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }

    /// <summary>Genau ein Satz je Ergebnis, ohne Adresse, Port und Rohantwort.</summary>
    public string Status { get => _status; private set { _status = value; Changed(); } }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static string TitleOf(VegaCapability capability) => capability switch
    {
        VegaCapability.Diagnosis => "Diagnose einer Adresse",
        VegaCapability.VdaConnection => "VDA-Verbindung",
        VegaCapability.PackageInstall => "VPKG-Installation",
        VegaCapability.DebugLogs => "Debug-Protokolle",
        VegaCapability.KodiControl => "Kodi auf Vega OS",
        _ => throw new ArgumentOutOfRangeException(nameof(capability))
    };

    /// <summary>
    /// Ein Klick ist ein Versuch: eigener Abbrechpunkt, gesperrte Knöpfe während des Laufs und ein
    /// fester Fehlertext statt einer Ausnahme in der Oberfläche. Es gibt keine Wiederholung und
    /// keinen zweiten Versuch aus demselben Klick.
    /// </summary>
    private async Task DiagnoseAsync()
    {
        if (IsBusy) return;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        try
        {
            var report = await _service.DiagnoseAsync(Host, Port, cancellation.Token);
            Status = report.Text;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Status = "Abgebrochen; es wurde nichts verändert.";
        }
        catch (Exception)
        {
            Status = "Die Prüfung ist unerwartet fehlgeschlagen; es wurde nichts verändert.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    /// <summary>
    /// Trägt nur die Adresse ein. Der Port bleibt leer, weil das Werkzeug bewusst keinen
    /// Standardport setzt; die Prüfung selbst bleibt eine eigene, ausdrückliche Aktion.
    /// </summary>
    private void UseDiscoveredHost()
    {
        if (Discovery.SelectedCandidate is not { } item) return;
        Host = item.Candidate.Address.ToString();
        Status = "Adresse aus der Gerätesuche übernommen. Der Port bleibt leer: VDA und ADB nutzen " +
            "üblicherweise 5555, das Werkzeug setzt aber keinen Standardport ein. Port eintragen und „Adresse prüfen“ wählen.";
    }

    private void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        CommandManager.InvalidateRequerySuggested();
    }

    private sealed class Command(Action action, Func<bool>? canExecute = null) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) { if (CanExecute(parameter)) action(); }
    }
}
