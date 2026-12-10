using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Backup;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.FireTv;
using Microsoft.Win32;

namespace Kodimans.App;

/// <summary>
/// Ein gefundenes ADB-Gerät für die Auswahl. Die Seriennummer ist der technische Schlüssel und wird
/// nur gekürzt angezeigt; sie wird weder gespeichert noch protokolliert.
/// </summary>
public sealed record FireTvDeviceItem(string Serial, AdbDeviceState State, string? Model)
{
    public bool Usable => State == AdbDeviceState.Device;

    public string Display => (Model is { Length: > 0 } ? Model : "Modell unbekannt") + " · " + State switch
    {
        AdbDeviceState.Device => "autorisiert",
        AdbDeviceState.Unauthorized => "nicht autorisiert",
        AdbDeviceState.Offline => "offline",
        _ => "unbekannt"
    } + " · " + Mask(Serial);

    private static string Mask(string serial) => serial.Length <= 4 ? "…" : serial[..4] + "…";
}

/// <summary>
/// Bedienoberfläche für Fire TV über ADB. Jede Aktion ist eine ausdrückliche Nutzeraktion, läuft
/// genau einmal und ist abbrechbar. Angezeigt werden feste Zustandstexte, keine Rohausgaben von
/// <c>adb</c>; Seriennummern, Adressen und Pairing-Codes gelangen nicht in das Journal.
/// </summary>
public sealed class FireTvViewModel : INotifyPropertyChanged
{
    private readonly DiagnosticEventLog _diagnostics;
    private readonly Func<string> _temporaryRoot;
    private AdbSession? _session;
    private ApkInspection? _apk;
    private CancellationTokenSource? _cancellation;
    private bool _isBusy;
    private string _adbPath = "";
    private string _toolStatus = "Noch nicht gesucht. Ohne gefundenes adb.exe sind alle Geräteaktionen gesperrt.";
    private string _deviceStatus = "Noch keine Geräteliste gelesen.";
    private string _propertiesStatus = "Noch keine Geräteeigenschaften gelesen.";
    private string _apkPath = "";
    private string _apkStatus = "Noch keine APK geprüft.";
    private string _backupPath = "";
    private string _backupStatus = "Noch keine Gerätesicherung erstellt.";
    private string _archivePath = "";
    private string _archiveStatus = "Noch kein Archiv geprüft.";
    private string _safetyPath = "";
    private string _confirmCount = "";
    private string _installStatus = "Noch keine Installation ausgeführt.";
    private string _restoreStatus = "Noch keine Wiederherstellung ausgeführt.";
    private string _wirelessHost = "";
    private string _wirelessPort = "5555";
    private string _pairingPort = "";
    private string _pairingCode = "";
    private string _wirelessStatus = "Kabelloses ADB ist nicht eingerichtet. Zuerst das Gerät über USB autorisieren.";
    private string _remoteStatus = "Fernbedienung bereit, sobald ein Gerät ausgewählt ist. Die Tasten wirken auf das Gerät, nicht auf Kodi.";
    private string _remoteText = "";
    private FireTvDeviceItem? _selectedDevice;

