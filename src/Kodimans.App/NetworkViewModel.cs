using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Controls;
using Kodimans.Core.Networking;
using Kodimans.Core.RemoteControl;

namespace Kodimans.App;

public interface IKodiProfileStorage
{
    Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken token);
    Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken token);
}

internal sealed class KodiProfileStorage : IKodiProfileStorage
{
    private readonly string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kodimans All In One Tool");
    public async Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory)) return Array.Empty<KodiDeviceProfile>();
        return await new KodiDeviceProfileStore(Path.Combine(directory, "devices.json")).LoadAsync(token);
    }
    public async Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Directory.CreateDirectory(directory);
        await new KodiDeviceProfileStore(Path.Combine(directory, "devices.json")).SaveAsync(profiles, token);
    }
}

/// <summary>Explizit gestartete, rein lesende mDNS-Suche; sendet keine Zugangsdaten.</summary>
public interface IKodiNetworkDiscovery
{
    Task<KodiDiscoveryResult> SearchAsync(CancellationToken token);
}

internal sealed class KodiNetworkDiscovery : IKodiNetworkDiscovery
{
    public async Task<KodiDiscoveryResult> SearchAsync(CancellationToken token) =>
        await new KodiMdnsDiscovery().DiscoverAsync(token);
}

/// <summary>
/// Ein gemeldeter Dienst als Auswahl für die Adressübernahme. Ein Fund belegt nur die
/// Meldung im Netz, nicht Erreichbarkeit, Identität oder eine funktionierende Anmeldung.
/// </summary>
public sealed record NetworkDiscoveredDevice
{
    public required string InstanceName { get; init; }

    public required string ServiceType { get; init; }

    /// <summary>Übernehmbare HTTP-Adresse; leer, wenn keine gültige Adresse ableitbar war.</summary>
    public required string Address { get; init; }

    public required bool RequiresAuthentication { get; init; }

    /// <summary>Anzeigetext ohne Zugangsdaten und ohne Steuerzeichen.</summary>
    public required string Display { get; init; }

    /// <summary>
    /// Bevorzugt eine gemeldete IPv4-Adresse, danach IPv6 in Klammern, zuletzt der Hostname
    /// ohne abschließenden Punkt. Das Schema ist HTTP, weil mDNS keine Verschlüsselung meldet.
    /// </summary>
    public static NetworkDiscoveredDevice FromService(KodiDiscoveredService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        var address = BuildAddress(service);
        var hint = service.RequiresAuthentication ? " · Diensttyp kennzeichnet Anmeldung" : "";
        return new NetworkDiscoveredDevice
        {
            InstanceName = service.InstanceName,
            ServiceType = service.ServiceType,
            Address = address,
            RequiresAuthentication = service.RequiresAuthentication,
            Display = $"{service.InstanceName} · {(address.Length == 0 ? "keine gültige Adresse" : address)}{hint}",
        };
    }

    private static string BuildAddress(KodiDiscoveredService service)
    {
        foreach (var candidate in Candidates(service))
        {
            if (KodiHttpEndpoint.TryCreate(candidate, out var endpoint) && endpoint is not null)
            {
                return endpoint.JsonRpcUri.AbsoluteUri;
            }
        }

        return "";
    }

    private static IEnumerable<string> Candidates(KodiDiscoveredService service)
    {
        foreach (var address in service.Addresses.Where(x => x.AddressFamily == AddressFamily.InterNetwork))
        {
            yield return $"http://{address}:{service.Port}/jsonrpc";
        }

        foreach (var address in service.Addresses.Where(x => x.AddressFamily != AddressFamily.InterNetwork))
        {
            yield return $"http://[{address}]:{service.Port}/jsonrpc";
        }

        var host = service.HostName.TrimEnd('.');
        if (host.Length > 0)
        {
            yield return $"http://{host}:{service.Port}/jsonrpc";
        }
    }
}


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

public interface IKodiPlaybackService
{
    Task<KodiPlaybackStatus> ReadAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token);
}

