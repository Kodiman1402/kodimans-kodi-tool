using System.Globalization;
using System.Text.RegularExpressions;

namespace Kodimans.Core.FireTv;

/// <summary>Validated network address of an ADB-over-TCP device (Android 11+ pairing uses a random port).</summary>
public sealed record AdbWirelessTarget(string Host, int Port)
{
    public const int DefaultPort = 5555;

    public string Endpoint => string.Create(CultureInfo.InvariantCulture, $"{Host}:{Port}");

    public static bool TryCreate(string? host, int port, out AdbWirelessTarget? target)
    {
        target = null;
        if (string.IsNullOrWhiteSpace(host)) return false;
        var value = host.Trim();
        if (value.Length is < 1 or > 253) return false;
        if (value[0] is '-' or '.' or ':') return false;
        foreach (var character in value)
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('.' or '-' or ':' or '[' or ']'))
                return false;
        if (value.Contains("..", StringComparison.Ordinal)) return false;
        if (value.Count(x => x == '[') > 1 || value.Count(x => x == ']') > 1) return false;
        if (value.Contains('[') != value.Contains(']')) return false;
        if (port is < 1 or > 65535) return false;
        target = new(value, port);
        return true;
    }

    public override string ToString() => Endpoint;
}

/// <summary>
/// Builds fixed argument lists for <c>adb</c>. Every value is validated before it becomes an
/// argument, values are never concatenated into a command string and no shell is used. Invalid
/// input throws instead of being passed on.
/// </summary>
public static partial class AdbCommands
{
    public const string KodiPackageName = "org.xbmc.kodi";
    public const int MaximumSerialLength = 128;
    public const int MaximumRemotePathLength = 2048;

    private static readonly Regex SerialPattern = new("^[A-Za-z0-9][A-Za-z0-9._:-]{0,127}$", RegexOptions.CultureInvariant);
    private static readonly Regex PairingCodePattern = new("^[0-9]{6}$", RegexOptions.CultureInvariant);
    private static readonly Regex PackagePattern = new("^[A-Za-z][A-Za-z0-9_]*(\\.[A-Za-z][A-Za-z0-9_]*)*$", RegexOptions.CultureInvariant);

    public static bool IsValidSerial(string? serial) =>
        !string.IsNullOrEmpty(serial) && serial.Length <= MaximumSerialLength && SerialPattern.IsMatch(serial);

    public static bool IsValidPairingCode(string? code) => code is not null && PairingCodePattern.IsMatch(code);

    public static bool IsValidPackageName(string? package) =>
        !string.IsNullOrEmpty(package) && package.Length <= 255 && PackagePattern.IsMatch(package);

    public static bool IsValidRemotePath(string? path) =>
        path is not null && path.Length is > 0 and <= MaximumRemotePathLength && path[0] == '/' &&
        !path.Contains('\r') && !path.Contains('\n') && !path.Contains('\0') &&
        !path.Split('/').Any(segment => segment == "..");

    public static IReadOnlyList<string> Devices() => Array.AsReadOnly(new[] { "devices", "-l" });

    public static IReadOnlyList<string> Version() => Array.AsReadOnly(new[] { "version" });

    public static IReadOnlyList<string> GetProperties(string serial) =>
        Array.AsReadOnly(new[] { "-s", RequireSerial(serial), "shell", "getprop" });

    public static IReadOnlyList<string> DirectoryExists(string serial, string remotePath) =>
        Array.AsReadOnly(new[] { "-s", RequireSerial(serial), "shell", "ls", "-d", RequireRemotePath(remotePath) });

    public static IReadOnlyList<string> PackagePath(string serial, string package) =>
        Array.AsReadOnly(new[] { "-s", RequireSerial(serial), "shell", "pm", "path", RequirePackage(package) });

    public static IReadOnlyList<string> Connect(AdbWirelessTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Array.AsReadOnly(new[] { "connect", target.Endpoint });
    }

    public static IReadOnlyList<string> Pair(AdbWirelessTarget target, string pairingCode)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!IsValidPairingCode(pairingCode)) throw new ArgumentException("Ungültiger Kopplungscode.", nameof(pairingCode));
        return Array.AsReadOnly(new[] { "pair", target.Endpoint, pairingCode });
    }

    public static IReadOnlyList<string> Disconnect(AdbWirelessTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Array.AsReadOnly(new[] { "disconnect", target.Endpoint });
    }

    /// <summary>
    /// Puts a USB-connected device into TCP mode on the given port. The device must already be
    /// authorised over the cable; only then can the wireless connection be established.
    /// </summary>
    public static IReadOnlyList<string> TcpIp(string serial, int port)
    {
        var validated = RequireSerial(serial);
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        return Array.AsReadOnly(new[] { "-s", validated, "tcpip", port.ToString(CultureInfo.InvariantCulture) });
    }

    public static string RequireSerial(string? serial) =>
        IsValidSerial(serial) ? serial! : throw new ArgumentException("Ungültige Gerätekennung.", nameof(serial));

    public static string RequireRemotePath(string? remotePath) =>
        IsValidRemotePath(remotePath) ? remotePath! : throw new ArgumentException("Ungültiger Gerätepfad.", nameof(remotePath));

    public static string RequirePackage(string? package) =>
        IsValidPackageName(package) ? package! : throw new ArgumentException("Ungültiger Paketname.", nameof(package));

    private static string RequireLocalFile(string? path, string parameterName)
    {
        var full = RequireLocalPath(path, parameterName);
        if (!File.Exists(full)) throw new FileNotFoundException("Die Datei ist nicht vorhanden.", parameterName);
        return full;
    }

    private static string RequireLocalPath(string? path, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Ungültiger Pfad.", parameterName);
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Der Pfad muss vollständig sein.", parameterName);
        if (path.Contains('\r') || path.Contains('\n') || path.Contains('\0'))
            throw new ArgumentException("Der Pfad enthält unzulässige Zeichen.", parameterName);
        return Path.GetFullPath(path);
    }
}
