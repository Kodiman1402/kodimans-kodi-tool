using System.Buffers.Binary;
using System.Net;
using System.Text;

namespace Kodimans.Core.Networking;

/// <summary>Ausgewertete mDNS-Ressourcentypen. Alle anderen Typen werden übersprungen.</summary>
public enum MdnsRecordType : ushort
{
    Address = 1,
    Pointer = 12,
    Text = 16,
    AddressV6 = 28,
    Service = 33,
}

/// <summary>
/// Ein einzelner mDNS-Ressourcensatz, auf die für die Geräteerkennung nötigen Felder
/// reduziert. TXT-Inhalte (etwa Pfade oder Schlüssel) werden verworfen, nur gezählt.
/// </summary>
public sealed record MdnsResourceRecord
{
    public required MdnsRecordType Type { get; init; }

    /// <summary>Name des Datensatzes: bei PTR der Diensttyp, sonst Instanz- oder Hostname.</summary>
    public required string Name { get; init; }

    /// <summary>Zielname bei PTR und SRV.</summary>
    public string? Target { get; init; }

    public int Priority { get; init; }

    public int Weight { get; init; }

    public int Port { get; init; }

    public IPAddress? Address { get; init; }

    /// <summary>Anzahl der TXT-Einträge; deren Inhalt wird nicht übernommen.</summary>
    public int TextEntries { get; init; }

    public override string ToString() => "mDNS-Ressourcensatz";
}

/// <summary>
/// Eine geprüfte mDNS-Antwort. Ein gültiges Paket belegt nur die Form, nicht den
/// Absender: Es kann von jedem Rechner im Netz stammen.
/// </summary>
public sealed record MdnsMessage(IReadOnlyList<MdnsResourceRecord> Records)
{
    public override string ToString() => "mDNS-Nachricht";
}

/// <summary>
/// Liest mDNS-Antworten (DNS-Nachrichtenformat nach RFC 1035/6762) streng und ohne
/// Namensauflösung: ausschließlich Antworten (QR = 1) ohne Opcode, Kürzung oder
/// Fehlercode, nur Klasse IN, mit begrenzten Paket-, Namens-, Label- und
/// Sprunglängen für die Namenskompression.
/// </summary>
public static class MdnsMessageReader
{
    public const int MaximumDatagramBytes = 9000;
    public const int MaximumRecords = 256;
    public const int MaximumNameLength = 255;
    public const int MaximumLabelLength = 63;
    public const int MaximumCompressionJumps = 8;
    public const int MaximumTextEntries = 64;

    private const int HeaderBytes = 12;
    private const int RecordHeaderBytes = 10;

    private static readonly UTF8Encoding s_utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Liest eine Antwort vollständig; bei jedem Verstoß gegen die Form ist das Ergebnis <c>false</c>.</summary>
    public static bool TryRead(ReadOnlySpan<byte> datagram, out MdnsMessage? message)
    {
        message = null;
        if (datagram.Length < HeaderBytes || datagram.Length > MaximumDatagramBytes)
        {
            return false;
        }

        var flags = BinaryPrimitives.ReadUInt16BigEndian(datagram[2..]);
        // Nur Antworten (QR = 1), Standard-Opcode, ungekürzt und Fehlercode 0.
        if ((flags & 0x8000) == 0 || (flags & 0x7800) != 0 || (flags & 0x0200) != 0 || (flags & 0x000F) != 0)
        {
            return false;
        }

        int questions = BinaryPrimitives.ReadUInt16BigEndian(datagram[4..]);
        int answers = BinaryPrimitives.ReadUInt16BigEndian(datagram[6..]);
        int authorities = BinaryPrimitives.ReadUInt16BigEndian(datagram[8..]);
        int additionals = BinaryPrimitives.ReadUInt16BigEndian(datagram[10..]);
        if (questions > MaximumRecords || answers + authorities + additionals > MaximumRecords)
        {
            return false;
        }

        var offset = HeaderBytes;
        for (var index = 0; index < questions; index++)
        {
            if (!TryReadName(datagram, ref offset, out _) || offset + 4 > datagram.Length)
            {
                return false;
            }

            offset += 4;
        }

        var records = new List<MdnsResourceRecord>(answers + authorities + additionals);
        for (var index = 0; index < answers + authorities + additionals; index++)
        {
            if (!TryReadRecord(datagram, ref offset, out var record))
            {
                return false;
            }

            if (record is not null)
            {
                records.Add(record);
            }
        }

        message = new MdnsMessage(records);
        return true;
    }

