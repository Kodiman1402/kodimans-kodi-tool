namespace Kodimans.Core.Backup;

/// <summary>Caller-supplied classification; Unknown must not be inferred from a path.</summary>
public enum RestorePreviewCategory { Unknown, Configuration, AddonConfiguration, AddonFiles, Database, Profile, Other }
public enum RestoreCollisionObservation { Unknown, NoCollisionObserved, CollisionObserved }
public enum RestoreCompatibilityObservation { Unknown, CompatibleObserved, IncompatibleObserved }
public enum RestoreIntegrityObservation { Unknown, HashesMatchObserved, HashMismatchObserved }

/// <summary>Untrusted metadata supplied by the caller, with no path or content.</summary>
public sealed record RestorePreviewItem(RestorePreviewCategory Category, long SizeBytes,
    RestoreCollisionObservation Collision);

/// <summary>Counts per supplied category; duplicate records are not detected.</summary>
public sealed record RestorePreviewCategorySummary(RestorePreviewCategory Category, int EntryCount,
    long TotalBytes, int CollisionsObserved, int NoCollisionsObserved, int CollisionsUnknown);

/// <summary>
/// An informational aggregation only. It is not bound to an archive snapshot or destination,
/// does not inspect files, authenticate contents, validate source metadata, or authorize a restore.
/// A matching hash is not proof of authenticity.
/// </summary>
public sealed record RestorePreviewSummary(int EntryCount, long TotalBytes,
    RestoreCompatibilityObservation Compatibility, RestoreIntegrityObservation Integrity,
    IReadOnlyList<RestorePreviewCategorySummary> Categories);

/// <summary>Aggregates explicitly supplied observations without I/O or restore operations.</summary>
public static class RestorePreview
{
    public const int MaximumEntries = BackupManifestValidator.MaximumEntries;
    public const long MaximumEntryBytes = BackupManifestValidator.MaximumEntryBytes;
    public const long MaximumTotalBytes = BackupManifestValidator.MaximumTotalBytes;

    public static RestorePreviewSummary Create(IReadOnlyList<RestorePreviewItem> items,
        RestoreCompatibilityObservation compatibility = RestoreCompatibilityObservation.Unknown,
        RestoreIntegrityObservation integrity = RestoreIntegrityObservation.Unknown)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count is < 1 or > MaximumEntries) throw new ArgumentOutOfRangeException(nameof(items));
        if (!Enum.IsDefined(compatibility)) throw new ArgumentOutOfRangeException(nameof(compatibility));
        if (!Enum.IsDefined(integrity)) throw new ArgumentOutOfRangeException(nameof(integrity));

        var counts = new Dictionary<RestorePreviewCategory, (int Count, long Bytes, int Conflicts, int Clear, int Unknown)>();
        long totalBytes = 0;
        foreach (var item in items)
        {
            if (item is null || !Enum.IsDefined(item.Category) || !Enum.IsDefined(item.Collision))
                throw new ArgumentException("Ungültige Vorschaumetadaten.", nameof(items));
            if (item.SizeBytes is < 0 or > MaximumEntryBytes || item.SizeBytes > MaximumTotalBytes - totalBytes)
                throw new ArgumentOutOfRangeException(nameof(items), "Größengrenze überschritten.");
            totalBytes += item.SizeBytes;
            counts.TryGetValue(item.Category, out var value);
            value.Count++;
            value.Bytes += item.SizeBytes;
            switch (item.Collision)
            {
                case RestoreCollisionObservation.CollisionObserved: value.Conflicts++; break;
                case RestoreCollisionObservation.NoCollisionObserved: value.Clear++; break;
                default: value.Unknown++; break;
            }
            counts[item.Category] = value;
        }
        var summaries = counts.OrderBy(pair => pair.Key).Select(pair => new RestorePreviewCategorySummary(
            pair.Key, pair.Value.Count, pair.Value.Bytes, pair.Value.Conflicts, pair.Value.Clear, pair.Value.Unknown)).ToArray();
        return new(items.Count, totalBytes, compatibility, integrity, Array.AsReadOnly(summaries));
    }
}
