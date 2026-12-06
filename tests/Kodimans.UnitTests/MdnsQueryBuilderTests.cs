using System.Buffers.Binary;
using System.Text;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class MdnsQueryBuilderTests
{
    [Fact]
    public void AnfrageEnthaeltAlleKodiDiensttypen()
    {
        var query = MdnsQueryBuilder.Build(KodiDiscoveryServiceType.All);

        Assert.Equal(0, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(2)));
        Assert.Equal(3, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(4)));
        Assert.Equal(0, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(6)));
        Assert.Equal(KodiDiscoveryServiceType.All, ReadQuestionNames(query));
    }

    private static IReadOnlyList<string> ReadQuestionNames(byte[] query)
    {
        var names = new List<string>();
        var offset = 12;
        var count = BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(4));
        for (var index = 0; index < count; index++)
        {
            var labels = new List<string>();
            while (query[offset] != 0)
            {
                var length = query[offset];
                labels.Add(Encoding.ASCII.GetString(query, offset + 1, length));
                offset += 1 + length;
            }

            offset += 1 + 4;
            names.Add(string.Join('.', labels));
        }

        return names;
    }

    [Fact]
    public void FrageTraegtPtrTypUndKlasseIn()
    {
        var query = MdnsQueryBuilder.Build([KodiDiscoveryServiceType.EventServer]);

        Assert.Equal(12, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(query.Length - 4)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(query.Length - 2)));
        Assert.Equal(0, query[^5]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("xbmc")]
    [InlineData("_xbmc-jsonrpc-h._tcp")]
    [InlineData("http._tcp.local")]
    [InlineData("_._tcp.local")]
    [InlineData("_xbmc-jsonrpc-h._sctp.local")]
    [InlineData("_xbmc-jsonrpc-h._tcp.example")]
    [InlineData("_xbmc jsonrpc._tcp.local")]
    [InlineData("_xbmc-jsonrpc-h-x-x-x-x-x-x-x-x-x-x._tcp.local")]
    public void UngueltigerDiensttypWirdAbgelehnt(string serviceType)
    {
        Assert.False(MdnsQueryBuilder.IsValidServiceType(serviceType));
        Assert.Throws<ArgumentException>(() => MdnsQueryBuilder.Build([serviceType]));
    }

    [Fact]
    public void DoppelterDiensttypWirdAbgelehnt() =>
        Assert.Throws<ArgumentException>(() => MdnsQueryBuilder.Build(
            [KodiDiscoveryServiceType.JsonRpcWithAuthentication, "_XBMC-JSONRPC-H._tcp.local"]));

    [Fact]
    public void LeereListeWirdAbgelehnt() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MdnsQueryBuilder.Build([]));

    [Fact]
    public void ZuVieleDiensttypenWerdenAbgelehnt()
    {
        var types = Enumerable.Range(0, MdnsQueryBuilder.MaximumServiceTypes + 1).Select(index => $"_x{index}._tcp.local").ToArray();

        Assert.Throws<ArgumentOutOfRangeException>(() => MdnsQueryBuilder.Build(types));
    }

    [Fact]
    public void BekannteDiensttypenWerdenErkannt()
    {
        Assert.True(KodiDiscoveryServiceType.IsKnown(KodiDiscoveryServiceType.JsonRpcWithoutAuthentication));
        Assert.False(KodiDiscoveryServiceType.IsKnown("_http._tcp.local"));
        Assert.False(KodiDiscoveryServiceType.IsKnown(null));
        Assert.True(KodiDiscoveryServiceType.RequiresAuthentication(KodiDiscoveryServiceType.JsonRpcWithAuthentication));
        Assert.False(KodiDiscoveryServiceType.RequiresAuthentication(KodiDiscoveryServiceType.JsonRpcWithoutAuthentication));
    }
}
