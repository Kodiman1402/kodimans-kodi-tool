using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Networking;
using Kodimans.Core.RemoteControl;

namespace Kodimans.App.Cross;

/// <summary>
/// Zugriff auf die Netzbausteine der Kernbibliothek. Die Ansicht kennt nur diese Schnittstelle,
/// damit sie ohne Netz und ohne Kodi prüfbar bleibt.
/// </summary>
public interface IKodiSessionGateway
{
    /// <summary>Ein ausdrückliches JSONRPC.Ping an genau die eingegebene Adresse.</summary>
    Task<KodiProbeState> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials,
        CancellationToken cancellationToken);

    /// <summary>Eine lesende Momentaufnahme der Wiedergabe.</summary>
    Task<KodiPlaybackStatus> ReadStatusAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials,
        CancellationToken cancellationToken);

    /// <summary>Transport der dreizehn freigegebenen Live-Control-Kommandos.</summary>
    IKodiLiveControlTransport CreateTransport(string deviceId, KodiHttpEndpoint endpoint,
        KodiBasicCredentials? credentials);
}

/// <summary>Die produktive Umsetzung: unveränderte Kern-Clients, kein Zwischenspeicher.</summary>
public sealed class KodiSessionGateway : IKodiSessionGateway
{
    public async Task<KodiProbeState> ProbeAsync(KodiHttpEndpoint endpoint, KodiBasicCredentials? credentials,
        CancellationToken cancellationToken)
    {
        using var probe = new KodiJsonRpcProbe();
        return (await probe.ProbeAsync(endpoint, credentials, cancellationToken)).State;
    }

    public async Task<KodiPlaybackStatus> ReadStatusAsync(KodiHttpEndpoint endpoint,
        KodiBasicCredentials? credentials, CancellationToken cancellationToken)
    {
        using var status = new KodiPlaybackStatusClient(endpoint);
        return await status.ReadAsync(credentials, cancellationToken);
    }

    public IKodiLiveControlTransport CreateTransport(string deviceId, KodiHttpEndpoint endpoint,
        KodiBasicCredentials? credentials) =>
        new KodiLiveControlHttpTransport(deviceId, endpoint, credentials: credentials);
}


/// <summary>Eine Zeile der festen Aktionsliste: Schlüssel, Beschriftung, Befehl und Volume-Angabe.</summary>
public sealed record KodiAction(string Key, string Label, KodiLiveControlCommand Command,
    KodiVolumeArgument? Volume);

/// <summary>
/// Datenmodell der Kodi-Sitzung: Adresse und Zugangsdaten gelten nur im Arbeitsspeicher, die
/// Verbindung entsteht ausschließlich auf Klick, und jede Aktion geht einzeln über
/// <see cref="KodiLiveControl"/>. Es gibt keine Wiederholung, keine Suche und kein Speichern.
/// </summary>
public sealed class KodiSessionViewModel : INotifyPropertyChanged, IDisposable
{
    private const string NoSession = "Keine aktive Sitzung; es wurde nichts gesendet.";

    private readonly IKodiSessionGateway _gateway;
    private readonly RelayCommand _connectCommand;
    private readonly RelayCommand _disconnectCommand;
    private readonly RelayCommand _statusCommand;
    private readonly RelayCommand _cancelCommand;
    private readonly Dictionary<string, RelayCommand> _actionCommands = [];
    private CancellationTokenSource? _cancellation;
    private KodiLiveControl? _control;
    private KodiHttpEndpoint? _endpoint;
    private KodiBasicCredentials? _credentials;
    private bool _isBusy;
    private bool _isConnected;
    private string _address = "";
    private string _userName = "";
    private string _password = "";
    private string _statusText =
        "Noch nicht verbunden. Geprüft wird ausschließlich die hier eingetragene Adresse mit einem " +
        "JSONRPC.Ping; Adresse und Zugangsdaten werden nicht gespeichert.";
    private string _playbackText = "Noch kein Status gelesen.";
    private string _actionText = "Noch keine Aktion gesendet.";

