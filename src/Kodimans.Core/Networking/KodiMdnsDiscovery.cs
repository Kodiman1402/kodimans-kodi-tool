using System.Net;
using System.Net.Sockets;

namespace Kodimans.Core.Networking;

/// <summary>
/// Einmalige, ausdrücklich gestartete mDNS-Suche nach Kodis JSON-RPC-Diensten. Sie sendet
/// genau eine PTR-Anfrage und sammelt für ein festes Zeitfenster Antworten. Es wird keine
/// Verbindung zu gefundenen Geräten aufgebaut, nichts gespeichert und nichts protokolliert.
/// </summary>
public sealed class KodiMdnsDiscovery
{
    public const int DefaultPort = 5353;
    public const int MaximumServices = 32;

    private static readonly IPAddress MulticastGroup = IPAddress.Parse("224.0.0.251");

    private readonly IPEndPoint target;
    private readonly TimeSpan window;

    /// <summary>
    /// <paramref name="target"/> erlaubt ein abweichendes Ziel (etwa für Prüfungen gegen einen
    /// lokalen Antwortgeber); Standard ist die mDNS-Gruppenadresse auf Port 5353.
    /// </summary>
    public KodiMdnsDiscovery(IPEndPoint? target = null, TimeSpan? window = null)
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
    /// Sendet die Anfrage und wartet das Zeitfenster ab. Ein Abbruch des Aufrufers beendet
    /// die Suche sofort; ein Sendefehler wird als <see cref="KodiDiscoveryState.Unreachable"/> gemeldet.
    /// </summary>
    public async Task<KodiDiscoveryResult> DiscoverAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = MdnsQueryBuilder.Build(KodiDiscoveryServiceType.All);
        using var socket = new UdpClient(AddressFamily.InterNetwork);
        socket.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        if (target.Address.Equals(MulticastGroup))
        {
            socket.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 255);
        }

        try
        {
            await socket.SendAsync(query, target, cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException)
        {
            return new KodiDiscoveryResult(KodiDiscoveryState.Unreachable, []);
        }

        var collector = new ServiceCollector();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(window);
        while (collector.Count < MaximumServices)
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

            collector.Accept(received.Buffer);
        }

        return new KodiDiscoveryResult(
            cancellationToken.IsCancellationRequested ? KodiDiscoveryState.Cancelled : KodiDiscoveryState.Completed,
            collector.Build());
    }

    /// <summary>
    /// Führt PTR-, SRV-, Adress- und TXT-Datensätze über mehrere Antworten hinweg zusammen.
    /// Einträge ohne Dienstbeschreibung (PTR) oder ohne gültigen Port (SRV) werden verworfen.
    /// </summary>
    private sealed class ServiceCollector
    {
        private const int MaximumAddressesPerHost = 8;

        private readonly Dictionary<string, (string Host, int Port)> servicesByInstance = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<IPAddress>> addressesByHost = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<(string ServiceType, string InstanceName)> announcements = [];
        private readonly HashSet<string> seenInstances = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Anzahl der angekündigten Dienste, auch der noch unvollständigen.</summary>
        public int Count => announcements.Count;

        public void Accept(ReadOnlySpan<byte> datagram)
        {
            if (!MdnsMessageReader.TryRead(datagram, out var message) || message is null)
            {
                return;
            }

            foreach (var record in message.Records)
            {
                switch (record.Type)
                {
                    case MdnsRecordType.Pointer:
                        AcceptAnnouncement(record);
                        break;

                    case MdnsRecordType.Service:
                        if (record.Target is not null && record.Port is >= 1 and <= 65535 && IsUsableName(record.Target))
                        {
                            servicesByInstance[record.Name] = (record.Target, record.Port);
                        }

                        break;

                    case MdnsRecordType.Address:
                    case MdnsRecordType.AddressV6:
                        AcceptAddress(record);
                        break;
                }
            }
        }

        public IReadOnlyList<KodiDiscoveredService> Build()
        {
            var services = new List<KodiDiscoveredService>();
            foreach (var (serviceType, instanceName) in announcements)
            {
                if (services.Count >= MaximumServices)
                {
                    break;
                }

                if (!servicesByInstance.TryGetValue(instanceName + "." + serviceType, out var endpoint))
                {
                    // Ankündigung ohne Dienstbeschreibung: unvollständig, wird nicht gemeldet.
                    continue;
                }

                services.Add(new KodiDiscoveredService
                {
                    ServiceType = serviceType,
                    InstanceName = instanceName,
                    HostName = endpoint.Host,
                    Port = endpoint.Port,
                    Addresses = addressesByHost.TryGetValue(endpoint.Host, out var addresses) ? addresses.ToArray() : [],
                });
            }

            return services;
        }

        private void AcceptAnnouncement(MdnsResourceRecord record)
        {
            if (record.Target is null || !KodiDiscoveryServiceType.IsKnown(record.Name))
            {
                return;
            }

            var suffix = "." + record.Name;
            if (record.Target.Length <= suffix.Length ||
                !record.Target.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var instanceName = record.Target[..^suffix.Length];
            if (!IsUsableName(instanceName) || !seenInstances.Add(record.Target))
            {
                return;
            }

            announcements.Add((record.Name, instanceName));
        }

        private void AcceptAddress(MdnsResourceRecord record)
        {
            if (record.Address is null || !IsUsableName(record.Name))
            {
                return;
            }

            if (!addressesByHost.TryGetValue(record.Name, out var addresses))
            {
                addresses = [];
                addressesByHost[record.Name] = addresses;
            }

            if (addresses.Count < MaximumAddressesPerHost && !addresses.Contains(record.Address))
            {
                addresses.Add(record.Address);
            }
        }

        private static bool IsUsableName(string value) =>
            value.Length is > 0 and <= MdnsMessageReader.MaximumNameLength && !value.Any(char.IsControl);
    }
}
