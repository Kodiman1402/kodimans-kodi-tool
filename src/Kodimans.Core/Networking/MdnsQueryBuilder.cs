using System.Buffers.Binary;
using System.Text;

namespace Kodimans.Core.Networking;

/// <summary>
/// Baut eine mDNS-Anfrage (PTR-Fragen für die angegebenen Diensttypen). Die Anfrage
/// enthält nur Dienstnamen, keine Geräte-, Benutzer- oder Zugangsdaten.
/// </summary>
public static class MdnsQueryBuilder
{
    public const int MaximumServiceTypes = 8;

    /// <summary>Erzeugt eine Anfrage ohne Antwortdatensätze (ID 0, keine Flags).</summary>
    public static byte[] Build(IEnumerable<string> serviceTypes)
    {
        ArgumentNullException.ThrowIfNull(serviceTypes);
        var distinct = new List<string>();
        foreach (var serviceType in serviceTypes)
        {
            if (!IsValidServiceType(serviceType) ||
                distinct.Exists(item => string.Equals(item, serviceType, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("Diensttyp ist ungültig oder doppelt.", nameof(serviceTypes));
            }

            distinct.Add(serviceType);
        }

        if (distinct.Count == 0 || distinct.Count > MaximumServiceTypes)
        {
            throw new ArgumentOutOfRangeException(nameof(serviceTypes));
        }

        using var stream = new MemoryStream();
        Span<byte> header = stackalloc byte[12];
        header.Clear();
        BinaryPrimitives.WriteUInt16BigEndian(header[4..], (ushort)distinct.Count);
        stream.Write(header);

        Span<byte> question = stackalloc byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(question, 12);
        BinaryPrimitives.WriteUInt16BigEndian(question[2..], 1);
        foreach (var serviceType in distinct)
        {
            foreach (var label in serviceType.Split('.'))
            {
                var bytes = Encoding.ASCII.GetBytes(label);
                stream.WriteByte((byte)bytes.Length);
                stream.Write(bytes);
            }

            stream.WriteByte(0);
            stream.Write(question);
        }

        return stream.ToArray();
    }

    /// <summary>Akzeptiert ausschließlich drei Abschnitte der Form <c>_dienst._tcp.local</c>.</summary>
    public static bool IsValidServiceType(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MdnsMessageReader.MaximumNameLength)
        {
            return false;
        }

        var labels = value.Split('.');
        if (labels.Length != 3 || !string.Equals(labels[2], "local", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var service = labels[0];
        if (service.Length is < 2 or > 32 || service[0] != '_' ||
            !service[1..].All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
        {
            return false;
        }

        return string.Equals(labels[1], "_tcp", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(labels[1], "_udp", StringComparison.OrdinalIgnoreCase);
    }
}
