using System.Globalization;

namespace Kodimans.Core.FireTv;

/// <summary>Bounded time limits: one interactive command, one long transfer and one installation.</summary>
public sealed record AdbSessionTimeouts(TimeSpan Command, TimeSpan Transfer, TimeSpan Install)
{
    public static AdbSessionTimeouts Default { get; } = new(
        TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(10));

    public void Validate()
    {
        if (Command <= TimeSpan.Zero || Command > TimeSpan.FromMinutes(2)) throw new ArgumentOutOfRangeException(nameof(Command));
        if (Transfer <= TimeSpan.Zero || Transfer > TimeSpan.FromHours(2)) throw new ArgumentOutOfRangeException(nameof(Transfer));
        if (Install <= TimeSpan.Zero || Install > TimeSpan.FromHours(1)) throw new ArgumentOutOfRangeException(nameof(Install));
    }
}

public sealed record AdbDeviceListResult(bool Succeeded, IReadOnlyList<AdbDevice> Devices)
{
    public static AdbDeviceListResult Failed() => new(false, Array.Empty<AdbDevice>());
}

public sealed record AdbPropertiesResult(bool Succeeded, AdbDeviceProperties Properties, FireTvDeviceKind Kind,
    AdbFailureReason Failure = AdbFailureReason.None)
{
    /// <summary>
    /// A failed read keeps its classified cause, so the interface can name the reason instead of a
    /// blanket sentence. The cause is a fixed value; no device answer is carried over.
    /// </summary>
    public static AdbPropertiesResult Failed(AdbFailureReason failure = AdbFailureReason.None) =>
        new(false, AdbDeviceProperties.Empty, FireTvDeviceKind.Unknown, failure);
}

public sealed record AdbUserDataResult(bool Found, string? RemotePath, bool PackageInstalled,
    AdbFailureReason Failure = AdbFailureReason.None)
{
    public static AdbUserDataResult NotFound(bool packageInstalled, AdbFailureReason failure = AdbFailureReason.None) =>
        new(false, null, packageInstalled, failure);
}

/// <summary>
/// Thin ADB facade: it builds validated argument lists, runs one bounded command at a time over
/// the injected runner and converts output into fixed states. Nothing is retried, polled or cached,
/// and no raw output is exposed for logging.
/// </summary>
public sealed partial class AdbSession
{
    private readonly IAdbProcessRunner _runner;
    private readonly AdbSessionTimeouts _timeouts;

    public AdbSession(string executablePath, IAdbProcessRunner? runner = null, AdbSessionTimeouts? timeouts = null)
    {
        if (!AdbToolLocator.IsAcceptableExecutable(executablePath))
            throw new ArgumentException("Ungültiger ProgrammPfad.", nameof(executablePath));
        ExecutablePath = Path.GetFullPath(executablePath);
        _runner = runner ?? new SystemAdbProcessRunner();
        _timeouts = timeouts ?? AdbSessionTimeouts.Default;
        _timeouts.Validate();
    }

    public string ExecutablePath { get; }

    public async Task<AdbVersionInfo> ReadVersionAsync(CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.Version(), _timeouts.Command, cancellationToken).ConfigureAwait(false);
        return result.Succeeded
            ? AdbVersionParser.Parse(result.StandardOutput + "\n" + result.StandardError)
            : new(AdbVersionState.Unreadable, null);
    }

    public async Task<AdbDeviceListResult> ListDevicesAsync(CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.Devices(), _timeouts.Command, cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded) return AdbDeviceListResult.Failed();
        return new(true, AdbDeviceListParser.Parse(result.StandardOutput + "\n" + result.StandardError));
    }

    public async Task<AdbPropertiesResult> ReadPropertiesAsync(string serial, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(ExecutablePath, AdbCommands.GetProperties(serial), _timeouts.Command, cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded) return AdbPropertiesResult.Failed(AdbFailureClassifier.Classify(result));
        var properties = AdbDeviceClassifier.ParseProperties(result.StandardOutput);
        return new(true, properties, AdbDeviceClassifier.Classify(properties));
    }

    /// <summary>
    /// Looks for the Kodi user data folder in fixed, documented candidates. A permission error is
    /// reported as "not found": the tool never claims access it could not prove.
    /// </summary>
    public async Task<AdbUserDataResult> FindKodiUserDataAsync(string serial, CancellationToken cancellationToken = default)
    {
        var package = await _runner.RunAsync(ExecutablePath, AdbCommands.PackagePath(serial, AdbCommands.KodiPackageName),
            _timeouts.Command, cancellationToken).ConfigureAwait(false);
        var installed = package.Succeeded && package.StandardOutput.Contains("package:", StringComparison.Ordinal);
        var lastFailure = AdbFailureReason.None;
        foreach (var candidate in AdbKodiDataPaths.UserDataCandidates)
        {
            var probe = await _runner.RunAsync(ExecutablePath, AdbCommands.DirectoryExists(serial, candidate),
                _timeouts.Command, cancellationToken).ConfigureAwait(false);
            if (probe.Succeeded && probe.StandardOutput.Contains(candidate, StringComparison.Ordinal))
                return new(true, candidate, installed);
            var reason = AdbFailureClassifier.Classify(probe);
            if (reason == AdbFailureReason.PermissionDenied) lastFailure = reason;
        }
        return AdbUserDataResult.NotFound(installed, lastFailure);
    }
}
