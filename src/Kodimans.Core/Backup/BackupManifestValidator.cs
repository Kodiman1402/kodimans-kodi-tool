using System.Text;
using System.Text.Json.Serialization;

namespace Kodimans.Core.Backup;

/// <summary>Proposed v1 metadata only; this type does not read or authenticate an archive.</summary>
public sealed record BackupManifest(int FormatVersion, IReadOnlyList<BackupManifestEntry> Entries);

/// <summary>
/// One relative archive entry. <paramref name="TimestampUtc"/> is optional so the restricted
/// addon.xml format stays unchanged; a full userdata backup always writes it.
/// </summary>
public sealed record BackupManifestEntry(
    string Path,
    long SizeBytes,
    string Sha256,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? TimestampUtc = null);

public enum ManifestValidationError
{
    None, MissingManifest, UnsupportedVersion, InvalidEntryCount, InvalidEntry,
    InvalidPath, DuplicatePath, ConflictingPath, InvalidSize, TotalSizeExceeded, InvalidChecksum,
    InvalidTimestamp
}

/// <summary>Index is zero-based; no untrusted entry contents are returned in errors.</summary>
public sealed record ManifestValidationResult(ManifestValidationError Error, int? EntryIndex = null)
{
    public bool IsValid => Error == ManifestValidationError.None;
}

/// <summary>
/// Lexical validation only. A successful result does not verify archive contents, hashes,
/// compression ratios, symlinks, extraction targets, authenticity, or filesystem races.
/// No file, archive, or network access occurs here.
/// </summary>
public static class BackupManifestValidator
{
    public const int SupportedFormatVersion = 1;
    // Aligned to M6-3: more than 50 000 entries, a file over 2 GiB, or a total over 20 GiB aborts.
    public const int MaximumEntries = 50_000;
    public const long MaximumEntryBytes = 2L * 1024 * 1024 * 1024;
    public const long MaximumTotalBytes = 20L * 1024 * 1024 * 1024;

    public static ManifestValidationResult Validate(BackupManifest? manifest)
    {
        if (manifest is null) return new(ManifestValidationError.MissingManifest);
        if (manifest.FormatVersion != SupportedFormatVersion) return new(ManifestValidationError.UnsupportedVersion);
        if (manifest.Entries is null || manifest.Entries.Count is < 1 or > MaximumEntries)
            return new(ManifestValidationError.InvalidEntryCount);

        var paths = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        for (var index = 0; index < manifest.Entries.Count; index++)
        {
            var entry = manifest.Entries[index];
            if (entry is null) return new(ManifestValidationError.InvalidEntry, index);
            if (!IsSafePath(entry.Path)) return new(ManifestValidationError.InvalidPath, index);
            if (!paths.TryAdd(entry.Path, index)) return new(ManifestValidationError.DuplicatePath, index);
            if (entry.SizeBytes is < 0 or > MaximumEntryBytes) return new(ManifestValidationError.InvalidSize, index);
            if (total > MaximumTotalBytes - entry.SizeBytes) return new(ManifestValidationError.TotalSizeExceeded, index);
            total += entry.SizeBytes;
            if (!IsSha256(entry.Sha256)) return new(ManifestValidationError.InvalidChecksum, index);
            // A timestamp is only accepted as a UTC instant; local offsets are rejected, not converted.
            if (entry.TimestampUtc is { } timestamp && timestamp.Offset != TimeSpan.Zero)
                return new(ManifestValidationError.InvalidTimestamp, index);
        }

        // A file cannot also be a parent directory of another manifest entry.
        foreach (var (path, index) in paths)
        {
            for (int slash = path.IndexOf('/'); slash >= 0; slash = path.IndexOf('/', slash + 1))
                if (paths.ContainsKey(path[..slash])) return new(ManifestValidationError.ConflictingPath, index);
        }
        return new(ManifestValidationError.None);
    }

    private static bool IsSha256(string? value)
    {
        if (value is null || value.Length != 64) return false;
        foreach (char c in value)
            if (!(c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')) return false;
        return true;
    }

    private static bool IsSafePath(string? path)
    {
        // Forward slashes only: reject, rather than reinterpret, alternative Windows separators.
        if (string.IsNullOrEmpty(path) || path.Length > 1024 || path[0] == '/' || path[^1] == '/' || path.Contains('\\')) return false;
        try { if (!path.IsNormalized(NormalizationForm.FormC)) return false; }
        catch (ArgumentException) { return false; }
        foreach (string part in path.Split('/'))
        {
            if (part.Length is < 1 or > 255 || part is "." or ".." || part[^1] is ' ' or '.') return false;
            foreach (char c in part)
                if (c < 32 || c is ':' or '<' or '>' or '"' or '|' or '?' or '*') return false;
            // Windows can treat spaces before an extension as part of a device alias.
            var stem = part.Split('.')[0].TrimEnd(' ');
            if (stem.Equals("CON", StringComparison.OrdinalIgnoreCase) || stem.Equals("PRN", StringComparison.OrdinalIgnoreCase) ||
                stem.Equals("AUX", StringComparison.OrdinalIgnoreCase) || stem.Equals("NUL", StringComparison.OrdinalIgnoreCase) ||
                stem.Equals("CONIN$", StringComparison.OrdinalIgnoreCase) || stem.Equals("CONOUT$", StringComparison.OrdinalIgnoreCase)) return false;
            if (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || stem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) &&
                (stem[3] is >= '1' and <= '9' or '¹' or '²' or '³')) return false;
        }
        return true;
    }
}
