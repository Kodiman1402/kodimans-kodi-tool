using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Networking;

namespace Kodimans.App;

/// <summary>
/// Eine Zeile der Geräteliste. Angezeigt werden nur gemeldete Angaben; der Typ bleibt ein Verdacht,
/// solange kein Modellcode gelesen wurde.
/// </summary>
public sealed record MediaDeviceItem(MediaDeviceCandidate Candidate)
{
    public string Display
    {
        get
        {
            var address = Candidate.Address.ToString();
            var name = Candidate.FriendlyName is { Length: > 0 } value ? value : null;
            var model = Candidate.ModelName is { Length: > 0 } modelName ? modelName : null;
            var parts = new List<string> { name ?? address };
            if (name is not null) parts.Add(address);
            if (model is not null) parts.Add(model);
            parts.Add(Candidate.KindText);
            return string.Join(" · ", parts);
        }
    }

    public override string ToString() => Display;
}

/// <summary>
/// Bedienoberfläche für die einmalige SSDP-Suche. Ein Klick sendet genau eine Anfrage, sammelt ein
/// festes Zeitfenster lang Antworten und verbindet sich mit keinem Gerät. Erst „Details laden“
/// liest die gemeldete Gerätebeschreibung genau eines Kandidaten. Adressen und Namen gelangen nicht
/// in das Journal; feste Codes genügen zur Nachvollziehbarkeit.
/// </summary>
public sealed class DeviceDiscoveryViewModel : INotifyPropertyChanged
{
    private readonly MediaDeviceDiscovery _discovery;
    private readonly MediaDeviceDescriptionReader _descriptions;
    private readonly DiagnosticEventLog _diagnostics;
    private CancellationTokenSource? _cancellation;
    private bool _isBusy;
    private string _status = "Noch nicht gesucht. Die Suche sendet genau eine Anfrage im eigenen Subnetz und verbindet sich mit keinem Gerät.";
    private MediaDeviceItem? _selected;

