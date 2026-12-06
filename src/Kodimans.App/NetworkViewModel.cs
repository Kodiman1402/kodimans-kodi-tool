using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Controls;
using Kodimans.Core.Networking;
using Kodimans.Core.RemoteControl;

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

public interface IKodiNavigationService
{
    Task<KodiNavigationDiscovery> DiscoverAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token);
    Task<KodiNavigationState> NavigateAsync(KodiHttpEndpoint endpoint, KodiNavigationCapabilities capabilities,
        KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken token);
}

internal sealed class KodiNavigationService : IKodiNavigationService
{
    public async Task<KodiNavigationDiscovery> DiscoverAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token)
    {
        using var transport = new KodiNavigationHttpTransport(endpoint.JsonRpcUri.AbsoluteUri, endpoint);
        return await transport.DiscoverAsync(credentials, token);
    }
    public async Task<KodiNavigationState> NavigateAsync(KodiHttpEndpoint endpoint, KodiNavigationCapabilities capabilities,
        KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken token)
    {
        using var transport = new KodiNavigationHttpTransport(endpoint.JsonRpcUri.AbsoluteUri, endpoint);
        return await new KodiNavigationController(transport).ExecuteAsync(action, capabilities, credentials, token);
    }
}

/// <summary>Manual, ephemeral connection test; credentials are not persisted.</summary>
public sealed class NetworkViewModel : INotifyPropertyChanged
{
    private readonly IKodiConnectionProbe _probe;
    private readonly IKodiNavigationService _navigation;
    private CancellationTokenSource? _cancellation;
    private string _address = "";
    private string _status = "Noch nicht geprüft.";
    private string _userName = "";
    private bool _useAuthentication;
    private bool _isTesting;
    private bool _connected;
    private bool _navigationInProgress;
    private KodiNavigationDiscovery? _discovery;
    private int _revision;

    public NetworkViewModel(IKodiConnectionProbe probe, IKodiNavigationService? navigation = null)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        _navigation = navigation ?? new KodiNavigationService();
        TestCommand = new Command(async parameter => await TestAsync(parameter), () => !IsTesting);
        CancelCommand = new Command(_ => Cancel(), () => IsTesting && _cancellation is { IsCancellationRequested: false });
        DiscoverCommand = new Command(async parameter => await DiscoverAsync(parameter), () => !IsTesting && _connected);
        UpCommand = NavigationCommand(KodiNavigationAction.Up);
        DownCommand = NavigationCommand(KodiNavigationAction.Down);
        LeftCommand = NavigationCommand(KodiNavigationAction.Left);
        RightCommand = NavigationCommand(KodiNavigationAction.Right);
        SelectCommand = NavigationCommand(KodiNavigationAction.Select);
        BackCommand = NavigationCommand(KodiNavigationAction.Back);
        HomeCommand = NavigationCommand(KodiNavigationAction.Home);
        ContextMenuCommand = NavigationCommand(KodiNavigationAction.ContextMenu);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand TestCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand DiscoverCommand { get; }
    public ICommand UpCommand { get; }
    public ICommand DownCommand { get; }
    public ICommand LeftCommand { get; }
    public ICommand RightCommand { get; }
    public ICommand SelectCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand HomeCommand { get; }
    public ICommand ContextMenuCommand { get; }
    public string Address
    {
        get => _address;
        set
        {
            value ??= "";
            if (_address == value) return;
            _address = value;
            InvalidateConnection("Adresse geändert. Bitte Verbindungstest starten.");
            Changed();
        }
    }
    public string Status { get => _status; private set { _status = value; Changed(); } }
    public bool UseAuthentication { get => _useAuthentication; set { if (_useAuthentication == value) return; _useAuthentication = value; InvalidateConnection("Anmeldung geändert. Bitte Verbindungstest starten."); Changed(); } }
    public string UserName { get => _userName; set { value ??= ""; if (_userName == value) return; _userName = value; InvalidateConnection("Anmeldung geändert. Bitte Verbindungstest starten."); Changed(); } }
    public bool IsTesting { get => _isTesting; private set { _isTesting = value; Changed(); Changed(nameof(CanEdit)); CommandManager.InvalidateRequerySuggested(); } }
    public bool CanEdit => !IsTesting;

