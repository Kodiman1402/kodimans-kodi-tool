using System.IO.Compression;
using Kodimans.Core.Backup;

namespace Kodimans.Core.FireTv;

public enum AdbBackupStatus
{
    Completed,
    RefusedNoDevice,
    RefusedUnsupportedDevice,
    RefusedNoKodiData,
    RefusedTargetExists,
    FailedPull,
    FailedArchive,
    Cancelled
}

public sealed record AdbKodiBackupResult(AdbBackupStatus Status, UserDataBackupResult? Backup,
    AdbFailureReason Failure = AdbFailureReason.None)
{
    public bool Completed => Status == AdbBackupStatus.Completed;
}

/// <summary>
/// Pulls the Kodi <c>userdata</c> folder from an Android-based Fire TV device into a temporary
/// folder and then hands that folder to the existing <see cref="UserDataBackupWriter"/>, so the
/// archive keeps the documented manifest, SHA-256 values and limits.
/// <para>
/// There is no force-stop: the caller must close Kodi on the device, otherwise the copy may be
/// inconsistent. The temporary folder is removed afterwards; a failed pull leaves no archive.
/// </para>
/// </summary>
public sealed class AdbKodiBackupService
{
    private readonly AdbSession _session;
    private readonly UserDataBackupWriter _writer;
    private readonly Func<string> _temporaryRoot;

    public AdbKodiBackupService(AdbSession session, UserDataBackupWriter? writer = null, Func<string>? temporaryRoot = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _writer = writer ?? new UserDataBackupWriter();
        _temporaryRoot = temporaryRoot ?? Path.GetTempPath;
    }

    public async Task<AdbKodiBackupResult> CreateAsync(string serial, string destinationZip,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(destinationZip) || !Path.IsPathFullyQualified(destinationZip) ||
            !string.Equals(Path.GetExtension(destinationZip), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Ungültiger Zielpfad.", nameof(destinationZip));
        var target = Path.GetFullPath(destinationZip);
        if (File.Exists(target)) return new(AdbBackupStatus.RefusedTargetExists, null);
        if (!Directory.Exists(Path.GetDirectoryName(target))) throw new DirectoryNotFoundException("Der Zielordner ist nicht vorhanden.");

        var devices = await _session.ListDevicesAsync(cancellationToken).ConfigureAwait(false);
        if (!devices.Succeeded || !devices.Devices.Any(x => x.IsUsable && string.Equals(x.Serial, serial, StringComparison.Ordinal)))
            return new(AdbBackupStatus.RefusedNoDevice, null);

        var properties = await _session.ReadPropertiesAsync(serial, cancellationToken).ConfigureAwait(false);
        if (properties.Succeeded && properties.Kind == FireTvDeviceKind.Unsupported)
            return new(AdbBackupStatus.RefusedUnsupportedDevice, null);

        var userData = await _session.FindKodiUserDataAsync(serial, cancellationToken).ConfigureAwait(false);
        if (!userData.Found || userData.RemotePath is null)
            return new(AdbBackupStatus.RefusedNoKodiData, null, userData.Failure);

        var temporary = CreateTemporaryDirectory();
        if (temporary is null) return new(AdbBackupStatus.FailedPull, null);
        var localUserData = Path.Combine(temporary, "userdata");
        try
        {
            var pull = await _session.PullAsync(serial, userData.RemotePath, localUserData, cancellationToken).ConfigureAwait(false);
            if (!pull.Succeeded || !Directory.Exists(localUserData) || !Directory.EnumerateFiles(localUserData, "*", SearchOption.AllDirectories).Any())
                return new(AdbBackupStatus.FailedPull, null, AdbFailureClassifier.Classify(pull));
            var backup = await _writer.CreateAsync(localUserData, target, cancellationToken).ConfigureAwait(false);
            return new(AdbBackupStatus.Completed, backup);
        }
        finally
        {
            DeleteTemporary(temporary);
        }
    }

    private string? CreateTemporaryDirectory()
    {
        try
        {
            var root = Path.GetFullPath(_temporaryRoot());
            var candidate = Path.Combine(root, "kodimans-adb-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(candidate);
            return candidate;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static void DeleteTemporary(string directory)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A leftover temporary folder contains only pulled Kodi data and no manifest; the result stands.
        }
    }
}