    public DeviceDiscoveryViewModel(
        MediaDeviceDiscovery? discovery = null,
        MediaDeviceDescriptionReader? descriptions = null,
        DiagnosticEventLog? diagnostics = null)
    {
        _discovery = discovery ?? new MediaDeviceDiscovery();
        _descriptions = descriptions ?? new MediaDeviceDescriptionReader();
        _diagnostics = diagnostics ?? new DiagnosticEventLog();
        Candidates = new ObservableCollection<MediaDeviceItem>();
        SearchCommand = new Command(async () => await SearchAsync(), () => !IsBusy);
        LoadDetailsCommand = new Command(async () => await LoadDetailsAsync(), () => !IsBusy && SelectedCandidate is not null);
        CancelCommand = new Command(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
    }

    public ObservableCollection<MediaDeviceItem> Candidates { get; }

    public ICommand SearchCommand { get; }

    public ICommand LoadDetailsCommand { get; }

    public ICommand CancelCommand { get; }

    public bool IsBusy { get => _isBusy; private set { _isBusy = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }

    public string Status { get => _status; private set { _status = value; Changed(); } }

    public MediaDeviceItem? SelectedCandidate
    {
        get => _selected;
        set { _selected = value; Changed(); CommandManager.InvalidateRequerySuggested(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>
    /// Rahmen für genau eine Aktion: ein Abbrechpunkt, gesperrte Befehle während des Laufs und
    /// feste Fehlertexte ohne Ausnahmen oder Rohantworten in der Oberfläche.
    /// </summary>
    private async Task RunAsync(Func<CancellationToken, Task> body, Action<string> report)
    {
        if (IsBusy) return;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        try
        {
            await body(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            report("Aktion abgebrochen; es wurde nichts übernommen.");
        }
        catch (Exception)
        {
            report("Die Aktion ist unerwartet fehlgeschlagen; es wurde nichts verändert.");
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private Task SearchAsync() => RunAsync(async token =>
    {
        Status = "Suche läuft: genau eine Anfrage im eigenen Subnetz, drei Sekunden Sammelzeit …";
        _diagnostics.Record(DiagnosticEventCode.DeviceDiscoveryStarted);
        var result = await _discovery.DiscoverAsync(token);
        if (result.State == MediaDeviceDiscoveryState.Cancelled)
        {
            _diagnostics.Record(DiagnosticEventCode.DeviceDiscoveryCancelled);
            Status = "Suche abgebrochen; die Liste wurde nicht verändert.";
            return;
        }

        Candidates.Clear();
        foreach (var candidate in result.Candidates)
        {
            Candidates.Add(new MediaDeviceItem(candidate));
        }

        SelectedCandidate = null;
        if (result.State == MediaDeviceDiscoveryState.Unreachable)
        {
            _diagnostics.Record(DiagnosticEventCode.DeviceDiscoveryFailed);
            Status = "Die Suchanfrage konnte nicht gesendet werden. Netzwerk, Firewall und Subnetz prüfen; es wurde nichts verändert.";
            return;
        }

        _diagnostics.Record(DiagnosticEventCode.DeviceDiscoveryCompleted);
        Status = result.Candidates.Count == 0
            ? "Keine Antwort auf die DIAL-Anfrage. Das ist kein Beweis, dass kein Gerät vorhanden ist: SSDP bleibt im eigenen Subnetz, und ein Gerät, das DIAL nicht ankündigt (etwa Vega OS), wird nicht gefunden."
            : $"{result.Candidates.Count} Kandidat(en) gemeldet. Adresse und Typ sind Angaben des Geräts; erst „Details laden“ liest Name und Modell. Verbunden wurde nichts.";
    }, text => Status = text);

    private Task LoadDetailsAsync() => RunAsync(async token =>
    {
        var item = SelectedCandidate;
        if (item is null)
        {
            Status = "Zuerst einen Kandidaten in der Liste auswählen.";
            return;
        }

        if (!MediaDeviceDescriptionReader.IsAllowedLocation(item.Candidate.DetailsLocation, out _))
        {
            Status = "Dieser Kandidat hat keine auswertbare Beschreibungsadresse gemeldet (erwartet wird HTTP mit IP und Port). Es wurde nichts geladen.";
            return;
        }

        Status = "Gerätebeschreibung wird gelesen …";
        var description = await _descriptions.ReadAsync(item.Candidate.DetailsLocation, token);
        if (description.State != MediaDeviceDescriptionState.Loaded)
        {
            _diagnostics.Record(DiagnosticEventCode.DeviceDescriptionFailed);
            Status = description.State switch
            {
                MediaDeviceDescriptionState.RefusedTarget =>
                    "Die gemeldete Adresse ist nicht zulässig: erlaubt ist nur HTTP auf eine IP-Adresse mit Port, ohne Zugangsdaten. Es wurde nichts geladen.",
                MediaDeviceDescriptionState.NotFound =>
                    "Der Dienst hat keine Gerätebeschreibung geliefert. Es wurde nichts übernommen.",
                MediaDeviceDescriptionState.TooLarge =>
                    "Die Gerätebeschreibung überschreitet 64 KiB und wird nicht ausgewertet.",
                MediaDeviceDescriptionState.Unanswered =>
                    "Das Zeitlimit wurde erreicht; es liegt keine Antwort vor. Es wurde nichts übernommen.",
                _ => "Die Gerätebeschreibung ist kein lesbares XML. Es wurde nichts übernommen."
            };
            return;
        }

        var updated = item.Candidate with
        {
            FriendlyName = description.FriendlyName,
            ModelName = description.ModelName,
            Manufacturer = description.Manufacturer,
            Kind = MediaDeviceClassifier.Classify(description.ModelName, description.Manufacturer, item.Candidate.Server),
        };
        var index = Candidates.IndexOf(item);
        if (index >= 0)
        {
            Candidates[index] = new MediaDeviceItem(updated);
            SelectedCandidate = Candidates[index];
        }

        _diagnostics.Record(DiagnosticEventCode.DeviceDescriptionLoaded);
        var name = updated.FriendlyName ?? "Name nicht gemeldet";
        var model = updated.ModelName ?? "nicht gemeldet";
        var manufacturer = updated.Manufacturer ?? "nicht gemeldet";
        // Der Kodi-Hinweis gehört nur zum Vega-Verdacht; bei Fire OS wäre er falsch. Am 10.12.2026
        // belegt: ein Vega-OS-Gerät (AFTCR001) nimmt ADB über das Netz an, seine Shell kennt aber
        // kein getprop. Der frühere Satz „ADB gibt es dort nicht“ war damit falsch.
        var hint = updated.Kind == MediaDeviceKind.VegaSuspected
            ? " Kodi ist auf Vega OS nicht verfügbar; ADB erreicht das Gerät zwar, die Android-Werkzeuge fehlen dort aber (getprop, APK-Installation)."
            : "";
        Status = $"{name}: {updated.KindText}. Modell: {model}; Hersteller: {manufacturer}. " +
            "Alle Angaben stammen vom Gerät und sind nicht geprüft." + hint;
    }, text => Status = text);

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
