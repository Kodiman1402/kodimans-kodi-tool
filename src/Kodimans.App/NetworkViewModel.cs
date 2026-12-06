using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Networking;

namespace Kodimans.App;

public interface IKodiConnectionProbe
{
    Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, CancellationToken cancellationToken);
}

internal sealed class KodiConnectionProbe : IKodiConnectionProbe
{
    public async Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, CancellationToken cancellationToken)
    {
        using var probe = new KodiJsonRpcProbe();
        return await probe.ProbeAsync(endpoint, cancellationToken);
    }
}

/// <summary>Manual, ephemeral connection test; no credentials or scan.</summary>
public sealed class NetworkViewModel : INotifyPropertyChanged
{
    private readonly IKodiConnectionProbe _probe;
    private CancellationTokenSource? _cancellation;
    private string _address = "";
    private string _status = "Noch nicht geprüft.";
    private bool _isTesting;
    private int _revision;

    public NetworkViewModel(IKodiConnectionProbe probe)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        TestCommand = new Command(async () => await TestAsync(), () => !IsTesting);
        CancelCommand = new Command(Cancel, () => IsTesting && _cancellation is { IsCancellationRequested: false });
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand TestCommand { get; }
    public ICommand CancelCommand { get; }
    public string Address
    {
        get => _address;
        set
        {
            value ??= "";
            if (_address == value) return;
            _address = value;
            _revision++;
            _cancellation?.Cancel();
            Status = "Adresse geändert. Bitte Verbindungstest starten.";
            Changed();
        }
    }
    public string Status { get => _status; private set { _status = value; Changed(); } }
    public bool IsTesting { get => _isTesting; private set { _isTesting = value; Changed(); Changed(nameof(CanEdit)); CommandManager.InvalidateRequerySuggested(); } }
    public bool CanEdit => !IsTesting;

    private async Task TestAsync()
    {
        if (IsTesting) return;
        if (!KodiHttpEndpoint.TryCreate(Address, out var endpoint) || endpoint is null)
        { Status = "Ungültige Adresse. Bitte HTTP(S)-Adresse ohne Zugangsdaten, Abfrage oder Fragment eingeben."; return; }
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        int revision = _revision;
        IsTesting = true;
        Status = "Verbindungstest läuft …";
        try
        {
            var result = await _probe.ProbeAsync(endpoint, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (revision != _revision) return;
            Status = result.State switch
            {
                KodiProbeState.Pong => "JSON-RPC-Antwort entspricht Ping. Identität und Echtheit des Geräts sind nicht nachgewiesen.",
                KodiProbeState.AuthenticationRequired => "Authentifizierung erforderlich oder Zugriff verweigert.",
                KodiProbeState.HttpError => "HTTP-Anfrage fehlgeschlagen oder Weiterleitung erhalten.",
                KodiProbeState.InvalidResponse => "Keine passende JSON-RPC-Ping-Antwort.",
                KodiProbeState.ResponseTooLarge => "Antwort überschreitet das Größenlimit.",
                KodiProbeState.Timeout => "Zeitüberschreitung beim Verbindungstest.",
                _ => "Endpunkt nicht erreichbar."
            };
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { if (revision == _revision) Status = "Verbindungstest abgebrochen."; }
        catch (Exception)
        { if (revision == _revision) Status = "Verbindungstest fehlgeschlagen."; }
        finally { _cancellation = null; IsTesting = false; }
    }

    private void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        Status = "Abbruch angefordert …";
        CommandManager.InvalidateRequerySuggested();
    }
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private sealed class Command(Action action, Func<bool> canExecute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute();
        public void Execute(object? parameter) { if (CanExecute(parameter)) action(); }
    }
}
