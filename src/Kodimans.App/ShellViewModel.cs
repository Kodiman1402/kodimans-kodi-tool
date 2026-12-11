using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Addons;
using Kodimans.Core.Backup;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Health;
using Kodimans.Infrastructure.Security;
using Kodimans.LocalAccess;
using Microsoft.Win32;

namespace Kodimans.App;

public sealed class ShellViewModel : INotifyPropertyChanged
{
    private readonly ILocalKodiDetector _detector;
    private readonly ILocalKodiSizeAnalyzer _sizeAnalyzer;
    private readonly ILocalKodiProfileAnalyzer _profileAnalyzer;
    private readonly ILocalKodiConfigurationAnalyzer _configurationAnalyzer;
    private readonly ILocalKodiAddonInventoryAnalyzer _addonAnalyzer;
    private readonly ILocalKodiSourcesAnalyzer _sourcesAnalyzer;
    private readonly ILocalKodiLogAnalyzer _logAnalyzer;
    private readonly DiagnosticEventLog _diagnosticLog;
    private readonly IKodiLogDiagnostics _logDiagnostics;
    private readonly UserDataBackupService _backupService;
    private readonly UserDataBackupVerifier _backupVerifier = new();
    private readonly UserDataRestoreService _restoreService;
    private CancellationTokenSource? _backupCancellation;
    private bool _isBackupBusy;
    private string _backupStatus = "Noch keine Sicherung oder Wiederherstellung geprüft.";
    private string _backupDetails = "";
    private UserDataRestorePlan? _restorePlan;
    private string? _restoreArchive;
    private string? _restoreDestination;
    private string _page = "dashboard";
    private string _linkStatus = "";
    private CancellationTokenSource? _scanCancellation;
    private bool _isScanning;
    private string _scanStatus = "Noch nicht geprüft.";
    private string _scanResults = "";
    private string _scanBaseResults = "";
    private IReadOnlyList<KodiInstallation> _installations = Array.Empty<KodiInstallation>();
    private readonly ObservableCollection<string> _selectedFolders = new();
    private string? _selectedFolder;
    private bool _autoScanDone;
    private readonly ObservableCollection<DashboardItem> _dashboard = new();

    public ShellViewModel(ILocalKodiDetector detector, ILocalKodiSizeAnalyzer sizeAnalyzer, ILocalKodiProfileAnalyzer profileAnalyzer, ILocalKodiConfigurationAnalyzer? configurationAnalyzer = null, ILocalKodiAddonInventoryAnalyzer? addonAnalyzer = null, ILocalKodiSourcesAnalyzer? sourcesAnalyzer = null, ILocalKodiLogAnalyzer? logAnalyzer = null, DiagnosticEventLog? diagnosticLog = null, IKodiConnectionProbe? connectionProbe = null, IKodiLogDiagnostics? logDiagnostics = null)
    {
        SelectedFolders = new ReadOnlyObservableCollection<string>(_selectedFolders);
        DashboardItems = new ReadOnlyObservableCollection<DashboardItem>(_dashboard);
        _detector = detector ?? throw new ArgumentNullException(nameof(detector));
        _sizeAnalyzer = sizeAnalyzer ?? throw new ArgumentNullException(nameof(sizeAnalyzer));
        _profileAnalyzer = profileAnalyzer ?? throw new ArgumentNullException(nameof(profileAnalyzer));
        _configurationAnalyzer = configurationAnalyzer ?? new LocalKodiConfigurationAnalyzer(new KodiConfigurationSyntaxAnalyzer());
        _addonAnalyzer = addonAnalyzer ?? new LocalKodiAddonInventoryAnalyzer(new KodiAddonInventoryAnalyzer());
        _sourcesAnalyzer = sourcesAnalyzer ?? new LocalKodiSourcesAnalyzer(new KodiSourcesAnalyzer());
        _logAnalyzer = logAnalyzer ?? new LocalKodiLogAnalyzer(new KodiLogAnalyzer());
        _diagnosticLog = diagnosticLog ?? new DiagnosticEventLog();
        _logDiagnostics = logDiagnostics ?? new KodiLogDiagnostics();
        _backupService = new UserDataBackupService(log: _diagnosticLog);
        _restoreService = new UserDataRestoreService(log: _diagnosticLog);
        Network = new NetworkViewModel(connectionProbe ?? new KodiConnectionProbe(), diagnosticLog: _diagnosticLog,
            credentialStore: new DpapiCredentialStore(Path.Combine(AppPaths.LocalDataDirectory, "credentials")));
        Discovery = new DeviceDiscoveryViewModel(diagnostics: _diagnosticLog);
        FireTv = new FireTvViewModel(_diagnosticLog, discovery: Discovery);
        Vega = new VegaViewModel(diagnostics: _diagnosticLog, discovery: Discovery);
        ShowDashboardCommand = new Command(() => SetPage("dashboard"));
        ShowExplorerCommand = new Command(ShowExplorer);
        ShowNetworkCommand = new Command(() => SetPage("network"));
        ShowFireTvCommand = new Command(() => SetPage("firetv"));
        ShowVegaCommand = new Command(() => SetPage("vega"));
        ShowBackupCommand = new Command(() => SetPage("backup"));
        ShowAboutCommand = new Command(() => SetPage("about"));
        OpenSupportCommand = new Command(() => OpenLink(ProductLinks.Support));
        OpenWebsiteCommand = new Command(() => OpenLink(ProductLinks.Website));
        OpenGitHubCommand = new Command(() => OpenLink(ProductLinks.GitHub));
        OpenTelegramCommand = new Command(() => OpenLink(ProductLinks.Telegram));
        RefreshDashboardCommand = new Command(RefreshDashboard);
        ScanCommand = new Command(async () => await ScanAsync(), () => !IsScanning);
        SelectFolderCommand = new Command(SelectFolder, () => !IsScanning);
        RemoveSelectedFolderCommand = new Command(RemoveSelectedFolder, () => !IsScanning && SelectedFolder is not null);
        ClearSelectedFoldersCommand = new Command(ClearSelectedFolders, () => !IsScanning && _selectedFolders.Count > 0);
        CancelScanCommand = new Command(CancelScan, () => IsScanning && _scanCancellation is { IsCancellationRequested: false });
        AnalyzeSizesCommand = new Command(async () => await AnalyzeSizesAsync(), () => !IsScanning && _installations.Any(x => x.UserDataDirectory is not null));
        AnalyzeProfilesCommand = new Command(async () => await AnalyzeProfilesAsync(), () => !IsScanning && _installations.Any(x => x.UserDataDirectory is not null && x.Kind != KodiInstallationKind.SubProfile));
        AnalyzeConfigurationCommand = new Command(async () => await AnalyzeConfigurationAsync(), () => !IsScanning && _installations.Any(x => x.UserDataDirectory is not null));
        AnalyzeSourcesCommand = new Command(async () => await AnalyzeSourcesAsync(), () => !IsScanning && _installations.Any(x => x.UserDataDirectory is not null));
        AnalyzeLogsCommand = new Command(async () => await AnalyzeLogsAsync(), () => !IsScanning && _installations.Any(x => GetLogDataDirectory(x) is not null));
        AnalyzeAddonsCommand = new Command(async () => await AnalyzeAddonsAsync(), () => !IsScanning && _installations.Any(x => x.AddonsDirectory is not null));
        DiagnoseLogCommand = new Command(async () => await DiagnoseLogAsync(), () => !IsScanning && _installations.Any(x => GetLogDataDirectory(x) is not null));
        CreateBackupCommand = new Command(async () => await CreateBackupAsync(), () => !IsScanning && !IsBackupBusy && _installations.Any(x => x.UserDataDirectory is not null));
        VerifyBackupCommand = new Command(async () => await VerifyBackupAsync(), () => !IsScanning && !IsBackupBusy);
        PreviewRestoreCommand = new Command(async () => await PreviewRestoreAsync(), () => !IsScanning && !IsBackupBusy);
        RestoreBackupCommand = new Command(async () => await RestoreBackupAsync(), () => !IsScanning && !IsBackupBusy && _restorePlan is not null);
        CancelBackupCommand = new Command(CancelBackup, () => IsBackupBusy && _backupCancellation is { IsCancellationRequested: false });
        RefreshDashboard();
    }

    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowExplorerCommand { get; }
    public ICommand ShowNetworkCommand { get; }
    public NetworkViewModel Network { get; }
    public ICommand ShowFireTvCommand { get; }
    public FireTvViewModel FireTv { get; }
    public ICommand ShowVegaCommand { get; }
    public VegaViewModel Vega { get; }

