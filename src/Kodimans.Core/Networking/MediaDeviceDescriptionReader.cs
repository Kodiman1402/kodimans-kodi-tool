using System.Net;
using System.Xml;
using System.Xml.Linq;

namespace Kodimans.Core.Networking;

/// <summary>
/// Liest die von einem Kandidaten gemeldete Gerätebeschreibung — ausschließlich auf ausdrückliche
/// Aktion, genau einmal, mit Zeitlimit und Größengrenze. Zulässig ist nur HTTP auf ein IP-Literal
/// mit Port; Namen, HTTPS, Zugangsdaten in der Adresse und Weiterleitungen werden abgelehnt, damit
/// die Anfrage das lokale Netz nicht verlässt. Übernommen werden nur <c>friendlyName</c>,
/// <c>modelName</c> und <c>manufacturer</c>.
/// </summary>
public sealed class MediaDeviceDescriptionReader : IDisposable
{
    public const int MaximumBytes = 64 * 1024;
    public const int MaximumTextLength = 128;
    public const int MaximumLocationLength = 2048;
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(4);

    private readonly HttpClient client;
    private bool disposed;

    /// <summary>
    /// <paramref name="handler"/> erlaubt eine Prüfung ohne Netz (etwa mit einem Testantwortgeber).
    /// Ohne Angabe wird ein Client ohne Weiterleitung, ohne Cookies und ohne Proxy verwendet.
    /// </summary>
    public MediaDeviceDescriptionReader(HttpMessageHandler? handler = null, TimeSpan? timeout = null)
    {
        var effective = handler ?? new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
        };
        var effectiveTimeout = timeout ?? DefaultTimeout;
        if (effectiveTimeout <= TimeSpan.Zero || effectiveTimeout > TimeSpan.FromSeconds(30))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        client = new HttpClient(effective, disposeHandler: true) { Timeout = effectiveTimeout };
    }

    /// <summary>Prüft eine gemeldete Adresse, bevor irgendetwas gesendet wird.</summary>
    public static bool IsAllowedLocation(string? location, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(location) || location.Length > MaximumLocationLength) return false;
        if (location.Any(char.IsControl)) return false;
        if (!Uri.TryCreate(location, UriKind.Absolute, out var parsed)) return false;
        if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)) return false;
        if (parsed.UserInfo.Length > 0) return false;
        if (!IPAddress.TryParse(parsed.Host, out _)) return false;

        // Ohne ausdrücklichen Port ergänzt Uri den Standardport (80). Gefordert ist ein
        // ausdrücklich gemeldeter Port, damit nie stillschweigend Port 80 angesprochen wird.
        if (parsed.IsDefaultPort) return false;
        if (parsed.Port is < 1 or > 65535) return false;

        uri = parsed;
        return true;
    }

    public async Task<MediaDeviceDescription> ReadAsync(string? location, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!IsAllowedLocation(location, out var uri) || uri is null)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.RefusedTarget);
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await client
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return new MediaDeviceDescription(MediaDeviceDescriptionState.NotFound);
            }

            if (response.Content.Headers.ContentLength is > MaximumBytes)
            {
                return new MediaDeviceDescription(MediaDeviceDescriptionState.TooLarge);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var buffer = new byte[MaximumBytes + 1];
            var total = 0;
            while (total < buffer.Length)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(total), cancellationToken).ConfigureAwait(false);
                if (read == 0) break;
                total += read;
            }

            if (total > MaximumBytes)
            {
                return new MediaDeviceDescription(MediaDeviceDescriptionState.TooLarge);
            }

            return Parse(buffer.AsSpan(0, total).ToArray());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.Unanswered);
        }
        catch (HttpRequestException)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.Unreadable);
        }
        catch (IOException)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.Unreadable);
        }
    }

    /// <summary>
    /// Liest nur die drei Textfelder aus dem Gerätebaum. DTDs sind verboten, der XML-Resolver ist
    /// abgeschaltet und die Dokumentgröße ist begrenzt.
    /// </summary>
    private static MediaDeviceDescription Parse(byte[] content)
    {
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                MaxCharactersInDocument = MaximumBytes,
            };
            using var stream = new MemoryStream(content, writable: false);
            using var reader = XmlReader.Create(stream, settings);
            var document = XDocument.Load(reader);
            if (document.Root is null)
            {
                return new MediaDeviceDescription(MediaDeviceDescriptionState.Unreadable);
            }

            return new MediaDeviceDescription(
                MediaDeviceDescriptionState.Loaded,
                ReadText(document.Root, "friendlyName"),
                ReadText(document.Root, "modelName"),
                ReadText(document.Root, "manufacturer"));
        }
        catch (XmlException)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.Unreadable);
        }
        catch (InvalidOperationException)
        {
            return new MediaDeviceDescription(MediaDeviceDescriptionState.Unreadable);
        }
    }

    private static string? ReadText(XElement root, string localName)
    {
        var element = root.Descendants()
            .FirstOrDefault(item => string.Equals(item.Name.LocalName, localName, StringComparison.Ordinal));
        if (element is null) return null;

        var text = element.Value.Trim();
        if (text.Length == 0) return null;
        if (text.Length > MaximumTextLength) text = text[..MaximumTextLength];
        return text.Any(char.IsControl) ? null : text;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        client.Dispose();
    }
}