    private async Task TestAsync(object? parameter)
    {
        if (IsTesting) return;
        _connected = false; _discovery = null; CommandManager.InvalidateRequerySuggested();
        if (!TryRequest(parameter, out var endpoint, out var credentials)) return;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        int revision = _revision;
        IsTesting = true;
        Status = "Verbindungstest läuft …";
        try
        {
            var result = await _probe.ProbeAsync(endpoint!, credentials, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (revision != _revision) return;
            _connected = result.State == KodiProbeState.Pong;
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

    private Command NavigationCommand(KodiNavigationAction action) =>
        new(async parameter => await NavigateAsync(action, parameter), () => CanNavigate(action));

    private bool CanNavigate(KodiNavigationAction action) => !IsTesting && _connected &&
        _discovery is { Permission: KodiNavigationPermission.Granted } discovery &&
        discovery.Methods.TryGetValue(action, out var state) && state == KodiNavigationMethodState.Described;

    private void InvalidateConnection(string status)
    {
        _revision++;
        _connected = false;
        _discovery = null;
        _cancellation?.Cancel();
        Status = _navigationInProgress ? status + " Das Ergebnis des laufenden Navigationsbefehls ist ungewiss." : status;
        CommandManager.InvalidateRequerySuggested();
    }

    private bool TryRequest(object? parameter, out KodiHttpEndpoint? endpoint, out KodiBasicCredentials? credentials)
    {
        var passwordBox = parameter as PasswordBox;
        string password = passwordBox?.Password ?? "";
        passwordBox?.Clear();
        credentials = null;
        if (!KodiHttpEndpoint.TryCreate(Address, out endpoint) || endpoint is null)
        { Status = "Ungültige Adresse. Bitte HTTP(S)-Adresse ohne Zugangsdaten, Abfrage oder Fragment eingeben."; return false; }
        if (!UseAuthentication) return true;
        try { credentials = new KodiBasicCredentials(UserName, password); return true; }
        catch (ArgumentException) { Status = "Ungültiger Benutzername oder ungültiges Passwort."; return false; }
    }

    private async Task DiscoverAsync(object? parameter)
    {
        if (IsTesting || !_connected) return;
        _discovery = null; CommandManager.InvalidateRequerySuggested();
        if (!TryRequest(parameter, out var endpoint, out var credentials)) return;
        using var cancellation = new CancellationTokenSource(); _cancellation = cancellation;
        int revision = _revision; IsTesting = true; Status = "Navigationsfähigkeiten werden geprüft …";
        try
        {
            var result = await _navigation.DiscoverAsync(endpoint!, credentials, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (revision != _revision) return;
            _discovery = result;
            int supported = result.Methods.Count(x => x.Value == KodiNavigationMethodState.Described);
            var permission = result.Permission switch { KodiNavigationPermission.Granted => "erteilt", KodiNavigationPermission.Denied => "verweigert", _ => "unbekannt" };
            Status = $"Navigationsberechtigung: {permission}; beschriebene Methoden: {supported}. Beschreibung und Berechtigung sind Momentaufnahmen, kein Erfolgsnachweis.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { if (revision == _revision) Status = "Fähigkeitsprüfung abgebrochen."; }
        catch (Exception) { if (revision == _revision) Status = "Fähigkeitsprüfung fehlgeschlagen."; }
        finally { _cancellation = null; IsTesting = false; }
    }

    private async Task NavigateAsync(KodiNavigationAction action, object? parameter)
    {
        if (!CanNavigate(action) || _discovery is null) return;
        if (!TryRequest(parameter, out var endpoint, out var credentials)) return;
        var snapshot = _discovery.Capabilities;
        using var cancellation = new CancellationTokenSource(); _cancellation = cancellation;
        int revision = _revision; _navigationInProgress = true; IsTesting = true; Status = "Navigationsbefehl wird ausgeführt …";
        try
        {
            var result = await _navigation.NavigateAsync(endpoint!, snapshot, action, credentials, cancellation.Token);
            if (revision != _revision) return;
            Status = result switch {
                KodiNavigationState.Accepted => "Kodi hat den Befehl bestätigt; eine sichtbare Änderung ist nicht nachgewiesen.",
                KodiNavigationState.Rejected => "Kodi hat den Befehl abgelehnt.",
                KodiNavigationState.NotVerified => "Fähigkeit für dieses Gerät nicht nachgewiesen.",
                KodiNavigationState.Unavailable => "Methode oder Berechtigung aktuell nicht nachgewiesen.",
                _ => "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."
            };
            if (result != KodiNavigationState.Accepted) _discovery = null;
        }
        catch (OperationCanceledException) { if (revision == _revision) { _discovery = null; Status = "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."; } }
        catch (Exception) { if (revision == _revision) { _discovery = null; Status = "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."; } }
        finally { _cancellation = null; _navigationInProgress = false; IsTesting = false; }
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
