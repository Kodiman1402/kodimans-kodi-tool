using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

/// <summary>Fixed, deliberately restricted navigation operations. No playback or power actions.</summary>
public enum KodiNavigationAction { Up, Down, Left, Right, Select, Back, Home, ContextMenu }

/// <summary>Accepted requires a matching successful RPC response, not merely an HTTP send; it does not prove a visible change.</summary>
public enum KodiNavigationTransportResult { Accepted, Rejected, Unavailable, OutcomeUnknown }
public enum KodiNavigationState { Accepted, Rejected, Unavailable, NotVerified, OutcomeUnknown }

/// <summary>
/// Transport bound to one explicitly chosen device. Implementations must map the enum to fixed
/// Kodi methods, impose their own time limits and honor cancellation. After dispatch, a timeout or
/// cancellation does not prove the device did not execute a command. No retries are permitted.
/// Accepted requires a valid matching JSON-RPC response with successful method result; HTTP status
/// or sending the request is insufficient. A method description does not establish permission.
/// </summary>
public interface IKodiNavigationTransport
{
    string DeviceId { get; }
    Task<KodiNavigationTransportResult> SendAsync(KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken cancellationToken);
}

/// <summary>
/// Per-device snapshot supplied by a trusted capability discovery layer. Callers must populate
/// verifiedActions only from current, successful method-level checks for that exact connection;
/// Ping, an address, or a Kodi version alone is not proof. This type cannot verify that evidence.
/// Recreate the snapshot when connection or device changes.
/// </summary>
public sealed class KodiNavigationCapabilities
{
    private readonly HashSet<KodiNavigationAction> verified;
    public string DeviceId { get; }

    public KodiNavigationCapabilities(string deviceId, IEnumerable<KodiNavigationAction> verifiedActions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentNullException.ThrowIfNull(verifiedActions);
        DeviceId = deviceId;
        verified = new HashSet<KodiNavigationAction>();
        foreach (var action in verifiedActions)
        {
            if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(verifiedActions));
            verified.Add(action);
        }
    }

    internal bool IsVerified(KodiNavigationAction action) => verified.Contains(action);
}

/// <summary>
/// No background work: a single command is dispatched only in response to an explicit call and
/// a matching per-device method observation. Not yet connected to a production Kodi transport.
/// </summary>
public sealed class KodiNavigationController(IKodiNavigationTransport transport)
{
    private readonly IKodiNavigationTransport transport = transport ?? throw new ArgumentNullException(nameof(transport));

    public async Task<KodiNavigationState> ExecuteAsync(KodiNavigationAction action,
        KodiNavigationCapabilities capabilities, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(action, capabilities, null, cancellationToken).ConfigureAwait(false);

    public async Task<KodiNavigationState> ExecuteAsync(KodiNavigationAction action,
        KodiNavigationCapabilities capabilities, KodiBasicCredentials? credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capabilities);
        cancellationToken.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));
        if (!string.Equals(transport.DeviceId, capabilities.DeviceId, StringComparison.Ordinal) || !capabilities.IsVerified(action))
            return KodiNavigationState.NotVerified;

        try
        {
            var result = await transport.SendAsync(action, credentials, cancellationToken).ConfigureAwait(false);
            // A cancellation after dispatch can race device execution; do not claim failure.
            if (cancellationToken.IsCancellationRequested) return KodiNavigationState.OutcomeUnknown;
            return result switch
            {
                KodiNavigationTransportResult.Accepted => KodiNavigationState.Accepted,
                KodiNavigationTransportResult.Rejected => KodiNavigationState.Rejected,
                KodiNavigationTransportResult.Unavailable => KodiNavigationState.Unavailable,
                _ => KodiNavigationState.OutcomeUnknown
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { return KodiNavigationState.OutcomeUnknown; }
        catch (Exception)
        { return KodiNavigationState.OutcomeUnknown; }
    }
}
