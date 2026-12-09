using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Kodimans.Core.Vega;

public enum VegaTargetError
{
    None,
    MissingHost,
    MissingPort,
    InvalidHost,
    InvalidPort
}

/// <summary>
/// A single, explicitly entered diagnosis target. Only an IPv4 literal or a plain DNS name with a
/// numeric port is accepted: no scheme, no path, no user info, no whitespace, no ranges and no
/// network sweep. The default port of both ADB over TCP and VDA is documented as 5555, but it is
/// never assumed: a missing port is an error so the caller cannot blame the tool for a wrong port.
/// </summary>
public readonly record struct VegaTarget(string Host, int Port)
{
    public const int DefaultPort = 5555;
    public const int MaximumHostLength = 253;
    public const int MaximumLabelLength = 63;

    public override string ToString() => Host + ":" + Port.ToString(CultureInfo.InvariantCulture);

    public static bool TryCreate(string? hostText, string? portText, out VegaTarget target, out VegaTargetError error)
    {
        target = default;
        var host = hostText?.Trim() ?? string.Empty;
        if (host.Length == 0)
        {
            error = VegaTargetError.MissingHost;
            return false;
        }

        if (!IsValidHost(host))
        {
            error = VegaTargetError.InvalidHost;
            return false;
        }

        var portValue = portText?.Trim() ?? string.Empty;
        if (portValue.Length == 0)
        {
            error = VegaTargetError.MissingPort;
            return false;
        }

        if (!int.TryParse(portValue, NumberStyles.None, CultureInfo.InvariantCulture, out var port) ||
            port is < 1 or > 65535)
        {
            error = VegaTargetError.InvalidPort;
            return false;
        }

        target = new VegaTarget(host, port);
        error = VegaTargetError.None;
        return true;
    }

    private static bool IsValidHost(string host)
    {
        if (host.Length > MaximumHostLength) return false;
        if (host.Any(char.IsWhiteSpace)) return false;
        if (host.IndexOfAny(['/', '\\', ':', '@', '?', '#', '%', '[', ']', '*', ',', ';']) >= 0) return false;

        var parts = host.Split('.');
        if (parts.Length == 4 && parts.All(IsIpv4Part))
            return IPAddress.TryParse(host, out var literal) && literal.AddressFamily == AddressFamily.InterNetwork;

        foreach (var part in parts)
        {
            if (part.Length is 0 or > MaximumLabelLength) return false;
            if (part[0] == '-' || part[^1] == '-') return false;
            if (!part.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')) return false;
        }

        // A numeric name without four dotted parts would be a mangled address, not a host name.
        return !parts.All(part => part.All(char.IsAsciiDigit));
    }

    private static bool IsIpv4Part(string part)
    {
        if (part.Length is 0 or > 3) return false;
        if (part.Length > 1 && part[0] == '0') return false;
        if (!part.All(char.IsAsciiDigit)) return false;
        return int.Parse(part, NumberStyles.None, CultureInfo.InvariantCulture) <= 255;
    }
}