internal sealed class KodiPlaybackService : IKodiPlaybackService
{
    public async Task<KodiPlaybackStatus> ReadAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials, CancellationToken token)
    {
        using var client = new KodiPlaybackStatusClient(endpoint);
        return await client.ReadAsync(credentials, token);
    }
}

public interface IKodiPlaybackControlService
{
    Task<KodiPlaybackControlState> ExecuteAsync(KodiHttpEndpoint endpoint, KodiPlaybackAction action, int playerId, KodiBasicCredentials? credentials, CancellationToken token);
}

internal sealed class KodiPlaybackControlService : IKodiPlaybackControlService
{
    public async Task<KodiPlaybackControlState> ExecuteAsync(KodiHttpEndpoint endpoint, KodiPlaybackAction action, int playerId, KodiBasicCredentials? credentials, CancellationToken token)
    {
        using var client = new KodiPlaybackControlClient(endpoint);
        return await client.ExecuteAsync(action, playerId, credentials, token);
    }
}

/// <summary>Manual, ephemeral connection test; credentials are not persisted.</summary>
public sealed class NetworkViewModel : INotifyPropertyChanged
{
    private const int MaximumProfileNameLength = 128;

    private readonly IKodiConnectionProbe _probe;
    private readonly IKodiNavigationService _navigation;
    private readonly IKodiPlaybackService _playback;
    private readonly IKodiPlaybackControlService _playbackControl;
    private int? _activePlayerId;
    private bool _playbackActionInProgress;
    private readonly IKodiProfileStorage _profileStorage;
    private readonly IKodiNetworkDiscovery _networkDiscovery;
    private readonly ObservableCollection<NetworkDiscoveredDevice> _discoveredDevices = new();
    private NetworkDiscoveredDevice? _selectedDiscoveredDevice;
    private string _discoveryStatus = "Netzwerksuche noch nicht gestartet.";
    private readonly ObservableCollection<KodiDeviceProfile> _profiles = new();
    private KodiDeviceProfile? _selectedProfile;
    private string _profileName = "";
    private bool _profileBusy;
    private CancellationTokenSource? _cancellation;
    private string _address = "";
    private string _status = "Noch nicht geprüft.";
    private string _playbackStatus = "Wiedergabe noch nicht abgefragt.";
    private string _userName = "";
    private bool _useAuthentication;
    private bool _isTesting;
    private bool _connected;
    private bool _navigationInProgress;
    private KodiNavigationDiscovery? _discovery;
    private int _revision;