    private static bool TryReadRecord(ReadOnlySpan<byte> data, ref int offset, out MdnsResourceRecord? record)
    {
        record = null;
        if (!TryReadName(data, ref offset, out var name) || offset + RecordHeaderBytes > data.Length)
        {
            return false;
        }

        var type = (MdnsRecordType)BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
        var recordClass = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 2)..]);
        var length = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 8)..]);
        if ((recordClass & 0x7FFF) != 1)
        {
            // Nur Klasse IN; das Cache-Flush-Bit (0x8000) ist bei mDNS zulässig.
            return false;
        }

        offset += RecordHeaderBytes;
        if (length > data.Length - offset)
        {
            return false;
        }

        var end = offset + length;
        switch (type)
        {
            case MdnsRecordType.Pointer:
                if (!TryReadName(data, ref offset, out var target) || offset != end)
                {
                    return false;
                }

                record = new MdnsResourceRecord { Type = type, Name = name, Target = target };
                break;

            case MdnsRecordType.Service:
                if (length < 7)
                {
                    return false;
                }

                var priority = BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
                var weight = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 2)..]);
                var port = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 4)..]);
                offset += 6;
                if (!TryReadName(data, ref offset, out var host) || offset != end)
                {
                    return false;
                }

                record = new MdnsResourceRecord
                {
                    Type = type,
                    Name = name,
                    Target = host,
                    Priority = priority,
                    Weight = weight,
                    Port = port,
                };
                break;

            case MdnsRecordType.Address:
                if (length != 4)
                {
                    return false;
                }

                record = new MdnsResourceRecord { Type = type, Name = name, Address = new IPAddress(data.Slice(offset, 4)) };
                break;

            case MdnsRecordType.AddressV6:
                if (length != 16)
                {
                    return false;
                }

                record = new MdnsResourceRecord { Type = type, Name = name, Address = new IPAddress(data.Slice(offset, 16)) };
                break;

            case MdnsRecordType.Text:
                {
                    var entries = 0;
                    var position = offset;
                    while (position < end)
                    {
                        var entryLength = data[position];
                        if (position + 1 + entryLength > end || ++entries > MaximumTextEntries)
                        {
                            return false;
                        }

                        position += 1 + entryLength;
                    }

                    record = new MdnsResourceRecord { Type = type, Name = name, TextEntries = entries };
                    break;
                }

            default:
                // Unbekannte Typen werden übersprungen, aber nur innerhalb der angegebenen Länge.
                break;
        }

        offset = end;
        return true;
    }

    private static bool TryReadName(ReadOnlySpan<byte> data, ref int offset, out string name)
    {
        name = string.Empty;
        var position = offset;
        var jumps = 0;
        var endPosition = -1;
        var builder = new StringBuilder(32);
        var length = 0;
        while (true)
        {
            if (position >= data.Length)
            {
                return false;
            }

            var labelLength = data[position];
            if (labelLength == 0)
            {
                position++;
                break;
            }

            if ((labelLength & 0xC0) == 0xC0)
            {
                if (position + 1 >= data.Length || ++jumps > MaximumCompressionJumps)
                {
                    return false;
                }

                var pointer = ((labelLength & 0x3F) << 8) | data[position + 1];
                if (pointer >= position)
                {
                    // Zeiger müssen auf frühere Bytes zeigen; Vorwärts- und Selbstverweise sind ungültig.
                    return false;
                }

                endPosition = endPosition < 0 ? position + 2 : endPosition;
                position = pointer;
                continue;
            }

            if ((labelLength & 0xC0) != 0 || labelLength > MaximumLabelLength)
            {
                return false;
            }

            position++;
            if (labelLength > data.Length - position)
            {
                return false;
            }

            var labelBytes = data.Slice(position, labelLength);
            if (!IsAcceptableLabel(labelBytes))
            {
                return false;
            }

            string label;
            try
            {
                label = s_utf8.GetString(labelBytes);
            }
            catch (DecoderFallbackException)
            {
                return false;
            }

            length += label.Length + 1;
            if (length > MaximumNameLength)
            {
                return false;
            }

            if (builder.Length > 0)
            {
                builder.Append('.');
            }

            builder.Append(label);
            position += labelLength;
        }

        offset = endPosition >= 0 ? endPosition : position;
        name = builder.ToString();
        return true;
    }

    private static bool IsAcceptableLabel(ReadOnlySpan<byte> label)
    {
        foreach (var value in label)
        {
            if (value < 0x20 || value == 0x7F)
            {
                return false;
            }
        }

        return true;
    }
}
