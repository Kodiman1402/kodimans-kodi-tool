using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.FireTv;

namespace Kodimans.App.Cross;

/// <summary>Eine Zeile der Geräteliste. Die Seriennummer wird gekürzt, wie in der Windows-Fassung.</summary>
public sealed record AdbDeviceRow(AdbDevice Device)
{
    public string Headline => MaskSerial(Device.Serial) + " · " + Device.DisplayName;

    /// <summary>Nur ein Gerät mit bestätigtem Zugriff lässt sich befragen.</summary>
    public bool IsUsable => Device.IsUsable;

    public override string ToString() => Headline;

    private static string MaskSerial(string serial) => serial.Length <= 4 ? "…" : serial[..4] + "…";
}

/// <summary>
/// Datenmodell der ADB-Ansicht: Werkzeugsuche über <see cref="AdbToolLocator"/>, Version und
/// Geräteliste über <see cref="AdbSession"/>, Geräteeigenschaften samt fester Ursache. Wie in der
/// Windows-Fassung gilt: ein Befehl je Klick, keine Wiederholung, kein Download; Seriennummern
/// erscheinen nur gekürzt und keine Rohantwort wird angezeigt.
/// </summary>
public sealed class AdbViewModel : INotifyPropertyChanged
{
    private readonly IAdbProcessRunner _runner;
    private readonly Func<string?, AdbToolLocation> _locate;
    private readonly RelayCommand _locateCommand;
    private readonly RelayCommand _listCommand;
    private readonly RelayCommand _propertiesCommand;
    private readonly RelayCommand _cancelCommand;
    private CancellationTokenSource? _cancellation;
    private AdbSession? _session;
    private bool _isBusy;
    private string _adbPath = "";
    private string _toolStatus;
    private string _deviceStatus = "Noch keine Geräteliste gelesen.";
    private string _propertiesText = "Noch keine Eigenschaften gelesen.";
    private IReadOnlyList<AdbDeviceRow> _devices = Array.Empty<AdbDeviceRow>();
    private AdbDeviceRow? _selected;

