using System.Text.Json;

namespace Kodimans.Core.Networking;

/// <summary>
/// Prüft JSON-RPC-Notifications einer Kodi-WebSocket-Sitzung nach einer festen,
/// engen Form: Objekt mit genau <c>jsonrpc</c> = <c>"2.0"</c>, <c>method</c> und
/// optional <c>params</c> (Objekt oder Array). Antworten mit <c>id</c>, unbekannte
/// Felder, doppelte Felder und ungültige Methodennamen werden abgelehnt.
/// </summary>
/// <remarks>
/// Nutzdaten werden nur syntaktisch begrenzt (Tiefe, Form) und nicht inhaltlich
/// ausgewertet. Ein erfolgreiches Ergebnis belegt nur die Form der Nachricht,
/// nicht deren Herkunft oder Echtheit des Absenders.
/// </remarks>
public static class KodiNotificationParser
{
    public const int MaximumMethodLength = 64;
    public const int MaximumSegmentLength = 32;
    public const int MaximumDepth = 8;

    private static readonly string[] s_allowedFields = ["jsonrpc", "method", "params"];

    public static bool TryParse(ReadOnlyMemory<byte> payload, out KodiNotification? notification)
    {
        notification = null;
        if (payload.IsEmpty)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(payload, new JsonDocumentOptions { MaxDepth = MaximumDepth });
            if (!TryReadMethod(document.RootElement, out var method))
            {
                return false;
            }

            notification = new KodiNotification(method);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            // Ungültiges UTF-8 kann in System.Text.Json als InvalidOperationException enden.
            return false;
        }
    }

    /// <summary>Erlaubt ASCII-Buchstaben und Ziffern in durch Punkte getrennten Abschnitten, z. B. <c>Player.OnPlay</c>.</summary>
    public static bool IsValidMethodName(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaximumMethodLength)
        {
            return false;
        }

        var separators = 0;
        var segment = 0;
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == '.')
            {
                if (segment == 0 || segment > MaximumSegmentLength)
                {
                    return false;
                }

                separators++;
                segment = 0;
                continue;
            }

            if (!char.IsAsciiLetterOrDigit(character) || (segment == 0 && !char.IsAsciiLetter(character)))
            {
                return false;
            }

            segment++;
        }

        return segment is > 0 and <= MaximumSegmentLength && separators > 0;
    }

    private static bool TryReadMethod(JsonElement root, out string method)
    {
        method = string.Empty;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
        {
            if (Array.IndexOf(s_allowedFields, property.Name) < 0 || !seen.Add(property.Name))
            {
                return false;
            }
        }

        if (!root.TryGetProperty("jsonrpc", out var version) ||
            version.ValueKind != JsonValueKind.String ||
            !string.Equals(version.GetString(), "2.0", StringComparison.Ordinal) ||
            root.TryGetProperty("id", out _) ||
            !root.TryGetProperty("method", out var name) ||
            name.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var value = name.GetString();
        if (!IsValidMethodName(value))
        {
            return false;
        }

        if (root.TryGetProperty("params", out var parameters) &&
            parameters.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
        {
            return false;
        }

        method = value!;
        return true;
    }
}
