using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Kodimans.App.Tests;

/// <summary>
/// Direkter JSON-RPC-Zugriff für die Vorbereitung der Wiedergabequelle und die Gegenprobe der
/// Lautstärke in den Live-Nachweisen. Er gehört nicht zur App-Fassade: Die Anwendung sendet
/// ausschließlich die freigegebenen Methoden, und ihre Anzeige nennt keinen Servertext.
/// </summary>
internal sealed class LiveKodiRpc : IDisposable
{
    private readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly Uri uri = new("http://127.0.0.1:8080/jsonrpc");
    private long id;

    public async Task<JsonElement> CallAsync(string method, object? parameters = null)
    {
        var next = Interlocked.Increment(ref id);
        var body = parameters is null
            ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, id = next })
            : JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters, id = next });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(uri, content);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (document.RootElement.TryGetProperty("error", out var error))
        {
            throw new InvalidOperationException(
                $"{method} wurde von der Testinstallation abgelehnt (Code {error.GetProperty("code").GetInt32()}).");
        }

        return document.RootElement.TryGetProperty("result", out var result) ? result.Clone() : default;
    }

    public async Task<int> ActivePlayerCountAsync() => (await CallAsync("Player.GetActivePlayers")).GetArrayLength();

    /// <summary>Liest die Lautstärke ausschließlich für die Gegenprobe; die App zeigt sie nie an.</summary>
    public async Task<int> VolumeAsync() =>
        (await CallAsync("Application.GetProperties", new { properties = new[] { "volume" } }))
            .GetProperty("volume").GetInt32();

    /// <summary>
    /// Liest die Wiedergabegeschwindigkeit des einzigen aktiven Players für die Gegenprobe
    /// (0 = pausiert, 1 = läuft). Liefert <c>null</c>, wenn kein oder mehr als ein Player aktiv ist
    /// oder die Eigenschaft nicht verfügbar ist; der Nachweis wertet das als „nicht abfragbar“.
    /// </summary>
    public async Task<int?> PlaybackSpeedAsync()
    {
        try
        {
            var players = await CallAsync("Player.GetActivePlayers");
            if (players.ValueKind != JsonValueKind.Array || players.GetArrayLength() != 1) return null;
            var playerId = players[0].GetProperty("playerid").GetInt32();
            var properties = await CallAsync("Player.GetProperties", new { playerid = playerId, properties = new[] { "speed" } });
            return properties.TryGetProperty("speed", out var speed) && speed.ValueKind == JsonValueKind.Number
                ? speed.GetInt32()
                : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Fingerabdruck der erreichten Instanz für den Wiederaufbau: dieselben festen Abfragen
    /// (Produktname, Version, Protokollversion) am selben Endpunkt. Eine kryptografische
    /// Gerätekennung bietet JSON-RPC nicht; verglichen wird deshalb die Antwort der Instanz.
    /// </summary>
    public async Task<string> IdentityAsync()
    {
        string application;
        try
        {
            application = (await CallAsync("Application.GetProperties", new { properties = new[] { "name", "version" } }))
                .GetRawText();
        }
        catch (InvalidOperationException)
        {
            // Die Testinstallation lehnt einzelne Eigenschaften ab; dann kennzeichnet nur die
            // Protokollantwort die Instanz. Der Bericht nennt diesen Fall ausdrücklich.
            application = "nicht abfragbar";
        }

        var protocol = await CallAsync("JSONRPC.Version");
        return $"Endpunkt {uri}; Anwendungsantwort {application}; Protokollantwort {protocol.GetRawText()}";
    }

    public void Dispose() => client.Dispose();
}
