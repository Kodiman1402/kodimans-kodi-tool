using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace Kodimans.App;

/// <summary>
/// Feste Adressen des Projekts. Geöffnet wird ausschließlich über den Standardbrowser; die
/// Anwendung selbst sendet bei einem Klick nur die Adresse an Windows und überträgt keine Daten.
/// Alle Adressen sind fest hinterlegt und werden nicht aus Eingaben gebildet.
/// </summary>
internal static class ProductLinks
{
    /// <summary>Unterstützung über Ko-fi.</summary>
    internal const string Support = "https://ko-fi.com/kodimanhimself";

    /// <summary>Projektwebseite.</summary>
    internal const string Website = "https://website.kodiman.uk/";

    /// <summary>GitHub-Seite des Projekts.</summary>
    internal const string GitHub = "https://kodiman1402.github.io/";

    /// <summary>Telegram-Kanal.</summary>
    internal const string Telegram = "https://t.me/Kodiman";

    /// <summary>
    /// Öffnet eine fest hinterlegte Adresse im Standardbrowser. Es wird nur https zugelassen,
    /// damit kein anderer Startweg über eine veränderte Adresse möglich ist. Fehler beim Start
    /// des Browsers werden als Klartextmeldung zurückgegeben statt als Ausnahme.
    /// </summary>
    internal static bool TryOpen(string address, out string message)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            message = "Die hinterlegte Adresse ist ungültig; es wurde nichts geöffnet.";
            return false;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            message = "Im Standardbrowser geöffnet: " + uri.Host + ".";
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException
            or PlatformNotSupportedException or FileNotFoundException)
        {
            message = "Der Browser konnte nicht gestartet werden; es wurde nichts geöffnet.";
            return false;
        }
    }
}
