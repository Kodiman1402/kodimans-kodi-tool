using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Vega;

namespace Kodimans.App.Cross;

/// <summary>Eine Zeile der Fähigkeitsliste; Titel und Zustand stehen zusammen in der Überschrift.</summary>
public sealed record VegaCapabilityRow(string Title, string StateText, string Reason)
{
    public string Headline => Title + " · " + StateText;

    /// <summary>Der Container liest sonst den technischen Datensatz vor.</summary>
    public override string ToString() => Headline;
}

/// <summary>
/// Datenmodell der plattformübergreifenden Oberfläche, Phase 1: die Vega-Diagnose aus
/// <see cref="VegaDiagnosisService"/> und die Fähigkeitsliste aus <see cref="VegaCapabilities"/>.
/// Wie in der Windows-Fassung gilt: genau ein Versuch je Klick, keine Wiederholung, keine
/// gespeicherte Adresse, und der Statustext nennt niemals Adresse, Port oder Rohantwort.
/// </summary>
public sealed class VegaPreviewViewModel : INotifyPropertyChanged
{
    private readonly VegaDiagnosisService _service;
    private readonly RelayCommand _probe;
    private readonly RelayCommand _cancel;
    private CancellationTokenSource? _cancellation;
    private bool _isBusy;
    private string _host = "";
    private string _port = "";
    private string _status = VegaDiagnosisText.NotProbed;

    public VegaPreviewViewModel(IVegaProbe? probe = null, DiagnosticEventLog? diagnostics = null)
    {
        var log = diagnostics ?? new DiagnosticEventLog();
        _service = new VegaDiagnosisService(probe ?? new TcpVegaProbe(), log);
        var platform = VegaCapabilities.DetectPlatform();
        PlatformText = "Erkanntes Betriebssystem dieses Rechners: " + PlatformName(platform) +
            ". Die Grenzen unten hängen davon ab; auf Windows ist der Vega-Teil grundsätzlich gesperrt.";
        Capabilities = VegaCapabilities.DescribeAll(platform)
            .Select(status => new VegaCapabilityRow(TitleOf(status.Capability),
                status.IsAvailable ? "verfügbar" : "gesperrt", status.Reason))
            .ToArray();
        _probe = new RelayCommand(() => _ = DiagnoseAsync(), () => !IsBusy);
        _cancel = new RelayCommand(Cancel, () => IsBusy && _cancellation is { IsCancellationRequested: false });
    }

    public IReadOnlyList<VegaCapabilityRow> Capabilities { get; }

    public string PlatformText { get; }

    public string ScopeHint => "Diese Fassung ist der Anfang der plattformübergreifenden Oberfläche " +
        "(Avalonia, Ziel macOS und Windows). Sie nutzt die geprüfte Kernbibliothek und bietet bisher die " +
        "Vega-Diagnose, die Fähigkeitsliste und die ADB-Werkzeugsuche mit Geräteliste und " +
        "Geräteeigenschaften; Sicherung, Installation und Kodi-Steuerung folgen in weiteren Schritten. " +
        "Die Windows-Fassung (WPF) bleibt unverändert und vollständig.";

    public string AboutText => "Vega OS ist über ADB erreichbar, hat aber keine Android-Werkzeuge: " +
        "getprop, pm und input fehlen (am 10.12.2026 an einem Gerät belegt). Für Entwicklermodus, VDA " +
        "und VPKG-Installation ist das Vega SDK nötig, das Amazon nur für macOS und Ubuntu anbietet; " +
        "dieses Werkzeug lädt und bündelt es nicht.";

    public ICommand ProbeCommand => _probe;

    public ICommand CancelCommand => _cancel;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;
            _isBusy = value;
            Changed();
            Changed(nameof(BusyText));
            _probe.RaiseCanExecuteChanged();
            _cancel.RaiseCanExecuteChanged();
        }
    }

    public string BusyText => IsBusy ? "Prüfung läuft …" : "";

    /// <summary>Die eingegebene Adresse; sie wird nicht gespeichert und nie in einen Satz übernommen.</summary>
    public string Host
    {
        get => _host;
        set { if (_host == value) return; _host = value; Changed(); _probe.RaiseCanExecuteChanged(); }
    }

    /// <summary>Der eingegebene Port; es gibt keinen stillen Standardport.</summary>
    public string Port
    {
        get => _port;
        set { if (_port == value) return; _port = value; Changed(); _probe.RaiseCanExecuteChanged(); }
    }

    /// <summary>Genau ein fester Satz je Ergebnis.</summary>
    public string Status
    {
        get => _status;
        private set { if (_status == value) return; _status = value; Changed(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private static string PlatformName(VegaHostPlatform platform) => platform switch
    {
        VegaHostPlatform.Windows => "Windows",
        VegaHostPlatform.MacOs => "macOS",
        VegaHostPlatform.Linux => "Linux",
        _ => throw new ArgumentOutOfRangeException(nameof(platform))
    };

    private static string TitleOf(VegaCapability capability) => capability switch
    {
        VegaCapability.Diagnosis => "Diagnose einer Adresse",
        VegaCapability.VdaConnection => "VDA-Verbindung",
        VegaCapability.PackageInstall => "VPKG-Installation",
        VegaCapability.DebugLogs => "Debug-Protokolle",
        VegaCapability.KodiControl => "Kodi auf Vega OS",
        _ => throw new ArgumentOutOfRangeException(nameof(capability))
    };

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

    private void Cancel()
    {
        if (_cancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        _cancel.RaiseCanExecuteChanged();
    }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

