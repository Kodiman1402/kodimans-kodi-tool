using System.IO.Compression;
using System.Security.Cryptography;

namespace Kodimans.Core.Backup;

public enum UserDataBackupVerificationState { Verified, Invalid, LimitExceeded, Unavailable }

/// <summary>Fixed status only: no archive names, data, or exception messages are returned.</summary>
public sealed record UserDataBackupVerification(UserDataBackupVerificationState State, int FilesVerified);

/// <summary>
/// Reads only the full <c>userdata</c> backup format produced by <see cref="UserDataBackupWriter"/>,
/// without extracting anything. Unlike <see cref="AddonManifestBackupVerifier"/>, this verifier
/// accepts the archive's own manifest format: every entry carries a mandatory UTC
/// <c>TimestampUtc</c>, every archive name starts with <c>userdata/</c>, and the manifest object
/// set must match the archive exactly.
/// <para>
/// Hash agreement detects corruption, not authenticity. The caller owns the explicitly opened
/// stream and is responsible for a safe open and a stable snapshot. This verifier relies on
/// <see cref="ZipArchive"/> for the ZIP structure and, unlike the addon verifier, does not reject
/// ZIP64 — a legitimate userdata archive above 4 GiB requires it. Instead the M6 limits
/// (50 000 entries, 2 GiB per file, 20 GiB total) are enforced from the manifest and per entry.
/// </para>
/// </summary>
public sealed class UserDataBackupVerifier
{
    public const int MaximumManifestBytes = 16 * 1024 * 1024;
    public const long MaximumArchiveBytes = BackupManifestValidator.MaximumTotalBytes + 64L * 1024 * 1024;
    public const int MaximumExpansionRatio = 1000;

    public async Task<UserDataBackupVerification> VerifyAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek) return new(UserDataBackupVerificationState.Unavailable, 0);
        try
        {
            if (stream.Length > MaximumArchiveBytes) return new(UserDataBackupVerificationState.LimitExceeded, 0);
            stream.Position = 0;
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            // Eine echte ZIP64-Struktur (mehr als 65 535 Einträge oder > 4 GiB) muss lesbar sein;
            // deshalb wird eine reine Überschreitung der M6-Grenze als LimitExceeded gemeldet.
            if (zip.Entries.Count < 2) return new(UserDataBackupVerificationState.Invalid, 0);
            if (zip.Entries.Count > BackupManifestValidator.MaximumEntries + 1)
                return new(UserDataBackupVerificationState.LimitExceeded, 0);
            var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in zip.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!entries.TryAdd(entry.FullName, entry) || IsLink(entry)) return new(UserDataBackupVerificationState.Invalid, 0);
                if (!WithinLimits(entry, entry.FullName == UserDataBackupWriter.ManifestEntryName ? MaximumManifestBytes : BackupManifestValidator.MaximumEntryBytes))
                    return new(UserDataBackupVerificationState.LimitExceeded, 0);
            }
            // Use exact canonical spelling; case aliases are never silently accepted.
            if (!entries.TryGetValue(UserDataBackupWriter.ManifestEntryName, out var manifestEntry) ||
                manifestEntry.FullName != UserDataBackupWriter.ManifestEntryName)
                return new(UserDataBackupVerificationState.Invalid, 0);
            var manifest = await UserDataManifestReader.TryReadAsync(manifestEntry, cancellationToken).ConfigureAwait(false);
            if (manifest is null || !BackupManifestValidator.Validate(manifest).IsValid)
                return new(UserDataBackupVerificationState.Invalid, 0);
            if (manifest.Entries.Count > BackupManifestValidator.MaximumEntries)
                return new(UserDataBackupVerificationState.LimitExceeded, 0);
            if (entries.Count != manifest.Entries.Count + 1)
                return new(UserDataBackupVerificationState.Invalid, 0);

            long total = 0;
            foreach (var expected in manifest.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!expected.Path.StartsWith(UserDataBackupWriter.ArchivePrefix, StringComparison.Ordinal) ||
                    !entries.TryGetValue(expected.Path, out var entry) || entry.FullName != expected.Path ||
                    entry.Length != expected.SizeBytes || expected.SizeBytes > BackupManifestValidator.MaximumEntryBytes)
                    return new(UserDataBackupVerificationState.Invalid, 0);
                if (expected.SizeBytes > BackupManifestValidator.MaximumTotalBytes - total)
                    return new(UserDataBackupVerificationState.LimitExceeded, 0);
                total += expected.SizeBytes;
                await using var input = entry.Open();
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var chunk = new byte[8192];
                long actual = 0;
                while (true)
                {
                    int count = await input.ReadAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    actual += count;
                    if (actual > expected.SizeBytes || actual > BackupManifestValidator.MaximumEntryBytes)
                        return new(UserDataBackupVerificationState.Invalid, 0);
                    hash.AppendData(chunk, 0, count);
                }
                if (actual != expected.SizeBytes || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(expected.Sha256)))
                    return new(UserDataBackupVerificationState.Invalid, 0);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return new(UserDataBackupVerificationState.Verified, manifest.Entries.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or NotSupportedException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or OverflowException)
        { return new(UserDataBackupVerificationState.Invalid, 0); }
    }

    private static bool IsLink(ZipArchiveEntry entry)
    {
        var attributes = unchecked((uint)entry.ExternalAttributes);
        return (attributes & 0x400u) != 0 || ((attributes >> 16) & 0xf000u) == 0xa000u;
    }

    private static bool WithinLimits(ZipArchiveEntry entry, long maxBytes) =>
        entry.Length >= 0 && entry.Length <= maxBytes && entry.CompressedLength >= 0 &&
        (entry.Length == 0 || (entry.CompressedLength > 0 &&
            entry.Length <= entry.CompressedLength * MaximumExpansionRatio));
}
