namespace Kodimans.Core.FireTv;

public enum AdbRemoteStatus { Sent, Failed, TimedOut }

/// <summary>
/// Result of one remote-control action. It carries a fixed state and, for failures, a fixed reason —
/// never the sent text and never raw device output.
/// </summary>
public sealed record AdbRemoteResult(AdbRemoteStatus Status, AdbFailureReason Failure = AdbFailureReason.None)
{
    public bool Sent => Status == AdbRemoteStatus.Sent;
}

/// <summary>
/// Remote control over ADB: one key press or one short text input per call. Every call is a single
/// bounded process start without shell, retry, hold or macro; the sent text is never stored.
/// </summary>
public sealed partial class AdbSession
{
    private static readonly string[] ErrorMarkers =
    [
        "error:", "exception", "unknown", "failed", "failure", "denied", "not permitted", "offline",
        "no devices", "usage:"
    ];

    public Task<AdbRemoteResult> SendKeyAsync(string serial, AdbKey key, CancellationToken cancellationToken = default) =>
        SendRemoteAsync(AdbCommands.KeyEvent(serial, key), cancellationToken);

    public Task<AdbRemoteResult> SendTextAsync(string serial, string text, CancellationToken cancellationToken = default) =>
        SendRemoteAsync(AdbCommands.TextInput(serial, text), cancellationToken);

    private async Task<AdbRemoteResult> SendRemoteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var result = await _runner.RunAsync(ExecutablePath, arguments, _timeouts.Command, cancellationToken).ConfigureAwait(false);
        if (result.State == AdbProcessState.TimedOut)
            return new(AdbRemoteStatus.TimedOut, AdbFailureReason.TimedOut);
        if (result.Succeeded && !HasErrorMarker(result))
            return new(AdbRemoteStatus.Sent);
        var reason = AdbFailureClassifier.Classify(result);
        return new(AdbRemoteStatus.Failed,
            reason == AdbFailureReason.None ? AdbFailureReason.Unknown : reason);
    }

    /// <summary>
    /// A zero exit code is not enough: ADB also reports some refusals on the standard output. The
    /// markers are compared on a lower-cased copy and never passed on.
    /// </summary>
    private static bool HasErrorMarker(AdbProcessResult result)
    {
        var text = (result.StandardOutput + "\n" + result.StandardError).ToLowerInvariant();
        return ErrorMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal));
    }
}
