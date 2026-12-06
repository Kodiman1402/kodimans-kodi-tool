using System.Buffers.Binary;
using System.Net;
using System.Text;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class KodiMdnsDiscoveryTests
{
    private const string ServiceType = KodiDiscoveryServiceType.JsonRpcWithAuthentication;
    private const string Instance = "Wohnzimmer." + ServiceType;
    private const string Host = "kodi.local";

    [Fact]
    public async Task DienstWirdAusAntwortGelesen()
    {
        var response = MdnsPacket.Response(
            MdnsPacket.Pointer(ServiceType, Instance),
            MdnsPacket.Service(Instance, 9090, Host),
            MdnsPacket.Address(Host, "192.0.2.20"));
        await using var responder = new LoopbackUdpResponder(_ => [response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(600));

        var result = await discovery.DiscoverAsync();

        Assert.Equal(KodiDiscoveryState.Completed, result.State);
        var service = Assert.Single(result.Services);
        Assert.Equal(ServiceType, service.ServiceType);
        Assert.Equal("Wohnzimmer", service.InstanceName);
        Assert.Equal(Host, service.HostName);
        Assert.Equal(9090, service.Port);
        Assert.True(service.RequiresAuthentication);
        Assert.Equal(new[] { IPAddress.Parse("192.0.2.20") }, service.Addresses);
    }

    [Fact]
    public async Task AnfrageEnthaeltKodiDiensttypen()
    {
        await using var responder = new LoopbackUdpResponder(_ => null);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(300));

        await discovery.DiscoverAsync();
        var queries = await WaitForQueriesAsync(responder);

        var query = Assert.Single(queries);
        var text = Encoding.ASCII.GetString(query);
        Assert.Equal(3, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(4)));
        Assert.Contains("_xbmc-jsonrpc-h", text, StringComparison.Ordinal);
        Assert.Contains("_xbmc-events", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AntwortOhneDienstbeschreibungWirdVerworfen()
    {
        var response = MdnsPacket.Response(MdnsPacket.Pointer(ServiceType, Instance));
        await using var responder = new LoopbackUdpResponder(_ => [response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(500));

        var result = await discovery.DiscoverAsync();

        Assert.Equal(KodiDiscoveryState.Completed, result.State);
        Assert.Empty(result.Services);
    }

    [Fact]
    public async Task UnbekannterDiensttypWirdIgnoriert()
    {
        var response = MdnsPacket.Response(
            MdnsPacket.Pointer("_http._tcp.local", "Router._http._tcp.local"),
            MdnsPacket.Service("Router._http._tcp.local", 80, "router.local"));
        await using var responder = new LoopbackUdpResponder(_ => [response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(500));

        var result = await discovery.DiscoverAsync();

        Assert.Empty(result.Services);
    }

    [Fact]
    public async Task ZweiDiensteWerdenGelesen()
    {
        var second = "Schlafzimmer." + KodiDiscoveryServiceType.JsonRpcWithoutAuthentication;
        var response = MdnsPacket.Response(
            MdnsPacket.Pointer(ServiceType, Instance),
            MdnsPacket.Pointer(KodiDiscoveryServiceType.JsonRpcWithoutAuthentication, second),
            MdnsPacket.Service(Instance, 9090, Host),
            MdnsPacket.Service(second, 8080, "kodi2.local"));
        await using var responder = new LoopbackUdpResponder(_ => [response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(600));

        var result = await discovery.DiscoverAsync();

        Assert.Equal(2, result.Services.Count);
        Assert.Contains(result.Services, service => service.Port == 9090 && service.RequiresAuthentication);
        Assert.Contains(result.Services, service => service.Port == 8080 && !service.RequiresAuthentication);
    }

    [Fact]
    public async Task DoppelteAntwortWirdEinmalGelesen()
    {
        var response = MdnsPacket.Response(
            MdnsPacket.Pointer(ServiceType, Instance),
            MdnsPacket.Service(Instance, 9090, Host));
        await using var responder = new LoopbackUdpResponder(_ => [response, response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(600));

        var result = await discovery.DiscoverAsync();

        Assert.Single(result.Services);
    }

    [Fact]
    public async Task AntwortOhneAdressenLiefertLeereAdressliste()
    {
        var response = MdnsPacket.Response(
            MdnsPacket.Pointer(ServiceType, Instance),
            MdnsPacket.Service(Instance, 8080, Host));
        await using var responder = new LoopbackUdpResponder(_ => [response]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(500));

        var result = await discovery.DiscoverAsync();

        Assert.Empty(Assert.Single(result.Services).Addresses);
    }

    [Fact]
    public async Task UngueltigeAntwortWirdIgnoriert()
    {
        var broken = MdnsPacket.Header(0x0000, 0, 0, 0, 0);
        await using var responder = new LoopbackUdpResponder(_ => [broken]);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(300));

        var result = await discovery.DiscoverAsync();

        Assert.Equal(KodiDiscoveryState.Completed, result.State);
        Assert.Empty(result.Services);
    }

    [Fact]
    public async Task OhneAntwortBleibtDasErgebnisLeer()
    {
        await using var responder = new LoopbackUdpResponder(_ => null);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromMilliseconds(200));

        var result = await discovery.DiscoverAsync();

        Assert.Equal(KodiDiscoveryState.Completed, result.State);
        Assert.Empty(result.Services);
    }

    [Fact]
    public async Task AbbruchMeldetCancelled()
    {
        await using var responder = new LoopbackUdpResponder(_ => null);
        var discovery = new KodiMdnsDiscovery(responder.EndPoint, TimeSpan.FromSeconds(5));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));

        var result = await discovery.DiscoverAsync(cancellation.Token);

        Assert.Equal(KodiDiscoveryState.Cancelled, result.State);
        Assert.Empty(result.Services);
    }

    [Fact]
    public void UngueltigesZeitfensterWirdAbgelehnt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KodiMdnsDiscovery(null, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new KodiMdnsDiscovery(null, TimeSpan.FromSeconds(31)));
    }

    [Fact]
    public void UngueltigesZielWirdAbgelehnt() =>
        Assert.Throws<ArgumentException>(() => new KodiMdnsDiscovery(new IPEndPoint(IPAddress.IPv6Loopback, 5353)));

    private static async Task<IReadOnlyList<byte[]>> WaitForQueriesAsync(LoopbackUdpResponder responder)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (responder.Queries.Count > 0)
            {
                return responder.Queries;
            }

            await Task.Delay(20);
        }

        return responder.Queries;
    }
}
