using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Kodimans.Core.Vega;

public enum VegaProbeState
{
    /// <summary>The port accepted the connection; the greeting decides the evidence.</summary>
    Answered,
    Refused,
    Unreachable,
    TimedOut,
    Unresolved,
    Cancelled
}

public enum VegaEvidence
{
    None,
    /// <summary>The peer opened with the documented ADB command word, so it speaks ADB.</summary>
    AdbGreeting,
    /// <summary>The port accepted the connection but sent nothing within the read window.</summary>
    NoGreeting,
    /// <summary>The port answered with bytes that are not an ADB greeting.</summary>
    NotAdb
}

public sealed record VegaProbeResult(VegaProbeState State, VegaEvidence Evidence, int ReceivedBytes)
{
    public static VegaProbeResult Cancelled { get; } = new(VegaProbeState.Cancelled, VegaEvidence.None, 0);
}

public interface IVegaProbe
{
    Task<VegaProbeResult> ProbeAsync(VegaTarget target, CancellationToken cancellationToken = default);
}

/// <summary>
/// One connection attempt to an explicitly entered target. The probe never sends a byte, so it
/// cannot be mistaken for an ADB client or for a VDA session, and it never repeats itself: a second
/// attempt requires a new call. Only the documented ADB command word is used as evidence, nothing
/// is guessed about the VDA protocol, which stays the task of the Amazon SDK.
/// </summary>
public sealed class TcpVegaProbe : IVegaProbe
{
    public const int MaximumGreetingBytes = 24;
    public static readonly TimeSpan DefaultConnectTimeout = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan DefaultReadTimeout = TimeSpan.FromMilliseconds(750);

    private static readonly byte[] AdbCommandWord = Encoding.ASCII.GetBytes("CNXN");
    private readonly TimeSpan connectTimeout;
    private readonly TimeSpan readTimeout;

    public TcpVegaProbe(TimeSpan? connectTimeout = null, TimeSpan? readTimeout = null)
    {
        this.connectTimeout = Validate(connectTimeout ?? DefaultConnectTimeout, nameof(connectTimeout));
        this.readTimeout = Validate(readTimeout ?? DefaultReadTimeout, nameof(readTimeout));
    }

    public async Task<VegaProbeResult> ProbeAsync(VegaTarget target, CancellationToken cancellationToken = default)
    {
        var address = await ResolveAsync(target.Host, cancellationToken).ConfigureAwait(false);
        if (address is null) return new VegaProbeResult(VegaProbeState.Unresolved, VegaEvidence.None, 0);

        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            using var connectTimeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            connectTimeoutSource.CancelAfter(connectTimeout);
            await socket.ConnectAsync(new IPEndPoint(address, target.Port), connectTimeoutSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new VegaProbeResult(VegaProbeState.TimedOut, VegaEvidence.None, 0);
        }
        catch (OperationCanceledException)
        {
            return VegaProbeResult.Cancelled;
        }
        catch (SocketException exception)
        {
            return new VegaProbeResult(MapFailure(exception.SocketErrorCode), VegaEvidence.None, 0);
        }

        var (evidence, received) = await ReadEvidenceAsync(socket, cancellationToken).ConfigureAwait(false);
        return evidence == VegaEvidence.None && cancellationToken.IsCancellationRequested
            ? VegaProbeResult.Cancelled
            : new VegaProbeResult(VegaProbeState.Answered, evidence, received);
    }

    private async Task<(VegaEvidence Evidence, int Received)> ReadEvidenceAsync(Socket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaximumGreetingBytes];
        var received = 0;
        try
        {
            using var readTimeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            readTimeoutSource.CancelAfter(readTimeout);
            while (received < buffer.Length)
            {
                var read = await socket.ReceiveAsync(buffer.AsMemory(received), SocketFlags.None, readTimeoutSource.Token)
                    .ConfigureAwait(false);
                if (read == 0) break;
                received += read;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // A silent peer is the normal case for a service that waits for a client greeting.
        }
        catch (OperationCanceledException)
        {
            return (VegaEvidence.None, 0);
        }
        catch (SocketException)
        {
            // Reset or closed by the peer: treat like silence instead of inventing evidence.
        }
        catch (ObjectDisposedException)
        {
        }

        var evidence = received == 0
            ? VegaEvidence.NoGreeting
            : buffer.AsSpan(0, received).StartsWith(AdbCommandWord) ? VegaEvidence.AdbGreeting : VegaEvidence.NotAdb;
        return (evidence, received);
    }

    private static async Task<IPAddress?> ResolveAsync(string host, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(host, out var literal)) return literal;
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
            return addresses.FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork);
        }
        catch (SocketException)
        {
            return null;
        }
    }

    private static VegaProbeState MapFailure(SocketError error) => error switch
    {
        SocketError.ConnectionRefused => VegaProbeState.Refused,
        SocketError.TimedOut => VegaProbeState.TimedOut,
        SocketError.HostNotFound => VegaProbeState.Unresolved,
        _ => VegaProbeState.Unreachable
    };

    private static TimeSpan Validate(TimeSpan value, string parameterName) =>
        value > TimeSpan.Zero && value <= TimeSpan.FromSeconds(30)
            ? value
            : throw new ArgumentOutOfRangeException(parameterName);
}
