using System.Globalization;

namespace Kodimans.Core.Addons;

/// <summary>Kodi-rule minimum-version comparison; never asserts activation or compatibility.</summary>
public enum AddonMinimumVersionState { AtLeastMinimum, BelowMinimum, Unknown }

/// <summary>
/// Port of Kodi's CAddonVersion comparison (Omega and later): an optional numeric epoch before ':',
/// dot/suffix upstream text, and an optional revision after '-'. Upstream and revision may only use
/// the Kodi characters [a-z0-9.+_@~]; comparison is the Debian-style component walk where '~' sorts
/// before everything (including the end) and digit runs compare numerically. In particular 1.0~beta
/// is older than 1.0 and 1.0 is older than 1.0.0.
/// Deviations from Kodi, all conservative: empty, over-long, non-numeric epoch, or out-of-alphabet
/// input yields <see cref="AddonMinimumVersionState.Unknown"/> instead of Kodi's silent 0.0.0 fallback
/// or dropped revision, so an uncertain ordering is never reported as a verdict.
/// Source: https://github.com/xbmc/xbmc/blob/master/xbmc/addons/AddonVersion.cpp
/// </summary>
public static class AddonMinimumVersion
{
    private const int MaxLength = 128;

    public static AddonMinimumVersionState Compare(string? available, string? minimum)
    {
        if (!TryParse(available, out var current) || !TryParse(minimum, out var required))
            return AddonMinimumVersionState.Unknown;

        if (current.Epoch != required.Epoch)
            return current.Epoch < required.Epoch
                ? AddonMinimumVersionState.BelowMinimum
                : AddonMinimumVersionState.AtLeastMinimum;

        var result = CompareComponent(current.Upstream, required.Upstream);
        if (result == 0) result = CompareComponent(current.Revision, required.Revision);
        return result < 0 ? AddonMinimumVersionState.BelowMinimum : AddonMinimumVersionState.AtLeastMinimum;
    }

    // Kodi's CAddonVersion::CompareComponent: compare non-digit runs character by character (with '~'
    // lower than every other character), then compare the following digit runs as numbers.
    private static int CompareComponent(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            while (i < a.Length && j < b.Length && !IsDigit(a[i]) && !IsDigit(b[j]))
            {
                if (a[i] != b[j])
                {
                    if (a[i] == '~') return -1;
                    if (b[j] == '~') return 1;
                    return a[i] < b[j] ? -1 : 1;
                }
                i++; j++;
            }
            if (i < a.Length && j < b.Length && (!IsDigit(a[i]) || !IsDigit(b[j])))
            {
                if (a[i] == '~') return -1;
                if (b[j] == '~') return 1;
                return IsDigit(a[i]) ? -1 : 1;
            }
            var order = CompareDigitRun(a, ref i, b, ref j);
            if (order != 0) return order;
        }
        if (i >= a.Length && j >= b.Length) return 0;
        if (i < a.Length) return a[i] == '~' ? -1 : 1;
        return b[j] == '~' ? 1 : -1;
    }

    // Exact comparison of two non-negative decimal runs (leading zeros ignored, length first),
    // avoiding the integer overflow that Kodi's strtol-based parse could reach on hostile input.
    private static int CompareDigitRun(string a, ref int i, string b, ref int j)
    {
        var startA = i;
        while (i < a.Length && IsDigit(a[i])) i++;
        var startB = j;
        while (j < b.Length && IsDigit(b[j])) j++;
        var zeroA = startA;
        while (zeroA < i && a[zeroA] == '0') zeroA++;
        var zeroB = startB;
        while (zeroB < j && b[zeroB] == '0') zeroB++;
        var lengthA = i - zeroA;
        var lengthB = j - zeroB;
        if (lengthA != lengthB) return lengthA < lengthB ? -1 : 1;
        for (var k = 0; k < lengthA; k++)
            if (a[zeroA + k] != b[zeroB + k]) return a[zeroA + k] < b[zeroB + k] ? -1 : 1;
        return 0;
    }

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    private static bool TryParse(string? value, out ParsedVersion version)
    {
        version = default;
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength) return false;
        var text = value.ToLowerInvariant();

        long epoch = 0;
        var colon = text.IndexOf(':');
        if (colon >= 0)
        {
            var epochText = text[..colon];
            if (epochText.Length == 0 ||
                !epochText.All(IsDigit) ||
                !long.TryParse(epochText, NumberStyles.None, CultureInfo.InvariantCulture, out epoch))
                return false;
            text = text[(colon + 1)..];
        }

        var revision = string.Empty;
        var dash = text.IndexOf('-');
        if (dash >= 0)
        {
            revision = text[(dash + 1)..];
            if (!IsValidText(revision)) return false;
            text = text[..dash];
        }

        if (!IsValidText(text)) return false;
        version = new ParsedVersion(epoch, text, revision);
        return true;
    }

    // Kodi's VALID_ADDON_VERSION_CHARACTERS without the stripped ':' and '-'; lowercased input only
    // needs a-z but uppercase is still accepted for parity with the source set.
    private static bool IsValidText(string value)
    {
        foreach (var c in value)
            if (!(c is >= 'a' and <= 'z' || c is >= 'A' and <= 'Z' || c is >= '0' and <= '9'
                || c is '.' or '+' or '_' or '@' or '~'))
                return false;
        return true;
    }

    private readonly record struct ParsedVersion(long Epoch, string Upstream, string Revision);
}