    public FireTvViewModel(DiagnosticEventLog? diagnostics = null, Func<string>? temporaryRoot = null, DeviceDiscoveryViewModel? discovery = null)
    {
        _diagnostics = diagnostics ?? new DiagnosticEventLog();
        _temporaryRoot = temporaryRoot ?? Path.GetTempPath;
        Discovery = discovery ?? new DeviceDiscoveryViewModel(diagnostics: _diagnostics);
        Devices = new ObservableCollection<FireTvDeviceItem>();
        LocateToolCommand = new Command(async () => await LocateToolAsync(), () => !IsBusy);
        ListDevicesCommand = new Command(async () => await ListDevicesAsync(), () => !IsBusy && HasSession);
        ReadPropertiesCommand = new Command(async () => await ReadPropertiesAsync(), () => !IsBusy && SelectedDevice is { Usable: true });
        BrowseApkCommand = new Command(BrowseApk, () => !IsBusy);
        InspectApkCommand = new Command(async () => await InspectApkAsync(), () => !IsBusy && ApkPath.Length > 0);
        InstallCommand = new Command(async () => await InstallAsync(), () => !IsBusy && SelectedDevice is { Usable: true } && _apk is not null);
        BrowseBackupCommand = new Command(BrowseBackup, () => !IsBusy);
        CreateBackupCommand = new Command(async () => await CreateBackupAsync(), () => !IsBusy && SelectedDevice is { Usable: true } && BackupPath.Length > 0);
        BrowseArchiveCommand = new Command(BrowseArchive, () => !IsBusy);
        VerifyArchiveCommand = new Command(async () => await VerifyArchiveAsync(), () => !IsBusy && ArchivePath.Length > 0);
        BrowseSafetyCommand = new Command(BrowseSafety, () => !IsBusy);
        RestoreCommand = new Command(async () => await RestoreAsync(), () => !IsBusy && SelectedDevice is { Usable: true } && ArchivePath.Length > 0 && SafetyPath.Length > 0);
        EnableTcpIpCommand = new Command(async () => await EnableTcpIpAsync(), () => !IsBusy && SelectedDevice is { Usable: true });
        PairWirelessCommand = new Command(async () => await PairWirelessAsync(),
            () => !IsBusy && WirelessHost.Trim().Length > 0 && PairingPort.Trim().Length > 0 && PairingCode.Trim().Length > 0);
        ConnectWirelessCommand = new Command(async () => await ConnectWirelessAsync(),
            () => !IsBusy && WirelessHost.Trim().Length > 0 && WirelessPort.Trim().Length > 0);
        DisconnectWirelessCommand = new Command(async () => await DisconnectWirelessAsync(),
            () => !IsBusy && WirelessHost.Trim().Length > 0 && WirelessPort.Trim().Length > 0);
        CancelCommand = new Command(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
        UseDiscoveredAddressCommand = new Command(UseDiscoveredAddress, () => !IsBusy && Discovery.SelectedCandidate is not null);
        RemoteKeys = new FireTvRemoteKey[]
        {
            Remote(AdbKey.Back, "Zurück", "Taste Zurück an das Fire TV senden"),
            Remote(AdbKey.Home, "Start", "Taste Start an das Fire TV senden"),
            Remote(AdbKey.Up, "Hoch", "Taste Hoch an das Fire TV senden"),
            Remote(AdbKey.Down, "Runter", "Taste Runter an das Fire TV senden"),
            Remote(AdbKey.Left, "Links", "Taste Links an das Fire TV senden"),
            Remote(AdbKey.Right, "Rechts", "Taste Rechts an das Fire TV senden"),
            Remote(AdbKey.Center, "OK", "Taste OK an das Fire TV senden"),
            Remote(AdbKey.Menu, "Menü", "Taste Menü an das Fire TV senden"),
            Remote(AdbKey.PlayPause, "Play/Pause", "Taste Play oder Pause an das Fire TV senden"),
            Remote(AdbKey.MediaNext, "Titel vor", "Nächsten Titel an das Fire TV senden"),
            Remote(AdbKey.MediaPrevious, "Titel zurück", "Vorherigen Titel an das Fire TV senden"),
            Remote(AdbKey.VolumeUp, "Lauter", "Taste Lauter an das Fire TV senden"),
            Remote(AdbKey.VolumeDown, "Leiser", "Taste Leiser an das Fire TV senden"),
            Remote(AdbKey.VolumeMute, "Stumm", "Taste Stumm an das Fire TV senden")
        };
        SendRemoteTextCommand = new Command(async () => await SendRemoteTextAsync(), () => CanSendRemote);
    }

    public ICommand LocateToolCommand { get; }
    public ICommand ListDevicesCommand { get; }
    public ICommand ReadPropertiesCommand { get; }
    public ICommand BrowseApkCommand { get; }
    public ICommand InspectApkCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand BrowseBackupCommand { get; }
    public ICommand CreateBackupCommand { get; }
    public ICommand BrowseArchiveCommand { get; }
    public ICommand VerifyArchiveCommand { get; }
    public ICommand BrowseSafetyCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand EnableTcpIpCommand { get; }
    public ICommand PairWirelessCommand { get; }
    public ICommand ConnectWirelessCommand { get; }
    public ICommand DisconnectWirelessCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand UseDiscoveredAddressCommand { get; }

    /// <summary>
    /// Die Gerätesuche im lokalen Netz. Sie verbindet nichts; erst „Adresse übernehmen“ trägt eine
    /// gefundene Adresse in das Feld für kabelloses ADB ein.
    /// </summary>
    public DeviceDiscoveryViewModel Discovery { get; }

    public ObservableCollection<FireTvDeviceItem> Devices { get; }

    public bool IsBusy { get => _isBusy; private set { _isBusy = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public bool HasSession => _session is not null;
    public string AdbPath { get => _adbPath; set { _adbPath = value; Changed(); } }
    public string ToolStatus { get => _toolStatus; private set { _toolStatus = value; Changed(); } }
    public string DeviceStatus { get => _deviceStatus; private set { _deviceStatus = value; Changed(); } }
    public string PropertiesStatus { get => _propertiesStatus; private set { _propertiesStatus = value; Changed(); } }
    public string ApkPath { get => _apkPath; set { _apkPath = value; _apk = null; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string ApkStatus { get => _apkStatus; private set { _apkStatus = value; Changed(); } }
    public string BackupPath { get => _backupPath; set { _backupPath = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string BackupStatus { get => _backupStatus; private set { _backupStatus = value; Changed(); } }
    public string ArchivePath { get => _archivePath; set { _archivePath = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string ArchiveStatus { get => _archiveStatus; private set { _archiveStatus = value; Changed(); } }
    public string SafetyPath { get => _safetyPath; set { _safetyPath = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string ConfirmCount { get => _confirmCount; set { _confirmCount = value; Changed(); } }
    public string RestoreStatus { get => _restoreStatus; private set { _restoreStatus = value; Changed(); } }
    public string InstallStatus { get => _installStatus; private set { _installStatus = value; Changed(); } }
    public string WirelessHost { get => _wirelessHost; set { _wirelessHost = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string WirelessPort { get => _wirelessPort; set { _wirelessPort = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string PairingPort { get => _pairingPort; set { _pairingPort = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string PairingCode { get => _pairingCode; set { _pairingCode = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public string WirelessStatus { get => _wirelessStatus; private set { _wirelessStatus = value; Changed(); } }
    public string RemoteStatus { get => _remoteStatus; private set { _remoteStatus = value; Changed(); } }
    public string RemoteText { get => _remoteText; set { _remoteText = value; Changed(); CommandManager.InvalidateRequerySuggested(); } }
    public IReadOnlyList<FireTvRemoteKey> RemoteKeys { get; }
    public ICommand SendRemoteTextCommand { get; }

    /// <summary>Fernbedienung nur mit gefundenem Werkzeug und ausgewähltem, autorisiertem Gerät.</summary>
    private bool CanSendRemote => !IsBusy && HasSession && SelectedDevice is { Usable: true };

    private FireTvRemoteKey Remote(AdbKey key, string label, string accessibleName) =>
        new(key, label, accessibleName, new Command(async () => await SendKeyAsync(key), () => CanSendRemote));

    public FireTvDeviceItem? SelectedDevice
    {
        get => _selectedDevice;
        set { _selectedDevice = value; Changed(); CommandManager.InvalidateRequerySuggested(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>
    /// Rahmen für genau eine Aktion: ein Abbrechpunkt, gesperrte Befehle während des Laufs und
    /// feste Fehlertexte ohne Ausnahmen oder Rohausgaben in der Oberfläche.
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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            report("Die Aktion konnte nicht abgeschlossen werden. Bitte Pfad, Gerät und Zugriffsrechte prüfen.");
        }
        catch (Exception)
        {
            report("Die Aktion ist unerwartet fehlgeschlagen.");
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private Task LocateToolAsync() => RunAsync(async token =>
    {
        ToolStatus = "adb.exe wird gesucht …";
        _session = null;
        Changed(nameof(HasSession));
        var configured = AdbPath.Trim();
        // Das Programmverzeichnis wird mitgegeben, damit ein vom Installer mitgeliefertes
        // platform-tools-Verzeichnis ohne PATH-Eintrag gefunden wird.
        var location = AdbToolLocator.Locate(configured.Length == 0 ? null : configured,
            applicationDirectory: AppContext.BaseDirectory);
        if (location.State != AdbToolState.Found || location.ExecutablePath is null)
        {
            ToolStatus = location.State switch
            {
                AdbToolState.InvalidPath =>
                    "Der angegebene Pfad ist keine gültige adb.exe. Erwartet wird ein vollständiger Pfad auf eine Datei adb.exe; Batchdateien und relative Pfade werden abgelehnt.",
                _ =>
                    "Kein adb.exe gefunden. Bitte die Android SDK Platform-Tools installieren oder den vollständigen Pfad eintragen; dieses Werkzeug lädt nichts herunter und installiert nichts."
            };
            return;
        }
        AdbPath = location.ExecutablePath;
        var session = new AdbSession(location.ExecutablePath);
        var version = await session.ReadVersionAsync(token);
        if (version.State == AdbVersionState.TooOld)
        {
            ToolStatus = $"adb.exe gefunden, aber zu alt ({version.Version}). Benötigt wird mindestens Version {AdbVersionParser.MinimumVersion}.";
            return;
        }
        if (version.State != AdbVersionState.Valid)
        {
            ToolStatus = "adb.exe gefunden, die Version ließ sich aber nicht lesen. Das Werkzeug wird nicht verwendet.";
            return;
        }
        _session = session;
        Changed(nameof(HasSession));
        CommandManager.InvalidateRequerySuggested();
        ToolStatus = $"adb.exe gefunden und verwendbar (Version {version.Version}). Als Nächstes die Geräteliste lesen.";
    }, text => ToolStatus = text);

    private Task ListDevicesAsync() => RunAsync(async token =>
    {
        if (_session is null)
        {
            DeviceStatus = "Kein verwendbares adb.exe gefunden. Bitte zuerst das Werkzeug suchen.";
            return;
        }
        DeviceStatus = "Geräteliste wird gelesen …";
        var result = await _session.ListDevicesAsync(token);
        if (!result.Succeeded)
        {
            DeviceStatus = "Die Geräteliste konnte nicht gelesen werden. Bitte USB-Debugging am Gerät, Kabel und Autorisierung prüfen.";
            return;
        }
        var previous = SelectedDevice?.Serial;
        Devices.Clear();
        foreach (var device in result.Devices)
            Devices.Add(new FireTvDeviceItem(device.Serial, device.State, device.Model));
        SelectedDevice = Devices.FirstOrDefault(x => previous is not null && string.Equals(x.Serial, previous, StringComparison.Ordinal)) ??
            Devices.FirstOrDefault(x => x.Usable) ?? Devices.FirstOrDefault();
        var usable = Devices.Count(x => x.Usable);
        DeviceStatus = Devices.Count == 0
            ? "Kein Gerät gemeldet. Developer Mode und USB-Debugging am Fire TV aktivieren; bei „nicht autorisiert“ die Verbindung am Bildschirm bestätigen."
            : $"{Devices.Count} Gerät(e) gemeldet, davon {usable} autorisiert. Hinweis: kabelloses ADB über IP und Port ist im lokalen Netz unverschlüsselt.";
    }, text => DeviceStatus = text);

    private Task ReadPropertiesAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is null) return;
        PropertiesStatus = "Geräteeigenschaften werden gelesen …";
        var result = await _session.ReadPropertiesAsync(SelectedDevice.Serial, token);
        if (!result.Succeeded)
        {
            // Die Ursache wird benannt, weil der allgemeine Satz bei einem Gerät ohne Android
            // (Vega OS: getprop fehlt) in die Irre führt. Ohne erkannte Ursache bleibt er allein.
            PropertiesStatus = AdbFailureClassifier.DescribeWithFallback(result.Failure,
                "Die Geräteeigenschaften konnten nicht gelesen werden. Ohne sie wird nichts installiert oder übertragen.");
            return;
        }
        var kind = result.Kind switch
        {
            FireTvDeviceKind.FireOs => "Fire OS (Android-basiert), APK-Installation möglich",
            FireTvDeviceKind.Android => "Android, APK-Installation möglich",
            FireTvDeviceKind.Unsupported => "nicht unterstützt (vermutlich Vega OS), APK-Installation nicht möglich",
            _ => "unbekannt, es wird nichts übertragen"
        };
        var properties = result.Properties;
        PropertiesStatus = $"Geräteart: {kind}. SDK: {properties.SdkLevel?.ToString() ?? "unbekannt"}; " +
            $"Hersteller: {properties.Manufacturer ?? "unbekannt"}; Modell: {properties.Model ?? "unbekannt"}; " +
            $"Fire OS: {properties.FireOsVersion ?? "nicht gemeldet"}; Architekturen: " +
            $"{(properties.SupportedAbis.Count == 0 ? "unbekannt" : string.Join(", ", properties.SupportedAbis))}.";
    }, text => PropertiesStatus = text);

    /// <summary>
    /// Ein Gerät muss genau einmal über Kabel autorisiert werden, bevor es auf WLAN umgestellt
    /// werden kann. Nur diese eine Stufe braucht USB; der Schalter selbst wird nicht wiederholt.
    /// </summary>
    private Task EnableTcpIpAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is null)
        {
            WirelessStatus = "Kein verwendbares adb.exe oder kein ausgewähltes Gerät. Zuerst Werkzeug suchen und die Geräteliste lesen.";
            return;
        }
        if (!TryReadPort(WirelessPort, out var port))
        {
            WirelessStatus = "Der Port muss eine ganze Zahl zwischen 1 und 65535 sein.";
            return;
        }
        WirelessStatus = $"Das Gerät wird für kabelloses ADB auf Port {port} umgestellt …";
        var status = await _session.EnableTcpIpAsync(SelectedDevice.Serial, port, token);
        WirelessStatus = status switch
        {
            AdbTcpIpStatus.Enabled =>
                $"Das Gerät nimmt jetzt Befehle auf Port {port} an. Kabel abziehen, die im Fire TV angezeigte IP-Adresse eintragen und verbinden.",
            AdbTcpIpStatus.TimedOut => "Das Zeitlimit wurde erreicht; die Umstellung ist nicht bestätigt.",
            _ => "Das Gerät hat die Umstellung nicht bestätigt. USB-Debugging, Autorisierung und Kabel prüfen; es wurde nichts verändert."
        };
    }, text => WirelessStatus = text);

    /// <summary>
    /// Kopplung nur für Geräte mit Android 11 oder neuer. Der Code wird genau einmal verwendet und
    /// danach aus dem Feld entfernt; er wird nicht gespeichert und nicht protokolliert.
    /// </summary>
    private Task PairWirelessAsync() => RunAsync(async token =>
    {
        if (_session is null)
        {
            WirelessStatus = "Kein verwendbares adb.exe gefunden. Bitte zuerst das Werkzeug suchen.";
            return;
        }
        if (!TryReadPort(PairingPort, out var pairingPort) || !AdbWirelessTarget.TryCreate(WirelessHost, pairingPort, out var target))
        {
            WirelessStatus = "Adresse und Kopplungsport prüfen: erwartet wird eine IP-Adresse und ein Port zwischen 1 und 65535.";
            return;
        }
        var code = PairingCode.Trim();
        if (!AdbCommands.IsValidPairingCode(code))
        {
            WirelessStatus = "Der Kopplungscode besteht aus genau sechs Ziffern; er steht am Fire TV im Dialog „Über WLAN koppeln“.";
            return;
        }
        WirelessStatus = "Kopplung läuft …";
        var status = await _session.PairAsync(target!, code, token);
        PairingCode = string.Empty;
        WirelessStatus = status switch
        {
            AdbPairStatus.Paired => "Kopplung bestätigt. Jetzt mit dem Kopplungsport verbinden; danach ist keine Kopplung mehr nötig.",
            AdbPairStatus.TimedOut => "Das Zeitlimit wurde erreicht; die Kopplung ist nicht bestätigt.",
            _ => "Die Kopplung ist fehlgeschlagen. Der Code gilt nur einmal und nur für den angezeigten Port; Dialog am Fire TV erneut öffnen."
        };
    }, text => WirelessStatus = text);

    private Task ConnectWirelessAsync() => RunAsync(async token =>
    {
        if (_session is null)
        {
            WirelessStatus = "Kein verwendbares adb.exe gefunden. Bitte zuerst das Werkzeug suchen.";
            return;
        }
        if (!TryReadPort(WirelessPort, out var port) || !AdbWirelessTarget.TryCreate(WirelessHost, port, out var target))
        {
            WirelessStatus = "Adresse und Port prüfen: erwartet wird eine IP-Adresse und ein Port zwischen 1 und 65535.";
            return;
        }
        var wireless = target!;
        WirelessStatus = $"Verbindung zu {wireless.Endpoint} wird aufgebaut …";
        var status = await _session.ConnectAsync(wireless, token);
        WirelessStatus = status switch
        {
            AdbConnectStatus.Connected =>
                $"Verbunden mit {wireless.Endpoint}. Jetzt die Geräteliste lesen; das Gerät erscheint dann als Netzwerkgerät.",
            AdbConnectStatus.TimedOut => "Das Zeitlimit wurde erreicht; es wurde keine Verbindung bestätigt.",
            _ => $"Die Verbindung zu {wireless.Endpoint} ist fehlgeschlagen. Gleiches Netzwerk, Adresse und Port prüfen; nach einem Neustart des Fire TV ist die Umstellung auf WLAN oft wieder aus."
        };
    }, text => WirelessStatus = text);

    private Task DisconnectWirelessAsync() => RunAsync(async token =>
    {
        if (_session is null)
        {
            WirelessStatus = "Kein verwendbares adb.exe gefunden. Bitte zuerst das Werkzeug suchen.";
            return;
        }
        if (!TryReadPort(WirelessPort, out var port) || !AdbWirelessTarget.TryCreate(WirelessHost, port, out var target))
        {
            WirelessStatus = "Adresse und Port prüfen: erwartet wird eine IP-Adresse und ein Port zwischen 1 und 65535.";
            return;
        }
        var wireless = target!;
        var result = await _session.DisconnectAsync(wireless, token);
        WirelessStatus = result.Succeeded
            ? $"Verbindung zu {wireless.Endpoint} getrennt. Eine neue Verbindung erfordert wieder eine ausdrückliche Aktion."
            : "Das Trennen wurde nicht bestätigt. " + AdbFailureClassifier.Describe(AdbFailureClassifier.Classify(result));
    }, text => WirelessStatus = text);

    /// <summary>
    /// Genau ein Tastendruck je Aktion. Die Taste stammt aus der festen Aufzählung; es gibt keine
    /// Wiederholung, kein Halten und keine Tastenfolge.
    /// </summary>
    private Task SendKeyAsync(AdbKey key) => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is not { Usable: true } device)
        {
            RemoteStatus = "Kein verwendbares adb.exe oder kein autorisiertes Gerät ausgewählt. Zuerst das Werkzeug suchen und die Geräteliste lesen.";
            return;
        }
        var result = await _session.SendKeyAsync(device.Serial, key, token);
        RemoteStatus = result.Status switch
        {
            AdbRemoteStatus.Sent => "Tastendruck gesendet. Ob eine Anwendung reagiert hat, ist nicht prüfbar.",
            AdbRemoteStatus.TimedOut => "Das Zeitlimit wurde erreicht; der Tastendruck ist nicht bestätigt.",
            _ => AdbFailureClassifier.DescribeWithFallback(result.Failure, "Der Tastendruck ist fehlgeschlagen.")
        };
    }, text => RemoteStatus = text);

    /// <summary>
    /// Kurze Texteingabe. Der Text wird vor dem Senden geprüft, als ein Argument übergeben und nach
    /// dem Versuch aus dem Feld entfernt; er erscheint in keinem Status, keinem Journal und keiner Datei.
    /// </summary>
    private Task SendRemoteTextAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is not { Usable: true } device)
        {
            RemoteStatus = "Kein verwendbares adb.exe oder kein autorisiertes Gerät ausgewählt. Zuerst das Werkzeug suchen und die Geräteliste lesen.";
            return;
        }
        var input = RemoteText;
        if (!AdbCommands.IsValidInputText(input))
        {
            RemoteStatus =
                "Text prüfen: 1 bis 64 Zeichen, nur druckbare ASCII-Zeichen ohne Prozentzeichen; Umlaute und Zeilenumbrüche sind nicht möglich. Es wurde nichts gesendet.";
            return;
        }
        var result = await _session.SendTextAsync(device.Serial, input, token);
        RemoteText = "";
        RemoteStatus = result.Status switch
        {
            AdbRemoteStatus.Sent => "Text gesendet. Ob eine Anwendung reagiert hat, ist nicht prüfbar.",
            AdbRemoteStatus.TimedOut => "Das Zeitlimit wurde erreicht; die Texteingabe ist nicht bestätigt.",
            _ => AdbFailureClassifier.DescribeWithFallback(result.Failure, "Die Texteingabe ist fehlgeschlagen.")
        };
    }, text => RemoteStatus = text);

    private static bool TryReadPort(string? value, out int port) =>
        int.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out port) && port is >= 1 and <= 65535;

    private void BrowseApk()
    {
        var dialog = new OpenFileDialog { Title = "Kodi-APK auswählen", Filter = "Android-Paket (*.apk)|*.apk", CheckFileExists = true };
        if (Show(dialog) == true) ApkPath = dialog.FileName;
    }

    private Task InspectApkAsync() => RunAsync(async token =>
    {
        ApkStatus = "APK wird geprüft …";
        var inspection = await KodiApkInspector.InspectAsync(ApkPath.Trim(), token);
        switch (inspection.State)
        {
            case ApkInspectionState.NotAnApk:
                ApkStatus = "Die Datei ist keine gültige APK (kein lesbarer ZIP-Container) oder hat nicht die Endung .apk.";
                return;
            case ApkInspectionState.NotFound:
                ApkStatus = "Die APK-Datei wurde nicht gefunden.";
                return;
            case ApkInspectionState.TooLarge:
                ApkStatus = "Die APK überschreitet die Grenze von 512 MiB oder ist leer.";
                return;
            case ApkInspectionState.Unreadable:
                ApkStatus = "Die APK konnte nicht gelesen werden. Bitte Zugriffsrechte prüfen.";
                return;
        }
        _apk = inspection;
        var abis = inspection.SupportedAbis.Count == 0 ? "keine (geräteunabhängig)" : string.Join(", ", inspection.SupportedAbis);
        ApkStatus = $"APK geprüft: {inspection.Length} Bytes, SHA-256 {inspection.Sha256![..16]}…, Architekturen: {abis}. " +
            "Die Prüfsumme belegt Unversehrtheit, nicht die Herkunft.";
    }, text => ApkStatus = text);

    private Task InstallAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is null || _apk is null) return;
        var serial = SelectedDevice.Serial;
        InstallStatus = "Installation wird vorbereitet …";
        _diagnostics.Record(DiagnosticEventCode.AdbInstallStarted);
        var properties = await _session.ReadPropertiesAsync(serial, token);
        if (!properties.Succeeded)
        {
            InstallStatus = "Die Geräteeigenschaften sind nicht lesbar; es wird nichts installiert.";
            _diagnostics.Record(DiagnosticEventCode.AdbInstallFailed);
            return;
        }
        if (properties.Kind == FireTvDeviceKind.Unsupported)
        {
            InstallStatus = AdbInstallEvaluator.Describe(AdbInstallStatus.RefusedUnsupportedDevice);
            _diagnostics.Record(DiagnosticEventCode.AdbInstallRefused);
            return;
        }
        if (!KodiApkInspector.IsCompatible(_apk, properties.Properties.SupportedAbis))
        {
            InstallStatus = AdbInstallEvaluator.Describe(AdbInstallStatus.RefusedAbiMismatch);
            _diagnostics.Record(DiagnosticEventCode.AdbInstallRefused);
            return;
        }
        InstallStatus = "Installation läuft. Das Gerät kann eine Rückfrage anzeigen …";
        var result = await _session.InstallAsync(serial, _apk.FullPath!, token);
        InstallStatus = AdbInstallEvaluator.Describe(result.Status) + (result.Installed
            ? " Kodi auf dem Gerät starten und die Version prüfen."
            : " Es wurde nichts deinstalliert und nichts überschrieben.");
        if (InstallCode(result.Status) is { } code) _diagnostics.Record(code);
    }, text => InstallStatus = text);

    /// <summary>Feste Journalcodes für Installationsergebnisse; Abbruch wird nicht als Fehler gezählt.</summary>
    private static DiagnosticEventCode? InstallCode(AdbInstallStatus status) => status switch
    {
        AdbInstallStatus.Installed => DiagnosticEventCode.AdbInstallCompleted,
        AdbInstallStatus.Cancelled => null,
        AdbInstallStatus.RefusedNotAnApk or AdbInstallStatus.RefusedFileUnreadable or
            AdbInstallStatus.RefusedApkTooLarge or AdbInstallStatus.RefusedAbiMismatch or
            AdbInstallStatus.RefusedUnsupportedDevice or AdbInstallStatus.RefusedNotAuthorized =>
            DiagnosticEventCode.AdbInstallRefused,
        _ => DiagnosticEventCode.AdbInstallFailed
    };

    private void BrowseBackup()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Ziel für die Gerätesicherung wählen",
            Filter = "ZIP-Archiv (*.zip)|*.zip",
            DefaultExt = ".zip",
            AddExtension = true,
            OverwritePrompt = true
        };
        if (Show(dialog) == true) BackupPath = dialog.FileName;
    }

    private Task CreateBackupAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is null) return;
        BackupStatus = "Sicherung läuft. Kodi muss am Gerät geschlossen sein …";
        _diagnostics.Record(DiagnosticEventCode.AdbBackupStarted);
        var service = new AdbKodiBackupService(_session, temporaryRoot: _temporaryRoot);
        var result = await service.CreateAsync(SelectedDevice.Serial, BackupPath.Trim(), token);
        BackupStatus = result.Status switch
        {
            AdbBackupStatus.Completed =>
                $"Sicherung abgeschlossen: {result.Backup!.FileCount} Dateien, {result.Backup.TotalBytes} Bytes. Ablage: {BackupPath.Trim()}. Vor einer Wiederherstellung das Archiv prüfen.",
            AdbBackupStatus.RefusedNoDevice => "Das gewählte Gerät ist nicht mehr autorisiert verbunden; es wurde nichts gesichert.",
            AdbBackupStatus.RefusedUnsupportedDevice => "Nicht unterstütztes Gerät (vermutlich Vega OS); es wurde nichts gesichert.",
            AdbBackupStatus.RefusedNoKodiData => AdbFailureClassifier.DescribeWithFallback(result.Failure,
                "Kein Kodi-Benutzerdatenordner an den dokumentierten Orten gefunden; es wurde nichts gesichert."),
            AdbBackupStatus.RefusedTargetExists => "Die Zieldatei existiert bereits und wird nicht überschrieben.",
            AdbBackupStatus.FailedPull => AdbFailureClassifier.DescribeWithFallback(result.Failure,
                "Der Transfer vom Gerät ist fehlgeschlagen; es wurde kein Archiv angelegt."),
            AdbBackupStatus.FailedArchive => "Das Archiv konnte nicht geschrieben werden.",
            _ => "Sicherung abgebrochen; es wurde kein Archiv angelegt."
        };
        _diagnostics.Record(result.Status switch
        {
            AdbBackupStatus.Completed => DiagnosticEventCode.AdbBackupCompleted,
            AdbBackupStatus.Cancelled => DiagnosticEventCode.AdbBackupCancelled,
            AdbBackupStatus.FailedPull or AdbBackupStatus.FailedArchive => DiagnosticEventCode.AdbBackupFailed,
            _ => DiagnosticEventCode.AdbBackupRefused
        });
    }, text => BackupStatus = text);

    private void BrowseArchive()
    {
        var dialog = new OpenFileDialog { Title = "Sicherungsarchiv auswählen", Filter = "ZIP-Archiv (*.zip)|*.zip", CheckFileExists = true };
        if (Show(dialog) == true) ArchivePath = dialog.FileName;
    }

    private void BrowseSafety()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Ziel für die Sicherung des aktuellen Gerätestands wählen",
            Filter = "ZIP-Archiv (*.zip)|*.zip",
            DefaultExt = ".zip",
            AddExtension = true,
            OverwritePrompt = true
        };
        if (Show(dialog) == true) SafetyPath = dialog.FileName;
    }

    private Task VerifyArchiveAsync() => RunAsync(async token =>
    {
        ArchiveStatus = "Archiv wird geprüft …";
        await using var stream = new FileStream(ArchivePath.Trim(), FileMode.Open, FileAccess.Read, FileShare.Read);
        var verification = await new UserDataBackupVerifier().VerifyAsync(stream, token);
        ArchiveStatus = verification.State switch
        {
            UserDataBackupVerificationState.Verified =>
                $"Archiv geprüft: {verification.FilesVerified} Dateien, alle Prüfsummen stimmen. Für die Wiederherstellung genau diese Zahl bestätigen.",
            UserDataBackupVerificationState.LimitExceeded => "Das Archiv überschreitet die Mengen- oder Größenbegrenzung.",
            UserDataBackupVerificationState.Unavailable => "Das Archiv ist nicht lesbar oder keine ZIP-Datei.",
            _ => "Archiv ungültig: Manifest, Pfade oder Prüfsummen weichen ab. Es wird nichts geschrieben."
        };
    }, text => ArchiveStatus = text);

    private Task RestoreAsync() => RunAsync(async token =>
    {
        if (_session is null || SelectedDevice is null) return;
        var archive = ArchivePath.Trim();
        var safety = SafetyPath.Trim();
        if (!int.TryParse(ConfirmCount.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var confirmed) || confirmed <= 0)
        {
            RestoreStatus = "Bitte zuerst das Archiv prüfen und die geprüfte Dateizahl eintragen. Ohne übereinstimmende Zahl wird nichts geschrieben.";
            return;
        }
        RestoreStatus = "Wiederherstellung läuft: prüfen, Gerätestand sichern, übertragen …";
        _diagnostics.Record(DiagnosticEventCode.AdbRestoreStarted);
        var service = new AdbKodiRestoreService(_session, temporaryRoot: _temporaryRoot);
        var result = await service.RestoreAsync(SelectedDevice.Serial, archive, safety, confirmed, token);
        RestoreStatus = result.Status switch
        {
            AdbRestoreStatus.Completed =>
                $"Wiederherstellung abgeschlossen: {result.FilesPushed} von {result.FilesVerified} geprüften Dateien übertragen. Sicherung des vorherigen Stands: {safety}.",
            AdbRestoreStatus.RefusedNotConfirmed =>
                $"Die Bestätigung passt nicht zum geprüften Archiv ({result.FilesVerified} Dateien). Es wurde nichts geschrieben.",
            AdbRestoreStatus.RefusedIntegrity => "Das Archiv ist ungültig oder wurde verändert; es wurde nichts geschrieben.",
            AdbRestoreStatus.RefusedNoDevice => "Das gewählte Gerät ist nicht mehr autorisiert verbunden; es wurde nichts geschrieben.",
            AdbRestoreStatus.RefusedUnsupportedDevice => "Nicht unterstütztes Gerät (vermutlich Vega OS); es wurde nichts geschrieben.",
            AdbRestoreStatus.RefusedNoKodiData => AdbFailureClassifier.DescribeWithFallback(result.Failure,
                "Kein Kodi-Benutzerdatenordner am Gerät gefunden; es wurde nichts geschrieben."),
            AdbRestoreStatus.RefusedSafetyBackup => "Die Sicherung des aktuellen Gerätestands ist fehlgeschlagen; es wurde nichts geschrieben.",
            AdbRestoreStatus.FailedExtract => "Das Archiv konnte nicht in den temporären Ordner entpackt werden; es wurde nichts übertragen.",
            AdbRestoreStatus.FailedPush => AdbFailureClassifier.DescribeWithFallback(result.Failure,
                "Der Transfer zum Gerät ist fehlgeschlagen. Der vorherige Stand liegt in der Sicherung; ein automatischer Rollback findet nicht statt."),
            _ => "Wiederherstellung abgebrochen; der Gerätestand wurde nicht verändert."
        };
        _diagnostics.Record(result.Status switch
        {
            AdbRestoreStatus.Completed => DiagnosticEventCode.AdbRestoreCompleted,
            AdbRestoreStatus.Cancelled => DiagnosticEventCode.AdbRestoreCancelled,
            AdbRestoreStatus.FailedExtract or AdbRestoreStatus.FailedPush => DiagnosticEventCode.AdbRestoreFailed,
            _ => DiagnosticEventCode.AdbRestoreRefused
        });
    }, text => RestoreStatus = text);

    private void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// Übernimmt ausschließlich die Adresse des in der Geräteliste gewählten Kandidaten. Der Port
    /// bleibt wie eingetragen, und es wird nichts verbunden: das bleibt ein eigener Befehl.
    /// </summary>
    private void UseDiscoveredAddress()
    {
        if (Discovery.SelectedCandidate is not { } item) return;
        WirelessHost = item.Candidate.Address.ToString();
        WirelessStatus = $"Adresse {item.Candidate.Address} übernommen. Verbunden wird erst mit „Verbinden“; der Port bleibt wie eingetragen.";
    }

    /// <summary>Modaler Dialog mit ausdrücklichem Besitzer, damit er nicht hinter dem Hauptfenster liegt.</summary>
    private static bool? Show(CommonDialog dialog)
    {
        var owner = System.Windows.Application.Current?.MainWindow;
        return owner is null || !owner.IsLoaded ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private sealed class Command(Action action, Func<bool>? canExecute = null) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) { if (CanExecute(parameter)) action(); }
    }
}
