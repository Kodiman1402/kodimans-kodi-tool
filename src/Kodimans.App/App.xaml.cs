using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Threading;
using Kodimans.Core.Diagnostics;
using Kodimans.Infrastructure.Diagnostics;
using Kodimans.LocalAccess;

namespace Kodimans.App;

public partial class App : Application
{
    /// <summary>Wiederholte Oberflächenfehler deuten auf einen beschädigten Zustand; dann wird beendet.</summary>
    private const int UiFailuresBeforeShutdown = 5;

    private DiagnosticEventLog? diagnosticLog;
    private int uiFailureCount;
    private bool userNotified;

    /// <summary>Ablageort ausschließlich im Benutzerprofil; Kodi-Verzeichnisse bleiben unberührt.</summary>
    internal static string DefaultLogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kodimans All In One Tool", "logs");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var log = CreateDiagnosticLog();
        diagnosticLog = log;
        RegisterErrorHandlers(log);
        log.Record(DiagnosticEventCode.ApplicationStarted);
        // Construct production dependencies once at the application boundary.
        var detector = new LocalKodiDetector(new KodiInstallationDetector());
        var sizes = new LocalKodiSizeAnalyzer(new KodiDirectorySizeAnalyzer());
        var profiles = new LocalKodiProfileAnalyzer(new KodiProfileAnalyzer());
        var config = new LocalKodiConfigurationAnalyzer(new KodiConfigurationSyntaxAnalyzer());
        var addons = new LocalKodiAddonInventoryAnalyzer(new KodiAddonInventoryAnalyzer());
        var sources = new LocalKodiSourcesAnalyzer(new KodiSourcesAnalyzer());
        var logs = new LocalKodiLogAnalyzer(new KodiLogAnalyzer());
        var viewModel = new ShellViewModel(detector, sizes, profiles, config, addons, sources, logs, log);
        var window = new MainWindow(viewModel, new ThemeSettings());
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        diagnosticLog?.Record(DiagnosticEventCode.ApplicationStopped);
        base.OnExit(e);
    }

    /// <summary>
    /// Erzeugt das Diagnoseprotokoll. Ein nicht verfügbares Dateijournal verhindert
    /// den Start nicht: Die Anwendung läuft dann nur mit dem Speicherpuffer weiter.
    /// </summary>
    private static DiagnosticEventLog CreateDiagnosticLog()
    {
        IDiagnosticJournal? journal = null;
        try
        {
            journal = new RollingFileDiagnosticJournal(DefaultLogDirectory);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or SecurityException)
        {
            journal = null;
        }

        var log = new DiagnosticEventLog(journal: journal);
        if (journal is null) log.Record(DiagnosticEventCode.DiagnosticJournalFailed);
        return log;
    }

    /// <summary>Alle drei Fehlerquellen werden auf feste Codes abgebildet, nie auf Ausnahmetexte.</summary>
    private void RegisterErrorHandlers(DiagnosticEventLog log)
    {
        DispatcherUnhandledException += (_, args) => args.Handled = HandleUiFailure(log);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            log.Record(ApplicationErrorClassifier.Classify(ApplicationErrorOrigin.Task));
            args.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, _) =>
        {
            log.Record(ApplicationErrorClassifier.Classify(ApplicationErrorOrigin.BackgroundThread));
        };
    }

    private bool HandleUiFailure(DiagnosticEventLog log)
    {
        log.Record(ApplicationErrorClassifier.Classify(ApplicationErrorOrigin.UiThread));
        var recoverable = ApplicationErrorClassifier.CanContinueAfter(ApplicationErrorOrigin.UiThread)
            && Interlocked.Increment(ref uiFailureCount) <= UiFailuresBeforeShutdown;
        if (!recoverable) return false;
        NotifyUserOnce(ApplicationErrorClassifier.UserMessageFor(ApplicationErrorOrigin.UiThread));
        return true;
    }

    /// <summary>Eine einzige Meldung pro Sitzung; das Anzeigen darf den Fehlerpfad nicht erneut auslösen.</summary>
    private void NotifyUserOnce(string message)
    {
        if (userNotified) return;
        userNotified = true;
        try
        {
            MessageBox.Show(message, "Kodimans All-In-One", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.Runtime.InteropServices.ExternalException)
        {
            // Ohne Meldung bleibt der protokollierte Code die einzige Spur.
        }
    }
}
