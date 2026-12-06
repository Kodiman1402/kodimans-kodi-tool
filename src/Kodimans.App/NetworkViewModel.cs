using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Controls;
using Kodimans.Core.Networking;

namespace Kodimans.App;

public interface IKodiConnectionProbe
{
    Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken cancellationToken);
}

internal sealed class KodiConnectionProbe : IKodiConnectionProbe
{
    public async Task<KodiProbeResult> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken cancellationToken)
    {
        using var probe = new KodiJsonRpcProbe();
        return await probe.ProbeAsync(endpoint, credentials, cancellationToken);
    }
}

/// <summary>Manual, ephemeral connection test; credentials are not persisted.</summary>
public sealed class NetworkViewModel : INotifyPropertyChanged
{
    private readonly IKodiConnectionProbe _probe;
    private CancellationTokenSource? _cancellation;
    private string _address = "";
    private string _status = "Noch nicht geprüft.";
    private string _userName = "";
    private bool _useAuthentication;
    private bool _isTesting;
    private int _revision;

    public NetworkViewModel(IKodiConnectionProbe probe)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        TestCommand = new Command(async parameter => await TestAsync(parameter), () => !IsTesting);
        CancelCommand = new Command(_ => Cancel(), () => IsTesting && _cancellation is { IsCancellationRequested: false });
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
    public bool UseAuthentication { get => _useAuthentication; set { _useAuthentication = value; Changed(); } }
    public string UserName { get => _userName; set { _userName = value ?? ""; Changed(); } }
    public bool IsTesting { get => _isTesting; private set { _isTesting = value; Changed(); Changed(nameof(CanEdit)); CommandManager.InvalidateRequerySuggested(); } }
    public bool CanEdit => !IsTesting;

    private async Task TestAsync(object? parameter)
    {
        if (IsTesting) return;
        // PasswordBox owns the UI secret; clear it immediately when an attempt starts.
        var passwordBox = parameter as PasswordBox;
        string password = passwordBox?.Password ?? "";
        passwordBox?.Clear();
        if (!KodiHttpEndpoint.TryCreate(Address, out var endpoint) || endpoint is null)
        { Status = "Ungültige Adresse. Bitte HTTP(S)-Adresse ohne Zugangsdaten, Abfrage oder Fragment eingeben."; return; }
        KodiBasicCredentials? credentials = null;
        if (UseAuthentication)
        {
            try { credentials = new KodiBasicCredentials(UserName, password); }
            catch (ArgumentException) { Status = "Ungültiger Benutzername oder ungültiges Passwort."; return; }
        }
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        int revision = _revision;
        IsTesting = true;
        Status = "Verbindungstest läuft …";
        try
        {
            var result = await _probe.ProbeAsync(endpoint, credentials, cancellation.Token);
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
    private sealed class Command(Action<object?> action, Func<bool> canExecute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute();
        public void Execute(object? parameter) { if (CanExecute(parameter)) action(parameter); }
    }
}
