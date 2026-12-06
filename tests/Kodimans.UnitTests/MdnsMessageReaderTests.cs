using System.Buffers.Binary;
using System.Net;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class MdnsMessageReaderTests
{
    private const string ServiceType = "_xbmc-jsonrpc-h._tcp.local";
    private const string Instance = "Wohnzimmer." + ServiceType;
    private const string Host = "kodi.local";

    [Fact]
    public void AntwortMitPtrWirdGelesen()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Pointer(ServiceType, Instance));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        var record = Assert.Single(message!.Records);
        Assert.Equal(MdnsRecordType.Pointer, record.Type);
        Assert.Equal(ServiceType, record.Name);
        Assert.Equal(Instance, record.Target);
    }

    [Fact]
    public void AnfrageWirdNichtAlsAntwortAkzeptiert()
    {
        var packet = MdnsPacket.Header(0x0000, 0, 0, 0, 0);

        Assert.False(MdnsMessageReader.TryRead(packet, out var message));
        Assert.Null(message);
    }

    [Fact]
    public void DienstbeschreibungWirdMitPortUndZielGelesen()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Service(Instance, 9090, Host));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        var record = Assert.Single(message!.Records);
        Assert.Equal(MdnsRecordType.Service, record.Type);
        Assert.Equal(Instance, record.Name);
        Assert.Equal(Host, record.Target);
        Assert.Equal(9090, record.Port);
    }

    [Fact]
    public void AdressenWerdenGelesen()
    {
        var packet = MdnsPacket.Response(
            MdnsPacket.Address(Host, "192.0.2.20"),
            MdnsPacket.Address(Host, "fe80::1"));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        Assert.Equal(2, message!.Records.Count);
        Assert.Equal(IPAddress.Parse("192.0.2.20"), message.Records[0].Address);
        Assert.Equal(MdnsRecordType.AddressV6, message.Records[1].Type);
        Assert.Equal(16, message.Records[1].Address!.GetAddressBytes().Length);
    }

    [Fact]
    public void TextEintraegeWerdenNurGezaehlt()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Text(Instance, "path=/jsonrpc", "txtvers=1"));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        var record = Assert.Single(message!.Records);
        Assert.Equal(MdnsRecordType.Text, record.Type);
        Assert.Equal(2, record.TextEntries);
        Assert.Null(record.Target);
    }

    [Fact]
    public void UnbekannterTypWirdUebersprungen()
    {
        var packet = MdnsPacket.Response(
            MdnsPacket.Record(Host, 47, [0x00]),
            MdnsPacket.Address(Host, "192.0.2.20"));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        var record = Assert.Single(message!.Records);
        Assert.Equal(MdnsRecordType.Address, record.Type);
    }

    [Fact]
    public void NamenskompressionWirdAufgeloest()
    {
        var first = MdnsPacket.Record(ServiceType, 12, MdnsPacket.Name(Instance));
        var instanceOffset = 12 + MdnsPacket.Name(ServiceType).Length + 10;
        var second = MdnsPacket.Record(ServiceType, 12, [(byte)(0xC0 | (instanceOffset >> 8)), (byte)(instanceOffset & 0xFF)]);
        var packet = MdnsPacket.Response(first, second);

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        Assert.Equal(2, message!.Records.Count);
        Assert.All(message.Records, record => Assert.Equal(Instance, record.Target));
    }

    [Fact]
    public void CacheFlushBitIstZulaessig()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Record(Host, 1, [192, 168, 178, 20], recordClass: 0x8001));

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        Assert.Single(message!.Records);
    }

    [Fact]
    public void GekuerzteAntwortWirdAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(MdnsPacket.Header(0x8600, 0, 0, 0, 0), out _));

    [Fact]
    public void FehlercodeWirdAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(MdnsPacket.Header(0x8403, 0, 0, 0, 0), out _));

    [Fact]
    public void ErweiterterOpcodeWirdAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(MdnsPacket.Header(0x8C00, 0, 0, 0, 0), out _));

    [Fact]
    public void ZuKurzesPaketWirdAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(new byte[11], out _));

    [Fact]
    public void ZuGrossesPaketWirdAbgelehnt()
    {
        var packet = new byte[MdnsMessageReader.MaximumDatagramBytes + 1];
        MdnsPacket.Header(0x8400, 0, 0, 0, 0).CopyTo(packet, 0);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void AbgeschnittenesPaketWirdAbgelehnt()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Service(Instance, 9090, Host));

        Assert.False(MdnsMessageReader.TryRead(packet[..^3], out _));
    }

    [Fact]
    public void UngueltigeKlasseWirdAbgelehnt()
    {
        var packet = MdnsPacket.Response(MdnsPacket.Record(Host, 1, [192, 168, 1, 1], recordClass: 3));

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void ZuVieleRecordsWerdenAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(MdnsPacket.Header(0x8400, 0, 257, 0, 0), out _));

    [Fact]
    public void SelbstverweisWirdAbgelehnt()
    {
        var packet = Concat(MdnsPacket.Header(0x8400, 0, 1, 0, 0), [0xC0, 0x0C], RecordHeader(1, 4), [192, 168, 1, 1]);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void VorwaertsverweisWirdAbgelehnt()
    {
        var packet = Concat(MdnsPacket.Header(0x8400, 0, 1, 0, 0), [0xC0, 0x14], RecordHeader(1, 4), [192, 168, 1, 1]);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void AchtSpruengeWerdenAkzeptiert()
    {
        // Sieben Kettenglieder plus der Verweis auf die Kette ergeben genau das erlaubte Maß.
        var packet = PacketWithPointerChain(7);

        Assert.True(MdnsMessageReader.TryRead(packet, out var message));
        Assert.Equal(2, message!.Records.Count);
        Assert.All(message.Records, record => Assert.Equal("x", record.Name));
    }

    [Fact]
    public void NeunSpruengeWerdenAbgelehnt() =>
        Assert.False(MdnsMessageReader.TryRead(PacketWithPointerChain(8), out _));

    [Fact]
    public void UngueltigesUtf8WirdAbgelehnt()
    {
        var packet = Concat(MdnsPacket.Header(0x8400, 0, 1, 0, 0), [0x02, 0xC3, 0x28, 0x00], RecordHeader(1, 4), [192, 168, 1, 1]);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void SteuerzeichenWirdAbgelehnt()
    {
        var packet = Concat(MdnsPacket.Header(0x8400, 0, 1, 0, 0), [0x01, 0x01, 0x00], RecordHeader(1, 4), [192, 168, 1, 1]);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void ErweitertesLabelWirdAbgelehnt()
    {
        var packet = Concat(MdnsPacket.Header(0x8400, 0, 1, 0, 0), [0x40, 0x00], RecordHeader(1, 4), [192, 168, 1, 1]);

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    [Fact]
    public void PtrMitUeberschuessigerLaengeWirdAbgelehnt()
    {
        var data = Concat(MdnsPacket.Name(Instance), [0x00]);
        var packet = MdnsPacket.Response(MdnsPacket.Record(ServiceType, 12, data));

        Assert.False(MdnsMessageReader.TryRead(packet, out _));
    }

    private static byte[] RecordHeader(ushort type, ushort length)
    {
        var header = new byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(header, type);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), 1);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), 60);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(8), length);
        return header;
    }

    private static byte[] PacketWithPointerChain(int pointers)
    {
        // Record 1 liefert das Label "x" bei Offset 12. Record 2 trägt als RDATA eine Kette
        // von <pointers> Zeigern, die jeweils auf das vorherige Element zeigen. Record 3
        // verweist auf den letzten Zeiger; damit entstehen <pointers> + 1 Sprünge.
        var bytes = new List<byte>(MdnsPacket.Header(0x8400, 0, 3, 0, 0));
        bytes.AddRange([0x01, (byte)'x', 0x00]);
        bytes.AddRange(RecordHeader(1, 4));
        bytes.AddRange([192, 168, 1, 1]);

        var chainStart = bytes.Count + 3 + 10;
        var chain = new List<int> { 12 };
        var chainBytes = new List<byte>();
        for (var index = 0; index < pointers; index++)
        {
            var target = chain[^1];
            chain.Add(chainStart + (2 * index));
            chainBytes.Add((byte)(0xC0 | (target >> 8)));
            chainBytes.Add((byte)(target & 0xFF));
        }

        bytes.AddRange([0x01, (byte)'y', 0x00]);
        bytes.AddRange(RecordHeader(47, (ushort)chainBytes.Count));
        bytes.AddRange(chainBytes);

        var nameTarget = chain[^1];
        bytes.Add((byte)(0xC0 | (nameTarget >> 8)));
        bytes.Add((byte)(nameTarget & 0xFF));
        bytes.AddRange(RecordHeader(1, 4));
        bytes.AddRange([192, 168, 1, 1]);
        return [.. bytes];
    }

    private static byte[] Concat(params byte[][] parts)
    {
        var result = new List<byte>();
        foreach (var part in parts)
        {
            result.AddRange(part);
        }

        return [.. result];
    }
}
