using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Kodimans.App;

namespace Kodimans.LiveRegion.Tests;

/// <summary>
/// Offline-Harness für die Live-Region. Er zeigt ein eigenes Fenster mit dem Produktionsfeld,
/// abonniert <c>LiveRegionChanged</c> über einen echten UIA-Client und prüft Ereignis und
/// Automationsnamen. Kodi-Daten, Netzwerkziele und Zugangsdaten werden nicht berührt.
/// </summary>
internal static class Program
{
    private static int _failed;

    [STAThread]
    private static int Main()
    {
        Run("Textwechsel löst LiveRegionChanged aus", TextChangeRaisesEvent);
        Run("Gleicher Text löst kein Ereignis aus", UnchangedTextRaisesNothing);
        Run("Anzeige des Fensters allein löst kein Ereignis aus", ShowingWindowRaisesNothing);
        Run("Ausgeblendetes Feld meldet nichts und nach dem Einblenden wieder", CollapsedFieldRaisesNothing);
        Run("Statusfeld ohne AutomationProperties.Name nennt den Text", PeerNameFallsBackToText);
        Run("AutomationProperties.Name hat Vorrang und bleibt sprechbar", ExplicitAutomationNameWins);
        Run("Layout verhält sich wie beim einfachen TextBlock", LayoutBehavesLikeTextBlock);
        Run("Statusfelder der Oberfläche tragen Live-Metadaten", StatusFieldsCarryLiveMetadata);

        Console.WriteLine(_failed == 0 ? "Alle Live-Region-Tests bestanden." : $"{_failed} Live-Region-Test(s) fehlgeschlagen.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            Console.WriteLine($"PASS {name}");
        }
        catch (Exception exception)
        {
            _failed++;
            Console.Error.WriteLine($"FAIL {name}: {exception.Message}");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void TextChangeRaisesEvent()
    {
        using var host = new StatusWindow("Bereit.");
        host.Show();
        host.Field.Text = "Prüfung läuft …";
        Check(host.WaitForEvent(TimeSpan.FromSeconds(2)), "Kein LiveRegionChanged nach dem Textwechsel empfangen");
        Check(PeerOf(host.Field).GetName() == "Prüfung läuft …", "Automationsname folgt dem Text nicht");
        Console.WriteLine($"     {host.Events} Ereignis(se) empfangen");
    }

    private static void UnchangedTextRaisesNothing()
    {
        using var host = new StatusWindow("Unverändert.");
        host.Show();
        host.Field.Text = "Unverändert.";
        Check(!host.WaitForEvent(TimeSpan.FromMilliseconds(400)), "Gleicher Text hat ein Ereignis ausgelöst");
    }

    private static void ShowingWindowRaisesNothing()
    {
        using var host = new StatusWindow("Vor dem Laden gesetzt.");
        host.Show();
        Check(!host.WaitForEvent(TimeSpan.FromMilliseconds(400)), "Das Anzeigen des Fensters hat ein Ereignis ausgelöst");
    }

    private static void CollapsedFieldRaisesNothing()
    {
        using var host = new StatusWindow("Sichtbar.");
        host.Show();
        host.Field.Visibility = Visibility.Collapsed;
        host.Field.Text = "Ausgeblendet.";
        Check(!host.WaitForEvent(TimeSpan.FromMilliseconds(400)), "Ein ausgeblendetes Feld hat gemeldet");
        host.Field.Visibility = Visibility.Visible;
        host.Field.Text = "Wieder sichtbar.";
        Check(host.WaitForEvent(TimeSpan.FromSeconds(2)), "Nach dem Einblenden wurde nichts gemeldet");
    }

    private static void PeerNameFallsBackToText()
    {
        using var host = new StatusWindow("Noch nicht geprüft.");
        host.Show();
        Check(PeerOf(host.Field).GetName() == "Noch nicht geprüft.", "Ohne Automationsnamen wurde der Text nicht übernommen");
    }

    private static void ExplicitAutomationNameWins()
    {
        using var host = new StatusWindow("Bereit.");
        AutomationProperties.SetName(host.Field, "Statusmeldung der Netzwerksuche");
        host.Show();
        Check(PeerOf(host.Field).GetName() == "Statusmeldung der Netzwerksuche", "Automationsname wurde nicht bevorzugt");
        host.Field.Text = "Suche läuft …";
        Check(host.WaitForEvent(TimeSpan.FromSeconds(2)), "Mit festem Automationsnamen wurde nichts gemeldet");
        Check(PeerOf(host.Field).GetName() == "Statusmeldung der Netzwerksuche", "Fester Automationsname wurde überschrieben");
    }

    /// <summary>
    /// Der Metadaten-Callback darf das Layoutverhalten des TextBlock nicht verändern: Breite und
    /// Höhe müssen sich bei gleichem Text wie beim Basistyp verhalten und mit dem Text wachsen.
    /// </summary>
    private static void LayoutBehavesLikeTextBlock()
    {
        var reference = new TextBlock { Text = "Status" };
        var live = new LiveRegionTextBlock { Text = "Status" };
        var shortReference = Measure(reference);
        var shortLive = Measure(live);
        Check(Math.Abs(shortReference.Width - shortLive.Width) < 0.01, "Kurzer Text wird unterschiedlich breit gemessen");
        Check(Math.Abs(shortReference.Height - shortLive.Height) < 0.01, "Kurzer Text wird unterschiedlich hoch gemessen");

        const string longText = "Die Suche im Netzwerk läuft noch, bitte einen Moment Geduld.";
        reference.Text = longText;
        live.Text = longText;
        var longReference = Measure(reference);
        var longLive = Measure(live);
        Check(Math.Abs(longReference.Width - longLive.Width) < 0.01, "Langer Text wird unterschiedlich breit gemessen");
        Check(longLive.Width > shortLive.Width, "Das Statusfeld wächst nicht mit seinem Text");
    }

    private static Size Measure(TextBlock block)
    {
        block.InvalidateMeasure();
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return block.DesiredSize;
    }

    /// <summary>
    /// Quelltextprüfung: Live-Metadaten dürfen nur noch am ausdrücklich auslösenden Feld stehen,
    /// und jedes Statusfeld braucht <c>LiveSetting</c>.
    /// </summary>
    private static void StatusFieldsCarryLiveMetadata()
    {
        var xaml = File.ReadAllText(Path.Combine(FindSolutionRoot(), "src", "Kodimans.App", "MainWindow.xaml"));
        var fields = Regex.Matches(xaml, "<local:LiveRegionTextBlock\\b[^>]*>", RegexOptions.Singleline)
            .Select(match => match.Value)
            .ToArray();
        Check(fields.Length == 23, $"Erwartet werden 23 Statusfelder, gefunden wurden {fields.Length}");
        Check(fields.Any(field => field.Contains("Vega.Status", StringComparison.Ordinal)),
            "Der Status der Vega-Diagnose ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.ToolStatus", StringComparison.Ordinal)),
            "Der ADB-Werkzeugstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.RemoteStatus", StringComparison.Ordinal)),
            "Der Status der Fire-TV-Fernbedienung ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.WirelessStatus", StringComparison.Ordinal)),
            "Der Status der kabellosen ADB-Verbindung ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.Discovery.Status", StringComparison.Ordinal)),
            "Der Status der Gerätesuche ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("Vega.Discovery.Status", StringComparison.Ordinal)),
            "Der Status der Gerätesuche im Vega-Bereich ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.BackupStatus", StringComparison.Ordinal)),
            "Der Gerätesicherungsstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("FireTv.RestoreStatus", StringComparison.Ordinal)),
            "Der Gerätewiederherstellungsstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("Network.SessionStatus", StringComparison.Ordinal)),
            "Der Sitzungsstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("Network.LiveControlStatus", StringComparison.Ordinal)),
            "Der Steuerungsstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("BackupStatus", StringComparison.Ordinal)),
            "Der Sicherungsstatus ist kein Live-Feld");
        Check(fields.Any(field => field.Contains("{Binding LinkStatus}", StringComparison.Ordinal)),
            "Der Status der Links auf der Über-Seite ist kein Live-Feld");
        Check(fields.Count(field => field.Contains("{Binding LinkStatus}", StringComparison.Ordinal)) == 2,
            "Der Linkstatus ist nicht auf Startseite und Über-Seite als Live-Feld eingebunden");
        Check(fields.Any(field => field.Contains("AutomationProperties.AutomationId=\"DashboardLinkStatus\"", StringComparison.Ordinal)),
            "Der Linkstatus der Startseite hat keine feste AutomationId");
        foreach (var field in fields)
        {
            Check(field.Contains("AutomationProperties.LiveSetting=\"Polite\"", StringComparison.Ordinal),
                "Statusfeld ohne LiveSetting=\"Polite\"");
            Check(field.Contains("AutomationProperties.Name=", StringComparison.Ordinal) ||
                  field.Contains("x:Name=\"ThemeStatus\"", StringComparison.Ordinal),
                "Statusfeld ohne Automationsnamen und ohne Textrückfall (ThemeStatus)");
        }

        Check(!Regex.IsMatch(xaml, "<TextBlock\\b[^>]*AutomationProperties\\.LiveSetting", RegexOptions.Singleline),
            "Ein einfaches TextBlock trägt LiveSetting; WPF löst dort kein Ereignis aus");
    }

    private static AutomationPeer PeerOf(UIElement element)
    {
        var peer = UIElementAutomationPeer.FromElement(element) ?? UIElementAutomationPeer.CreatePeerForElement(element);
        return peer ?? throw new InvalidOperationException("Das Statusfeld hat keinen Automationspeer.");
    }

    private static string FindSolutionRoot()
    {
        var candidate = new DirectoryInfo(AppContext.BaseDirectory);
        while (candidate is not null)
        {
            if (File.Exists(Path.Combine(candidate.FullName, "KodimansAllInOne.sln"))) return candidate.FullName;
            candidate = candidate.Parent;
        }

        throw new DirectoryNotFoundException("Das Projektverzeichnis mit 'KodimansAllInOne.sln' wurde nicht gefunden.");
    }

    /// <summary>Verarbeitet Nachrichten, damit Rückrufe des UIA-Clients eintreffen können.</summary>
    private static void Pump(TimeSpan duration)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = duration };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Fenster mit einem Statusfeld und einem UIA-Abonnement auf <c>LiveRegionChanged</c>.</summary>
    private sealed class StatusWindow : IDisposable
    {
        private readonly AutomationElement _root;
        private readonly AutomationEventHandler _handler;

        public StatusWindow(string initialText)
        {
            Field = new LiveRegionTextBlock { Text = initialText };
            Window = new Window
            {
                Title = "Live-Region-Test",
                Width = 360,
                Height = 140,
                Left = 0,
                Top = 0,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Content = new StackPanel { Margin = new Thickness(12), Children = { Field } },
            };
            // Der Handle entsteht vor dem Anzeigen, damit das Abonnement auch Ereignisse
            // während des Ladens erfassen kann.
            var handle = new WindowInteropHelper(Window).EnsureHandle();
            _root = AutomationElement.FromHandle(handle);
            _handler = (_, _) => Events++;
            Automation.AddAutomationEventHandler(
                AutomationElementIdentifiers.LiveRegionChangedEvent, _root, TreeScope.Subtree, _handler);
        }

        public Window Window { get; }

        public LiveRegionTextBlock Field { get; }

        public int Events { get; private set; }

        public void Show()
        {
            Window.Show();
            Pump(TimeSpan.FromMilliseconds(250));
        }

        public bool WaitForEvent(TimeSpan timeout) => PumpUntil(() => Events > 0, timeout);

        public void Dispose()
        {
            Automation.RemoveAutomationEventHandler(
                AutomationElementIdentifiers.LiveRegionChangedEvent, _root, _handler);
            Window.Close();
            Pump(TimeSpan.FromMilliseconds(100));
        }

        private static bool PumpUntil(Func<bool> condition, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition() && stopwatch.Elapsed < timeout) Pump(TimeSpan.FromMilliseconds(50));
            return condition();
        }
    }
}
