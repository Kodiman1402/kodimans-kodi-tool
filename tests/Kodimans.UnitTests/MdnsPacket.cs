using System.Buffers.Binary;
using System.Net;
using System.Text;

namespace Kodimans.UnitTests;

/// <summary>Baut mDNS-Pakete für Tests. Nur für Loopback-Prüfungen gedacht, keine Produktionshilfe.</summary>
internal static class MdnsPacket
{
    public static byte[] Name(string value)
    {
        using var stream = new MemoryStream();
        foreach (var label in value.Split('.'))
        {
            var bytes = Encoding.UTF8.GetBytes(label);
            stream.WriteByte((byte)bytes.Length);
            stream.Write(bytes);
        }

        stream.WriteByte(0);
        return stream.ToArray();
    }

    public static byte[] Header(ushort flags, ushort questions, ushort answers, ushort authorities, ushort additionals)
    {
        var header = new byte[12];
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), flags);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), questions);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(6), answers);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(8), authorities);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(10), additionals);
        return header;
    }

    public static byte[] Record(string name, ushort type, byte[] data, ushort recordClass = 1, uint ttl = 120)
    {
        using var stream = new MemoryStream();
        stream.Write(Name(name));
        Span<byte> header = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(header, type);
        BinaryPrimitives.WriteUInt16BigEndian(header[2..], recordClass);
        BinaryPrimitives.WriteUInt32BigEndian(header[4..], ttl);
        BinaryPrimitives.WriteUInt16BigEndian(header[8..], (ushort)data.Length);
        stream.Write(header);
        stream.Write(data);
        return stream.ToArray();
    }

    public static byte[] Pointer(string serviceType, string instance) =>
        Record(serviceType, 12, Name(instance));

    public static byte[] Service(string instance, int port, string target)
    {
        var name = Name(target);
        var data = new byte[6 + name.Length];
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(4), (ushort)port);
        name.CopyTo(data, 6);
        return Record(instance, 33, data);
    }

    public static byte[] Address(string host, string address)
    {
        var bytes = IPAddress.Parse(address).GetAddressBytes();
        return Record(host, (ushort)(bytes.Length == 4 ? 1 : 28), bytes);
    }

    public static byte[] Text(string name, params string[] entries)
    {
        using var stream = new MemoryStream();
        foreach (var entry in entries)
        {
            var bytes = Encoding.UTF8.GetBytes(entry);
            stream.WriteByte((byte)bytes.Length);
            stream.Write(bytes);
        }

        return Record(name, 16, stream.ToArray());
    }

    public static byte[] Response(params byte[][] records) => Response(records.Length, 0, records);

    public static byte[] Response(int answers, int additionals, params byte[][] records)
    {
        using var stream = new MemoryStream();
        stream.Write(Header(0x8400, 0, (ushort)answers, 0, (ushort)additionals));
        foreach (var record in records)
        {
            stream.Write(record);
        }

        return stream.ToArray();
    }
}
