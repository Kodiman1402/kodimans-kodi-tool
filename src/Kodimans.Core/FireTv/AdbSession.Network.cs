namespace Kodimans.Core.FireTv;

public enum AdbConnectStatus { Connected, Failed, TimedOut }

public enum AdbPairStatus { Paired, Failed, TimedOut }

/// <summary>Result of switching a USB-connected device into TCP mode.</summary>
public enum AdbTcpIpStatus { Enabled, Failed, TimedOut }

public sealed record AdbInstallResult(AdbInstallStatus Status, ApkInspection? Apk)
{
    public bool Installed => Status == AdbInstallStatus.Installed;
}

/// <summary>
/// Network pairing and APK installation. Every step is explicitly requested by the caller; the
/// pairing code is used once and never stored. A Vega OS device is refused before any transfer.
/// </summary>
public sealed partial class AdbSession
{
    public async Task<AdbConnectStatus> ConnectAsync(AdbWirelessTarget target, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.Connect(target), _timeouts.Command, cancellationToken)
            .ConfigureAwait(false);
        return Classify(result, "connected to");
    }

    public async Task<AdbPairStatus> PairAsync(AdbWirelessTarget target, string pairingCode,
        CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.Pair(target, pairingCode), _timeouts.Command, cancellationToken)
            .ConfigureAwait(false);
        if (result.State == AdbProcessState.TimedOut) return AdbPairStatus.TimedOut;
        var text = result.StandardOutput + "\n" + result.StandardError;
        return result.Succeeded && text.Contains("Successfully paired", StringComparison.OrdinalIgnoreCase)
            ? AdbPairStatus.Paired
            : AdbPairStatus.Failed;
    }

    public Task<AdbProcessResult> DisconnectAsync(AdbWirelessTarget target, CancellationToken cancellationToken = default) =>
        _runner.RunAsync(ExecutablePath, AdbCommands.Disconnect(target), _timeouts.Command, cancellationToken);

    /// <summary>
    /// Switches an authorised USB device into TCP mode. The answer is only accepted when ADB
    /// confirms the restart; the address of the device is not read from the output.
    /// </summary>
    public async Task<AdbTcpIpStatus> EnableTcpIpAsync(string serial, int port = AdbWirelessTarget.DefaultPort,
        CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.TcpIp(serial, port), _timeouts.Command, cancellationToken)
            .ConfigureAwait(false);
        if (result.State == AdbProcessState.TimedOut) return AdbTcpIpStatus.TimedOut;
        var text = result.StandardOutput + "\n" + result.StandardError;
        return result.Succeeded && text.Contains("restarting in tcp mode", StringComparison.OrdinalIgnoreCase)
            ? AdbTcpIpStatus.Enabled
            : AdbTcpIpStatus.Failed;
    }

    /// <summary>
    /// Refuses non-APK files, oversized files, incompatible ABIs and devices without Android
    /// properties before a single byte is transferred to the device.
    /// </summary>
    public async Task<AdbInstallResult> InstallAsync(string serial, string apkPath,
        CancellationToken cancellationToken = default)
    {
        var inspection = await KodiApkInspector.InspectAsync(apkPath, cancellationToken).ConfigureAwait(false);
        switch (inspection.State)
        {
            case ApkInspectionState.NotFound: return new(AdbInstallStatus.RefusedFileUnreadable, inspection);
            case ApkInspectionState.Unreadable: return new(AdbInstallStatus.RefusedFileUnreadable, inspection);
            case ApkInspectionState.NotAnApk: return new(AdbInstallStatus.RefusedNotAnApk, inspection);
            case ApkInspectionState.TooLarge: return new(AdbInstallStatus.RefusedApkTooLarge, inspection);
        }

        var properties = await ReadPropertiesAsync(serial, cancellationToken).ConfigureAwait(false);
        if (!properties.Succeeded) return new(AdbInstallStatus.FailedNoDevice, inspection);
        if (properties.Kind == FireTvDeviceKind.Unsupported)
            return new(AdbInstallStatus.RefusedUnsupportedDevice, inspection);
        if (properties.Kind != FireTvDeviceKind.FireOs && properties.Kind != FireTvDeviceKind.Android)
            return new(AdbInstallStatus.FailedUnknown, inspection);
        if (!KodiApkInspector.IsCompatible(inspection, properties.Properties.SupportedAbis))
            return new(AdbInstallStatus.RefusedAbiMismatch, inspection);

        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.Install(serial, inspection.FullPath!),
            _timeouts.Install, cancellationToken).ConfigureAwait(false);
        return new(AdbInstallEvaluator.Evaluate(result), inspection);
    }

    private static AdbConnectStatus Classify(AdbProcessResult result, string successMarker)
    {
        if (result.State == AdbProcessState.TimedOut) return AdbConnectStatus.TimedOut;
        var text = result.StandardOutput + "\n" + result.StandardError;
        if (text.Contains("cannot connect", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("failed to connect", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("unable to connect", StringComparison.OrdinalIgnoreCase))
            return AdbConnectStatus.Failed;
        return text.Contains(successMarker, StringComparison.OrdinalIgnoreCase)
            ? AdbConnectStatus.Connected
            : AdbConnectStatus.Failed;
    }
}
