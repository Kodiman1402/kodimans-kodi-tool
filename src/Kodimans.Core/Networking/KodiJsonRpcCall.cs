using System.Text.Json;

namespace Kodimans.Core.Networking;

/// <summary>Fester Ausgang einer JSON-RPC-Anfrage über die WebSocket-Sitzung; enthält keine Servertexte.</summary>
public enum KodiJsonRpcCallOutcome
{
    Result,
    ErrorResponse,
    InvalidResponse,
    Timeout,
    ClosedByServer,
    MessageTooLarge,
    InvalidMessage,
    TransportError,
    NotConnected,
}

/// <summary>
/// Formal geprüfte Antwort. <c>ResultText</c> enthält höchstens eine kurze Zeichenkette,
/// <c>ErrorCode</c> nur den ganzzahligen Fehlercode.
/// </summary>
public sealed record KodiJsonRpcResponse(KodiJsonRpcCallOutcome Outcome, int? ErrorCode, string? ResultText);

/// <summary>
/// Ergebnis einer Anfrage. Während der Anfrage empfangene Notifications bleiben in
/// <see cref="Notifications"/> erhalten, statt unbemerkt verloren zu gehen.
/// </summary>
public sealed record KodiJsonRpcCallResult(KodiJsonRpcCallOutcome Outcome, int? ErrorCode = null, string? ResultText = null)
{
    public IReadOnlyList<KodiNotification> Notifications { get; init; } = Array.Empty<KodiNotification>();
}

/// <summary>
/// Prüft JSON-RPC-Antworten nach einer festen, engen Form: Objekt mit genau
/// <c>jsonrpc</c> = <c>"2.0"</c>, der erwarteten <c>id</c> und genau einem von
/// <c>result</c> oder <c>error</c>. Unbekannte oder doppelte Felder, fremde IDs und
/// fehlerhafte Formen werden abgelehnt.
/// </summary>
/// <remarks>
/// Aus <c>error</c> wird ausschließlich der ganzzahlige Code übernommen; Servertexte
/// (etwa <c>message</c> oder <c>data</c>) werden weder gespeichert noch weitergegeben.
/// Aus <c>result</c> wird nur eine kurze Zeichenkette (höchstens
/// <see cref="MaximumResultTextLength"/> Zeichen, ohne Steuerzeichen) übernommen, damit
/// der Aufrufer etwa das <c>pong</c> von <c>JSONRPC.Ping</c> prüfen kann. Strukturierte
/// Nutzdaten bleiben bewusst unzugänglich.
/// </remarks>
public static class KodiJsonRpcResponseParser
{
    public const int MaximumDepth = 8;
    public const int MaximumResultTextLength = 64;

    private static readonly string[] s_allowedFields = ["jsonrpc", "id", "result", "error"];

    public static bool TryParse(ReadOnlyMemory<byte> payload, long expectedId, out KodiJsonRpcResponse? response)
    {
        response = null;
        if (payload.IsEmpty)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(payload, new JsonDocumentOptions { MaxDepth = MaximumDepth });
            return TryRead(document.RootElement, expectedId, out response);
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

    private static bool TryRead(JsonElement root, long expectedId, out KodiJsonRpcResponse? response)
    {
        response = null;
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
            !root.TryGetProperty("id", out var id) ||
            id.ValueKind != JsonValueKind.Number ||
            !id.TryGetInt64(out var parsedId) ||
            parsedId != expectedId)
        {
            return false;
        }

        var hasResult = root.TryGetProperty("result", out var result);
        var hasError = root.TryGetProperty("error", out var error);
        if (hasResult == hasError)
        {
            return false;
        }

        if (hasResult)
        {
            response = new(KodiJsonRpcCallOutcome.Result, null, ReadResultText(result));
            return true;
        }

        if (error.ValueKind != JsonValueKind.Object || !TryReadErrorCode(error, out var code))
        {
            return false;
        }

        response = new(KodiJsonRpcCallOutcome.ErrorResponse, code, null);
        return true;
    }

    private static string? ReadResultText(JsonElement result)
    {
        if (result.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = result.GetString();
        if (value is null || value.Length > MaximumResultTextLength)
        {
            return null;
        }

        foreach (var character in value)
        {
            if (char.IsControl(character))
            {
                return null;
            }
        }

        return value;
    }

    private static bool TryReadErrorCode(JsonElement error, out int code)
    {
        code = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in error.EnumerateObject())
        {
            if (property.Name is not ("code" or "message" or "data") || !seen.Add(property.Name))
            {
                return false;
            }
        }

        return error.TryGetProperty("code", out var value) &&
            value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out code);
    }
}