    public NetworkViewModel(IKodiConnectionProbe probe, IKodiNavigationService? navigation = null, IKodiProfileStorage? profileStorage = null, IKodiPlaybackService? playback = null, IKodiPlaybackControlService? playbackControl = null, IKodiNetworkDiscovery? networkDiscovery = null)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        _navigation = navigation ?? new KodiNavigationService();
        _playback = playback ?? new KodiPlaybackService();
        _playbackControl = playbackControl ?? new KodiPlaybackControlService();
        _profileStorage = profileStorage ?? new KodiProfileStorage();
        _networkDiscovery = networkDiscovery ?? new KodiNetworkDiscovery();
        Profiles = new ReadOnlyObservableCollection<KodiDeviceProfile>(_profiles);
        DiscoveredDevices = new ReadOnlyObservableCollection<NetworkDiscoveredDevice>(_discoveredDevices);
        LoadProfilesCommand = new Command(async _ => await LoadProfilesAsync(), () => CanEdit);
        SaveProfileCommand = new Command(async _ => await SaveProfileAsync(), () => CanEdit);
        UseProfileCommand = new Command(UseProfile, () => CanEdit && SelectedProfile is not null);
        DeleteProfileCommand = new Command(async _ => await DeleteProfileAsync(), () => CanEdit && SelectedProfile is not null);
        SearchNetworkCommand = new Command(async _ => await SearchNetworkAsync(), () => CanEdit);
        UseDiscoveredDeviceCommand = new Command(UseDiscoveredDevice,
            () => CanEdit && SelectedDiscoveredDevice is { Address.Length: > 0 });
        SaveDiscoveredAsProfileCommand = new Command(async _ => await SaveDiscoveredAsProfileAsync(),
            () => CanEdit && SelectedDiscoveredDevice is { Address.Length: > 0 });
        TestCommand = new Command(async parameter => await TestAsync(parameter), () => CanEdit);
        CancelCommand = new Command(_ => Cancel(), () => IsTesting && _cancellation is { IsCancellationRequested: false });
        DiscoverCommand = new Command(async parameter => await DiscoverAsync(parameter), () => CanEdit && _connected);
        PlaybackCommand = new Command(async parameter => await ReadPlaybackAsync(parameter), () => CanEdit && _connected);
        PlayPauseCommand = new Command(async parameter => await ControlPlaybackAsync(KodiPlaybackAction.PlayPause, parameter), () => CanEdit && _connected && _activePlayerId.HasValue);
        StopPlaybackCommand = new Command(async parameter => await ControlPlaybackAsync(KodiPlaybackAction.Stop, parameter), () => CanEdit && _connected && _activePlayerId.HasValue);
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
    public ICommand LoadProfilesCommand { get; }
    public ICommand SaveProfileCommand { get; }
    public ICommand UseProfileCommand { get; }
    public ICommand DeleteProfileCommand { get; }
    public ReadOnlyObservableCollection<KodiDeviceProfile> Profiles { get; }
    public ReadOnlyObservableCollection<NetworkDiscoveredDevice> DiscoveredDevices { get; }
    public NetworkDiscoveredDevice? SelectedDiscoveredDevice
    {
        get => _selectedDiscoveredDevice;
        set
        {
            if (ReferenceEquals(_selectedDiscoveredDevice, value)) return;
            _selectedDiscoveredDevice = value;
            Changed();
            CommandManager.InvalidateRequerySuggested();
        }
    }
    public string DiscoveryStatus { get => _discoveryStatus; private set { _discoveryStatus = value; Changed(); } }
    public ICommand SearchNetworkCommand { get; }
    public ICommand UseDiscoveredDeviceCommand { get; }
    public ICommand SaveDiscoveredAsProfileCommand { get; }
    public KodiDeviceProfile? SelectedProfile { get => _selectedProfile; set { _selectedProfile = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string ProfileName { get => _profileName; set { _profileName = value ?? ""; Changed(); } }
    public ICommand CancelCommand { get; }
    public ICommand DiscoverCommand { get; }
    public ICommand PlaybackCommand { get; }
    public ICommand PlayPauseCommand { get; }
    public ICommand StopPlaybackCommand { get; }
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
    public string PlaybackStatus { get => _playbackStatus; private set { _playbackStatus = value; Changed(); } }
    public bool UseAuthentication { get => _useAuthentication; set { if (_useAuthentication == value) return; _useAuthentication = value; InvalidateConnection("Anmeldung geändert. Bitte Verbindungstest starten."); Changed(); } }
    public string UserName { get => _userName; set { value ??= ""; if (_userName == value) return; _userName = value; InvalidateConnection("Anmeldung geändert. Bitte Verbindungstest starten."); Changed(); } }
    public bool IsTesting { get => _isTesting; private set { _isTesting = value; Changed(); Changed(nameof(CanEdit)); CommandManager.InvalidateRequerySuggested(); } }
    public bool CanEdit => !IsTesting && !_profileBusy;

    private void SetProfileBusy(bool busy)
    {
        _profileBusy = busy;
        Changed(nameof(CanEdit));
        CommandManager.InvalidateRequerySuggested();
    }

    private void ReplaceProfiles(IReadOnlyList<KodiDeviceProfile> profiles)
    {
        _profiles.Clear();
        foreach (var profile in profiles) _profiles.Add(profile);
        SelectedProfile = null;
    }

    private async Task LoadProfilesAsync()
    {
        if (!CanEdit) return;
        SetProfileBusy(true);
        try { var profiles = await _profileStorage.LoadAsync(CancellationToken.None); ReplaceProfiles(profiles); Status = $"Geräteprofile geladen: {profiles.Count}."; }
        catch (Exception) { Status = "Geräteprofile konnten nicht geladen werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    private async Task SaveProfileAsync()
    {
        if (!CanEdit) return;
        if (string.IsNullOrWhiteSpace(ProfileName) || ProfileName.Length > 128 || ProfileName.Any(char.IsControl) ||
            !KodiHttpEndpoint.TryCreate(Address, out var endpoint) || endpoint is null)
        { Status = "Profil benötigt einen gültigen Namen und eine HTTP(S)-Adresse ohne Zugangsdaten."; return; }
        SetProfileBusy(true);
        try
        {
            var profiles = (await _profileStorage.LoadAsync(CancellationToken.None)).ToList();
            profiles.Add(new KodiDeviceProfile(Guid.NewGuid(), ProfileName, endpoint.JsonRpcUri.AbsoluteUri));
            await _profileStorage.SaveAsync(profiles, CancellationToken.None);
            ReplaceProfiles(profiles);
            Status = "Geräteprofil gespeichert; Zugangsdaten werden nicht gespeichert.";
        }
        catch (Exception) { Status = "Geräteprofil konnte nicht gespeichert werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    private async Task DeleteProfileAsync()
    {
        if (!CanEdit || SelectedProfile is null) return;
        var id = SelectedProfile.Id;
        SetProfileBusy(true);
        try
        {
            var profiles = (await _profileStorage.LoadAsync(CancellationToken.None)).ToList();
            if (profiles.RemoveAll(p => p.Id == id) == 0) { ReplaceProfiles(profiles); Status = "Geräteprofil wurde nicht gefunden."; return; }
            await _profileStorage.SaveAsync(profiles, CancellationToken.None);
            ReplaceProfiles(profiles);
            Status = "Geräteprofil entfernt. Kodi-Daten wurden nicht verändert.";
        }
        catch (Exception) { Status = "Geräteprofil konnte nicht entfernt werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    private void UseProfile(object? parameter)
    {
        if (!CanEdit || SelectedProfile is null) return;
        (parameter as PasswordBox)?.Clear();
        var profile = SelectedProfile;
        InvalidateConnection("Geräteprofil gewählt. Bitte Verbindungstest starten.");
        Address = profile.Endpoint;
        UserName = "";
        UseAuthentication = false;
        ProfileName = profile.Name;
        Status = "Geräteprofil gewählt. Bitte Verbindungstest starten.";
    }

    private async Task SearchNetworkAsync()
    {
        if (!CanEdit) return;
        _discoveredDevices.Clear();
        SelectedDiscoveredDevice = null;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsTesting = true;
        DiscoveryStatus = "Netzwerksuche läuft; sie endet nach wenigen Sekunden.";
        try
        {
            var result = await _networkDiscovery.SearchAsync(cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            foreach (var service in result.Services) _discoveredDevices.Add(NetworkDiscoveredDevice.FromService(service));
            DiscoveryStatus = result.State switch
            {
                KodiDiscoveryState.Unreachable => "Netzwerksuche konnte keine Anfrage senden. Netzwerk und Firewall prüfen.",
                KodiDiscoveryState.Cancelled => "Netzwerksuche abgebrochen.",
                _ when _discoveredDevices.Count == 0 =>
                    "Netzwerksuche abgeschlossen: kein Kodi-Dienst gemeldet. Kodi unter Windows meldet sich nicht in jedem Fall per mDNS.",
                _ => $"Netzwerksuche abgeschlossen: {_discoveredDevices.Count} gemeldete Dienste. Ein Fund belegt weder Erreichbarkeit noch Identität; Adresse erst ausdrücklich übernehmen."
            };
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { DiscoveryStatus = "Netzwerksuche abgebrochen."; }
        catch (Exception) { DiscoveryStatus = "Netzwerksuche fehlgeschlagen. Netzwerk, Firewall oder Rechte prüfen."; }
        finally { _cancellation = null; IsTesting = false; }
    }

    /// <summary>
    /// Speichert einen ausdrücklich ausgewählten Treffer als Geräteprofil: nur Anzeigename und
    /// Adresse, keine Zugangsdaten und kein Verbindungsaufbau. Ein bereits gespeicherter
    /// Endpunkt wird nicht doppelt abgelegt.
    /// </summary>
    private async Task SaveDiscoveredAsProfileAsync()
    {
        if (!CanEdit || SelectedDiscoveredDevice is not { Address.Length: > 0 } device) return;
        SetProfileBusy(true);
        try
        {
            var profiles = (await _profileStorage.LoadAsync(CancellationToken.None)).ToList();
            if (profiles.Any(x => string.Equals(x.Endpoint, device.Address, StringComparison.OrdinalIgnoreCase)))
            {
                ReplaceProfiles(profiles);
                Status = "Für diese Adresse ist bereits ein Profil gespeichert; nichts geändert.";
                return;
            }

            profiles.Add(new KodiDeviceProfile(Guid.NewGuid(), ProfileNameFor(device), device.Address));
            await _profileStorage.SaveAsync(profiles, CancellationToken.None);
            ReplaceProfiles(profiles);
            Status = "Treffer als Geräteprofil gespeichert: nur Name und Adresse, keine Zugangsdaten, keine Verbindung.";
        }
        catch (Exception) { Status = "Treffer konnte nicht als Profil gespeichert werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    /// <summary>Profilname ohne Steuerzeichen, auf 128 Zeichen begrenzt, mit Rückfall auf den Host.</summary>
    private static string ProfileNameFor(NetworkDiscoveredDevice device)
    {
        var name = new string(device.InstanceName.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (name.Length > MaximumProfileNameLength) name = name[..MaximumProfileNameLength].TrimEnd();
        if (name.Length == 0 && Uri.TryCreate(device.Address, UriKind.Absolute, out var uri)) name = uri.Host;
        if (name.Length > MaximumProfileNameLength) name = name[..MaximumProfileNameLength];
        return name.Length == 0 ? "Kodi" : name;
    }

    private void UseDiscoveredDevice(object? parameter)
    {
        if (!CanEdit || SelectedDiscoveredDevice is not { Address.Length: > 0 } device) return;
        (parameter as PasswordBox)?.Clear();
        InvalidateConnection("Adresse aus Netzwerksuche übernommen. Bitte Verbindungstest starten.");
        Address = device.Address;
        UserName = "";
        UseAuthentication = false;
        Status = device.RequiresAuthentication
            ? "Adresse aus Netzwerksuche übernommen; der Diensttyp kennzeichnet eine Anmeldung. Bitte Benutzername und Passwort eingeben und Verbindung testen."
            : "Adresse aus Netzwerksuche übernommen. Bitte Verbindungstest starten.";
    }

    private async Task TestAsync(object? parameter)
    {
        if (IsTesting) return;
        _connected = false; _discovery = null; _activePlayerId = null; CommandManager.InvalidateRequerySuggested();
        PlaybackStatus = "Wiedergabe noch nicht abgefragt.";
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

    private bool CanNavigate(KodiNavigationAction action) => CanEdit && _connected &&
        _discovery is { Permission: KodiNavigationPermission.Granted } discovery &&
        discovery.Methods.TryGetValue(action, out var state) && state == KodiNavigationMethodState.Described;

    private void InvalidateConnection(string status)
    {
        _revision++;
        _connected = false;
        _discovery = null;
        _activePlayerId = null;
        PlaybackStatus = "Wiedergabe noch nicht abgefragt.";
        _cancellation?.Cancel();
        Status = _navigationInProgress || _playbackActionInProgress ? status + " Das Ergebnis des laufenden Befehls ist ungewiss." : status;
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

    private async Task ReadPlaybackAsync(object? parameter)
    {
        if (!CanEdit || !_connected) return;
        _activePlayerId = null; CommandManager.InvalidateRequerySuggested();
        PlaybackStatus = "Wiedergabe wird abgefragt …";
        if (!TryRequest(parameter, out var endpoint, out var credentials))
        { PlaybackStatus = "Wiedergabe konnte nicht abgefragt werden."; return; }
        using var cancellation = new CancellationTokenSource(); _cancellation = cancellation;
        int revision = _revision; IsTesting = true;
        try
        {
            var result = await _playback.ReadAsync(endpoint!, credentials, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (revision != _revision) return;
            if (result.State == KodiPlaybackState.NoActivePlayers)
                PlaybackStatus = "Kein aktiver Player zum Zeitpunkt der Abfrage.";
            else if (result.State is KodiPlaybackState.Available or KodiPlaybackState.Partial)
            {
                if (result.Players.Count == 1 && result.Players[0].Id >= 0) _activePlayerId = result.Players[0].Id;
                var lines = new List<string> { result.State == KodiPlaybackState.Partial
                    ? "Wiedergabe teilweise abgefragt; Angaben können fehlen." : "Wiedergabe zum Zeitpunkt der Abfrage:" };
                foreach (var player in result.Players.Take(KodiPlaybackStatusClient.MaximumPlayers))
                {
                    var kind = player.Kind switch { KodiPlaybackKind.Audio => "Audio", KodiPlaybackKind.Video => "Video", KodiPlaybackKind.Picture => "Bilder", _ => "Unbekannt" };
                    var speed = player.Speed is null ? "unbekannt" : player.Speed == 0 ? "pausiert" : $"Geschwindigkeit {player.Speed}";
                    var progress = player.Percentage is null ? "unbekannt" : $"{player.Percentage.Value:0.##} %";
                    lines.Add($"Player {player.Id} ({kind}): {speed}; Fortschritt {progress}; Zeit {player.Position?.ToString("c") ?? "unbekannt"} / {player.Duration?.ToString("c") ?? "unbekannt"}.");
                }
                PlaybackStatus = string.Join("\n", lines);
            }
            else PlaybackStatus = result.State == KodiPlaybackState.AuthenticationRequired
                ? "Wiedergabe nicht verfügbar: Anmeldung erforderlich oder Zugriff verweigert."
                : "Wiedergabe nicht verfügbar; Verbindung oder Antwort prüfen.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { if (revision == _revision) PlaybackStatus = "Wiedergabeabfrage abgebrochen."; }
        catch (Exception)
        { if (revision == _revision) PlaybackStatus = "Wiedergabeabfrage fehlgeschlagen."; }
        finally { _cancellation = null; IsTesting = false; }
    }

    private async Task ControlPlaybackAsync(KodiPlaybackAction action, object? parameter)
    {
        if (!CanEdit || !_connected || !_activePlayerId.HasValue) return;
        int selectedPlayer = _activePlayerId.Value;
        _activePlayerId = null; CommandManager.InvalidateRequerySuggested();
        if (!TryRequest(parameter, out var endpoint, out var credentials)) return;
        using var cancellation = new CancellationTokenSource(); _cancellation = cancellation;
        int revision = _revision; _playbackActionInProgress = true; IsTesting = true;
        PlaybackStatus = "Wiedergabebefehl wird geprüft und gesendet …";
        try
        {
            var result = await _playbackControl.ExecuteAsync(endpoint!, action, selectedPlayer, credentials, cancellation.Token);
            if (revision != _revision) return;
            PlaybackStatus = result switch
            {
                KodiPlaybackControlState.Accepted => "Kodi hat den Wiedergabebefehl bestätigt. Bitte Status erneut abfragen.",
                KodiPlaybackControlState.Rejected => "Kodi hat den Wiedergabebefehl abgelehnt.",
                KodiPlaybackControlState.NoActivePlayer => "Kein aktiver Player. Bitte Status erneut abfragen.",
                KodiPlaybackControlState.AmbiguousPlayers => "Mehrere aktive Player; keine Aktion gesendet.",
                KodiPlaybackControlState.PlayerChanged => "Aktiver Player hat sich geändert; keine Aktion gesendet.",
                KodiPlaybackControlState.Unavailable => "Berechtigung, Methode oder Player nicht nachgewiesen; keine Aktion gesendet.",
                _ => "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."
            };
        }
        catch (OperationCanceledException) { if (revision == _revision) PlaybackStatus = "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."; }
        catch (Exception) { if (revision == _revision) PlaybackStatus = "Ergebnis ungewiss; der Befehl könnte ausgeführt worden sein."; }
        finally { _cancellation = null; _playbackActionInProgress = false; IsTesting = false; }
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
            Status = result switch
            {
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
