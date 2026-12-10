using System.Text;

namespace Kodimans.Core.Networking;

/// <summary>Die gelesenen Kopfzeilen einer SSDP-Antwort; alles andere wird verworfen.</summary>
public sealed record SsdpResponse(string ServiceType, string Server, string Usn, string Location);

/// <summary>
/// Liest eine SSDP-Antwort (UDP) streng: nur die Startzeile <c>HTTP/1.x</c>, höchstens 32
/// Kopfzeilen, höchstens 2048 Byte und keine Steuerzeichen. Eine Antwort ohne <c>ST</c> oder
/// <c>NT</c> gilt als unbrauchbar; ein fehlender Absenderhinweis ist kein Fehler.
/// </summary>
public static class SsdpResponseParser
{
    public const int MaximumDatagramBytes = 2048;
    public const int MaximumHeaderLines = 32;
    public const int MaximumNameLength = 64;
    public const int MaximumValueLength = 512;

    public static bool TryParse(ReadOnlySpan<byte> datagram, out SsdpResponse? response)
    {
        response = null;
        if (datagram.Length is 0 or > MaximumDatagramBytes) return false;

        var text = Encoding.ASCII.GetString(datagram);
        var lines = text.Split('\n');
        if (lines.Length < 2) return false;
        if (!lines[0].TrimEnd('\r').StartsWith("HTTP/1.", StringComparison.Ordinal)) return false;

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var headerCount = 0;
        for (var index = 1; index < lines.Length; index++)
        {
            var line = lines[index].TrimEnd('\r');
            if (line.Length == 0) break;
            if (++headerCount > MaximumHeaderLines) return false;

            var separator = line.IndexOf(':');
            if (separator <= 0) return false;

            var name = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (name.Length is 0 or > MaximumNameLength || value.Length > MaximumValueLength) return false;
            if (name.Any(char.IsControl) || value.Any(char.IsControl)) return false;

            headers[name] = value;
        }

        if (!headers.TryGetValue("ST", out var serviceType) && !headers.TryGetValue("NT", out serviceType))
        {
            return false;
        }

        response = new SsdpResponse(
            serviceType,
            headers.TryGetValue("SERVER", out var server) ? server : "",
            headers.TryGetValue("USN", out var usn) ? usn : "",
            headers.TryGetValue("LOCATION", out var location) ? location : "");
        return true;
    }
}
