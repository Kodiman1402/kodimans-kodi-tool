using System.Globalization;

namespace Kodimans.Core.Addons;

/// <summary>Numeric minimum-version comparison only; never asserts activation or compatibility.</summary>
public enum AddonMinimumVersionState { AtLeastMinimum, BelowMinimum, Unknown }

/// <summary>
/// Conservative subset of Kodi Omega's CAddonVersion comparison. Only dot-separated,
/// non-negative decimal components are compared; qualifiers, epochs and revisions remain unknown.
/// In particular 1.0 is older than 1.0.0, unlike common padded semantic-version comparisons.
/// Source: https://github.com/xbmc/xbmc/blob/Omega/xbmc/addons/AddonVersion.h
/// </summary>
public static class AddonMinimumVersion
{
    private const int MaxLength = 128;
    private const int MaxParts = 16;
    private const int MaxDigits = 9;

    public static AddonMinimumVersionState Compare(string? available, string? minimum)
    {
        if (!TryParse(available, out var current) || !TryParse(minimum, out var required))
            return AddonMinimumVersionState.Unknown;

        for (var i = 0; i < Math.Min(current.Length, required.Length); i++)
        {
            if (current[i] < required[i]) return AddonMinimumVersionState.BelowMinimum;
            if (current[i] > required[i]) return AddonMinimumVersionState.AtLeastMinimum;
        }
        return current.Length < required.Length
            ? AddonMinimumVersionState.BelowMinimum
            : AddonMinimumVersionState.AtLeastMinimum;
    }

    private static bool TryParse(string? value, out int[] parts)
    {
        parts = [];
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength) return false;
        var strings = value.Split('.');
        if (strings.Length > MaxParts) return false;
        var values = new int[strings.Length];
        for (var i = 0; i < strings.Length; i++)
        {
            var part = strings[i];
            if (part.Length is < 1 or > MaxDigits ||
                part.Any(c => c is < '0' or > '9') ||
                !int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out values[i]))
                return false;
        }
        parts = values;
        return true;
    }
}