    /// <param name="runner">Prozessläufer; ohne Angabe der echte, zeitlich begrenzte Läufer.</param>
    /// <param name="locate">Werkzeugsuche; ohne Angabe die festen Orte dieser Plattform. Nur für Prüfungen.</param>
    public AdbViewModel(IAdbProcessRunner? runner = null, Func<string?, AdbToolLocation>? locate = null)
    {
        _runner = runner ?? new SystemAdbProcessRunner();
        _locate = locate ?? (path => AdbToolLocator.Locate(string.IsNullOrWhiteSpace(path) ? null : path,
            applicationDirectory: AppContext.BaseDirectory));
        _toolStatus = "Noch nicht gesucht. Gesucht wird " + AdbToolLocator.ExecutableName +
            " an festen Orten: neben dem Programm, in den SDK-Ordnern und im PATH. Gesucht wird nur auf " +
            "diesem Rechner; geladen oder installiert wird nichts.";
        _locateCommand = new RelayCommand(() => _ = LocateAsync(), () => !IsBusy);
        _listCommand = new RelayCommand(() => _ = ListDevicesAsync(), () => !IsBusy && _session is not null);
        _propertiesCommand = new RelayCommand(() => _ = ReadPropertiesAsync(),
            () => !IsBusy && _session is not null && SelectedDevice is { IsUsable: true });
        _cancelCommand = new RelayCommand(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
    }

    public ICommand LocateCommand => _locateCommand;

    public ICommand ListDevicesCommand => _listCommand;

    public ICommand PropertiesCommand => _propertiesCommand;

    public ICommand CancelCommand => _cancelCommand;

    /// <summary>Wahr, sobald ein geprüftes Werkzeug vorliegt.</summary>
    public bool HasSession => _session is not null;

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

    /// <summary>Optionaler Pfad zum Werkzeug; er wird nicht gespeichert.</summary>
    public string AdbPath
    {
        get => _adbPath;
        set { if (_adbPath == value) return; _adbPath = value; Changed(); }
    }

    public string ToolStatus
    {
        get => _toolStatus;
        private set { if (_toolStatus == value) return; _toolStatus = value; Changed(); }
    }

    public string DeviceStatus
    {
        get => _deviceStatus;
        private set { if (_deviceStatus == value) return; _deviceStatus = value; Changed(); }
    }

    public string PropertiesText
    {
        get => _propertiesText;
        private set { if (_propertiesText == value) return; _propertiesText = value; Changed(); }
    }

    public IReadOnlyList<AdbDeviceRow> Devices
    {
        get => _devices;
        private set { _devices = value; Changed(); }
    }

    public AdbDeviceRow? SelectedDevice
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(_selected, value)) return;
            _selected = value;
            Changed();
            _propertiesCommand.RaiseCanExecuteChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Bricht den laufenden Befehl ab; es wird dabei nichts verändert.</summary>
    public void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        _cancelCommand.RaiseCanExecuteChanged();
    }

    private async Task LocateAsync()
    {
        if (IsBusy) return;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        _session = null;
        Changed(nameof(HasSession));
        Devices = Array.Empty<AdbDeviceRow>();
        SelectedDevice = null;
        DeviceStatus = "Noch keine Geräteliste gelesen.";
        PropertiesText = "Noch keine Eigenschaften gelesen.";
        ToolStatus = "Das Werkzeug wird gesucht …";
        try
        {
            var configured = AdbPath.Trim();
            var location = _locate(configured.Length == 0 ? null : configured);
            if (location.State != AdbToolState.Found || location.ExecutablePath is null)
            {
                ToolStatus = location.State == AdbToolState.InvalidPath
                    ? "Der angegebene Pfad ist kein gültiges Werkzeug. Erwartet wird ein vollständiger Pfad auf die Datei " +
                      AdbToolLocator.ExecutableName + "; Batchdateien und relative Pfade werden abgelehnt."
                    : "Kein " + AdbToolLocator.ExecutableName + " gefunden. Bitte die Android SDK Platform-Tools installieren " +
                      "oder den vollständigen Pfad eintragen; dieses Werkzeug lädt nichts herunter und installiert nichts.";
                return;
            }

            AdbPath = location.ExecutablePath;
            var session = new AdbSession(location.ExecutablePath, _runner);
            var version = await session.ReadVersionAsync(cancellation.Token);
            if (version.State == AdbVersionState.TooOld)
            {
                ToolStatus = "Werkzeug gefunden, aber zu alt (" + version.Version + "). Benötigt wird mindestens Version " +
                    AdbVersionParser.MinimumVersion + "; es wird nicht verwendet.";
                return;
            }

            if (version.State != AdbVersionState.Valid)
            {
                ToolStatus = "Werkzeug gefunden, die Version ließ sich aber nicht lesen. Es wird nicht verwendet.";
                return;
            }

            _session = session;
            Changed(nameof(HasSession));
            ToolStatus = "Werkzeug gefunden und verwendbar (Version " + version.Version +
                "). Als Nächstes die Geräteliste lesen.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            ToolStatus = "Abgebrochen; es wurde nichts verändert.";
        }
        catch (Exception)
        {
            ToolStatus = "Die Suche ist unerwartet fehlgeschlagen; es wurde nichts verändert.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private async Task ListDevicesAsync()
    {
        if (IsBusy) return;
        if (_session is not { } session)
        {
            DeviceStatus = "Erst das Werkzeug suchen; ohne Werkzeug wird nichts gelesen.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        DeviceStatus = "Die Geräteliste wird gelesen …";
        try
        {
            var list = await session.ListDevicesAsync(cancellation.Token);
            if (!list.Succeeded)
            {
                Devices = Array.Empty<AdbDeviceRow>();
                SelectedDevice = null;
                DeviceStatus = "Die Geräteliste ließ sich nicht lesen. Werkzeug und Verbindung prüfen; " +
                    "es wurde nichts verändert.";
                return;
            }

            var rows = list.Devices.Select(device => new AdbDeviceRow(device)).ToArray();
            Devices = rows;
            SelectedDevice = rows.FirstOrDefault(row => row.IsUsable) ?? rows.FirstOrDefault();
            DeviceStatus = rows.Length switch
            {
                0 => "Kein Gerät gemeldet. Kabel, kabelloses ADB und die Bestätigung am Gerät prüfen.",
                1 => "Ein Gerät gemeldet. Seriennummern werden nur gekürzt angezeigt.",
                _ => rows.Length + " Geräte gemeldet. Seriennummern werden nur gekürzt angezeigt."
            };
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            DeviceStatus = "Abgebrochen; es wurde nichts verändert.";
        }
        catch (Exception)
        {
            DeviceStatus = "Die Geräteliste ist unerwartet fehlgeschlagen; es wurde nichts verändert.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    private async Task ReadPropertiesAsync()
    {
        if (IsBusy) return;
        if (_session is not { } session || SelectedDevice is not { } row)
        {
            PropertiesText = "Erst ein Gerät auswählen; ohne Auswahl wird nichts gelesen.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;
        PropertiesText = "Die Geräteeigenschaften werden gelesen …";
        try
        {
            var report = await session.ReadPropertiesAsync(row.Device.Serial, cancellation.Token);
            PropertiesText = report.Succeeded
                ? DescribeProperties(report)
                : AdbFailureClassifier.DescribeWithFallback(report.Failure,
                    "Die Geräteeigenschaften konnten nicht gelesen werden. Ohne sie wird nichts installiert oder übertragen.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            PropertiesText = "Abgebrochen; es wurde nichts verändert.";
        }
        catch (Exception)
        {
            PropertiesText = "Das Lesen der Eigenschaften ist unerwartet fehlgeschlagen; es wurde nichts verändert.";
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    /// <summary>Fester Satz je Geräteklasse; die Rohantwort des Geräts wird nicht übernommen.</summary>
    private static string DescribeProperties(AdbPropertiesResult report)
    {
        var properties = report.Properties;
        var details = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(properties.Model)) details.Add("Modell " + properties.Model);
        if (!string.IsNullOrWhiteSpace(properties.Manufacturer)) details.Add("Hersteller " + properties.Manufacturer);
        if (properties.SdkLevel is { } sdkLevel) details.Add("Android-SDK " + sdkLevel);
        var detailText = details.Count == 0 ? "" : " Erkannt: " + string.Join(", ", details) + ".";
        var consequence = report.Kind switch
        {
            FireTvDeviceKind.FireOs => " Sicherung und Kodi-Steuerung folgen in einem späteren Schritt.",
            FireTvDeviceKind.Unsupported =>
                " Auf diesem Gerät sind keine Android-Werkzeuge belegt; Installation und Kodi-Steuerung bleiben gesperrt.",
            _ => ""
        };
        return "Geräteeigenschaften gelesen: " + DescribeKind(report.Kind) + "." + detailText + consequence;
    }

    private static string DescribeKind(FireTvDeviceKind kind) => kind switch
    {
        FireTvDeviceKind.FireOs => "Fire OS",
        FireTvDeviceKind.Android => "Android",
        FireTvDeviceKind.Unsupported => "nicht unterstützt (Vega OS vermutet, nicht bestätigt)",
        _ => "unbekannt"
    };

    private void RaiseCommandStates()
    {
        _locateCommand.RaiseCanExecuteChanged();
        _listCommand.RaiseCanExecuteChanged();
        _propertiesCommand.RaiseCanExecuteChanged();
        _cancelCommand.RaiseCanExecuteChanged();
    }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
