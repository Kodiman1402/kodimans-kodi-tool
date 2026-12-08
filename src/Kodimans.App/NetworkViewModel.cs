using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Controls;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Domain;
using Kodimans.Core.Networking;
using Kodimans.Core.RemoteControl;
using Kodimans.Core.Security;

namespace Kodimans.App;

public interface IKodiProfileStorage
{
    Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken token);
    Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken token);
}

/// <summary>
/// Ablage der Geräteliste über <see cref="DeviceStore"/>: Die Datei behält ihren Namen, wird aber
/// im Geräteformat (Host, Port, Transport, Herkunft) geschrieben. Ein vorhandener Bestand im
/// früheren Profilformat wird einmalig übernommen. Gespeichert werden nur Name und Endpunkt;
/// Zugangsdaten bleiben unberührt, und es wird nichts automatisch verbunden.
/// </summary>
public sealed class KodiProfileStorage : IKodiProfileStorage
{
    private readonly string directory;

    public KodiProfileStorage(string? directory = null)
    {
        this.directory = directory ?? AppPaths.LocalDataDirectory;
    }

    private string FilePath => Path.Combine(directory, AppPaths.DeviceProfileFileName);

    public async Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory)) return Array.Empty<KodiDeviceProfile>();
        IReadOnlyList<KodiDevice> devices;
        try
        {
            devices = await new DeviceStore(FilePath).LoadAsync(token);
        }
        catch (InvalidDataException)
        {
            // Früheres Profilformat (Eigenschaften id/name/endpoint) einmalig in das Geräteformat übernehmen.
            var legacy = await new KodiDeviceProfileStore(FilePath).LoadAsync(token);
            if (legacy.Count == 0) return Array.Empty<KodiDeviceProfile>();
            await SaveAsync(legacy, token);
            return legacy;
        }

        var profiles = new List<KodiDeviceProfile>(devices.Count);
        foreach (var device in devices)
        {
            profiles.Add(new KodiDeviceProfile(device.Id, device.Name, device.JsonRpcUri.AbsoluteUri));
        }

        return profiles.AsReadOnly();
    }

    public async Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        token.ThrowIfCancellationRequested();
        var devices = new List<KodiDevice>(profiles.Count);
        foreach (var profile in profiles)
        {
            if (!KodiHttpEndpoint.TryCreate(profile.Endpoint, out var endpoint) || endpoint is null)
            {
                throw new InvalidDataException("Geräteprofil enthält keinen gültigen Endpunkt.");
            }

            devices.Add(new KodiDevice
            {
                Id = profile.Id,
                Name = profile.Name,
                Host = endpoint.JsonRpcUri.Host,
                Port = endpoint.JsonRpcUri.Port,
                Transport = endpoint.JsonRpcUri.Scheme == Uri.UriSchemeHttps ? KodiTransport.Https : KodiTransport.Http,
                Source = DeviceSource.Manual,
            });
        }

        Directory.CreateDirectory(directory);
        await new DeviceStore(FilePath).SaveAsync(devices, token);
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

    /// <summary>
    /// Wahr, wenn der Treffer Kodis HTTP-Webserver bezeichnet und damit vom HTTP-Verbindungstest
    /// angesprochen werden kann. Der reine JSON-RPC-Dienst auf dem TCP-/WebSocket-Port (Standard
    /// 9090) und der Ereignisdienst (UDP) beantworten keine HTTP-Anfrage.
    /// </summary>
    public required bool IsHttpService { get; init; }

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
        var isHttp = IsHttpWebServer(service);
        var hint = isHttp
            ? service.RequiresAuthentication ? " · Diensttyp kennzeichnet Anmeldung (HTTP-Webserver, meist Port 8080)" : ""
            : IsEventServer(service)
                ? " · kein HTTP-Dienst (Kodi-Ereignisdienst); für den Verbindungstest den Webserver-Eintrag mit Anmeldung wählen"
                : " · kein HTTP-Dienst (Kodi TCP-/WebSocket-JSON-RPC); für den Verbindungstest den Webserver-Eintrag mit Anmeldung wählen";
        return new NetworkDiscoveredDevice
        {
            InstanceName = service.InstanceName,
            ServiceType = service.ServiceType,
            Address = address,
            RequiresAuthentication = service.RequiresAuthentication,
            IsHttpService = isHttp,
            Display = $"{service.InstanceName} · {(address.Length == 0 ? "keine gültige Adresse" : address)}{hint}",
        };
    }

    /// <summary>
    /// Wahr, wenn der Dienst voraussichtlich Kodis HTTP-Webserver ist. Der Zusatz <c>-h</c>
    /// kennzeichnet ihn; der reine JSON-RPC-Dienst auf dem TCP-/WebSocket-Port (Standard 9090)
    /// und der Ereignisdienst sind kein HTTP-Webserver.
    /// </summary>
    private static bool IsHttpWebServer(KodiDiscoveredService service) =>
        service.RequiresAuthentication
        || (!IsEventServer(service) && service.Port != KodiWebSocketEndpoint.DefaultPort);

    private static bool IsEventServer(KodiDiscoveredService service) =>
        string.Equals(service.ServiceType, KodiDiscoveryServiceType.EventServer, StringComparison.OrdinalIgnoreCase);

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
    private const int MaximumSessionNotifications = 20;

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
    private readonly Func<IKodiNotificationSession> _sessionFactory;
    private readonly IReadOnlyList<TimeSpan> _sessionReconnectDelays;
    private readonly ObservableCollection<string> _sessionNotifications = new();
    private SessionContext? _session;
    private bool _sessionActive;
    private bool _sessionPingInProgress;
    private bool _sessionReconnecting;
    private CancellationTokenSource? _sessionReconnectCancellation;
    private string _webSocketAddress = "";
    private string _sessionStatus = "Netzwerksitzung noch nicht verbunden.";
    private int _sessionNotificationCount;
    private readonly DiagnosticEventLog? _diagnostics;
    private readonly Func<KodiHttpEndpoint, KodiBasicCredentials?, IKodiLiveControlTransport> _liveControlTransportFactory;
    private IKodiLiveControlTransport? _liveTransport;
    private KodiLiveControl? _liveControl;
    private KodiHttpEndpoint? _liveControlEndpoint;
    private bool _liveControlBusy;
    private string _liveControlStatus = "Live-Steuerung nicht verbunden.";
    private string _liveVolumeValue = "";
    private readonly ProfileCredentialStore? _profileCredentials;
    private bool _rememberPassword;
    private string? _rememberedPassword;

    public NetworkViewModel(IKodiConnectionProbe probe, IKodiNavigationService? navigation = null, IKodiProfileStorage? profileStorage = null, IKodiPlaybackService? playback = null, IKodiPlaybackControlService? playbackControl = null, IKodiNetworkDiscovery? networkDiscovery = null, Func<IKodiNotificationSession>? notificationSessionFactory = null, IReadOnlyList<TimeSpan>? sessionReconnectDelays = null, DiagnosticEventLog? diagnosticLog = null, Func<KodiHttpEndpoint, KodiBasicCredentials?, IKodiLiveControlTransport>? liveControlTransportFactory = null, ICredentialStore? credentialStore = null)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        _navigation = navigation ?? new KodiNavigationService();
        _playback = playback ?? new KodiPlaybackService();
        _playbackControl = playbackControl ?? new KodiPlaybackControlService();
        _profileStorage = profileStorage ?? new KodiProfileStorage();
        _networkDiscovery = networkDiscovery ?? new KodiNetworkDiscovery();
        _sessionFactory = notificationSessionFactory ?? (() => new KodiNotificationSession());
        _sessionReconnectDelays = sessionReconnectDelays ?? [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];
        _diagnostics = diagnosticLog;
        _liveControlTransportFactory = liveControlTransportFactory ?? CreateDefaultLiveControlTransport;
        _profileCredentials = credentialStore is null ? null : new ProfileCredentialStore(credentialStore);
        Profiles = new ReadOnlyObservableCollection<KodiDeviceProfile>(_profiles);
        DiscoveredDevices = new ReadOnlyObservableCollection<NetworkDiscoveredDevice>(_discoveredDevices);
        SessionNotifications = new ReadOnlyObservableCollection<string>(_sessionNotifications);
        LoadProfilesCommand = new Command(async _ => await LoadProfilesAsync(), () => CanEdit);
        SaveProfileCommand = new Command(async parameter => await SaveProfileAsync(parameter), () => CanEdit);
        UseProfileCommand = new Command(async parameter => await UseProfileAsync(parameter), () => CanEdit && SelectedProfile is not null);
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
        DeriveSessionAddressCommand = new Command(_ => DeriveSessionAddress(), () => CanEdit && _session is null && !_sessionReconnecting);
        DeriveSessionFromProfileCommand = new Command(_ => DeriveSessionFromProfile(),
            () => CanEdit && SelectedProfile is not null && _session is null && !_sessionReconnecting);
        ConnectSessionCommand = new Command(async parameter => await ConnectSessionAsync(parameter), () => CanEdit && _session is null && !_sessionReconnecting);
        DisconnectSessionCommand = new Command(_ => DisconnectSession(), () => _session is not null || _sessionReconnecting);
        PingSessionCommand = new Command(async _ => await PingSessionAsync(), () => CanEdit && _sessionActive && !_sessionPingInProgress);
        LiveUpCommand = LiveCommand(KodiLiveControlCommand.InputUp);
        LiveDownCommand = LiveCommand(KodiLiveControlCommand.InputDown);
        LiveLeftCommand = LiveCommand(KodiLiveControlCommand.InputLeft);
        LiveRightCommand = LiveCommand(KodiLiveControlCommand.InputRight);
        LiveSelectCommand = LiveCommand(KodiLiveControlCommand.InputSelect);
        LiveBackCommand = LiveCommand(KodiLiveControlCommand.InputBack);
        LiveHomeCommand = LiveCommand(KodiLiveControlCommand.InputHome);
        LiveContextMenuCommand = LiveCommand(KodiLiveControlCommand.InputContextMenu);
        LivePlayPauseCommand = LiveCommand(KodiLiveControlCommand.PlayerPlayPause);
        LiveStopCommand = LiveCommand(KodiLiveControlCommand.PlayerStop);
        LiveActivePlayersCommand = LiveCommand(KodiLiveControlCommand.PlayerGetActivePlayers);
        LiveGetVolumeCommand = LiveCommand(KodiLiveControlCommand.ApplicationGetVolume);
        LiveSetVolumeCommand = new Command(async parameter => await SetLiveVolumeFromInputAsync(parameter), () => CanLiveControl);
        LiveVolumeUpCommand = LiveCommand(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Increment());
        LiveVolumeDownCommand = LiveCommand(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Decrement());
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
    public ICommand DeriveSessionAddressCommand { get; }

    /// <summary>
    /// Leitet die WebSocket-Adresse unmittelbar aus dem ausgewählten Profil der Geräteablage
    /// (<c>devices.json</c>) ab. Der Befehl sendet nichts, übernimmt keine Zugangsdaten und baut
    /// keine Sitzung auf.
    /// </summary>
    public ICommand DeriveSessionFromProfileCommand { get; }
    public ICommand ConnectSessionCommand { get; }
    public ICommand DisconnectSessionCommand { get; }

    /// <summary>
    /// Sendet <c>JSONRPC.Ping</c> über die bestehende Sitzung. Nur verfügbar, solange eine
    /// Sitzung aktiv ist; das Ergebnis wird ausschließlich als fester Text gemeldet.
    /// </summary>
    public ICommand PingSessionCommand { get; }

    /// <summary>
    /// Die dreizehn freigegebenen Live-Control-Kommandos sowie zwei Lautstärkeschritte. Jeder
    /// Aufruf sendet genau eine HTTP-Anfrage an dasselbe Gerät; ohne aktive Sitzung sind alle
    /// Kommandos gesperrt, und nach einem Wiederaufbau wird nichts nachgeholt (M7-3/M7-5).
    /// </summary>
    public ICommand LiveUpCommand { get; }
    public ICommand LiveDownCommand { get; }
    public ICommand LiveLeftCommand { get; }
    public ICommand LiveRightCommand { get; }
    public ICommand LiveSelectCommand { get; }
    public ICommand LiveBackCommand { get; }
    public ICommand LiveHomeCommand { get; }
    public ICommand LiveContextMenuCommand { get; }
    public ICommand LivePlayPauseCommand { get; }
    public ICommand LiveStopCommand { get; }
    public ICommand LiveActivePlayersCommand { get; }
    public ICommand LiveGetVolumeCommand { get; }
    public ICommand LiveSetVolumeCommand { get; }
    public ICommand LiveVolumeUpCommand { get; }
    public ICommand LiveVolumeDownCommand { get; }

    /// <summary>
    /// Wahr, solange eine HTTP-Steuerung gebunden ist. Die Steuerung hängt bewusst nicht an der
    /// WebSocket-Sitzung: Jeder Befehl geht als eigene HTTP-Anfrage an den geprüften Endpunkt.
    /// </summary>
    public bool LiveControlAvailable => _liveControl is not null && _liveControlEndpoint is not null;
    public bool IsLiveControlBusy => _liveControlBusy;

    /// <summary>Fester Statustext der Steuerung; enthält nie Servertexte oder Zugangsdaten.</summary>
    public string LiveControlStatus { get => _liveControlStatus; private set { _liveControlStatus = value; Changed(); } }

    /// <summary>Ganzzahlige Zieleingabe für <see cref="LiveSetVolumeCommand"/> (0 bis 100).</summary>
    public string LiveVolumeValue { get => _liveVolumeValue; set { _liveVolumeValue = value ?? ""; Changed(); } }

    /// <summary>Steuerung nur bei gebundenem Endpunkt und ohne laufende Aktion.</summary>
    private bool CanLiveControl => CanEdit && _liveControl is not null && _liveControlEndpoint is not null && !_liveControlBusy;
    public ReadOnlyObservableCollection<string> SessionNotifications { get; }
    public bool IsSessionActive => _sessionActive;
    public int SessionNotificationCount => _sessionNotificationCount;
    public string SessionStatus { get => _sessionStatus; private set { _sessionStatus = value; Changed(); } }
    public string WebSocketAddress
    {
        get => _webSocketAddress;
        set
        {
            value ??= "";
            if (_webSocketAddress == value) return;
            _webSocketAddress = value;
            Changed();
        }
    }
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

    /// <summary>Wahr, wenn eine Zugangsdatenablage eingebunden ist und Merken möglich ist.</summary>
    public bool CanRememberPassword => _profileCredentials is not null;

    /// <summary>
    /// Merkt Benutzername und Passwort für aufeinanderfolgende Aktionen und legt sie auf
    /// ausdrücklichen Wunsch verschlüsselt am Geräteprofil ab. Ohne diese Markierung bleibt es
    /// beim bisherigen Verhalten: Das Passwortfeld wird nach jeder Aktion geleert.
    /// </summary>
    public bool RememberPassword
    {
        get => _rememberPassword;
        set
        {
            if (_rememberPassword == value) return;
            _rememberPassword = value;
            if (!value) _rememberedPassword = null;
            Changed();
        }
    }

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
        // Nach dem Laden bleibt die Liste bedienbar: Das erste Profil wird ausgewählt, damit
        // „Profil übernehmen“ nicht gesperrt wirkt. Auswahl ist keine Verbindung und füllt keine Felder.
        SelectedProfile = _profiles.Count > 0 ? _profiles[0] : null;
    }

    private async Task LoadProfilesAsync()
    {
        if (!CanEdit) return;
        SetProfileBusy(true);
        try
        {
            var profiles = await _profileStorage.LoadAsync(CancellationToken.None);
            ReplaceProfiles(profiles);
            Status = profiles.Count == 0
                ? "Keine Geräteprofile gespeichert. Namen und Adresse eingeben und „Profil speichern“ wählen."
                : $"Geräteprofile geladen: {profiles.Count}. Ausgewählt: „{SelectedProfile?.Name}“. Mit „Profil übernehmen“ werden Name und Adresse in die Felder übernommen.";
        }
        catch (Exception) { Status = "Geräteprofile konnten nicht geladen werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    /// <summary>
    /// Speichert Name und Adresse als Geräteprofil. Auf ausdrücklichen Wunsch
    /// (<see cref="RememberPassword"/>) werden Benutzername und Passwort zusätzlich verschlüsselt
    /// über die Zugangsdatenablage an das Profil gebunden; die Gerätedatei selbst bleibt frei von
    /// Zugangsdaten.
    /// </summary>
    private async Task SaveProfileAsync(object? parameter)
    {
        if (!CanEdit) return;
        if (string.IsNullOrWhiteSpace(ProfileName) || ProfileName.Length > MaximumProfileNameLength || ProfileName.Any(char.IsControl) ||
            !KodiHttpEndpoint.TryCreate(Address, out var endpoint) || endpoint is null)
        { Status = "Profil benötigt einen gültigen Namen und eine HTTP(S)-Adresse ohne Zugangsdaten."; return; }
        SetProfileBusy(true);
        try
        {
            var profiles = (await _profileStorage.LoadAsync(CancellationToken.None)).ToList();
            string target = endpoint.JsonRpcUri.AbsoluteUri;
            var existing = profiles.FirstOrDefault(p => string.Equals(p.Endpoint, target, StringComparison.OrdinalIgnoreCase));
            KodiDeviceProfile profile;
            if (existing is null)
            {
                profile = new KodiDeviceProfile(Guid.NewGuid(), ProfileName, target);
                profiles.Add(profile);
                await _profileStorage.SaveAsync(profiles, CancellationToken.None);
            }
            else
            {
                // Die Ablage erlaubt je Adresse genau ein Profil. Vorhandenes Profil verwenden,
                // statt die Speicherung abzulehnen; nur die Zugangsdaten kommen hinzu.
                profile = existing;
            }

            ReplaceProfiles(profiles);

            // Das gerade gespeicherte Profil bleibt ausgewählt, damit „Profil übernehmen“ sofort nutzbar ist.
            SelectedProfile = _profiles.FirstOrDefault(p => p.Id == profile.Id) ?? SelectedProfile;

            if (!RememberPassword || _profileCredentials is null)
            {
                Status = existing is null
                    ? "Geräteprofil gespeichert; Zugangsdaten werden nicht gespeichert."
                    : $"Für diese Adresse ist bereits das Profil „{profile.Name}“ gespeichert; nichts geändert. Kästchen „Passwort im Profil speichern“ anhaken, um die Anmeldung abzulegen.";
                return;
            }

            string password = (parameter as PasswordBox)?.Password ?? _rememberedPassword ?? "";
            try { _ = new KodiBasicCredentials(UserName, password); }
            catch (ArgumentException)
            {
                Status = "Geräteprofil gespeichert; Zugangsdaten wurden nicht übernommen, weil Benutzername oder Passwort fehlt. Bitte beides eingeben und Profil erneut speichern.";
                return;
            }

            await _profileCredentials.StoreAsync(profile.Id, UserName, password, CancellationToken.None);
            _rememberedPassword = password;
            Status = existing is null
                ? "Geräteprofil gespeichert; Benutzername und Passwort liegen verschlüsselt am Profil (nur dieser Windows-Benutzer). Die Gerätedatei enthält keine Zugangsdaten."
                : $"Anmeldung am bereits gespeicherten Profil „{profile.Name}“ hinterlegt: Benutzername und Passwort liegen verschlüsselt am Profil (nur dieser Windows-Benutzer).";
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
            if (_profileCredentials is not null) await _profileCredentials.RemoveAsync(id, CancellationToken.None);
            _rememberedPassword = null;
            Status = "Geräteprofil entfernt; zugehörige gespeicherte Zugangsdaten wurden gelöscht. Kodi-Daten wurden nicht verändert.";
        }
        catch (Exception) { Status = "Geräteprofil konnte nicht entfernt werden. Datei oder Zugriff prüfen."; }
        finally { SetProfileBusy(false); }
    }

    /// <summary>
    /// Übernimmt ein Geräteprofil. Sind am Profil verschlüsselte Zugangsdaten abgelegt, werden
    /// Benutzername und Passwort in die Felder übernommen, damit die nächste Aktion ohne
    /// Neueingabe möglich ist. Ohne gespeicherte Zugangsdaten bleiben die Felder leer.
    /// </summary>
    private async Task UseProfileAsync(object? parameter)
    {
        if (!CanEdit || SelectedProfile is null) return;
        var profile = SelectedProfile;
        var passwordBox = parameter as PasswordBox;
        passwordBox?.Clear();
        _rememberedPassword = null;
        InvalidateConnection("Geräteprofil gewählt. Bitte Verbindungstest starten.");
        Address = profile.Endpoint;
        UserName = "";
        UseAuthentication = false;
        ProfileName = profile.Name;
        Status = "Geräteprofil gewählt. Bitte Verbindungstest starten.";

        if (_profileCredentials is null) return;
        SetProfileBusy(true);
        try
        {
            var stored = await _profileCredentials.RetrieveAsync(profile.Id, CancellationToken.None);
            if (stored is not { } credential)
            {
                RememberPassword = false;
                Status = "Geräteprofil gewählt; für dieses Profil sind keine Zugangsdaten gespeichert. Bitte Verbindungstest starten.";
                return;
            }

            try { _ = new KodiBasicCredentials(credential.UserName, credential.Password); }
            catch (ArgumentException)
            {
                RememberPassword = false;
                Status = "Geräteprofil gewählt, aber die gespeicherten Zugangsdaten sind ungültig. Bitte Zugangsdaten neu eingeben und Profil erneut speichern.";
                return;
            }

            UserName = credential.UserName;
            UseAuthentication = true;
            RememberPassword = true;
            _rememberedPassword = credential.Password;
            if (passwordBox is not null) passwordBox.Password = credential.Password;
            Status = "Geräteprofil gewählt; gespeicherte Anmeldung übernommen. Bitte Verbindungstest starten; das Passwortfeld bleibt gefüllt.";
        }
        catch (InvalidDataException)
        {
            RememberPassword = false;
            Status = "Geräteprofil gewählt, aber die gespeicherten Zugangsdaten sind unlesbar. Bitte Passwort neu eingeben und Profil erneut speichern.";
        }
        catch (Exception)
        {
            RememberPassword = false;
            Status = "Geräteprofil gewählt; gespeicherte Zugangsdaten konnten nicht gelesen werden. Bitte Passwort erneut eingeben.";
        }
        finally { SetProfileBusy(false); }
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
        Status = !device.IsHttpService
            ? "Adresse übernommen, aber dieser Dienst ist kein Kodi-HTTP-Webserver (meist Kodis TCP-/WebSocket-JSON-RPC oder Ereignisdienst). Der HTTP-Verbindungstest kann so nicht gelingen: Bitte den Treffer mit „Anmeldung“ (Webserver, meist Port 8080) übernehmen. Die WebSocket-Sitzung lässt sich aus einer gültigen HTTP-Adresse dieses Hosts ableiten."
            : device.RequiresAuthentication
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
            if (_connected && endpoint is not null) AttachLiveControl(endpoint);
            else DetachLiveControl();
            Status = result.State switch
            {
                KodiProbeState.Pong => "JSON-RPC-Antwort entspricht Ping. Identität und Echtheit des Geräts sind nicht nachgewiesen.",
                KodiProbeState.AuthenticationRequired => UseAuthentication
                    ? "Authentifizierung erforderlich oder Zugriff verweigert. Benutzername und Passwort prüfen; das Passwortfeld leert sich nach jeder Aktion."
                    : "Authentifizierung erforderlich oder Zugriff verweigert: „HTTP-Basic-Anmeldung verwenden“ ist nicht angehakt, deshalb wurden keine Zugangsdaten gesendet. Kästchen aktivieren, Benutzername und Passwort eingeben und den Test wiederholen.",
                KodiProbeState.HttpError => "HTTP-Anfrage fehlgeschlagen oder Weiterleitung erhalten.",
                KodiProbeState.InvalidResponse => "Keine passende JSON-RPC-Ping-Antwort.",
                KodiProbeState.ResponseTooLarge => "Antwort überschreitet das Größenlimit.",
                KodiProbeState.Timeout => "Zeitüberschreitung beim Verbindungstest.",
                _ => "Endpunkt nicht erreichbar. Adresse und Port prüfen: Der HTTP-Verbindungstest spricht nur den Kodi-Webserver an (meist Port 8080), nicht den JSON-RPC-/WebSocket-Port 9090."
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
        DetachLiveControl();
        _connected = false;
        _discovery = null;
        _activePlayerId = null;
        PlaybackStatus = "Wiedergabe noch nicht abgefragt.";
        _cancellation?.Cancel();
        _sessionReconnectCancellation?.Cancel();
        if (_session is { } session)
        {
            // Die Sitzung gehört zur bisherigen Adresse und zu den bisherigen Zugangsdaten.
            session.StopRequested = true;
            SessionStatus = "Sitzung wird getrennt …";
            session.Cancellation.Cancel();
        }
        Status = _navigationInProgress || _playbackActionInProgress ? status + " Das Ergebnis des laufenden Befehls ist ungewiss." : status;
        CommandManager.InvalidateRequerySuggested();
    }

    private bool TryRequest(object? parameter, out KodiHttpEndpoint? endpoint, out KodiBasicCredentials? credentials)
    {
        var passwordBox = parameter as PasswordBox;
        if (RememberPassword && passwordBox is not null && passwordBox.Password.Length == 0 && _rememberedPassword is not null)
            passwordBox.Password = _rememberedPassword;
        string password = passwordBox?.Password ?? "";
        // Ohne gemerktes Passwort bleibt es beim bisherigen Verhalten: Das Feld wird nach jeder Aktion geleert.
        if (!RememberPassword) passwordBox?.Clear();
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
            else PlaybackStatus = result.State switch
            {
                KodiPlaybackState.AuthenticationRequired => UseAuthentication
                    ? "Wiedergabe nicht verfügbar: Anmeldung erforderlich oder Zugriff verweigert. Benutzername und Passwort prüfen."
                    : "Wiedergabe nicht verfügbar: Anmeldung erforderlich oder Zugriff verweigert. „HTTP-Basic-Anmeldung verwenden“ ist nicht angehakt, deshalb wurden keine Zugangsdaten gesendet.",
                _ => "Wiedergabe nicht verfügbar; Verbindung oder Antwort prüfen."
            };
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

    private Command LiveCommand(KodiLiveControlCommand command, KodiVolumeArgument? volume = null) =>
        new(async parameter => await ExecuteLiveAsync(command, volume, parameter), () => CanLiveControl);

    /// <summary>
    /// Sendet genau eine freigegebene Aktion über die gebundene Fassade. Angezeigt wird
    /// ausschließlich der feste Text aus <see cref="KodiLiveControlResult.DisplayText"/>; während
    /// einer laufenden Aktion bleiben alle Kommandos gesperrt (M7-3). Bei aktivierter Anmeldung
    /// werden Benutzername und Passwort aus den Eingabefeldern je Aktion neu übernommen; der
    /// Transport gilt nur für diesen einen Aufruf und wird danach verworfen. Das Passwortfeld wird
    /// hier nicht geleert, sonst wäre keine aufeinanderfolgende Fernbedienung möglich.
    /// </summary>
    private async Task ExecuteLiveAsync(KodiLiveControlCommand command, KodiVolumeArgument? volume = null,
        object? parameter = null)
    {
        var control = _liveControl;
        var endpoint = _liveControlEndpoint;
        if (control is null || endpoint is null) { LiveControlStatus = "Live-Steuerung nicht bereit: bitte zuerst den Verbindungstest ausführen."; return; }
        if (_liveControlBusy) { LiveControlStatus = "Eine Aktion läuft bereits."; return; }

        if (RememberPassword && parameter is PasswordBox box && box.Password.Length == 0 && _rememberedPassword is not null)
            box.Password = _rememberedPassword;

        KodiBasicCredentials? credentials = null;
        if (UseAuthentication)
        {
            string password = (parameter as PasswordBox)?.Password ?? "";
            if (password.Length == 0)
            {
                LiveControlStatus = "Passwortfeld ist leer. Bei aktivierter Anmeldung lehnt Kodi den Befehl sonst ab (401). Bitte Passwort eingeben – oder „Passwort im Profil speichern“ anhaken.";
                return;
            }
            try { credentials = new KodiBasicCredentials(UserName, password); }
            catch (ArgumentException)
            {
                LiveControlStatus = "Anmeldung unvollständig: Benutzername fehlt oder ist ungültig. Das Passwortfeld bleibt hier gefüllt.";
                return;
            }
        }

        _liveControlBusy = true;
        Changed(nameof(IsLiveControlBusy));
        CommandManager.InvalidateRequerySuggested();
        LiveControlStatus = "Aktion wird gesendet …";
        try
        {
            if (credentials is null || endpoint is null)
            {
                var plain = await control.ExecuteAsync(command, volume);
                LiveControlStatus = plain.DisplayText;
            }
            else
            {
                var transport = _liveControlTransportFactory(endpoint, credentials);
                try
                {
                    using var scoped = new KodiLiveControl(transport, () => true);
                    var authenticated = await scoped.ExecuteAsync(command, volume);
                    LiveControlStatus = authenticated.DisplayText;
                }
                finally
                {
                    (transport as IDisposable)?.Dispose();
                }
            }
        }
        catch (ObjectDisposedException) { LiveControlStatus = "Keine aktive Sitzung."; }
        catch (Exception) { LiveControlStatus = "Ergebnis ungewiss."; }
        finally
        {
            _liveControlBusy = false;
            Changed(nameof(IsLiveControlBusy));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Nimmt ausschließlich eine ganzzahlige Eingabe von 0 bis 100 als Zielwert an.</summary>
    private async Task SetLiveVolumeFromInputAsync(object? parameter)
    {
        if (!int.TryParse(LiveVolumeValue.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value is < 0 or > 100)
        {
            LiveControlStatus = "Lautstärke muss eine ganze Zahl von 0 bis 100 sein.";
            return;
        }

        await ExecuteLiveAsync(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Absolute(value), parameter);
    }

    /// <summary>
    /// Bindet die Live-Control-Fassade an den geprüften HTTP-Endpunkt. Die Kommandos gehen als
    /// einzelne HTTP-Anfragen an denselben Host: bevorzugt über die eingegebene HTTP-Adresse, sonst
    /// über den Standardport 8080. Ohne bestimmbare HTTP-Adresse bleibt die Steuerung gesperrt.
    /// Eine WebSocket-Sitzung ist dafür nicht erforderlich (M7-7).
    /// </summary>
    private void AttachLiveControl(KodiWebSocketEndpoint sessionEndpoint)
    {
        var controlEndpoint = ResolveControlEndpoint(sessionEndpoint);
        if (controlEndpoint is null)
        {
            DetachLiveControl();
            LiveControlStatus = "Live-Steuerung nicht verfügbar: zum Sitzungsziel ließ sich keine HTTP-Adresse bestimmen.";
            return;
        }

        AttachLiveControl(controlEndpoint);
    }

    /// <summary>Bindet die Steuerung an einen geprüften HTTP-Endpunkt (nach dem Verbindungstest).</summary>
    private void AttachLiveControl(KodiHttpEndpoint controlEndpoint)
    {
        DetachLiveControl();
        try
        {
            _liveControlEndpoint = controlEndpoint;
            _liveTransport = _liveControlTransportFactory(controlEndpoint, null);
            _liveControl = new KodiLiveControl(_liveTransport, () => true);
            LiveControlStatus = "Live-Steuerung bereit: je Klick genau eine Anfrage an " + controlEndpoint.JsonRpcUri.Authority + ".";
        }
        catch (Exception)
        {
            DetachLiveControl();
            LiveControlStatus = "Live-Steuerung nicht verfügbar: Transport konnte nicht eingerichtet werden.";
            return;
        }

        Changed(nameof(LiveControlAvailable));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Löst die Steuerung von der Sitzung; eine laufende Aktion wird nicht wiederholt.</summary>
    private void DetachLiveControl()
    {
        var wasAttached = _liveControl is not null || _liveTransport is not null;
        _liveControl?.Dispose();
        _liveControl = null;
        (_liveTransport as IDisposable)?.Dispose();
        _liveTransport = null;
        _liveControlEndpoint = null;
        _liveControlBusy = false;
        if (wasAttached) LiveControlStatus = "Live-Steuerung gesperrt: bitte Verbindung erneut testen.";
        Changed(nameof(LiveControlAvailable));
        Changed(nameof(IsLiveControlBusy));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// Bestimmt die HTTP-Adresse für die Steuerung: die eingegebene Adresse, sofern ihr Host dem
    /// Sitzungsziel entspricht, sonst der Standard-Webserver-Port 8080 am Sitzungshost. Die
    /// Ableitung sendet nichts und belegt keine Erreichbarkeit.
    /// </summary>
    private KodiHttpEndpoint? ResolveControlEndpoint(KodiWebSocketEndpoint sessionEndpoint)
    {
        if (KodiHttpEndpoint.TryCreate(Address, out var entered) && entered is not null &&
            string.Equals(entered.JsonRpcUri.Host, sessionEndpoint.Uri.Host, StringComparison.OrdinalIgnoreCase))
            return entered;
        try
        {
            var scheme = sessionEndpoint.Uri.Scheme == "wss" ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
            var builder = new UriBuilder(scheme, sessionEndpoint.Uri.Host, 8080);
            return KodiHttpEndpoint.TryCreate(builder.Uri.GetLeftPart(UriPartial.Authority), out var derived) ? derived : null;
        }
        catch (UriFormatException)
        {
            return null;
        }
    }

    private static IKodiLiveControlTransport CreateDefaultLiveControlTransport(KodiHttpEndpoint endpoint,
        KodiBasicCredentials? credentials) =>
        new KodiLiveControlHttpTransport(endpoint.JsonRpcUri.Authority, endpoint, credentials: credentials);

    /// <summary>
    /// Leitet die WebSocket-Adresse nur aus einer bereits gültigen HTTP(S)-Adresse ab. Der
    /// JSON-RPC-TCP-Dienst auf Port 9090 muss in Kodi ausdrücklich aktiviert sein; die
    /// Ableitung sendet nichts und belegt keine Erreichbarkeit.
    /// </summary>
    private void DeriveSessionAddress()
    {
        if (!CanEdit || _session is not null || _sessionReconnecting) return;
        if (!KodiHttpEndpoint.TryCreate(Address, out var endpoint) || endpoint is null)
        {
            SessionStatus = "Zum Ableiten wird zuerst eine gültige HTTP(S)-Adresse ohne Zugangsdaten benötigt.";
            return;
        }

        SessionStatus = TryApplyDerivedSessionAddress(endpoint)
            ? $"WebSocket-Adresse abgeleitet (Port {KodiWebSocketEndpoint.DefaultPort}). Der Dienst muss in Kodi aktiviert und erreichbar sein; die Ableitung sendet nichts."
            : "WebSocket-Adresse konnte nicht abgeleitet werden. Bitte Adresse prüfen oder direkt eingeben.";
    }

    /// <summary>
    /// Leitet die WebSocket-Adresse unmittelbar aus dem ausgewählten Profil der Geräteablage
    /// (<c>devices.json</c>) ab. Der Befehl sendet nichts, übernimmt keine Zugangsdaten und baut
    /// keine Sitzung auf; er ersetzt nur den Umweg über „Profil übernehmen“.
    /// </summary>
    private void DeriveSessionFromProfile()
    {
        if (!CanEdit || _session is not null || _sessionReconnecting) return;
        if (SelectedProfile is not { } profile)
        {
            SessionStatus = "Zum Ableiten wird zuerst ein Geräteprofil ausgewählt.";
            return;
        }

        if (!KodiHttpEndpoint.TryCreate(profile.Endpoint, out var endpoint) || endpoint is null)
        {
            SessionStatus = "Das Geräteprofil enthält keine gültige HTTP(S)-Adresse; bitte das Profil prüfen.";
            return;
        }

        Address = profile.Endpoint;
        UserName = "";
        UseAuthentication = false;
        SessionStatus = TryApplyDerivedSessionAddress(endpoint)
            ? $"WebSocket-Adresse aus dem Geräteprofil abgeleitet (Port {KodiWebSocketEndpoint.DefaultPort}). Es werden keine Zugangsdaten übernommen und keine Sitzung aufgebaut."
            : "WebSocket-Adresse konnte aus dem Geräteprofil nicht abgeleitet werden. Bitte Adresse prüfen oder direkt eingeben.";
    }

    private bool TryApplyDerivedSessionAddress(KodiHttpEndpoint endpoint)
    {
        try
        {
            var secure = endpoint.JsonRpcUri.Scheme == Uri.UriSchemeHttps;
            var derived = KodiWebSocketEndpoint.FromHost(endpoint.JsonRpcUri.Host, KodiWebSocketEndpoint.DefaultPort, secure);
            WebSocketAddress = derived.Uri.AbsoluteUri;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Baut eine ausdrücklich angeforderte WebSocket-Sitzung auf. Zugangsdaten gelten nur für
    /// diesen Aufbau, werden nicht gespeichert und nicht erneut verwendet.
    /// </summary>
    private async Task ConnectSessionAsync(object? parameter)
    {
        if (!CanEdit || _session is not null || _sessionReconnecting) return;
        var passwordBox = parameter as PasswordBox;
        string password = passwordBox?.Password ?? "";
        passwordBox?.Clear();
        if (!KodiWebSocketEndpoint.TryCreate(WebSocketAddress, out var endpoint) || endpoint is null)
        {
            SessionStatus = "Ungültige WebSocket-Adresse. Bitte ws:// oder wss:// ohne Zugangsdaten, Abfrage und Fragment eingeben.";
            return;
        }

        KodiBasicCredentials? credentials = null;
        if (UseAuthentication)
        {
            try { credentials = new KodiBasicCredentials(UserName, password); }
            catch (ArgumentException) { SessionStatus = "Ungültiger Benutzername oder ungültiges Passwort."; return; }
        }

        var context = new SessionContext(_sessionFactory())
        {
            Endpoint = endpoint,
            UsedCredentials = credentials is not null,
        };
        _session = context;
        SessionStatus = "WebSocket-Sitzung wird aufgebaut …";
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var result = await context.Session.ConnectAsync(endpoint, credentials, context.Cancellation.Token);
            if (!ReferenceEquals(_session, context)) return;
            if (result.Outcome != KodiWebSocketConnectOutcome.Connected)
            {
                _session = null;
                RecordDiagnostic(DiagnosticEventCode.NetworkSessionConnectFailed);
                SessionStatus = result.Outcome switch
                {
                    KodiWebSocketConnectOutcome.AuthenticationRequired => UseAuthentication
                        ? "Sitzung nicht aufgebaut: Anmeldung erforderlich oder Zugriff verweigert. Benutzername und Passwort prüfen; das Passwortfeld leert sich nach jeder Aktion."
                        : "Sitzung nicht aufgebaut: Anmeldung erforderlich oder Zugriff verweigert. „HTTP-Basic-Anmeldung verwenden“ ist nicht angehakt, deshalb wurden keine Zugangsdaten gesendet.",
                    KodiWebSocketConnectOutcome.RejectedByServer => "Sitzung nicht aufgebaut: Der Server hat den Handshake abgelehnt.",
                    KodiWebSocketConnectOutcome.Timeout => "Sitzung nicht aufgebaut: Zeitüberschreitung.",
                    _ => "Sitzung nicht aufgebaut: Endpunkt nicht erreichbar."
                };
                await DisposeSessionAsync(context);
                return;
            }

            _sessionActive = true;
            RecordDiagnostic(DiagnosticEventCode.NetworkSessionConnected);
            Changed(nameof(IsSessionActive));
            AttachLiveControl(endpoint);
            SessionStatus = "Sitzung verbunden. Der Server ist nicht als Kodi authentifiziert; Ping ist über die Sitzung möglich. Ein unerwartetes Ende wird ohne Anmeldung bis zu dreimal begrenzt wieder aufgebaut.";
            CommandManager.InvalidateRequerySuggested();
            context.Loop = RunSessionLoopAsync(context);
        }
        catch (OperationCanceledException)
        {
            if (!ReferenceEquals(_session, context)) return;
            _session = null;
            SessionStatus = "Verbindungsaufbau abgebrochen.";
            await DisposeSessionAsync(context);
        }
        catch (Exception)
        {
            if (!ReferenceEquals(_session, context)) return;
            _session = null;
            RecordDiagnostic(DiagnosticEventCode.NetworkSessionConnectFailed);
            SessionStatus = "Verbindungsaufbau fehlgeschlagen.";
            await DisposeSessionAsync(context);
        }
        finally
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void DisconnectSession()
    {
        // Ein laufender Wiederaufbau wird zuerst beendet: Dort besteht zeitweise keine Sitzung,
        // die sonst als "nichts zu tun" gelten würde.
        _sessionReconnectCancellation?.Cancel();
        if (_session is not { } context)
        {
            CommandManager.InvalidateRequerySuggested();
            return;
        }

        context.StopRequested = true;
        // Zwischenmeldung vor dem Abbruch setzen: nach Cancel() darf der Empfangsloop den
        // Endstatus schreiben, ohne von hier aus wieder überschrieben zu werden.
        SessionStatus = "Sitzung wird getrennt …";
        context.Cancellation.Cancel();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Beendet eine bestehende Sitzung beim Schließen des Fensters ohne weitere Statusmeldung.</summary>
    internal void ShutdownSession()
    {
        _sessionReconnectCancellation?.Cancel();
        if (_session is not { } context) return;
        context.StopRequested = true;
        context.Cancellation.Cancel();
    }

    /// <summary>
    /// Empfängt Meldungen, bis der Server schließt, ein Fehler auftritt oder ausdrücklich
    /// getrennt wird. Ein unerwartetes Ende (Server-Schließung oder Transportfehler) löst einen
    /// begrenzten Wiederaufbau ohne Zugangsdaten aus; ein Protokollfehler oder ein
    /// ausdrückliches Trennen beendet die Sitzung endgültig.
    /// </summary>
    private async Task RunSessionLoopAsync(SessionContext context)
    {
        var reconnectEligible = false;
        try
        {
            while (true)
            {
                var result = await context.Session.ReceiveAsync(context.Cancellation.Token);
                if (!ReferenceEquals(_session, context)) return;
                if (result.Outcome == KodiNotificationReadOutcome.Notification && result.Notification is not null)
                {
                    AddSessionNotification(result.Notification.Method);
                    continue;
                }

                context.EndReason = result.Outcome switch
                {
                    KodiNotificationReadOutcome.ClosedByServer => "Der Server hat die Sitzung beendet",
                    KodiNotificationReadOutcome.InvalidMessage => "Unerwarteter Nachrichtentyp",
                    KodiNotificationReadOutcome.MessageTooLarge => "Nachricht überschritt das Größenlimit",
                    _ => "Transportfehler",
                };
                SessionStatus = result.Outcome switch
                {
                    KodiNotificationReadOutcome.ClosedByServer => "Der Server hat die Sitzung beendet. Meldungen aus der Unterbrechung werden nicht nachgeliefert.",
                    KodiNotificationReadOutcome.InvalidMessage => "Sitzung beendet: unerwarteter Nachrichtentyp. Kein Wiederaufbau, weil die Sitzung nicht vertrauenswürdig ist.",
                    KodiNotificationReadOutcome.MessageTooLarge => "Sitzung beendet: Nachricht überschritt das Größenlimit. Kein Wiederaufbau.",
                    _ => "Sitzung beendet: Transportfehler."
                };
                reconnectEligible = result.Outcome is KodiNotificationReadOutcome.ClosedByServer or KodiNotificationReadOutcome.TransportError;
                RecordDiagnostic(result.Outcome is KodiNotificationReadOutcome.InvalidMessage or KodiNotificationReadOutcome.MessageTooLarge
                    ? DiagnosticEventCode.NetworkSessionProtocolFailure
                    : DiagnosticEventCode.NetworkSessionEnded);
                break;
            }
        }
        catch (OperationCanceledException)
        {
            // Ausdrückliches Trennen oder Schließen des Fensters: kein Wiederaufbau.
        }
        catch (Exception)
        {
            if (ReferenceEquals(_session, context))
            {
                SessionStatus = "Sitzung beendet: unerwarteter Fehler.";
                context.EndReason = "Unerwarteter Fehler";
                reconnectEligible = true;
                RecordDiagnostic(DiagnosticEventCode.NetworkSessionEnded);
            }
        }
        finally
        {
            if (ReferenceEquals(_session, context))
            {
                _session = null;
                _sessionActive = false;
                DetachLiveControl();
                Changed(nameof(IsSessionActive));
                if (context.StopRequested || context.Cancellation.IsCancellationRequested)
                {
                    SessionStatus = "Sitzung getrennt. Es erfolgt kein automatischer Wiederaufbau.";
                    RecordDiagnostic(DiagnosticEventCode.NetworkSessionDisconnected);
                }
            }

            await DisposeSessionAsync(context);
            context.Ended.TrySetResult();
            CommandManager.InvalidateRequerySuggested();
        }

        if (reconnectEligible && !context.StopRequested && !context.Cancellation.IsCancellationRequested)
        {
            try
            {
                await TryReconnectAsync(context);
            }
            catch (Exception)
            {
                SessionStatus = "Wiederaufbau fehlgeschlagen: unerwarteter Fehler. Bitte ausdrücklich neu verbinden.";
            }
        }
    }

    /// <summary>
    /// Sendet <c>JSONRPC.Ping</c> über die aktive Sitzung und meldet ausschließlich einen festen
    /// Text aus <see cref="KodiJsonRpcCallResult.Outcome"/> und <see cref="KodiJsonRpcCallResult.ErrorCode"/>.
    /// Servertexte werden nicht angezeigt, und es wird keine Wiedergabe gesteuert. Beendet der Ping
    /// die Sitzung (Zeitlimit, Transportfehler, Ende durch den Server), wird der genauere
    /// Ping-Befund nach dem Sitzungsende gesetzt.
    /// </summary>
    private async Task PingSessionAsync()
    {
        if (_session is not { } context || !_sessionActive || _sessionPingInProgress) return;
        _sessionPingInProgress = true;
        CommandManager.InvalidateRequerySuggested();
        SessionStatus = "JSONRPC.Ping wird über die Sitzung gesendet …";
        try
        {
            var result = await context.Session.SendRequestAsync("JSONRPC.Ping", context.Cancellation.Token);
            if (!ReferenceEquals(_session, context)) return;
            if (PingResultText(result) is { } text)
            {
                RecordDiagnostic(DiagnosticEventCode.NetworkSessionPingAnswered);
                SessionStatus = text;
                return;
            }

            // Sitzungsbeendender Ausgang: erst den Endstatus der Empfängerschleife abwarten,
            // damit der genauere Ping-Befund nicht überschrieben wird.
            try { await context.Ended.Task.WaitAsync(TimeSpan.FromSeconds(5)); }
            catch (TimeoutException) { }
            RecordDiagnostic(DiagnosticEventCode.NetworkSessionPingEnded);
            if (!_sessionActive) SessionStatus = PingEndedText(result.Outcome);
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(_session, context)) SessionStatus = "Ping abgebrochen.";
        }
        catch (Exception)
        {
            if (ReferenceEquals(_session, context)) SessionStatus = "Ping fehlgeschlagen: unerwarteter Fehler.";
        }
        finally
        {
            _sessionPingInProgress = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Fester Meldungstext für einen Ping-Ausgang, der die Sitzung nicht beendet.</summary>
    private static string? PingResultText(KodiJsonRpcCallResult result) => result.Outcome switch
    {
        KodiJsonRpcCallOutcome.Result => string.Equals(result.ResultText, "pong", StringComparison.Ordinal)
            ? "Ping über die Sitzung beantwortet: „pong“. Das belegt nur die Antwort dieses Dienstes, nicht Identität oder Echtheit des Geräts."
            : "Ping beantwortet, aber nicht mit dem erwarteten „pong“. Antwort abweichend; keine weitere Auswertung.",
        KodiJsonRpcCallOutcome.ErrorResponse =>
            $"Ping mit Fehlercode {result.ErrorCode?.ToString(CultureInfo.InvariantCulture) ?? "unbekannt"} beantwortet; der Dienst lehnt die Anfrage ab.",
        KodiJsonRpcCallOutcome.InvalidResponse => "Ping ohne auswertbare Antwort; das Ergebnis ist ungewiss.",
        KodiJsonRpcCallOutcome.NotConnected => "Ping nicht gesendet: Die Sitzung ist nicht mehr verbunden.",
        _ => null,
    };

    /// <summary>Fester Meldungstext für einen Ping-Ausgang, der die Sitzung beendet.</summary>
    private static string PingEndedText(KodiJsonRpcCallOutcome outcome) => outcome switch
    {
        KodiJsonRpcCallOutcome.Timeout =>
            "Ping ohne Antwort: Zeitüberschreitung mit ungewissem Ergebnis; die Sitzung wurde beendet und nicht automatisch wiederhergestellt.",
        KodiJsonRpcCallOutcome.ClosedByServer => "Ping nicht beantwortet: Der Server hat die Sitzung beendet.",
        KodiJsonRpcCallOutcome.InvalidMessage or KodiJsonRpcCallOutcome.MessageTooLarge =>
            "Ping nicht beantwortet: Die Sitzung endete wegen einer unerwarteten Nachricht.",
        _ => "Ping fehlgeschlagen: Transportfehler; die Sitzung wurde beendet.",
    };

    /// <summary>
    /// Übernimmt ausschließlich den geprüften Methodennamen in die Anzeige. Nutzdaten,
    /// Absender und Zeitpunkte werden nicht gespeichert; die Liste enthält die neuesten
    /// Einträge und ist begrenzt.
    /// </summary>
    private void AddSessionNotification(string method)
    {
        _sessionNotificationCount++;
        _sessionNotifications.Insert(0, $"{_sessionNotificationCount}: {method}");
        while (_sessionNotifications.Count > MaximumSessionNotifications)
        {
            _sessionNotifications.RemoveAt(_sessionNotifications.Count - 1);
        }

        Changed(nameof(SessionNotificationCount));
        SessionStatus = $"Meldung {_sessionNotificationCount} empfangen: {method}.";
    }

    /// <summary>
    /// Begrenzter Wiederaufbau nach einem unerwarteten Sitzungsende. Nur ohne Anmeldung:
    /// Zugangsdaten werden nicht gespeichert und deshalb nicht erneut verwendet. Es gibt
    /// höchstens so viele Versuche, wie Pausen konfiguriert sind; ein ausdrückliches Trennen
    /// bricht den Wiederaufbau ab. Der neue Aufbau prüft denselben Endpunkt erneut; Nachrichten
    /// aus der Unterbrechung werden nicht nachgeliefert.
    /// </summary>
    private async Task TryReconnectAsync(SessionContext ended)
    {
        if (ended.Endpoint is not { } endpoint) return;
        if (ended.UsedCredentials)
        {
            SessionStatus = $"{EndReason(ended)}. Zugangsdaten gelten nur für den ersten Aufbau; kein automatischer Wiederaufbau. Bitte ausdrücklich neu verbinden.";
            return;
        }

        if (_sessionReconnectDelays.Count == 0)
        {
            SessionStatus = $"{EndReason(ended)}. Automatischer Wiederaufbau ist nicht aktiviert; bitte ausdrücklich neu verbinden.";
            return;
        }

        if (ended.ReconnectGeneration >= _sessionReconnectDelays.Count)
        {
            SessionStatus = $"{EndReason(ended)}. Automatischer Wiederaufbau wurde ausgeschöpft; bitte ausdrücklich neu verbinden.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _sessionReconnectCancellation = cancellation;
        _sessionReconnecting = true;
        CommandManager.InvalidateRequerySuggested();
        var total = _sessionReconnectDelays.Count;
        var failure = "";
        SessionContext? context = null;
        try
        {
            for (var attempt = 1; attempt <= total; attempt++)
            {
                var delay = _sessionReconnectDelays[attempt - 1];
                SessionStatus = $"{EndReason(ended)}. Wiederaufbauversuch {attempt} von {total} in {DelayText(delay)}; es werden keine Zugangsdaten verwendet.";
                await Task.Delay(delay, cancellation.Token);
                context = new SessionContext(_sessionFactory()) { Endpoint = endpoint, UsedCredentials = false, ReconnectGeneration = ended.ReconnectGeneration + 1 };
                _session = context;
                SessionStatus = $"Wiederaufbauversuch {attempt} von {total} läuft; es werden keine Zugangsdaten verwendet.";
                CommandManager.InvalidateRequerySuggested();
                KodiWebSocketConnectResult result;
                try
                {
                    result = await context.Session.ConnectAsync(endpoint, null, cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    if (ReferenceEquals(_session, context)) _session = null;
                    await DisposeSessionAsync(context);
                    context = null;
                    throw;
                }
                catch (Exception)
                {
                    result = new KodiWebSocketConnectResult(KodiWebSocketConnectOutcome.Unreachable);
                }

                if (result.Outcome == KodiWebSocketConnectOutcome.Connected)
                {
                    _sessionActive = true;
                    RecordDiagnostic(DiagnosticEventCode.NetworkSessionReconnectSucceeded);
                    Changed(nameof(IsSessionActive));
                    AttachLiveControl(endpoint);
                    SessionStatus = $"Sitzung wieder aufgebaut (Versuch {attempt} von {total}, ohne Anmeldung). Meldungen aus der Unterbrechung wurden nicht nachgeliefert.";
                    CommandManager.InvalidateRequerySuggested();
                    context.Loop = RunSessionLoopAsync(context);
                    context = null;
                    return;
                }

                failure = result.Outcome switch
                {
                    KodiWebSocketConnectOutcome.AuthenticationRequired => "Anmeldung erforderlich oder Zugriff verweigert",
                    KodiWebSocketConnectOutcome.RejectedByServer => "Handshake abgelehnt",
                    KodiWebSocketConnectOutcome.Timeout => "Zeitüberschreitung",
                    _ => "Endpunkt nicht erreichbar"
                };
                if (ReferenceEquals(_session, context)) _session = null;
                await DisposeSessionAsync(context);
                context = null;
            }

            SessionStatus = $"{EndReason(ended)}. Automatischer Wiederaufbau blieb nach {total} Versuchen ohne Erfolg (zuletzt: {failure}); bitte ausdrücklich neu verbinden.";
            RecordDiagnostic(DiagnosticEventCode.NetworkSessionReconnectFailed);
        }
        catch (OperationCanceledException)
        {
            SessionStatus = "Wiederaufbau abgebrochen. Es erfolgt kein automatischer Wiederaufbau.";
        }
        finally
        {
            if (context is not null)
            {
                if (ReferenceEquals(_session, context)) _session = null;
                await DisposeSessionAsync(context);
            }

            if (ReferenceEquals(_sessionReconnectCancellation, cancellation)) _sessionReconnectCancellation = null;
            _sessionReconnecting = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Grund des Sitzungsendes als Satzanfang; ohne erfassten Grund ein neutraler Text.</summary>
    private static string EndReason(SessionContext context) => context.EndReason ?? "Sitzung beendet";

    /// <summary>Kurze, kulturunabhängige Dauer für Statusmeldungen des Wiederaufbaus.</summary>
    private static string DelayText(TimeSpan delay) =>
        delay <= TimeSpan.Zero ? "sofort" : $"{delay.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s";

    private static async Task DisposeSessionAsync(SessionContext context)
    {
        try
        {
            await context.Session.CloseAsync(CancellationToken.None);
        }
        catch (Exception)
        {
        }

        try
        {
            await context.Session.DisposeAsync();
        }
        catch (Exception)
        {
        }

        context.Cancellation.Dispose();
    }

    private sealed class SessionContext(IKodiNotificationSession session)
    {
        public IKodiNotificationSession Session { get; } = session;
        public CancellationTokenSource Cancellation { get; } = new();
        public bool StopRequested { get; set; }

        /// <summary>Endpunkt des Aufbaus; nur damit ist ein erneuter Aufbau möglich.</summary>
        public KodiWebSocketEndpoint? Endpoint { get; set; }

        /// <summary>Kennzeichnet einen Aufbau mit Zugangsdaten: dann kein Wiederaufbau.</summary>
        public bool UsedCredentials { get; set; }

        /// <summary>Empfängerschleife der Sitzung, damit ein Ping ihr Ende abwarten kann.</summary>
        public Task Loop { get; set; } = Task.CompletedTask;

        /// <summary>Wird genau einmal gesetzt, sobald die Empfängerschleife die Sitzung aufgegeben hat.</summary>
        public TaskCompletionSource Ended { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Kurzer, fester Grund des Sitzungsendes für Statusmeldungen des Wiederaufbaus.</summary>
        public string? EndReason { get; set; }

        /// <summary>
        /// Zählt Wiederaufbau-Episoden dieser Sitzungskette. Damit endet auch eine Folge von
        /// Aufbauten, die der Server sofort wieder schließt, nach der konfigurierten Anzahl.
        /// </summary>
        public int ReconnectGeneration { get; set; }
    }

    private void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        Status = "Abbruch angefordert …";
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// Feste Sitzungscodes für das Diagnosejournal: Endpunkte, Benutzernamen, Methodennamen,
    /// Servertexte und Zugangsdaten gelangen nie in das Journal.
    /// </summary>
    private void RecordDiagnostic(DiagnosticEventCode code) => _diagnostics?.Record(code);

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private sealed class Command(Action<object?> action, Func<bool> canExecute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute();
        public void Execute(object? parameter) { if (CanExecute(parameter)) action(parameter); }
    }
}