    /// <param name="gateway">Netzbausteine; ohne Angabe die echten Kern-Clients.</param>
    public KodiSessionViewModel(IKodiSessionGateway? gateway = null)
    {
        _gateway = gateway ?? new KodiSessionGateway();
        _connectCommand = new RelayCommand(() => _ = ConnectAsync(), () => !IsBusy);
        _disconnectCommand = new RelayCommand(Disconnect, () => !IsBusy && IsConnected);
        _statusCommand = new RelayCommand(() => _ = RefreshStatusAsync(), () => !IsBusy && IsConnected);
        _cancelCommand = new RelayCommand(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
        foreach (var action in Actions)
        {
            _actionCommands[action.Key] = new RelayCommand(() => _ = ExecuteAsync(action), () => IsConnected);
        }
    }

    /// <summary>Die feste Aktionsliste der Oberfläche; Reihenfolge und Beschriftung stehen hier.</summary>
    public static IReadOnlyList<KodiAction> Actions { get; } =
    [
        new("left", "Links", KodiLiveControlCommand.InputLeft, null),
        new("right", "Rechts", KodiLiveControlCommand.InputRight, null),
        new("up", "Hoch", KodiLiveControlCommand.InputUp, null),
        new("down", "Runter", KodiLiveControlCommand.InputDown, null),
        new("select", "OK", KodiLiveControlCommand.InputSelect, null),
        new("back", "Zurück", KodiLiveControlCommand.InputBack, null),
        new("home", "Start", KodiLiveControlCommand.InputHome, null),
        new("context", "Kontextmenü", KodiLiveControlCommand.InputContextMenu, null),
        new("playpause", "Wiedergabe/Pause", KodiLiveControlCommand.PlayerPlayPause, null),
        new("stop", "Stopp", KodiLiveControlCommand.PlayerStop, null),
        new("volumeup", "Lauter", KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Increment()),
        new("volumedown", "Leiser", KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Decrement()),
    ];

    public ICommand ConnectCommand => _connectCommand;

    public ICommand DisconnectCommand => _disconnectCommand;

    public ICommand RefreshStatusCommand => _statusCommand;

    public ICommand CancelCommand => _cancelCommand;

    public ICommand LeftCommand => _actionCommands["left"];

    public ICommand RightCommand => _actionCommands["right"];

    public ICommand UpCommand => _actionCommands["up"];

    public ICommand DownCommand => _actionCommands["down"];

    public ICommand SelectCommand => _actionCommands["select"];

    public ICommand BackCommand => _actionCommands["back"];

    public ICommand HomeCommand => _actionCommands["home"];

    public ICommand ContextMenuCommand => _actionCommands["context"];

    public ICommand PlayPauseCommand => _actionCommands["playpause"];

    public ICommand StopCommand => _actionCommands["stop"];

    public ICommand VolumeUpCommand => _actionCommands["volumeup"];

    public ICommand VolumeDownCommand => _actionCommands["volumedown"];

    /// <summary>Wahr, sobald ein Ping bestätigt wurde; nur dann sind Aktionen freigegeben.</summary>
    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (_isConnected == value) return;
            _isConnected = value;
            Changed();
            RaiseCommandStates();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;
            _isBusy = value;
            Changed();
            Changed(nameof(BusyText));
            RaiseCommandStates();
        }
    }

    public string BusyText => IsBusy ? "Vorgang läuft …" : "";

    /// <summary>Adresse wie eingegeben; sie wird nicht gespeichert und nicht ergänzt.</summary>
    public string Address
    {
        get => _address;
        set { if (_address == value) return; _address = value; Changed(); }
    }

    /// <summary>Benutzername der HTTP-Anmeldung; ohne ihn werden keine Zugangsdaten gesendet.</summary>
    public string UserName
    {
        get => _userName;
        set { if (_userName == value) return; _userName = value; Changed(); }
    }

    /// <summary>Passwort der HTTP-Anmeldung; nur im Arbeitsspeicher, nie angezeigt oder gespeichert.</summary>
    public string Password
    {
        get => _password;
        set { if (_password == value) return; _password = value; Changed(); }
    }

    public string StatusText
    {
        get => _statusText;
        private set { if (_statusText == value) return; _statusText = value; Changed(); }
    }

    /// <summary>Lesende Momentaufnahme; Titel, Pfade und Servertexte werden nicht übernommen.</summary>
    public string PlaybackText
    {
        get => _playbackText;
        private set { if (_playbackText == value) return; _playbackText = value; Changed(); }
    }

    /// <summary>Fester Satz der letzten Aktion aus <see cref="KodiLiveControl"/>.</summary>
    public string ActionText
    {
        get => _actionText;
        private set { if (_actionText == value) return; _actionText = value; Changed(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Bricht den laufenden Vorgang ab; eine begonnene Aktion kann damit ungewiss enden.</summary>
    public void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        _cancelCommand.RaiseCanExecuteChanged();
    }

    public void Dispose()
    {
        _control?.Dispose();
        _control = null;
        _credentials = null;
        _endpoint = null;
    }

    private async Task RefreshStatusAsync()
    {
        if (IsBusy) return;
        if (_endpoint is not { } endpoint)
        {
            PlaybackText = "Keine aktive Sitzung; es wurde nichts gelesen.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        PlaybackText = "Der Status wird gelesen …";
        try
        {
            var status = await _gateway.ReadStatusAsync(endpoint, _credentials, cancellation.Token);
            PlaybackText = DescribePlayback(status);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            PlaybackText = "Abgebrochen; es wurde nichts verändert.";
        }
        catch (Exception)
        {
            PlaybackText = "Der Status ließ sich nicht lesen; es wurde nichts verändert.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private async Task ExecuteAsync(KodiAction action)
    {
        if (_control is not { } control)
        {
            ActionText = NoSession;
            return;
        }

        var result = await control.ExecuteAsync(action.Command, action.Volume, CancellationToken.None);
        ActionText = action.Label + ": " + result.DisplayText;
    }

    /// <summary>Fester Satz je Prüfergebnis; Servertexte werden nicht übernommen.</summary>
    private static string DescribeProbe(KodiProbeState state) => state switch
    {
        KodiProbeState.AuthenticationRequired =>
            "Kodi verlangt Zugangsdaten (HTTP-Anmeldung). Ohne sie entsteht keine Sitzung.",
        KodiProbeState.HttpError => "Die Adresse antwortet mit einem HTTP-Fehler; eine Sitzung entsteht nicht.",
        KodiProbeState.InvalidResponse => "Die Antwort ist kein gültiges JSON-RPC; eine Sitzung entsteht nicht.",
        KodiProbeState.ResponseTooLarge =>
            "Die Antwort war zu groß und wurde verworfen; eine Sitzung entsteht nicht.",
        KodiProbeState.Timeout => "Zeitüberschreitung. Es wird nicht wiederholt.",
        _ => "Die Adresse ist nicht erreichbar. Es wird nicht wiederholt.",
    };

    /// <summary>Feste Beschreibung der Momentaufnahme ohne Titel, Pfade oder Adressen.</summary>
    private static string DescribePlayback(KodiPlaybackStatus status)
    {
        var players = string.Join(" · ", status.Players.Select(DescribePlayer));
        var count = status.Players.Count;
        return status.State switch
        {
            KodiPlaybackState.NoActivePlayers => "Kein aktiver Player.",
            KodiPlaybackState.AuthenticationRequired =>
                "Kodi verlangt Zugangsdaten (HTTP-Anmeldung); es wurde nichts gelesen.",
            KodiPlaybackState.Unavailable => "Kein Status erhalten. Es wird nicht wiederholt.",
            KodiPlaybackState.Partial => count == 0
                ? "Angaben unvollständig; kein Player auswertbar."
                : count + " Player gemeldet, Angaben unvollständig: " + players + ".",
            _ => count == 0 ? "Kein Player gemeldet." : count + " Player aktiv: " + players + ".",
        };
    }

    private static string DescribePlayer(KodiPlaybackPlayer player)
    {
        var kind = player.Kind switch
        {
            KodiPlaybackKind.Video => "Video",
            KodiPlaybackKind.Audio => "Ton",
            KodiPlaybackKind.Picture => "Bild",
            _ => "unbekannt",
        };
        var percentage = player.Percentage is { } value ? " " + (int)Math.Round(value) + " %" : "";
        var position = player.Position is { } start ? " " + FormatTime(start) : "";
        var duration = player.Duration is { } end ? "/" + FormatTime(end) : "";
        var speed = player.Speed is { } rate ? " (Tempo " + rate + ")" : "";
        return kind + percentage + position + duration + speed;
    }

    /// <summary>Stunden:Minuten:Sekunden ohne Tagesüberlauf.</summary>
    private static string FormatTime(TimeSpan value) =>
        value < TimeSpan.Zero ? "?" : (int)value.TotalHours + ":" + value.ToString("mm\\:ss");

    private async Task ConnectAsync()
    {
        if (IsBusy) return;
        var address = Address.Trim();
        if (address.Length == 0)
        {
            StatusText = "Bitte eine Adresse eintragen, zum Beispiel http://192.168.178.20:8080.";
            return;
        }

        if (!KodiHttpEndpoint.TryCreate(address, out var endpoint) || endpoint is null)
        {
            StatusText = "Die Adresse ist ungültig. Erlaubt sind nur http oder https mit Host und Port, ohne " +
                "Zugangsdaten, Pfadzusatz, Abfrage oder Sprungmarke.";
            return;
        }

        KodiBasicCredentials? credentials = null;
        if (!string.IsNullOrWhiteSpace(UserName))
        {
            try
            {
                credentials = new KodiBasicCredentials(UserName.Trim(), Password);
            }
            catch (ArgumentException)
            {
                StatusText = "Die Zugangsdaten sind ungültig: Ein Doppelpunkt im Benutzernamen und " +
                    "Steuerzeichen werden abgelehnt.";
                return;
            }
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        CloseSession();
        StatusText = "Die Adresse wird geprüft …";
        try
        {
            var state = await _gateway.ProbeAsync(endpoint, credentials, cancellation.Token);
            if (state != KodiProbeState.Pong)
            {
                StatusText = DescribeProbe(state);
                return;
            }

            _endpoint = endpoint;
            _credentials = credentials;
            _control = new KodiLiveControl(_gateway.CreateTransport("kodi-session", endpoint, credentials),
                () => IsConnected);
            IsConnected = true;
            Address = endpoint.JsonRpcUri.GetLeftPart(UriPartial.Authority);
            StatusText = "Verbunden: Kodi antwortet auf JSONRPC.Ping. Das belegt die Protokollantwort, nicht " +
                "die Echtheit des Geräts. Jede Aktion wird einzeln gesendet und nicht wiederholt.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            StatusText = "Abgebrochen; es wurde nichts gesendet.";
        }
        catch (Exception)
        {
            StatusText = "Die Prüfung ist unerwartet fehlgeschlagen; eine Sitzung entsteht nicht.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private void Disconnect()
    {
        CloseSession();
        Password = "";
        StatusText = "Getrennt. Das Passwort wurde aus dem Arbeitsspeicher entfernt; gespeichert wurde nichts.";
    }

    private void CloseSession()
    {
        _control?.Dispose();
        _control = null;
        _endpoint = null;
        _credentials = null;
        IsConnected = false;
        PlaybackText = "Noch kein Status gelesen.";
        ActionText = "Noch keine Aktion gesendet.";
    }

    private void RaiseCommandStates()
    {
        _connectCommand.RaiseCanExecuteChanged();
        _disconnectCommand.RaiseCanExecuteChanged();
        _statusCommand.RaiseCanExecuteChanged();
        _cancelCommand.RaiseCanExecuteChanged();
        foreach (var command in _actionCommands.Values) command.RaiseCanExecuteChanged();
    }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
