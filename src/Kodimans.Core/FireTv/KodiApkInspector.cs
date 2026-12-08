using System.IO.Compression;
using System.Security.Cryptography;

namespace Kodimans.Core.FireTv;

public enum ApkInspectionState { Valid, NotFound, NotAnApk, TooLarge, Unreadable }

/// <summary>
/// Result of reading an APK container. The hash is computed over the readable bytes; it proves
/// integrity of the local file, not its origin. No entry is extracted.
/// </summary>
public sealed record ApkInspection(ApkInspectionState State, string? FullPath, long Length, string? Sha256,
    IReadOnlyList<string> SupportedAbis)
{
    public static ApkInspection Failed(ApkInspectionState state) => new(state, null, 0, null, Array.Empty<string>());
}

/// <summary>
/// Reads only the ZIP central directory of an APK to determine the packaged native ABIs and
/// computes SHA-256 over the file. Limits: no signature check, no manifest parsing, no content
/// inspection; the APK is treated as untrusted input.
/// </summary>
public static class KodiApkInspector
{
    public const long MaximumApkBytes = 512L * 1024 * 1024;
    private static readonly string[] KnownAbis = { "arm64-v8a", "armeabi-v7a", "armeabi", "x86", "x86_64" };

    public static async Task<ApkInspection> InspectAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) ||
            !string.Equals(Path.GetExtension(path), ".apk", StringComparison.OrdinalIgnoreCase))
            return ApkInspection.Failed(ApkInspectionState.NotAnApk);
        var full = Path.GetFullPath(path);
        FileInfo info;
        try
        {
            info = new FileInfo(full);
            if (!info.Exists) return ApkInspection.Failed(ApkInspectionState.NotFound);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return ApkInspection.Failed(ApkInspectionState.Unreadable);
        }
        if (info.Length is <= 0 or > MaximumApkBytes) return ApkInspection.Failed(ApkInspectionState.TooLarge);

        try
        {
            var abis = new SortedSet<string>(StringComparer.Ordinal);
            using (var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in zip.Entries)
                {
                    var name = entry.FullName;
                    if (!name.StartsWith("lib/", StringComparison.Ordinal)) continue;
                    var parts = name.Split('/');
                    if (parts.Length < 3) continue;
                    if (Array.IndexOf(KnownAbis, parts[1]) >= 0) abis.Add(parts[1]);
                }
            }
            string hash;
            using (var hashing = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read))
                hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(hashing, cancellationToken).ConfigureAwait(false));
            return new(ApkInspectionState.Valid, full, info.Length, hash, Array.AsReadOnly(abis.ToArray()));
        }
        catch (OperationCanceledException) { throw; }
        catch (InvalidDataException) { return ApkInspection.Failed(ApkInspectionState.NotAnApk); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return ApkInspection.Failed(ApkInspectionState.Unreadable);
        }
    }

    /// <summary>An APK without native libraries is treated as device independent.</summary>
    public static bool IsCompatible(ApkInspection apk, IReadOnlyList<string> deviceAbis)
    {
        ArgumentNullException.ThrowIfNull(apk);
        ArgumentNullException.ThrowIfNull(deviceAbis);
        if (apk.State != ApkInspectionState.Valid) return false;
        if (apk.SupportedAbis.Count == 0) return true;
        if (deviceAbis.Count == 0) return false;
        return apk.SupportedAbis.Any(abi => deviceAbis.Contains(abi, StringComparer.Ordinal));
    }
}
