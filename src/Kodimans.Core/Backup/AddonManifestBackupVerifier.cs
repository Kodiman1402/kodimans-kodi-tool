using System.IO.Compression;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace Kodimans.Core.Backup;

public enum AddonBackupVerificationState { Verified, Invalid, LimitExceeded, Unavailable }

/// <summary>Fixed status only: no archive names, data, or exception messages are returned.</summary>
public sealed record AddonBackupVerification(AddonBackupVerificationState State, int FilesVerified);

/// <summary>
/// Reads only the restricted addon.xml backup format, without extracting anything.
/// Hash agreement detects corruption, not authenticity. The caller owns the explicitly
/// opened stream and is responsible for a safe open and a stable snapshot. ZipArchive
/// validates its supported ZIP structure; this is not a complete independent ZIP header audit.
/// </summary>
public sealed class AddonManifestBackupVerifier
{
    public const int MaximumManifestBytes = 1024 * 1024;
    public const long MaximumArchiveBytes = 160L * 1024 * 1024;
    public const int MaximumExpansionRatio = 1000;

    public async Task<AddonBackupVerification> VerifyAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek) return new(AddonBackupVerificationState.Unavailable, 0);
        try
        {
            if (stream.Length > MaximumArchiveBytes) return new(AddonBackupVerificationState.LimitExceeded, 0);
            // Reject ZIP64/multi-disk archives and excessive central-directory counts before
            // ZipArchive materializes entry objects. Only the format produced here is supported.
            if (!HasBoundedDirectory(stream, cancellationToken)) return new(AddonBackupVerificationState.Invalid, 0);
            stream.Position = 0;
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count is < 2 or > AddonManifestBackupWriter.MaximumFiles + 1)
                return new(AddonBackupVerificationState.Invalid, 0);
            var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in zip.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!entries.TryAdd(entry.FullName, entry) || IsLink(entry)) return new(AddonBackupVerificationState.Invalid, 0);
                if (!WithinLimits(entry, entry.FullName == "manifest.json" ? MaximumManifestBytes : AddonManifestBackupWriter.MaximumFileBytes))
                    return new(AddonBackupVerificationState.LimitExceeded, 0);
            }
            // Use exact canonical spelling; case aliases are never silently accepted.
            if (!entries.TryGetValue("manifest.json", out var manifestEntry) || manifestEntry.FullName != "manifest.json")
                return new(AddonBackupVerificationState.Invalid, 0);
            byte[] manifestBytes;
            await using (var source = manifestEntry.Open())
            using (var buffer = new MemoryStream())
            {
                var scratch = new byte[8192];
                while (true)
                {
                    int count = await source.ReadAsync(scratch.AsMemory(), cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    if (buffer.Length + count > MaximumManifestBytes) return new(AddonBackupVerificationState.LimitExceeded, 0);
                    buffer.Write(scratch, 0, count);
                }
                if (buffer.Length != manifestEntry.Length) return new(AddonBackupVerificationState.Invalid, 0);
                manifestBytes = buffer.ToArray();
            }
            using var document = JsonDocument.Parse(manifestBytes, new JsonDocumentOptions { MaxDepth = 8 });
            if (!TryReadManifest(document.RootElement, out var manifest) ||
                manifest is null || !BackupManifestValidator.Validate(manifest).IsValid ||
                manifest.Entries.Count > AddonManifestBackupWriter.MaximumFiles ||
                entries.Count != manifest.Entries.Count + 1)
                return new(AddonBackupVerificationState.Invalid, 0);

            long total = 0;
            foreach (var expected in manifest.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!expected.Path.StartsWith("files/", StringComparison.Ordinal) ||
                    !expected.Path.EndsWith("/addon.xml", StringComparison.OrdinalIgnoreCase) ||
                    !entries.TryGetValue(expected.Path, out var entry) || entry.FullName != expected.Path ||
                    entry.Length != expected.SizeBytes || expected.SizeBytes > AddonManifestBackupWriter.MaximumFileBytes)
                    return new(AddonBackupVerificationState.Invalid, 0);
                if (expected.SizeBytes > AddonManifestBackupWriter.MaximumTotalBytes - total)
                    return new(AddonBackupVerificationState.LimitExceeded, 0);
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
                    if (actual > expected.SizeBytes || actual > AddonManifestBackupWriter.MaximumFileBytes)
                        return new(AddonBackupVerificationState.Invalid, 0);
                    hash.AppendData(chunk, 0, count);
                }
                if (actual != expected.SizeBytes || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(expected.Sha256)))
                    return new(AddonBackupVerificationState.Invalid, 0);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return new(AddonBackupVerificationState.Verified, manifest.Entries.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or FormatException or NotSupportedException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or OverflowException)
        { return new(AddonBackupVerificationState.Invalid, 0); }
    }

    private static bool IsLink(ZipArchiveEntry entry)
    {
        var attributes = unchecked((uint)entry.ExternalAttributes);
        return (attributes & 0x400u) != 0 || ((attributes >> 16) & 0xf000u) == 0xa000u;
    }

    private static bool HasBoundedDirectory(Stream stream, CancellationToken token)
    {
        const int eocdLength = 22;
        if (stream.Length < eocdLength) return false;
        int size = (int)Math.Min(stream.Length, eocdLength + 65535L);
        var buffer = new byte[size];
        stream.Position = stream.Length - size;
        int position = 0;
        while (position < size)
        {
            token.ThrowIfCancellationRequested();
            int count = stream.Read(buffer, position, size - position);
            if (count == 0) return false;
            position += count;
        }
        for (int i = size - eocdLength; i >= 0; i--)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(i, 4)) != 0x06054b50u) continue;
            int comment = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(i + 20, 2));
            if (i + eocdLength + comment != size) continue;
            ushort disk = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(i + 4, 2));
            ushort centralDisk = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(i + 6, 2));
            ushort diskCount = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(i + 8, 2));
            ushort count = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(i + 10, 2));
            uint centralSize = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(i + 12, 4));
            uint centralOffset = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(i + 16, 4));
            long eocdOffset = stream.Length - size + i;
            return disk == 0 && centralDisk == 0 && diskCount == count &&
                   count is >= 2 and <= AddonManifestBackupWriter.MaximumFiles + 1 &&
                   centralSize != uint.MaxValue && centralOffset != uint.MaxValue &&
                   (long)centralOffset + centralSize == eocdOffset;
        }
        return false;
    }

    private static bool WithinLimits(ZipArchiveEntry entry, long maxBytes) =>
        entry.Length >= 0 && entry.Length <= maxBytes && entry.CompressedLength >= 0 &&
        (entry.Length == 0 || (entry.CompressedLength > 0 &&
            entry.Length <= entry.CompressedLength * MaximumExpansionRatio));

    private static bool TryReadManifest(JsonElement root, out BackupManifest? manifest)
    {
        manifest = null;
        if (!ReadFields(root, ["FormatVersion", "Entries"], out var rootFields) ||
            !rootFields["FormatVersion"].TryGetInt32(out int version) ||
            rootFields["Entries"].ValueKind != JsonValueKind.Array ||
            rootFields["Entries"].GetArrayLength() is < 1 or > AddonManifestBackupWriter.MaximumFiles) return false;
        var entries = new List<BackupManifestEntry>();
        foreach (var value in rootFields["Entries"].EnumerateArray())
        {
            if (!ReadFields(value, ["Path", "SizeBytes", "Sha256"], out var fields) ||
                fields["Path"].ValueKind != JsonValueKind.String || fields["Sha256"].ValueKind != JsonValueKind.String ||
                !fields["SizeBytes"].TryGetInt64(out long size)) return false;
            entries.Add(new(fields["Path"].GetString()!, size, fields["Sha256"].GetString()!));
        }
        manifest = new(version, entries.AsReadOnly());
        return true;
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
