using System.Globalization;
using System.Text.RegularExpressions;

namespace Kodimans.Core.FireTv;

public enum AdbVersionState { Valid, Unreadable, TooOld }

public sealed record AdbVersionInfo(AdbVersionState State, Version? Version);

/// <summary>
/// Parses the fixed first line of <c>adb version</c> ("Android Debug Bridge version 1.0.41").
/// Only the numeric ADB version is interpreted; build identifiers are ignored.
/// </summary>
public static class AdbVersionParser
{
    public static Version MinimumVersion { get; } = new(1, 0, 39);

    private static readonly Regex VersionPattern = new(@"^Android Debug Bridge version (\d+)\.(\d+)\.(\d+)$", RegexOptions.CultureInvariant);

    public static AdbVersionInfo Parse(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return new(AdbVersionState.Unreadable, null);
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim('\r', ' ', '\t');
            var match = VersionPattern.Match(line);
            if (!match.Success) continue;
            if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var major) ||
                !int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var minor) ||
                !int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var patch))
                return new(AdbVersionState.Unreadable, null);
            var version = new Version(major, minor, patch);
            return new(version >= MinimumVersion ? AdbVersionState.Valid : AdbVersionState.TooOld, version);
        }
        return new(AdbVersionState.Unreadable, null);
    }
}
