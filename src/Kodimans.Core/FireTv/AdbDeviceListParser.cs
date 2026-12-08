namespace Kodimans.Core.FireTv;

public enum AdbDeviceState { Device, Unauthorized, Offline, Unknown }

/// <summary>
/// One entry of <c>adb devices -l</c>. The serial number is shown in the interface but is never
/// part of <see cref="ToString"/>, so no log or journal can pick it up accidentally.
/// </summary>
public sealed record AdbDevice(string Serial, AdbDeviceState State, string? Model, string? Product, string? DeviceName)
{
    public bool IsUsable => State == AdbDeviceState.Device;

    public string DisplayName
    {
        get
        {
            var name = Model ?? Product ?? DeviceName;
            var state = State switch
            {
                AdbDeviceState.Device => "bereit",
                AdbDeviceState.Unauthorized => "nicht autorisiert",
                AdbDeviceState.Offline => "offline",
                _ => "unbekannter Zustand"
            };
            return name is null ? $"Gerät ({state})" : $"{name} ({state})";
        }
    }

    public override string ToString() => DisplayName;
}

/// <summary>
/// Strict parser for <c>adb devices -l</c>. Unknown or malformed lines are ignored instead of being
/// interpreted; the daemon banner and blank lines are skipped. Serial numbers must use the fixed
/// character set of ADB itself and must not start with a hyphen.
/// </summary>
public static class AdbDeviceListParser
{
    public static IReadOnlyList<AdbDevice> Parse(string? output)
    {
        var devices = new List<AdbDevice>();
        if (string.IsNullOrWhiteSpace(output)) return devices.AsReadOnly();
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim('\r', ' ', '\t');
            if (line.Length == 0) continue;
            if (line.StartsWith('*')) continue;
            if (line.StartsWith("List of devices attached", StringComparison.OrdinalIgnoreCase)) continue;
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length < 2) continue;
            var serial = fields[0];
            if (!AdbCommands.IsValidSerial(serial)) continue;
            var state = ParseState(fields[1]);
            string? model = null, product = null, device = null;
            for (var index = 2; index < fields.Length; index++)
            {
                var field = fields[index];
                if (field.StartsWith("model:", StringComparison.Ordinal)) model = Sanitize(field[6..]);
                else if (field.StartsWith("product:", StringComparison.Ordinal)) product = Sanitize(field[8..]);
                else if (field.StartsWith("device:", StringComparison.Ordinal)) device = Sanitize(field[7..]);
            }
            devices.Add(new(serial, state, model, product, device));
        }
        return devices.AsReadOnly();
    }

    private static AdbDeviceState ParseState(string value) => value switch
    {
        "device" => AdbDeviceState.Device,
        "unauthorized" => AdbDeviceState.Unauthorized,
        "offline" => AdbDeviceState.Offline,
        _ => AdbDeviceState.Unknown
    };

    /// <summary>Model names are free text in the protocol; only a short, plain token is kept.</summary>
    private static string? Sanitize(string value)
    {
        if (value.Length == 0 || value.Length > 64) return null;
        foreach (var character in value)
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-' or '.' or ' '))
                return null;
        return value;
    }
}
