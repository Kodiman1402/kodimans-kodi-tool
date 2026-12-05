using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.LocalAccess;
using Microsoft.Win32;

namespace Kodimans.App;

public sealed class ShellViewModel : INotifyPropertyChanged
{
    private readonly KodiInstallationDetector _detector;
    private string _page = "dashboard";
    private CancellationTokenSource? _scanCancellation;
    private bool _isScanning;
    private string _scanStatus = "Noch nicht geprüft.";
    private string _scanResults = "";

    public ShellViewModel() : this(new KodiInstallationDetector()) { }

    public ShellViewModel(KodiInstallationDetector detector)
    {
        _detector = detector ?? throw new ArgumentNullException(nameof(detector));
        ShowDashboardCommand = new Command(() => SetPage("dashboard"));
        ShowExplorerCommand = new Command(() => SetPage("explorer"));
        ShowAboutCommand = new Command(() => SetPage("about"));
        ScanCommand = new Command(async () => await ScanAsync(null), () => !IsScanning);
        SelectFolderCommand = new Command(async () => await SelectFolderAndScanAsync(), () => !IsScanning);
        CancelScanCommand = new Command(CancelScan, () => IsScanning && _scanCancellation is { IsCancellationRequested: false });
    }

    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowExplorerCommand { get; }
    public ICommand ShowAboutCommand { get; }
    public ICommand ScanCommand { get; }
    public ICommand SelectFolderCommand { get; }
    public ICommand CancelScanCommand { get; }
    public bool IsExplorer => _page == "explorer";
    public bool IsScanning { get => _isScanning; private set { _isScanning = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); } }
    public string ScanStatus { get => _scanStatus; private set { _scanStatus = value; OnPropertyChanged(); } }
    public string ScanResults { get => _scanResults; private set { _scanResults = value; OnPropertyChanged(); } }
    public string PageTitle => _page switch { "about" => "Über das Programm", "explorer" => "Local Kodi Explorer", _ => "Willkommen" };
    public string PageSubtitle => _page switch { "about" => "Kodimans All In One Tool", "explorer" => "Lokale Installationen lesend erkennen", _ => "Deine Kodi-Werkzeuge an einem Ort" };
    public string SectionTitle => _page switch { "about" => "Development-Build · Version 0.1.0", "explorer" => "Prüfumfang", _ => "Entwicklung läuft" };
    public string SectionText => _page switch {
        "about" => "Ein unabhängiges Windows-Werkzeug von Kodiman. Dieses Programm ist kein offizielles Produkt des Kodi-Projekts.",
        "explorer" => "Prüft bekannte Standardorte und auf Wunsch einen ausgewählten Ordner. Es werden nur Dateinamen und Metadaten gelesen; Konfigurationsinhalte werden nicht angezeigt.",
        _ => "Die Anwendung befindet sich im Aufbau. Geräte, Diagnosen und Sicherungen wurden noch nicht geprüft." };
    public string DetailTitle => _page == "about" ? "Datenschutz und Betrieb" : "Entwicklungsstand";
    public string DetailText => _page == "about"
        ? "Diese Grundoberfläche überträgt keine Daten und führt keine verändernden Kodi-Aktionen aus. Der Entwicklungsstand und die nächsten Schritte stehen in der Projektdokumentation."
        : "Geräteverwaltung, Diagnose, Add-on-Analyse, Backup und Fernbedienung werden ergänzt. Die lokale Erkennung deckt noch nicht alle Installationsarten ab.";

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task SelectFolderAndScanAsync()
    {
        try
        {
            var dialog = new OpenFolderDialog { Title = "Kodi-Installations- oder Datenordner auswählen" };
            if (dialog.ShowDialog() == true) await ScanAsync(dialog.FolderName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ScanStatus = "Ordnerauswahl fehlgeschlagen.";
            ScanResults = ex.Message;
        }
        catch (Exception)
        {
            ScanStatus = "Ordnerauswahl unerwartet fehlgeschlagen.";
            ScanResults = "Bitte versuche es erneut.";
        }
    }

    private async Task ScanAsync(string? folder)
    {
        if (IsScanning) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = "";
        ScanStatus = "Prüfung läuft …";
        try
        {
            var result = await _detector.DetectAsync(folder is null ? null : new[] { folder }, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            var lines = result.Installations.Select(FormatInstallation).ToList();
            lines.AddRange(result.Installations.Where(x => !string.IsNullOrEmpty(x.AssociationNote)).Select(x => $"Zuordnung {x.UserDataDirectory}: {x.AssociationNote}"));
            lines.AddRange(result.Issues.Select(x => $"Hinweis: {x.Path} – {x.Message}"));
            ScanResults = string.Join("\n\n", lines);
            ScanStatus = $"Prüfung abgeschlossen: {result.Installations.Count} Ergebnis(se), {result.Issues.Count} Hinweis(e).";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            ScanStatus = "Prüfung abgebrochen.";
            ScanResults = "Es wurden keine Ergebnisse übernommen.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            ScanStatus = "Prüfung fehlgeschlagen.";
            ScanResults = ex.Message;
        }
        catch (Exception)
        {
            ScanStatus = "Prüfung unerwartet fehlgeschlagen.";
            ScanResults = "Bitte versuche es erneut.";
        }
        finally
        {
            _scanCancellation = null;
            IsScanning = false;
        }
    }

    private static string FormatInstallation(KodiInstallation installation)
    {
        var process = installation.ProcessStatus switch
        {
            KodiProcessStatus.Running => "Programmprozess gefunden",
            KodiProcessStatus.NotRunning => "Kein Prozess dieser Programmdatei gefunden",
            _ => "Nicht ermittelbar"
        };
        var free = installation.FreeSpaceBytes is long bytes
            ? $"{bytes / (1024d * 1024 * 1024):N2} GiB" : "nicht ermittelbar";
        var modified = installation.ConfigurationModifiedUtc.Count == 0
            ? "keine Änderungsdaten ermittelt"
            : string.Join(", ", installation.ConfigurationModifiedUtc.Select(pair => $"{pair.Key}: {pair.Value.ToLocalTime():g}"));
        return $"{installation.Kind} | Version: {installation.Version ?? "unbekannt"}\n" +
            $"Programm: {installation.InstallationDirectory ?? "nicht nachgewiesen"}\n" +
            $"Benutzerdaten: {installation.UserDataDirectory}\n" +
            $"Add-ons: {installation.AddonsDirectory ?? "nicht gefunden"}\n" +
            $"Datenbanken: {installation.DatabaseDirectory ?? "nicht gefunden"}\n" +
            $"Thumbnails: {installation.ThumbnailsDirectory ?? "nicht gefunden"}\n" +
            $"Logs: {(installation.LogFiles.Count == 0 ? "nicht gefunden" : string.Join(", ", installation.LogFiles))}\n" +
            $"Prozess: {process}. Das verwendete Benutzerprofil ist dadurch nicht nachgewiesen.\n" +
            $"Freier Speicher des Laufwerks: {free}\nKonfigurationsdateien, letzte Änderung (lokale Zeit): {modified}";
    }
    public void CancelScan()
    {
        if (_scanCancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        ScanStatus = "Abbruch angefordert …";
        CommandManager.InvalidateRequerySuggested();
    }

    private void SetPage(string page)
    {
        _page = page;
        foreach (var name in new[] { nameof(IsExplorer), nameof(PageTitle), nameof(PageSubtitle), nameof(SectionTitle), nameof(SectionText), nameof(DetailTitle), nameof(DetailText) }) OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class Command(Action action, Func<bool>? canExecute = null) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) => action();
    }
}


