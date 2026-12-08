using Kodimans.Core.Backup;

namespace Kodimans.Core.FireTv;

public enum AdbRestoreStatus
{
    Completed,
    RefusedNotConfirmed,
    RefusedIntegrity,
    RefusedNoDevice,
    RefusedUnsupportedDevice,
    RefusedNoKodiData,
    RefusedSafetyBackup,
    FailedExtract,
    FailedPush,
    Cancelled
}

public sealed record AdbKodiRestoreResult(AdbRestoreStatus Status, int FilesVerified, int FilesPushed,
    AdbFailureReason Failure = AdbFailureReason.None)
{
    public bool Completed => Status == AdbRestoreStatus.Completed;
}

/// <summary>
/// Restores a <see cref="UserDataBackupWriter"/> archive onto an Android-based Fire TV device.
/// Order of operations, all before any write to the device: verify the complete archive (paths,
/// lengths, SHA-256, limits), require an explicit confirmation matching the verified file count,
/// re-check the device and the user data folder, and create a safety backup of the current device
/// data. Only then is the archive extracted to a temporary folder and pushed.
/// <para>
/// Limits: no per-file conflict detection on the device, no rollback beyond the safety backup, and
/// scoped storage on newer Fire OS versions may refuse the write; that is reported as
/// <see cref="AdbRestoreStatus.FailedPush"/>.
/// </para>
/// </summary>
public sealed partial class AdbKodiRestoreService
{
    private readonly AdbSession _session;
    private readonly AdbKodiBackupService _backupService;
    private readonly UserDataBackupVerifier _verifier;
    private readonly Func<string> _temporaryRoot;

    public AdbKodiRestoreService(AdbSession session, AdbKodiBackupService? backupService = null,
        UserDataBackupVerifier? verifier = null, Func<string>? temporaryRoot = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _backupService = backupService ?? new AdbKodiBackupService(session, temporaryRoot: temporaryRoot);
        _verifier = verifier ?? new UserDataBackupVerifier();
        _temporaryRoot = temporaryRoot ?? Path.GetTempPath;
    }

    public async Task<AdbKodiRestoreResult> RestoreAsync(string serial, string archivePath, string safetyBackupZip,
        int confirmedFileCount, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(archivePath) || !Path.IsPathFullyQualified(archivePath))
            throw new ArgumentException("Ungültiger Archivpfad.", nameof(archivePath));
        if (string.IsNullOrWhiteSpace(safetyBackupZip) || !Path.IsPathFullyQualified(safetyBackupZip))
            throw new ArgumentException("Ungültiger Pfad für die Sicherung.", nameof(safetyBackupZip));

        UserDataBackupVerification verification;
        await using (var stream = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            verification = await _verifier.VerifyAsync(stream, cancellationToken).ConfigureAwait(false);
        if (verification.State != UserDataBackupVerificationState.Verified)
            return new(AdbRestoreStatus.RefusedIntegrity, verification.FilesVerified, 0);
        if (confirmedFileCount <= 0 || confirmedFileCount != verification.FilesVerified)
            return new(AdbRestoreStatus.RefusedNotConfirmed, verification.FilesVerified, 0);

        var devices = await _session.ListDevicesAsync(cancellationToken).ConfigureAwait(false);
        if (!devices.Succeeded || !devices.Devices.Any(x => x.IsUsable && string.Equals(x.Serial, serial, StringComparison.Ordinal)))
            return new(AdbRestoreStatus.RefusedNoDevice, verification.FilesVerified, 0);

        var properties = await _session.ReadPropertiesAsync(serial, cancellationToken).ConfigureAwait(false);
        if (properties.Succeeded && properties.Kind == FireTvDeviceKind.Unsupported)
            return new(AdbRestoreStatus.RefusedUnsupportedDevice, verification.FilesVerified, 0);

        var userData = await _session.FindKodiUserDataAsync(serial, cancellationToken).ConfigureAwait(false);
        if (!userData.Found || userData.RemotePath is null)
            return new(AdbRestoreStatus.RefusedNoKodiData, verification.FilesVerified, 0, userData.Failure);

        var safety = await _backupService.CreateAsync(serial, safetyBackupZip, cancellationToken).ConfigureAwait(false);
        if (!safety.Completed) return new(AdbRestoreStatus.RefusedSafetyBackup, verification.FilesVerified, 0);

        var temporary = CreateTemporaryDirectory();
        if (temporary is null) return new(AdbRestoreStatus.FailedExtract, verification.FilesVerified, 0);
        try
        {
            var extracted = await ExtractAsync(archivePath, temporary, cancellationToken).ConfigureAwait(false);
            if (extracted != verification.FilesVerified) return new(AdbRestoreStatus.FailedExtract, verification.FilesVerified, 0);
            var push = await _session.PushAsync(serial, Path.Combine(temporary, "userdata"), userData.RemotePath, cancellationToken)
                .ConfigureAwait(false);
            return push.Succeeded
                ? new(AdbRestoreStatus.Completed, verification.FilesVerified, extracted)
                : new(AdbRestoreStatus.FailedPush, verification.FilesVerified, 0, AdbFailureClassifier.Classify(push));
        }
        finally
        {
            DeleteTemporary(temporary);
        }
    }
}
