using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.LocalAccess;
using Microsoft.Win32;

namespace Kodimans.App;

public sealed class ShellViewModel : INotifyPropertyChanged
{
    private string _page = "dashboard";
    private bool _busy;
    private string _scanStatus = "Noch nicht geprüft.";
    private string _scanResults = "";

    public ShellViewModel()
    {
        ShowDashboardCommand = new Command(() => SetPage("dashboard"));
        ShowExplorerCommand = new Command(() => SetPage("explorer"));
        ShowAboutCommand = new Command(() => SetPage("about"));
        ScanCommand = new Command(async () => await ScanAsync(null), () => !_busy);
        SelectFolderCommand = new Command(async () =>
        {
            var dialog = new OpenFolderDialog { Title = "Kodi-Installations- oder Datenordner auswählen" };
            if (dialog.ShowDialog() == true) await ScanAsync(dialog.FolderName);
        }, () => !_busy);
    }

    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowExplorerCommand { get; }
    public ICommand ShowAboutCommand { get; }
    public ICommand ScanCommand { get; }
    public ICommand SelectFolderCommand { get; }
    public bool IsExplorer => _page == "explorer";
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

    private async Task ScanAsync(string? folder)
    {
        _busy = true;
        CommandManager.InvalidateRequerySuggested();
        ScanStatus = "Prüfung läuft …";
        try
        {
            var result = await new KodiInstallationDetector().DetectAsync(folder is null ? null : new[] { folder });
            var lines = result.Installations.Select(x => $"{x.Kind} | Version: {x.Version ?? "unbekannt"}\nProgramm: {x.InstallationDirectory ?? "nicht nachgewiesen"}\nBenutzerdaten: {x.UserDataDirectory}\nAdd-ons: {x.AddonsDirectory ?? "nicht gefunden"}\nDatenbanken: {x.DatabaseDirectory ?? "nicht gefunden"}\nLogs: {string.Join(", ", x.LogFiles)}").ToList();
            lines.AddRange(result.Installations.Where(x => !string.IsNullOrEmpty(x.AssociationNote)).Select(x => $"Zuordnung {x.UserDataDirectory}: {x.AssociationNote}"));
            lines.AddRange(result.Issues.Select(x => $"Hinweis: {x.Path} – {x.Message}"));
            ScanResults = string.Join("\n\n", lines);
            ScanStatus = $"Prüfung abgeschlossen: {result.Installations.Count} Ergebnis(se), {result.Issues.Count} Hinweis(e).";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ScanStatus = "Prüfung fehlgeschlagen.";
            ScanResults = ex.Message;
        }
        finally { _busy = false; CommandManager.InvalidateRequerySuggested(); }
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