    /// <summary>
    /// Die eine Gerätesuche im lokalen Netz. Fire TV und Vega OS teilen sie: gefunden wird nur, wer
    /// den DIAL-Dienst ankündigt, und ein Fund verbindet nichts.
    /// </summary>
    public DeviceDiscoveryViewModel Discovery { get; }
    public ICommand ShowAboutCommand { get; }
    public ICommand OpenSupportCommand { get; }
    public ICommand OpenWebsiteCommand { get; }
    public ICommand OpenGitHubCommand { get; }
    public ICommand OpenTelegramCommand { get; }
    /// <summary>Adresse hinter dem Ko-fi-Knopf; nur zur Anzeige im Tooltip, nie veränderbar.</summary>
    public string SupportLink => ProductLinks.Support;
    public string WebsiteLink => ProductLinks.Website;
    public string GitHubLink => ProductLinks.GitHub;
    public string TelegramLink => ProductLinks.Telegram;
    /// <summary>Ergebnis des letzten Link-Klicks als fester Text; ohne Klick leer.</summary>
    public string LinkStatus { get => _linkStatus; private set { _linkStatus = value; OnPropertyChanged(); } }
    public ICommand RefreshDashboardCommand { get; }
    public ICommand ScanCommand { get; }
    public ICommand SelectFolderCommand { get; }
    public ICommand RemoveSelectedFolderCommand { get; }
    public ICommand ClearSelectedFoldersCommand { get; }
    public ReadOnlyObservableCollection<string> SelectedFolders { get; }
    public string? SelectedFolder
    {
        get => _selectedFolder;
        set { _selectedFolder = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); }
    }
    public ICommand CancelScanCommand { get; }
    public ICommand AnalyzeSizesCommand { get; }
    public ICommand AnalyzeProfilesCommand { get; }
    public ICommand AnalyzeConfigurationCommand { get; }
    public ICommand AnalyzeSourcesCommand { get; }
    public ICommand AnalyzeLogsCommand { get; }
    public ICommand AnalyzeAddonsCommand { get; }
    public ICommand DiagnoseLogCommand { get; }
    public ICommand ShowBackupCommand { get; }
    public ICommand CreateBackupCommand { get; }
    public ICommand VerifyBackupCommand { get; }
    public ICommand PreviewRestoreCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand CancelBackupCommand { get; }
    public bool IsBackup => _page == "backup";
    public bool IsDashboard => _page == "dashboard";

    /// <summary>
    /// Übersicht der Module mit dem zuletzt erreichten Stand. Jeder Eintrag öffnet nur die
    /// zugehörige Seite; es wird nichts geprüft, verbunden oder geschrieben.
    /// </summary>
    public ReadOnlyObservableCollection<DashboardItem> DashboardItems { get; }
    public bool IsBackupBusy
    {
        get => _isBackupBusy;
        private set { _isBackupBusy = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); }
    }
    public string BackupStatus { get => _backupStatus; private set { _backupStatus = value; OnPropertyChanged(); } }
    public string BackupDetails { get => _backupDetails; private set { _backupDetails = value; OnPropertyChanged(); } }
    public bool IsExplorer => _page == "explorer";
    public bool IsNetwork => _page == "network";
    public bool IsFireTv => _page == "firetv";
    public bool IsVega => _page == "vega";
    public bool IsAbout => _page == "about";
    public bool IsScanning { get => _isScanning; private set { _isScanning = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); } }
    public string ScanStatus { get => _scanStatus; private set { _scanStatus = value; OnPropertyChanged(); } }
    public string ScanResults { get => _scanResults; private set { _scanResults = value; OnPropertyChanged(); } }
    /// <summary>Seitenleiste: eine Quelle für die angezeigte Version ist `Directory.Build.props`.</summary>
    public string VersionLabel => "ALPHA · " + ProductVersion;

    public string PageTitle => _page switch { "about" => "Über das Programm", "explorer" => "Local Kodi Explorer", "network" => "Kodi-Verbindung", "firetv" => "Fire TV (ADB)", "vega" => "Vega OS (Diagnose)", "backup" => "Sicherung & Wiederherstellung", _ => "Willkommen" };
    public string PageSubtitle => _page switch { "about" => "Kodimans Kodi Tool", "explorer" => "Lokale Installationen lesend erkennen", "network" => "Manueller JSON-RPC-Verbindungstest", "firetv" => "Fire-TV-Geräte per ADB prüfen, Kodi installieren, Benutzerdaten sichern", "vega" => "Eingegebene Adresse einmal prüfen und Fire OS von einem Vega-Verdacht trennen", "backup" => "Benutzerdaten als ZIP sichern, prüfen und wiederherstellen", _ => "Deine Kodi-Werkzeuge an einem Ort" };
    public string SectionTitle => _page switch { "about" => "Alpha-Build · Version " + ProductVersion, "explorer" => "Prüfumfang", "network" => "Umfang und Grenzen", "firetv" => "Umfang und Grenzen", "vega" => "Umfang und Grenzen", "backup" => "Umfang und Grenzen", _ => "Entwicklung läuft" };
    public string SectionText => _page switch
    {
        "about" => "Ein unabhängiges Windows-Werkzeug von Kodiman. Dieses Programm ist kein offizielles Produkt des Kodi-Projekts. Alpha-Version: frühe Entwicklungsfassung ohne Abnahme für den täglichen Einsatz.",
        "network" => "Verbindung, Fähigkeiten und Navigation werden nur auf ausdrückliche Aktion geprüft oder ausgelöst. Die Netzwerksuche ist einmalig und rein lesend; gemeldete Dienste übernehmen Sie ausdrücklich als Adresse. Profile speichern Namen und Adresse lokal; Zugangsdaten gelten jeweils nur für die Anfrage. Eine passende Antwort belegt keine Identität.",
        "explorer" => "Prüft bekannte Standardorte und alle zusätzlich ausgewählten Ordner. Die optionale Profilanalyse liest Profilnamen und IDs; Sperrdaten werden nicht angezeigt.",
        "firetv" => "Nutzt eine vorhandene adb.exe aus dem Android SDK oder dem PATH; dieses Werkzeug lädt kein ADB herunter und bündelt keines. Fire OS und Android werden unterstützt; Fire-TV-Geräte mit Vega OS (z. B. Stick 4K Select) werden abgelehnt, weil dort die Android-Werkzeuge fehlen (getprop, pm, input) — ADB erreicht solche Geräte über das Netz sehr wohl (belegt am 10.12.2026), nutzbar ist davon aber nichts. Die Gerätesuche sendet einmalig eine SSDP-Anfrage nach dem DIAL-Dienst im eigenen Subnetz; sie verbindet nichts, speichert nichts und liefert nur Kandidaten, deren Angaben das Gerät selbst behauptet. Jede ADB-Aktion ist ein einzelner, zeitlich begrenzter Aufruf ohne Shell; kabelloses ADB über IP und Port ist im lokalen Netz unverschlüsselt. Die Wiederherstellung prüft das Archiv, verlangt die geprüfte Dateizahl und sichert vorher den Gerätestand.",
        "vega" => "Geprüft wird ausschließlich die hier eingetragene Adresse: genau ein Verbindungsversuch mit Zeitlimit, ohne eigene Netzsuche, ohne Broadcast und ohne Wiederholung. Eine Adresse kann aus der Gerätesuche im Fire-TV-Bereich übernommen werden; der Port bleibt dabei leer. Das Werkzeug sendet nichts, sondern liest höchstens 24 Byte der Antwort. Beleg für ein Betriebssystem ist die ADB-Kennung nicht: ein Vega-OS-Gerät ist über ADB erreichbar (geprüft am 10.12.2026) und kennt trotzdem kein getprop oder pm; welche Seite vorliegt, zeigt erst die Abfrage der Geräteeigenschaften im Fire-TV-Bereich. Ohne diese Kennung bleibt es bei „möglicherweise Vega OS – nicht bestätigt“, denn VDA und ADB über TCP nutzen denselben Port. VDA-Verbindungen, VPKG-Installation, Debug-Protokolle und Kodi-Aktionen sind gesperrt: Das Vega SDK gibt es laut Amazon nur für macOS und Ubuntu, und Kodi existiert für Vega OS nicht.",
        "backup" => "Gesichert werden alle Dateien des erkannten Benutzerdatenordners außer Cache und Thumbnails der obersten Ebene; Verweise werden nicht verfolgt, Dateiinhalte nicht auf Geheimnisse geprüft. Vor dem Start werden ein laufendes Kodi und exklusiv belegte Dateien erkannt; bei einem Treffer wird die Sicherung verweigert. Die Wiederherstellung prüft zuerst das gesamte Archiv samt SHA-256, bietet einen Trockenlauf und verlangt für jeden Konflikt eine Bestätigung. SHA-256 belegt Unversehrtheit, nicht Echtheit.",
        _ => "Die Anwendung befindet sich im Aufbau. Geräte, Diagnosen und Sicherungen wurden noch nicht geprüft."
    };
    public string DetailTitle => _page switch { "about" => "Datenschutz und Betrieb", "backup" => "Hinweise zu Wiederherstellung und Journal", "firetv" => "Hinweise zu Geräten und Journal", "vega" => "Hinweise zu Diagnose und Journal", _ => "Entwicklungsstand" };
    public string DetailText => _page switch
    {
        "about" => "Diese Grundoberfläche überträgt keine Daten und führt keine verändernden Kodi-Aktionen aus. Die Knöpfe darüber öffnen Unterstützung, Webseite, GitHub und Telegram im Standardbrowser; das Werkzeug selbst sendet dabei nichts. Der Entwicklungsstand und die nächsten Schritte stehen in der Projektdokumentation.",
        "backup" => "Jede Datei wird über eine temporäre Nachbardatei atomar veröffentlicht; ein Abbruch oder Fehler hinterlässt kein halb geschriebenes Ziel. Identische vorhandene Dateien bleiben unverändert. Verweigerungen, Abbrüche und Fehler werden mit festen Codes im Journal vermerkt. Kodi sollte während Sicherung und Wiederherstellung geschlossen sein.",
        "firetv" => "Seriennummern werden nur gekürzt angezeigt; Adressen, gefundene Gerätenamen, Pairing-Codes und Rohausgaben von adb gelangen nie in das Journal. Feste Codes (AdbBackup*, AdbRestore*, AdbInstall*, DeviceDiscovery*, DeviceDescription*) mit Zeit und Schweregrad genügen zur Nachvollziehbarkeit. Es gibt kein Polling, keine Wiederholung und kein force-stop. Ohne angeschlossenes Gerät bleibt jeder Nachweis auf der sicheren Seite eine Verweigerung – das ist kein Erfolgsnachweis.",
        "vega" => "Je Aktion entsteht genau ein Journalcode mit Zeit und Schweregrad: VegaProbeStarted, VegaProbeAnswered, VegaProbeUnanswered, VegaProbeCancelled oder VegaProbeFailed. Adresse, Port, Gerätekennung und Antwortinhalt gelangen in keine Datei und in keinen Journalcode. Ohne echte Vega-Hardware ist die Diagnose nur gegen Testserver belegt – das ist kein Erfolgsnachweis, und ein offener Port bleibt ein Verdacht.",
        _ => "Geräteverwaltung, Diagnose, Add-on-Analyse, Backup und Fernbedienung werden ergänzt. Die lokale Erkennung deckt noch nicht alle Installationsarten ab."
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SelectFolder()
    {
        try
        {
            var dialog = new OpenFolderDialog { Title = "Kodi-Installations- oder Datenordner auswählen" };
            // Ohne Besitzerfenster kann der modale Dialog hinter dem Hauptfenster liegen
            // und die Oberfläche blockieren; deshalb wird der Besitzer ausdrücklich gesetzt.
            var owner = System.Windows.Application.Current?.MainWindow;
            var accepted = owner is null || !owner.IsLoaded ? dialog.ShowDialog() == true : dialog.ShowDialog(owner) == true;
            if (accepted && !AddSelectedFolder(dialog.FolderName))
                ScanStatus = "Dieser Ordner ist bereits in der Auswahl.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ResetScanState();
            ScanStatus = "Ordnerauswahl fehlgeschlagen.";
            ScanResults = "Der Ordner konnte nicht ausgewählt werden. Bitte prüfe den Pfad und die Zugriffsrechte.";
        }
        catch (Exception)
        {
            ResetScanState();
            ScanStatus = "Ordnerauswahl unerwartet fehlgeschlagen.";
            ScanResults = "Bitte versuche es erneut.";
        }
    }

    /// <summary>Adds an explicitly selected folder without reading or scanning it.</summary>
    public bool AddSelectedFolder(string folder)
    {
        if (IsScanning) return false;
        if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentException("Ordnerpfad fehlt.", nameof(folder));
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (_selectedFolders.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x, full))) return false;
        _selectedFolders.Add(full);
        SelectedFolder = full;
        SelectionChanged();
        return true;
    }

    private void RemoveSelectedFolder()
    {
        if (IsScanning || SelectedFolder is null) return;
        if (!_selectedFolders.Remove(SelectedFolder)) return;
        SelectedFolder = null;
        SelectionChanged();
    }

    private void ClearSelectedFolders()
    {
        if (IsScanning || _selectedFolders.Count == 0) return;
        _selectedFolders.Clear();
        SelectedFolder = null;
        SelectionChanged();
    }

    private void SelectionChanged()
    {
        ResetScanState();
        ScanResults = "";
        ScanStatus = "Auswahl geändert. Bitte Prüfung starten.";
    }

    private async Task ScanAsync()
    {
        if (IsScanning) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        _installations = Array.Empty<KodiInstallation>();
        _scanBaseResults = "";
        ScanResults = "";
        ScanStatus = "Prüfung läuft …";
        _diagnosticLog.Record(DiagnosticEventCode.LocalScanStarted);
        try
        {
            var roots = _selectedFolders.ToArray();
            var result = await _detector.DetectAsync(roots, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            _installations = result.Installations;
            var lines = result.Installations.Select((installation, index) =>
                FormatInstallation(installation) + "\n" + LocalCapabilityPresenter.Describe(installation, index)).ToList();
            lines.AddRange(result.Installations.Where(x => !string.IsNullOrEmpty(x.AssociationNote)).Select(x => $"Zuordnung {InstallationLabel(x)}: {x.AssociationNote}"));
            lines.AddRange(result.Issues.Select(x => $"Hinweis: {x.Path} – {x.Message}"));
            ScanResults = string.Join("\n\n", lines);
            _scanBaseResults = ScanResults;
            ScanStatus = $"Prüfung abgeschlossen: {result.Installations.Count} Ergebnis(se), {result.Issues.Count} Hinweis(e).";
            _diagnosticLog.Record(DiagnosticEventCode.LocalScanCompleted);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            ScanStatus = "Prüfung abgebrochen.";
            ScanResults = "Es wurden keine Ergebnisse übernommen.";
            _diagnosticLog.Record(DiagnosticEventCode.LocalScanCancelled);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            ReportScanFailure(unexpected: false);
        }
        catch (Exception)
        {
            ReportScanFailure(unexpected: true);
        }
        finally
        {
            _scanCancellation = null;
            IsScanning = false;
        }
    }

    private void ReportScanFailure(bool unexpected)
    {
        ScanStatus = unexpected ? "Prüfung unerwartet fehlgeschlagen." : "Prüfung fehlgeschlagen.";
        ScanResults = unexpected
            ? "Bitte versuche es erneut."
            : "Die Prüfung konnte nicht abgeschlossen werden. Bitte prüfe die ausgewählten Pfade und Zugriffsrechte.";
        _diagnosticLog.Record(DiagnosticEventCode.LocalScanFailed);
    }

    // Das jeweilige Analyseergebnis steht bewusst VOR der unveränderten Prüfbasis. Sonst zeigt die
    // begrenzte Ergebnis-Box bei jedem Befehl zuerst denselben Erkennungskopf (Basis), und der neu
    // erzeugte Befund bliebe unterhalb des sichtbaren Bereichs verborgen – alle Befehle wirken gleich.
    private string ComposeWithBase(string analysisText) =>
        analysisText + "\n\n— Prüfbasis (Erkennung und Fähigkeiten, unverändert) —\n\n" + _scanBaseResults;

    private static string AddonLabel(KodiAddonInfo addon) =>
        addon.Name is { Length: > 0 } ? $"{addon.Name} ({addon.Id})" : addon.Id;


    private async Task AnalyzeAddonsAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Add-on-Inventar wird gelesen …";
        try
        {
            var lines = new List<string> { "Nur lokales Benutzer-Add-on-Verzeichnis; Kodi-System-Add-ons, Aktivierung und Kompatibilität sind nicht geprüft." };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                if (installation.AddonsDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Add-on-Verzeichnis nicht nachgewiesen."); continue; }
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(installation.AddonsDirectory)))
                { lines.Add($"{InstallationLabel(installation)}: Gleiches Add-on-Verzeichnis bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var result = await _addonAnalyzer.AnalyzeAsync(installation.AddonsDirectory, cancellation.Token);
                var state = result.State switch { AddonInventoryState.Complete => "ohne bekannte Auslassungen gelesen", AddonInventoryState.Partial => "teilweise gelesen", _ => "nicht verfügbar" };
                lines.Add($"{installation.AddonsDirectory}: {state}; {result.Addons.Count} Add-ons, {result.Skipped} ausgelassen. " + string.Join(" ", result.Notices));
                foreach (var addon in result.Addons.Take(200))
                    lines.Add($"  {AddonLabel(addon)} · Version {addon.Version ?? "unbekannt"} · {addon.Dependencies.Count} Abhängigkeiten");
                if (result.Addons.Count > 200) lines.Add("  Anzeige auf 200 Add-ons begrenzt.");
                if (result.State != AddonInventoryState.Unavailable)
                {
                    lines.Add("  Abhängigkeiten nur im gelesenen Benutzerinventar verglichen: Kodi-System-Add-ons können vorhanden sein; Aktivierung und vollständige Kompatibilität sind ungeprüft.");
                    try
                    {
                        var analysis = await Task.Run(() =>
                        {
                            cancellation.Token.ThrowIfCancellationRequested();
                            if (result.Addons.Count > AddonDependencyGraph.MaximumNodes ||
                                result.Addons.Sum(a => (long)a.Dependencies.Count) > AddonDependencyGraph.MaximumEdges)
                                throw new ArgumentOutOfRangeException(nameof(result));
                            var nodes = result.Addons.Select(a => new AddonGraphNode(a.Id,
                                a.Dependencies.Select(d => new AddonGraphDependency(d.Id, d.Optional)).ToArray())).ToArray();
                            var graph = AddonDependencyGraph.Analyze(nodes, result.State != AddonInventoryState.Complete, cancellation.Token);
                            var unique = result.Addons.GroupBy(a => a.Id, StringComparer.Ordinal)
                                .Where(group => group.Count() == 1)
                                .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
                            var versions = new List<(string Source, string Target, bool Optional, AddonMinimumVersionState State)>();
                            foreach (var source in unique.Values)
                            {
                                cancellation.Token.ThrowIfCancellationRequested();
                                foreach (var dependency in source.Dependencies)
                                {
                                    cancellation.Token.ThrowIfCancellationRequested();
                                    if (unique.TryGetValue(dependency.Id, out var target))
                                        versions.Add((source.Id, dependency.Id, dependency.Optional,
                                            AddonMinimumVersion.Compare(target.Version, dependency.MinimumVersion)));
                                }
                            }
                            return (Graph: graph, Versions: versions);
                        }, cancellation.Token);
                        var graph = analysis.Graph;
                        if (graph.InventoryPartial) lines.Add("  Inventar unvollständig; auch die Abhängigkeitsübersicht ist unvollständig.");
                        var unresolved = graph.Edges.Where(e => e.State != AddonReferenceState.PresentInInventory).ToArray();
                        var graphAssessment = LocalObservationRules.AssessAddonGraph(new(
                            graph.InventoryPartial ? LocalObservationCoverage.Partial : LocalObservationCoverage.Complete,
                            unresolved.Count(x => x.State == AddonReferenceState.NotInInventory && !x.Optional),
                            unresolved.Count(x => x.State == AddonReferenceState.NotInInventory && x.Optional),
                            unresolved.Count(x => x.State == AddonReferenceState.AmbiguousId), graph.Cycles.Count));
                        lines.Add($"  Beobachtung im Benutzerinventar ({(graphAssessment.Coverage == LocalObservationCoverage.Partial ? "teilweise" : "ohne bekannte Auslassungen")}): {graphAssessment.RequiredOutsideInventory} erforderliche und {graphAssessment.OptionalOutsideInventory} optionale Abhängigkeiten nicht zugeordnet; {graphAssessment.AmbiguousReferences} mehrdeutig; {graphAssessment.CyclicGroups} zyklische Gruppen. System-Add-ons können vorhanden sein; kein Gesundheitsurteil.");
                        lines.Add($"  Nicht eindeutig zugeordnet: {unresolved.Length}; doppelte IDs: {graph.DuplicateIds.Count}; zyklische Gruppen: {graph.Cycles.Count} (einschließlich optionaler Kanten).");
                        foreach (var edge in unresolved.Take(100))
                            lines.Add($"    {edge.SourceId} → {edge.TargetId}: {(edge.Optional ? "optional" : "erforderlich")}, {(edge.State == AddonReferenceState.AmbiguousId ? "ID mehrfach im Inventar" : "nicht im Benutzerinventar")}");
                        if (unresolved.Length > 100) lines.Add("    Anzeige nicht zugeordneter Abhängigkeiten auf 100 begrenzt.");
                        foreach (var cycle in graph.Cycles.Take(20))
                            lines.Add($"    Zyklische Gruppe: {string.Join(", ", cycle.Take(20))}{(cycle.Count > 20 ? " …" : "")}");
                        if (graph.Cycles.Count > 20) lines.Add("    Anzeige zyklischer Gruppen auf 20 begrenzt.");
                        lines.Add("  Mindestversionsvergleich nur für eindeutige IDs nach Kodi-Regeln (numerische Segmente, Suffixe, Epoche und Revision); ungültige, fehlende oder abweichende Angaben bleiben unbekannt. Keine Aussage über Aktivierung oder Kompatibilität.");
                        foreach (var version in analysis.Versions.Take(100))
                        {
                            var verdict = version.State switch
                            {
                                AddonMinimumVersionState.AtLeastMinimum => "Mindestversion erreicht",
                                AddonMinimumVersionState.BelowMinimum => "unter Mindestversion",
                                _ => "Mindestversion unbekannt"
                            };
                            lines.Add($"    {version.Source} → {version.Target}: {(version.Optional ? "optional" : "erforderlich")}, {verdict}.");
                        }
                        if (analysis.Versions.Count > 100) lines.Add("    Anzeige der Mindestversionsvergleiche auf 100 begrenzt.");
                    }
                    catch (ArgumentException)
                    { lines.Add("  Abhängigkeitsübersicht nicht verfügbar: ungültige Einträge oder Analysegrenzen."); }
                }
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n", lines));
            ScanStatus = "Add-on-Inventar abgeschlossen; Einzelstatus beachten.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Add-on-Inventar abgebrochen; keine Ergebnisse übernommen."; }
        catch (Exception)
        { ScanStatus = "Add-on-Inventar fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private static string? GetLogDataDirectory(KodiInstallation installation)
    {
        if (installation.Kind is KodiInstallationKind.SubProfile or KodiInstallationKind.InstallationOnly ||
            string.IsNullOrWhiteSpace(installation.UserDataDirectory)) return null;
        var userdata = Path.TrimEndingDirectorySeparator(installation.UserDataDirectory);
        if (!string.Equals(Path.GetFileName(userdata), "userdata", StringComparison.OrdinalIgnoreCase)) return null;
        return Path.GetDirectoryName(userdata);
    }

    private async Task AnalyzeLogsAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Logübersicht wird gelesen …";
        try
        {
            var lines = new List<string> { "Logübersicht: gezählte Schweregradmarker im Kodi-21-Format, maximal die ersten 1 MiB und 10.000 Zeilen je Datei. Andere Formate werden nicht erfasst. Keine Logzeilen, Ursachen- oder Gesundheitsbeurteilung; laufende Änderungen können das Ergebnis beeinflussen." };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                var dataDirectory = GetLogDataDirectory(installation);
                if (dataDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Log-Datenstamm nicht nachgewiesen; keine Logzuordnung."); continue; }
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(dataDirectory)))
                { lines.Add($"{InstallationLabel(installation)}: Gleicher Log-Datenstamm bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var results = await _logAnalyzer.AnalyzeAsync(dataDirectory, cancellation.Token);
                lines.Add($"{dataDirectory}:");
                foreach (var fileName in new[] { "kodi.log", "kodi.old.log" })
                {
                    var result = results.FirstOrDefault(x => string.Equals(x.FileName, fileName, StringComparison.Ordinal));
                    if (result is null) { lines.Add($"  {fileName}: kein Ergebnis."); continue; }
                    var status = result.State switch { KodiLogState.Complete => "gelesen", KodiLogState.Partial => "teilweise gelesen", KodiLogState.Missing => "nicht vorhanden", _ => "nicht verfügbar" };
                    lines.Add($"  {fileName}: {status}.");
                    if (result.State is KodiLogState.Complete or KodiLogState.Partial)
                    {
                        lines.Add($"    Zeilen: {result.LinesExamined}, Debug: {result.DebugCount}, Info: {result.InfoCount}, Warnung: {result.WarningCount}, Fehler: {result.ErrorCount}, Fatal: {result.FatalCount}.");
                        var observation = new LogObservation(
                            result.State == KodiLogState.Complete ? LogObservationState.Read : LogObservationState.PartiallyRead,
                            result.LinesExamined, checked(result.DebugCount + result.InfoCount + result.WarningCount + result.ErrorCount + result.FatalCount),
                            result.WarningCount, result.ErrorCount, result.FatalCount);
                        var assessment = LogObservationRules.Evaluate(observation);
                        if (assessment.Findings.Count == 0)
                            lines.Add("    Keine Warnungs-, Fehler- oder Fatalmarker im untersuchten Ausschnitt erkannt; kein Gesundheitsurteil.");
                        foreach (var finding in assessment.Findings)
                        {
                            var label = finding.Code switch { LogFindingCode.FatalMarkers => "Fatalmarker", LogFindingCode.ErrorMarkers => "Fehlermarker", LogFindingCode.WarningMarkers => "Warnungsmarker", _ => null };
                            if (label is not null) lines.Add($"    Beobachtung: {label}: {finding.Count}.");
                        }
                    }
                }
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n", lines));
            ScanStatus = "Logübersicht abgeschlossen; Einzelstatus beachten.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Logübersicht abgebrochen; keine Ergebnisse übernommen."; }
        catch (Exception)
        { ScanStatus = "Logübersicht fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private async Task DiagnoseLogAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Kodi-Log-Diagnose wird gelesen …";
        _diagnosticLog.Record(DiagnosticEventCode.KodiLogDiagnosticsStarted);
        try
        {
            var lines = new List<string>
            {
                "Kodi-Log-Diagnose: liest ausschließlich kodi.log im erkannten Benutzerdaten-Pfad, rein lesend und begrenzt (Vorgabe 64 MiB und 500.000 Zeilen). Ausgegeben werden nur feste Anzahlangaben je Befundcode; keine Logzeilen, Pfade, Benutzernamen oder Ursachen. Ein Nullbefund ist keine Gesundmeldung."
            };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var fatal = 0;
            var error = 0;
            var warning = 0;
            var filesRead = 0;
            var anyPartial = false;
            var anyUnreadable = false;
            var index = 0;
            foreach (var installation in _installations)
            {
                var dataDirectory = GetLogDataDirectory(installation);
                if (dataDirectory is null) continue;
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(dataDirectory))) continue;
                index++;
                var logPath = Path.Combine(dataDirectory, "kodi.log");
                // Der Leser arbeitet synchron; ein Hintergrundtask hält die Oberfläche bedienbar und abbrechbar.
                var result = await Task.Run(() => _logDiagnostics.Read(logPath, cancellation.Token), cancellation.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                var assessment = result.Assessment;
                var state = assessment.State switch
                {
                    LogObservationState.Read => "vollständig gelesen",
                    LogObservationState.PartiallyRead => "teilweise gelesen",
                    LogObservationState.Missing => "nicht vorhanden",
                    LogObservationState.Unavailable => "nicht verfügbar",
                    LogObservationState.Cancelled => "abgebrochen",
                    _ => "nicht geprüft"
                };
                if (assessment.State is LogObservationState.Missing or LogObservationState.Unavailable)
                {
                    lines.Add($"Kodi-Log {index}: {state}; keine Diagnose.");
                    anyUnreadable = true;
                    continue;
                }
                filesRead++;
                lines.Add($"Kodi-Log {index}: {state}; Zeilen: {assessment.LinesExamined}; erkannte Marker: {assessment.RecognizedMarkers}.");
                if (assessment.State == LogObservationState.PartiallyRead) anyPartial = true;
                if (result.SkippedLines > 0 || result.LimitReached)
                    lines.Add($"  Teilbefund: {result.SkippedLines} Zeile(n) übersprungen{(result.LimitReached ? ", Lesegrenze erreicht" : "")}.");
                foreach (var finding in assessment.Findings)
                {
                    switch (finding.Code)
                    {
                        case LogFindingCode.FatalMarkers: fatal += finding.Count; break;
                        case LogFindingCode.ErrorMarkers: error += finding.Count; break;
                        case LogFindingCode.WarningMarkers: warning += finding.Count; break;
                    }
                }
            }
            if (filesRead > 0)
            {
                // Höchstens eine feste Zeile je Befundcode – unabhängig von der Trefferzahl.
                if (fatal > 0) lines.Add($"Befund Fatalmarker (Fehler): {fatal}.");
                if (error > 0) lines.Add($"Befund Fehlermarker (Fehler): {error}.");
                if (warning > 0) lines.Add($"Befund Warnungsmarker (Warnung): {warning}.");
                if (fatal == 0 && error == 0 && warning == 0)
                    lines.Add("Keine Warnungs-, Fehler- oder Fatalmarker im untersuchten Ausschnitt erkannt; kein Gesundheitsurteil.");
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n", lines));
            ScanStatus = "Kodi-Log-Diagnose abgeschlossen; Gesamtzustand je Datei beachten.";
            _diagnosticLog.Record(anyUnreadable
                ? DiagnosticEventCode.KodiLogDiagnosticsFailed
                : anyPartial
                    ? DiagnosticEventCode.KodiLogDiagnosticsPartial
                    : DiagnosticEventCode.KodiLogDiagnosticsCompleted);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Kodi-Log-Diagnose abgebrochen; keine Ergebnisse übernommen."; }
        catch (Exception)
        {
            ScanStatus = "Kodi-Log-Diagnose fehlgeschlagen.";
            _diagnosticLog.Record(DiagnosticEventCode.KodiLogDiagnosticsFailed);
        }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private async Task AnalyzeSourcesAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Quellenstruktur wird gelesen …";
        try
        {
            var lines = new List<string> { "sources.xml: Anzahl direkter source-Elemente je bekannter Kategorie. Namen und Adressen werden nicht angezeigt; Gültigkeit und Erreichbarkeit sind nicht geprüft." };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                if (installation.UserDataDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Benutzerprofil nicht nachgewiesen; Quellenübersicht nicht verfügbar."); continue; }
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(installation.UserDataDirectory)))
                { lines.Add($"{InstallationLabel(installation)}: Gleiches Benutzerprofil bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var result = await _sourcesAnalyzer.AnalyzeAsync(installation.UserDataDirectory, cancellation.Token);
                var status = result.State switch
                {
                    KodiSourcesAnalysisState.Available => "gelesen",
                    KodiSourcesAnalysisState.Partial => "teilweise gelesen",
                    KodiSourcesAnalysisState.Missing => "nicht vorhanden",
                    KodiSourcesAnalysisState.Invalid => "ungültiges XML oder unerwartete Struktur",
                    KodiSourcesAnalysisState.TooLarge => "Größenlimit überschritten",
                    _ => "nicht verfügbar"
                };
                lines.Add($"{installation.UserDataDirectory}: {status}.");
                if (result.State is KodiSourcesAnalysisState.Available or KodiSourcesAnalysisState.Partial)
                {
                    foreach (var category in result.Categories)
                    {
                        var name = category.Category switch { "video" => "Video", "music" => "Musik", "pictures" => "Bilder", "programs" => "Programme", "files" => "Dateien", _ => null };
                        if (name is not null) lines.Add($"  {name}: {category.Count}");
                    }
                }
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n", lines));
            ScanStatus = "Quellenstruktur abgeschlossen; Einzelstatus beachten.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Quellenstruktur abgebrochen; keine Ergebnisse übernommen."; }
        catch (Exception)
        { ScanStatus = "Quellenstruktur fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private async Task AnalyzeConfigurationAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "XML-Syntaxprüfung läuft …";
        try
        {
            var lines = new List<string> { "XML-Syntaxprüfung; Kodi-Inhalt und Bedeutung werden nicht geprüft." };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                if (installation.UserDataDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Benutzerprofil nicht nachgewiesen; XML-Prüfung nicht verfügbar."); continue; }
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(installation.UserDataDirectory)))
                { lines.Add($"{InstallationLabel(installation)}: Gleiches Benutzerprofil bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var results = await _configurationAnalyzer.AnalyzeAsync(installation.UserDataDirectory, cancellation.Token);
                lines.Add(installation.UserDataDirectory + "\n" + FormatXmlObservations(results));
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n\n", lines));
            ScanStatus = "XML-Syntaxprüfung abgeschlossen; Einzelstatus beachten.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "XML-Syntaxprüfung abgebrochen; keine Ergebnisse übernommen."; }
        catch (Exception)
        { ScanStatus = "XML-Syntaxprüfung fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private async Task AnalyzeProfilesAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Profilanalyse läuft …";
        try
        {
            var lines = new List<string>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                if (installation.UserDataDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Benutzerprofil nicht nachgewiesen; Profilanalyse nicht verfügbar."); continue; }
                if (installation.Kind == KodiInstallationKind.SubProfile)
                { lines.Add($"{InstallationLabel(installation)}: Profilübersicht nur für ein erkanntes Haupt-Benutzerdatenverzeichnis verfügbar."); continue; }
                if (!seenPaths.Add(Path.TrimEndingDirectorySeparator(installation.UserDataDirectory)))
                { lines.Add($"{InstallationLabel(installation)}: Gleiches Benutzerprofil bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var result = await _profileAnalyzer.AnalyzeAsync(installation.UserDataDirectory, cancellation.Token);
                var names = string.Join("\n", result.Profiles.Select(x => $"  {x.Id}: {x.Name}"));
                var state = result.State switch { KodiProfileAnalysisState.Available => "verfügbar", KodiProfileAnalysisState.Partial => "teilweise", KodiProfileAnalysisState.Invalid => "ungültig", _ => "nicht verfügbar" };
                lines.Add($"Profile für {installation.UserDataDirectory}: {state}\n{result.Message}" +
                    (names.Length == 0 ? "" : "\n" + names));
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n\n", lines));
            ScanStatus = "Profilanalyse abgeschlossen; nicht verfügbare und teilweise Ergebnisse sind gekennzeichnet.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Profilanalyse abgebrochen; keine Profile übernommen."; }
        catch (Exception)
        { ScanStatus = "Profilanalyse fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private async Task AnalyzeSizesAsync()
    {
        if (IsScanning || _installations.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        IsScanning = true;
        ScanResults = _scanBaseResults;
        ScanStatus = "Größenanalyse läuft …";
        try
        {
            var lines = new List<string> { "Logische Dateigrößen; Kategorien können sich überschneiden." };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var installation in _installations)
            {
                if (installation.UserDataDirectory is null)
                { lines.Add($"{InstallationLabel(installation)}: Benutzerprofil nicht nachgewiesen; Größenanalyse nicht verfügbar."); continue; }
                var sizeKey = $"{Path.TrimEndingDirectorySeparator(installation.UserDataDirectory)}\0{TrimOptional(installation.AddonsDirectory)}\0{TrimOptional(installation.ThumbnailsDirectory)}";
                if (!seenPaths.Add(sizeKey))
                { lines.Add($"{InstallationLabel(installation)}: Gleiche Verzeichnisse bereits einmal geprüft; Zuordnung bleibt unbestätigt."); continue; }
                var sizes = await _sizeAnalyzer.AnalyzeAsync(installation, cancellation.Token);
                lines.Add($"{installation.UserDataDirectory}\n{FormatSize("Benutzerdaten", sizes.UserData)}\n{FormatSize("Add-ons", sizes.Addons)}\n{FormatSize("Thumbnails", sizes.Thumbnails)}");
            }
            cancellation.Token.ThrowIfCancellationRequested();
            ScanResults = ComposeWithBase(string.Join("\n\n", lines));
            ScanStatus = "Größenanalyse abgeschlossen; Teilresultate sind gekennzeichnet.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { ScanStatus = "Größenanalyse abgebrochen; keine Größen übernommen."; }
        catch (Exception)
        { ScanStatus = "Größenanalyse fehlgeschlagen."; }
        finally { _scanCancellation = null; IsScanning = false; }
    }

    private static string FormatSize(string label, DirectorySizeResult result)
    {
        var state = result.State switch { DirectorySizeState.Complete => "vollständig", DirectorySizeState.Partial => "teilweise", _ => "nicht verfügbar" };
        var size = result.Bytes is long bytes ? $"{bytes:N0} Bytes" : "nicht ermittelt";
        var notes = result.Notices.Count > 0 ? " – " + string.Join(" ", result.Notices) : "";
        return $"{label}: {size} ({state}; {result.FilesCounted} Dateien; {result.SkippedEntries} ausgelassen){notes}";
    }

    private static string InstallationLabel(KodiInstallation installation) =>
        installation.UserDataDirectory ?? installation.InstallationDirectory ?? "Unbekannter Eintrag";

    private static string? TrimOptional(string? path) => path is null ? null : Path.TrimEndingDirectorySeparator(path);

    private static string FormatXmlObservations(IReadOnlyList<KodiXmlSyntaxResult> results)
    {
        var observations = new List<XmlObservation>();
        var seen = new HashSet<LocalXmlFile>();
        var omitted = results.Count > 6;
        foreach (var result in results.Take(6))
        {
            var file = result?.FileName switch
            {
                "guisettings.xml" => LocalXmlFile.GuiSettings,
                "advancedsettings.xml" => LocalXmlFile.AdvancedSettings,
                "sources.xml" => LocalXmlFile.Sources,
                "profiles.xml" => LocalXmlFile.Profiles,
                "passwords.xml" => LocalXmlFile.Passwords,
                "favourites.xml" => LocalXmlFile.Favourites,
                _ => (LocalXmlFile?)null
            };
            if (file is null || !seen.Add(file.Value)) { omitted = true; continue; }
            var state = result!.State switch
            {
                KodiXmlSyntaxState.Valid => XmlSyntaxObservation.Valid,
                KodiXmlSyntaxState.Invalid => XmlSyntaxObservation.Invalid,
                KodiXmlSyntaxState.Missing => XmlSyntaxObservation.Missing,
                KodiXmlSyntaxState.Unavailable => XmlSyntaxObservation.Unavailable,
                KodiXmlSyntaxState.TooLarge => XmlSyntaxObservation.TooLarge,
                _ => XmlSyntaxObservation.NotChecked
            };
            observations.Add(new(file.Value, state));
        }
        var assessment = LocalObservationRules.AssessXml(observations);
        var lines = assessment.Files.Select(item =>
        {
            var name = item.File switch
            {
                LocalXmlFile.GuiSettings => "guisettings.xml",
                LocalXmlFile.AdvancedSettings => "advancedsettings.xml",
                LocalXmlFile.Sources => "sources.xml",
                LocalXmlFile.Profiles => "profiles.xml",
                LocalXmlFile.Passwords => "passwords.xml",
                _ => "favourites.xml"
            };
            var state = item.State switch
            {
                XmlSyntaxObservation.Valid => "Syntax gültig",
                XmlSyntaxObservation.Invalid => "XML ungültig oder DTD verboten",
                XmlSyntaxObservation.Missing => "nicht vorhanden",
                XmlSyntaxObservation.Unavailable => "nicht verfügbar",
                XmlSyntaxObservation.TooLarge => "Größenlimit überschritten",
                _ => "nicht geprüft"
            };
            return $"{name}: {state}.";
        }).ToList();
        if (omitted) lines.Add("Einige XML-Ergebnisse konnten nicht eindeutig zugeordnet werden.");
        lines.Add("Nur XML-Syntax; keine Bewertung von Kodi-Inhalt oder Gesamtsystem.");
        return string.Join("\n", lines);
    }

    private static string FormatInstallation(KodiInstallation installation)
    {
        var process = installation.ProcessStatus switch
        {
            KodiProcessStatus.Running => "Programmprozess gefunden",
            KodiProcessStatus.NotRunning => "Kein Prozess dieser Programmdatei gefunden",
            _ => "Nicht ermittelbar"
        };
        var free = installation.FreeSpaceBytes is long bytes && bytes >= 0
            ? $"{bytes / (1024d * 1024 * 1024):N2} GiB" : "nicht ermittelbar";
        var space = LocalObservationRules.AssessStorage(installation.FreeSpaceBytes is long freeBytes && freeBytes >= 0
            ? new(LocalObservationCoverage.Complete, freeBytes) : new(LocalObservationCoverage.Unavailable, null));
        var spaceNote = space.Finding switch
        {
            StorageFinding.UnderOneGiB => "unter 1 GiB verfügbar",
            StorageFinding.UnderFiveGiB => "mindestens 1 GiB und unter 5 GiB verfügbar",
            StorageFinding.NoThresholdCrossed => "mindestens 5 GiB verfügbar",
            _ => "nicht ausgewertet"
        };
        var modified = installation.ConfigurationModifiedUtc.Count == 0
            ? "keine Änderungsdaten ermittelt"
            : string.Join(", ", installation.ConfigurationModifiedUtc.Select(pair => $"{pair.Key}: {pair.Value.ToLocalTime():g}"));
        var kind = installation.Kind == KodiInstallationKind.SubProfile ? "Unterprofil" : installation.Kind.ToString();
        return $"{kind} | Version: {installation.Version ?? "unbekannt"}\n" +
            $"Erkennung: {installation.VerificationNote}\n" +
            $"Programm: {installation.InstallationDirectory ?? "nicht nachgewiesen"}\n" +
            $"Benutzerdaten: {installation.UserDataDirectory ?? "nicht nachgewiesen"}\n" +
            $"Add-ons: {installation.AddonsDirectory ?? "nicht nachgewiesen"}\n" +
            $"Datenbanken: {installation.DatabaseDirectory ?? "nicht nachgewiesen"}\n" +
            $"Thumbnails: {installation.ThumbnailsDirectory ?? "nicht nachgewiesen"}\n" +
            $"Logs: {(installation.LogFiles.Count == 0 ? "nicht nachgewiesen" : string.Join(", ", installation.LogFiles))}\n" +
            $"Prozess: {process}. Das verwendete Benutzerprofil ist dadurch nicht nachgewiesen.\n" +
            $"Freier Speicher des Laufwerks: {free}\nSpeicherbeobachtung (Schwellen 1 und 5 GiB): {spaceNote}; Momentaufnahme, kein Gesundheitsurteil.\nKonfigurationsdateien, letzte Änderung (lokale Zeit): {modified}";
    }
    private async Task CreateBackupAsync()
    {
        if (IsScanning || IsBackupBusy) return;
        var source = _installations.FirstOrDefault(x => x.UserDataDirectory is not null)?.UserDataDirectory;
        if (source is null)
        {
            BackupStatus = "Keine Installation mit Benutzerdatenordner geprüft.";
            BackupDetails = "Bitte im Local Kodi Explorer eine Installation prüfen und erneut versuchen.";
            return;
        }
        var target = PickSaveFile("Zielsicherung wählen", "userdata-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
        if (target is null) return;
        using var cancellation = new CancellationTokenSource();
        _backupCancellation = cancellation;
        IsBackupBusy = true;
        BackupStatus = "Sicherung läuft …";
        BackupDetails = "Vorprüfung auf laufendes Kodi und gesperrte Dateien; danach werden alle Dateien außer Cache und Thumbnails gesichert.";
        try
        {
            var operation = await _backupService.CreateAsync(source, target, cancellation.Token);
            BackupStatus = operation.Status switch
            {
                UserDataBackupOperationStatus.Completed => $"Sicherung abgeschlossen: {operation.Backup!.FileCount} Dateien, {operation.Backup.TotalBytes:N0} Bytes.",
                UserDataBackupOperationStatus.RefusedKodiRunning => "Sicherung verweigert: Kodi läuft.",
                UserDataBackupOperationStatus.RefusedSourceBusy => "Sicherung verweigert: Eine Datei ist gesperrt.",
                _ => "Sicherung verweigert: Quelle nicht verfügbar."
            };
            BackupDetails = operation.Status switch
            {
                UserDataBackupOperationStatus.Completed =>
                    $"Archiv: {target}\nAusgelassene Verweise: {operation.Backup!.SkippedEntries}.\nDie SHA-256-Werte belegen Unversehrtheit, nicht Echtheit. Die Vorprüfung war eine Momentaufnahme.",
                UserDataBackupOperationStatus.RefusedKodiRunning => "Kodi bitte schließen und erneut starten. Es wurde kein Ziel angelegt.",
                UserDataBackupOperationStatus.RefusedSourceBusy => "Bitte Kodi schließen und erneut versuchen. Es wurde kein Ziel angelegt.",
                _ => "Bitte Pfad und Zugriffsrechte prüfen. Es wurde kein Ziel angelegt."
            };
            if (operation.Status == UserDataBackupOperationStatus.Completed) _restorePlan = null;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            BackupStatus = "Sicherung abgebrochen.";
            BackupDetails = "Es wurde kein Ziel veröffentlicht; temporäre Dateien wurden entfernt.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            BackupStatus = "Sicherung fehlgeschlagen.";
            BackupDetails = "Bitte Zielpfad, freien Speicher und Zugriffsrechte prüfen; ein festes Ereignis steht im Journal.";
        }
        catch (Exception)
        {
            BackupStatus = "Sicherung unerwartet fehlgeschlagen.";
            BackupDetails = "Es wurde kein Ziel veröffentlicht. Bitte erneut versuchen.";
        }
        finally { _backupCancellation = null; IsBackupBusy = false; }
    }

    private async Task VerifyBackupAsync()
    {
        if (IsScanning || IsBackupBusy) return;
        var archive = PickOpenFile("Sicherungsarchiv prüfen", "ZIP-Archiv (*.zip)|*.zip");
        if (archive is null) return;
        using var cancellation = new CancellationTokenSource();
        _backupCancellation = cancellation;
        IsBackupBusy = true;
        BackupStatus = "Archivprüfung läuft …";
        BackupDetails = "Geprüft werden Manifest, Pfade, Längen, SHA-256 und Grenzen; es wird nichts entpackt oder geschrieben.";
        try
        {
            using var stream = new FileStream(archive, FileMode.Open, FileAccess.Read, FileShare.Read);
            var verification = await _backupVerifier.VerifyAsync(stream, cancellation.Token);
            BackupStatus = verification.State switch
            {
                UserDataBackupVerificationState.Verified => $"Archivprüfung bestanden: {verification.FilesVerified} Dateien.",
                UserDataBackupVerificationState.Invalid => "Archivprüfung fehlgeschlagen: Format ungültig oder Inhalt weicht ab.",
                UserDataBackupVerificationState.LimitExceeded => "Archivprüfung abgebrochen: Anzahl- oder Größenlimit überschritten.",
                _ => "Archivprüfung nicht möglich: Datei nicht lesbar."
            };
            BackupDetails = $"Archiv: {archive}\nEin bestandener Hashvergleich belegt Unversehrtheit, nicht Echtheit des Archivs.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { BackupStatus = "Archivprüfung abgebrochen."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            BackupStatus = "Archivprüfung fehlgeschlagen: Datei nicht lesbar.";
            BackupDetails = "Bitte Pfad und Zugriffsrechte prüfen.";
        }
        finally { _backupCancellation = null; IsBackupBusy = false; }
    }

    private async Task PreviewRestoreAsync()
    {
        if (IsScanning || IsBackupBusy) return;
        var archive = PickOpenFile("Sicherungsarchiv für die Wiederherstellung wählen", "ZIP-Archiv (*.zip)|*.zip");
        if (archive is null) return;
        var destination = PickFolder("Zielordner für die Wiederherstellung wählen");
        if (destination is null) return;
        IsBackupBusy = true;
        BackupStatus = "Trockenlauf läuft …";
        BackupDetails = "Das gesamte Archiv wird geprüft; es wird nichts geschrieben.";
        try
        {
            using var stream = new FileStream(archive, FileMode.Open, FileAccess.Read, FileShare.Read);
            var inspection = await _restoreService.InspectAsync(stream, destination);
            if (inspection.Status != UserDataRestoreInspectionStatus.Ready || inspection.Plan is not { } plan)
            {
                _restorePlan = null;
                _restoreArchive = null;
                _restoreDestination = null;
                BackupStatus = inspection.Status == UserDataRestoreInspectionStatus.RefusedIntegrity
                    ? "Trockenlauf verweigert: Archiv ungültig oder Grenze überschritten."
                    : "Trockenlauf verweigert: Zielordner nicht geeignet.";
                BackupDetails = "Es wurde nichts geschrieben.";
                return;
            }
            _restorePlan = plan;
            _restoreArchive = archive;
            _restoreDestination = destination;
            BackupStatus = $"Trockenlauf: {plan.EntryCount} Einträge, {plan.TotalBytes:N0} Bytes; neu {plan.NewFiles}, identisch {plan.IdenticalFiles}, Konflikte {plan.ConflictingFiles}.";
            var lines = new List<string> { $"Archiv: {archive}", $"Ziel: {destination}", "Es wurde nichts geschrieben." };
            if (plan.ConflictingFiles > 0)
            {
                lines.Add("Konflikte (relative Archivnamen, höchstens 20 angezeigt):");
                lines.AddRange(plan.Conflicts.Take(20).Select(path => "  " + path));
                if (plan.ConflictsTruncated) lines.Add($"  … und {plan.ConflictingFiles - plan.Conflicts.Count} weitere.");
                lines.Add("Die Wiederherstellung verlangt eine ausdrückliche Bestätigung dieser Konflikte.");
            }
            BackupDetails = string.Join("\n", lines);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _restorePlan = null;
            _restoreArchive = null;
            _restoreDestination = null;
            BackupStatus = "Trockenlauf fehlgeschlagen.";
            BackupDetails = "Archiv oder Zielordner nicht lesbar; bitte Pfade und Rechte prüfen.";
        }
        finally { IsBackupBusy = false; CommandManager.InvalidateRequerySuggested(); }
    }

    private async Task RestoreBackupAsync()
    {
        if (IsScanning || IsBackupBusy || _restorePlan is not { } plan ||
            _restoreArchive is null || _restoreDestination is null) return;
        var writeCount = plan.NewFiles + plan.ConflictingFiles;
        var text = plan.ConflictingFiles > 0
            ? $"{writeCount} Datei(en) werden wiederhergestellt, davon {plan.ConflictingFiles} Konflikt(e) überschrieben:\n\n" +
              string.Join("\n", plan.Conflicts.Take(20)) +
              (plan.ConflictsTruncated ? "\n… (Liste begrenzt)" : "") +
              "\n\nNur bestätigen, wenn die Liste geprüft wurde. Kodi muss geschlossen sein."
            : $"{writeCount} neue Datei(en) werden wiederhergestellt. Kodi muss geschlossen sein.";
        if (!Confirm("Wiederherstellung bestätigen", text, plan.ConflictingFiles > 0))
        {
            BackupStatus = "Wiederherstellung nicht bestätigt.";
            BackupDetails = "Es wurde nichts geschrieben.";
            return;
        }
        using var cancellation = new CancellationTokenSource();
        _backupCancellation = cancellation;
        IsBackupBusy = true;
        BackupStatus = "Wiederherstellung läuft …";
        BackupDetails = "Die Integrität wurde geprüft; jede Datei wird atomar veröffentlicht.";
        try
        {
            using var stream = new FileStream(_restoreArchive, FileMode.Open, FileAccess.Read, FileShare.Read);
            var result = await _restoreService.RestoreAsync(stream, _restoreDestination,
                new(plan.ConflictingFiles, true), cancellation.Token);
            BackupStatus = result.Status switch
            {
                UserDataRestoreStatus.Completed => $"Wiederherstellung abgeschlossen: {result.FilesWritten} Datei(en), {result.BytesWritten:N0} Bytes.",
                UserDataRestoreStatus.RefusedConflicts => "Wiederherstellung verweigert: Konflikte nicht vollständig bestätigt.",
                UserDataRestoreStatus.RefusedIntegrity => "Wiederherstellung verweigert: Archiv ungültig oder Grenze überschritten.",
                UserDataRestoreStatus.RefusedKodiRunning => "Wiederherstellung verweigert: Kodi läuft.",
                UserDataRestoreStatus.RefusedDestination => "Wiederherstellung verweigert: Ziel nicht geeignet oder gesperrt.",
                _ => "Wiederherstellung fehlgeschlagen."
            };
            BackupDetails = result.Status == UserDataRestoreStatus.Completed
                ? $"Übersprungene identische Dateien: {result.FilesSkipped}; Konflikte: {result.ConflictsObserved}. Ein Abbruch hinterlässt kein halb geschriebenes Ziel."
                : "Es wurde keine vollständige Wiederherstellung gemeldet; ein festes Ereignis steht im Journal.";
            if (result.Status == UserDataRestoreStatus.Completed) _restorePlan = null;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            BackupStatus = "Wiederherstellung abgebrochen.";
            BackupDetails = "Bereits veröffentlichte Dateien sind vollständig; temporäre Dateien wurden entfernt.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            BackupStatus = "Wiederherstellung fehlgeschlagen.";
            BackupDetails = "Bitte Zielpfad, freien Speicher und Zugriffsrechte prüfen; ein festes Ereignis steht im Journal.";
        }
        finally { _backupCancellation = null; IsBackupBusy = false; CommandManager.InvalidateRequerySuggested(); }
    }

    public void CancelBackup()
    {
        if (_backupCancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        BackupStatus = "Abbruch angefordert …";
        CommandManager.InvalidateRequerySuggested();
    }

    private static string? PickOpenFile(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter, CheckFileExists = true };
        return ShowDialog(dialog) ? dialog.FileName : null;
    }

    private static string? PickSaveFile(string title, string fileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = "ZIP-Archiv (*.zip)|*.zip",
            DefaultExt = ".zip",
            AddExtension = true,
            FileName = fileName,
            OverwritePrompt = true
        };
        return ShowDialog(dialog) ? dialog.FileName : null;
    }

    private static string? PickFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return ShowDialog(dialog) ? dialog.FolderName : null;
    }

    private static bool ShowDialog(CommonDialog dialog)
    {
        var owner = System.Windows.Application.Current?.MainWindow;
        return owner is null || !owner.IsLoaded ? dialog.ShowDialog() == true : dialog.ShowDialog(owner) == true;
    }

    private static bool Confirm(string title, string text, bool warning)
    {
        var owner = System.Windows.Application.Current?.MainWindow;
        var image = warning ? System.Windows.MessageBoxImage.Warning : System.Windows.MessageBoxImage.Question;
        var result = owner is null
            ? System.Windows.MessageBox.Show(text, title, System.Windows.MessageBoxButton.YesNo, image)
            : System.Windows.MessageBox.Show(owner, text, title, System.Windows.MessageBoxButton.YesNo, image);
        return result == System.Windows.MessageBoxResult.Yes;
    }

    public void CancelScan()
    {
        if (_scanCancellation is not { IsCancellationRequested: false } cancellation) return;
        cancellation.Cancel();
        ScanStatus = "Abbruch angefordert …";
        CommandManager.InvalidateRequerySuggested();
    }

    private void ResetScanState()
    {
        _installations = Array.Empty<KodiInstallation>();
        _scanBaseResults = "";
        CommandManager.InvalidateRequerySuggested();
    }

    private void SetPage(string page)
    {
        _page = page;
        foreach (var name in new[] { nameof(IsExplorer), nameof(IsNetwork), nameof(IsBackup), nameof(IsDashboard), nameof(IsFireTv), nameof(IsVega), nameof(IsAbout), nameof(PageTitle), nameof(PageSubtitle), nameof(SectionTitle), nameof(SectionText), nameof(DetailTitle), nameof(DetailText) }) OnPropertyChanged(name);
        if (page == "dashboard") RefreshDashboard();
    }

    /// <summary>
    /// Öffnet eine der fest hinterlegten Projektadressen. Der Status nennt nur Host und Ergebnis,
    /// nie die vollständige Adresse oder eine Laufzeitmeldung des Browsers.
    /// </summary>
    private void OpenLink(string address)
    {
        ProductLinks.TryOpen(address, out var message);
        LinkStatus = message;
    }

    /// <summary>Angezeigte Version aus der Assembly; eine Quelle ist `Directory.Build.props`.</summary>
    public static string ProductVersion { get; } =
        typeof(ShellViewModel).Assembly.GetName().Version is { } version
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "unbekannt";

    /// <summary>
    /// Füllt die Übersicht ausschließlich mit bereits erreichten Statusfeldern. Es wird nichts
    /// geprüft, verbunden, gesucht oder geschrieben; jeder Eintrag öffnet nur seine Seite.
    /// </summary>
    private void RefreshDashboard()
    {
        var events = _diagnosticLog.Snapshot();
        var entries = new (string Title, string Status, string Hint, ICommand Open)[]
        {
            ("Lokaler Bestand",
                _installations.Count == 0 ? ScanStatus : $"{_installations.Count} Kodi-Installation(en) erkannt.",
                "Bekannte Standardorte rein lesend prüfen und Größen, Profile, Quellen, Add-ons sowie Protokolle auswerten.",
                ShowExplorerCommand),
            ("Kodi-Verbindung", Network.SessionStatus,
                "Adresse und Anmeldung prüfen, Sitzung ausdrücklich aufbauen, Ping senden und Lautstärke steuern.",
                ShowNetworkCommand),
            ("Fire TV (ADB)", FireTv.ToolStatus,
                FireTv.Devices.Count == 0
                    ? "adb.exe suchen, Geräteliste lesen, Kodi installieren oder Benutzerdaten sichern – auch über WLAN."
                    : $"{FireTv.Devices.Count} Gerät(e) in der Geräteliste.",
                ShowFireTvCommand),
            ("Vega OS (Diagnose)", Vega.Status,
                "Eine eingegebene Adresse einmal prüfen und Fire OS von einem Vega-Verdacht trennen; Steuerung bleibt gesperrt.",
                ShowVegaCommand),
            ("Sicherung & Wiederherstellung", BackupStatus,
                "Benutzerdaten als ZIP sichern, prüfen und mit Trockenlauf wiederherstellen.",
                ShowBackupCommand),
            ("Diagnosejournal",
                events.Count == 0 ? "Noch keine Ereignisse aufgezeichnet." : $"{events.Count} Ereignis(se) aufgezeichnet.",
                "Feste Codes mit Zeit und Schweregrad; keine Adressen, Seriennummern oder Zugangsdaten.",
                ShowAboutCommand),
            ("Über das Programm", "Version " + ProductVersion,
                "Inoffizielles Werkzeug für Kodi: Herkunft, Datenschutz und Betriebsregeln.",
                ShowAboutCommand)
        };
        _dashboard.Clear();
        foreach (var entry in entries)
            _dashboard.Add(new DashboardItem(entry.Title, entry.Status, entry.Hint, entry.Open));
    }

    /// <summary>
    /// Öffnet den Explorer und prüft beim ersten Aufruf die bekannten Standardorte rein lesend,
    /// damit die Analyseaktionen sofort nutzbar sind, ohne dass zuerst manuell geprüft werden muss.
    /// </summary>
    private void ShowExplorer()
    {
        SetPage("explorer");
        TryAutoScanKnownLocations();
    }

    /// <summary>
    /// Führt höchstens einmal je Sitzung und nur solange noch keine Installation oder Auswahl
    /// vorliegt automatisch die Prüfung der bekannten Standardorte aus. Rein lesend, ohne Laufwerkssuche.
    /// </summary>
    private void TryAutoScanKnownLocations()
    {
        if (_autoScanDone || IsScanning || _installations.Count > 0 || _selectedFolders.Count > 0) return;
        _autoScanDone = true;
        _ = ScanAsync();
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class Command(Action action, Func<bool>? canExecute = null) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) => action();
    }
}




