using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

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
            if (zip.Entries.Count is < 2 or > BackupManifestValidator.MaximumEntries + 1)
                return new(UserDataBackupVerificationState.Invalid, 0);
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
            byte[] manifestBytes;
            await using (var source = manifestEntry.Open())
            using (var buffer = new MemoryStream())
            {
                var scratch = new byte[8192];
                while (true)
                {
                    int count = await source.ReadAsync(scratch.AsMemory(), cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    if (buffer.Length + count > MaximumManifestBytes) return new(UserDataBackupVerificationState.LimitExceeded, 0);
                    buffer.Write(scratch, 0, count);
                }
                if (buffer.Length != manifestEntry.Length) return new(UserDataBackupVerificationState.Invalid, 0);
                manifestBytes = buffer.ToArray();
            }
            using var document = JsonDocument.Parse(manifestBytes, new JsonDocumentOptions { MaxDepth = 8 });
            if (!TryReadManifest(document.RootElement, out var manifest) ||
                manifest is null || !BackupManifestValidator.Validate(manifest).IsValid ||
                manifest.Entries.Count > BackupManifestValidator.MaximumEntries ||
                entries.Count != manifest.Entries.Count + 1)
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
        catch (Exception ex) when (ex is InvalidDataException or JsonException or FormatException or NotSupportedException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or OverflowException)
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

    /// <summary>
    /// Strict reader for the writer's manifest. Exactly <c>FormatVersion</c> and <c>Entries</c> are
    /// allowed at the root; every entry requires exactly <c>Path</c>, <c>SizeBytes</c>, <c>Sha256</c>
    /// and a mandatory UTC <c>TimestampUtc</c>.
    /// </summary>
    private static bool TryReadManifest(JsonElement root, out BackupManifest? manifest)
    {
        manifest = null;
        if (!ReadFields(root, ["FormatVersion", "Entries"], out var rootFields) ||
            !rootFields["FormatVersion"].TryGetInt32(out int version) ||
            rootFields["Entries"].ValueKind != JsonValueKind.Array ||
            rootFields["Entries"].GetArrayLength() is < 1 or > BackupManifestValidator.MaximumEntries) return false;
        var entries = new List<BackupManifestEntry>();
        foreach (var value in rootFields["Entries"].EnumerateArray())
        {
            if (!ReadFields(value, ["Path", "SizeBytes", "Sha256", "TimestampUtc"], out var fields) ||
                fields["Path"].ValueKind != JsonValueKind.String || fields["Sha256"].ValueKind != JsonValueKind.String ||
                !fields["SizeBytes"].TryGetInt64(out long size) ||
                !TryReadUtcTimestamp(fields["TimestampUtc"], out var timestamp)) return false;
            entries.Add(new(fields["Path"].GetString()!, size, fields["Sha256"].GetString()!, timestamp));
        }
        manifest = new(version, entries.AsReadOnly());
        return true;
    }

    /// <summary>A userdata backup timestamp must be an explicit UTC instant; local offsets are rejected, not converted.</summary>
    private static bool TryReadUtcTimestamp(JsonElement element, out DateTimeOffset timestamp)
    {
        timestamp = default;
        if (element.ValueKind != JsonValueKind.String) return false;
        var text = element.GetString();
        if (text is null || !(text.EndsWith('Z') || text.EndsWith("+00:00", StringComparison.Ordinal))) return false;
        return element.TryGetDateTimeOffset(out timestamp) && timestamp.Offset == TimeSpan.Zero;
    }

    private static bool ReadFields(JsonElement value, string[] allowed, out Dictionary<string, JsonElement> fields)
    {
        fields = new(StringComparer.Ordinal);
        if (value.ValueKind != JsonValueKind.Object) return false;
        foreach (var property in value.EnumerateObject())
            if (!allowed.Contains(property.Name, StringComparer.Ordinal) || !fields.TryAdd(property.Name, property.Value)) return false;
        return fields.Count == allowed.Length;
    }
}
