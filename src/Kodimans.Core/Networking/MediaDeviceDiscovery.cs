using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Kodimans.Core.Networking;

/// <summary>
/// Einmalige, ausdrücklich gestartete SSDP-Suche nach Geräten, die den DIAL-Dienst ankündigen
/// (üblich für Fire-TV-Geräte). Gesendet wird genau eine <c>M-SEARCH</c>-Anfrage an die
/// SSDP-Gruppenadresse; danach wird ein festes Zeitfenster lang gesammelt. Es wird keine
/// Verbindung aufgebaut, keine Gerätebeschreibung geladen, nichts wiederholt und nichts gespeichert.
/// Grenzen: SSDP bleibt im eigenen Subnetz; ein Absender kann jede Angabe behaupten; ein Gerät,
/// das DIAL nicht ankündigt, wird nicht gefunden.
/// </summary>
public sealed class MediaDeviceDiscovery
{
    public const int DefaultPort = 1900;
    public const int MaximumCandidates = 32;
    public const string DialServiceType = "urn:dial-multiscreen-org:service:dial:1";

    private static readonly IPAddress MulticastGroup = IPAddress.Parse("239.255.255.250");

    private readonly IPEndPoint target;
    private readonly TimeSpan window;

    /// <summary>
    /// <paramref name="target"/> erlaubt ein abweichendes Ziel (etwa für Prüfungen gegen einen
    /// lokalen Antwortgeber); Standard ist die SSDP-Gruppenadresse auf Port 1900.
    /// </summary>
    public MediaDeviceDiscovery(IPEndPoint? target = null, TimeSpan? window = null)
    {
        this.target = target ?? new IPEndPoint(MulticastGroup, DefaultPort);
        if (this.target.AddressFamily != AddressFamily.InterNetwork || this.target.Port is < 1 or > 65535)
        {
            throw new ArgumentException("Ziel muss eine IPv4-Adresse mit gültigem Port sein.", nameof(target));
        }

        this.window = window ?? TimeSpan.FromSeconds(3);
        if (this.window <= TimeSpan.Zero || this.window > TimeSpan.FromSeconds(30))
        {
            throw new ArgumentOutOfRangeException(nameof(window));
        }
    }

    /// <summary>
    /// Die feste Suchanfrage. Sie enthält keine Eingaben des Benutzers, keine Kennung und keine
    /// Zugangsdaten und sucht ausschließlich nach dem DIAL-Dienst.
    /// </summary>
    public static byte[] BuildSearchRequest() => Encoding.ASCII.GetBytes(
        "M-SEARCH * HTTP/1.1\r\n" +
        "HOST: 239.255.255.250:1900\r\n" +
        "MAN: \"ssdp:discover\"\r\n" +
        "MX: 3\r\n" +
        "ST: " + DialServiceType + "\r\n" +
        "\r\n");

    /// <summary>
    /// Sendet die Anfrage und wartet das Zeitfenster ab. Ein Sendefehler wird als
    /// <see cref="MediaDeviceDiscoveryState.Unreachable"/> gemeldet; ein leeres Ergebnis ist kein
    /// Beweis dafür, dass kein Gerät vorhanden ist.
    /// </summary>
    public async Task<MediaDeviceDiscoveryResult> DiscoverAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var socket = new UdpClient(AddressFamily.InterNetwork);
        socket.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        if (target.Address.Equals(MulticastGroup))
        {
            socket.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 2);
        }

        try
        {
            await socket.SendAsync(BuildSearchRequest(), target, cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException)
        {
            return new MediaDeviceDiscoveryResult(MediaDeviceDiscoveryState.Unreachable, []);
        }

        var candidates = new List<MediaDeviceCandidate>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(window);
        while (candidates.Count < MaximumCandidates)
        {
            UdpReceiveResult received;
            try
            {
                received = await socket.ReceiveAsync(limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }

            if (!SsdpResponseParser.TryParse(received.Buffer, out var response) || response is null)
            {
                continue;
            }

            if (!IsMediaService(response.ServiceType))
            {
                continue;
            }

            var address = received.RemoteEndPoint.Address;
            if (address.AddressFamily != AddressFamily.InterNetwork)
            {
                continue;
            }

            // Dieselbe Adresse kann mehrfach antworten; gemeldet wird sie einmal.
            if (!seen.Add(address + "|" + response.ServiceType))
            {
                continue;
            }

            candidates.Add(new MediaDeviceCandidate
            {
                Address = address,
                ServiceType = response.ServiceType,
                Server = response.Server,
                Usn = response.Usn,
                DetailsLocation = response.Location,
                Kind = MediaDeviceClassifier.Classify(null, null, response.Server),
            });
        }

        return new MediaDeviceDiscoveryResult(
            cancellationToken.IsCancellationRequested
                ? MediaDeviceDiscoveryState.Cancelled
                : MediaDeviceDiscoveryState.Completed,
            candidates);
    }

    /// <summary>Akzeptiert wird ausschließlich der angekündigte DIAL-Dienst.</summary>
    public static bool IsMediaService(string? serviceType) =>
        serviceType is not null && string.Equals(serviceType.Trim(), DialServiceType, StringComparison.OrdinalIgnoreCase);
}
