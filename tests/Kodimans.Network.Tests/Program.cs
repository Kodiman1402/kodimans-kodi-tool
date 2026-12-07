using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Networking;

var failures = 0;
async Task Test(string name, Func<Task> test)
{
    try { await test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
KodiHttpEndpoint Endpoint(string value)
{
    if (!KodiHttpEndpoint.TryCreate(value, out var result) || result is null) throw new Exception("Endpoint rejected.");
    return result;
}
HttpResponseMessage Json(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, "application/json") };

await Test("Nur explizite HTTP(S)-Endpunkte ohne Geheimnisse und Zusatzpfade", () =>
{
    Check(Endpoint("http://localhost:8080").JsonRpcUri.AbsoluteUri == "http://localhost:8080/jsonrpc");
    Check(Endpoint("https://[::1]:9090/jsonrpc").JsonRpcUri.AbsolutePath == "/jsonrpc");
    foreach (var bad in new[] { "", "ftp://host", "http://name:password@host/", "http://host/other", "http://host/?x=1", "http://host/#x", "localhost" })
        Check(!KodiHttpEndpoint.TryCreate(bad, out _));
    return Task.CompletedTask;
});

await Test("Ping sendet nur feste Methode und prüft Antwort-ID", async () =>
{
    var handler = new FakeHandler(async (request, _) =>
    {
        Check(request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/jsonrpc");
        Check(request.Headers.Authorization is null && !request.Headers.Contains("Cookie"));
        using var requestJson = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
        Check(requestJson.RootElement.GetProperty("method").GetString() == "JSONRPC.Ping");
        var id = requestJson.RootElement.GetProperty("id").GetInt64();
        return Json($"{{\"jsonrpc\":\"2.0\",\"id\":{id},\"result\":\"pong\"}}");
    });
    using var probe = new KodiJsonRpcProbe(handler: handler);
    Check((await probe.ProbeAsync(Endpoint("http://example.test:8080"))).State == KodiProbeState.Pong);
    Check((await probe.ProbeAsync(Endpoint("http://example.test:8080"))).State == KodiProbeState.Pong);
});

await Test("Basic-Zugangsdaten gelten nur für die ausdrücklich angeforderte Anfrage", async () =>
{
    var calls = 0;
    using var probe = new KodiJsonRpcProbe(handler: new FakeHandler(async (request, _) =>
    {
        calls++;
        var header = request.Headers.Authorization;
        if (calls == 1)
        {
            Check(header?.Scheme == "Basic");
            Check(Encoding.UTF8.GetString(Convert.FromBase64String(header!.Parameter!)) == "benutzer:geheim");
        }
        else Check(header is null);
        using var requestJson = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
        var id = requestJson.RootElement.GetProperty("id").GetInt64();
        return Json($"{{\"jsonrpc\":\"2.0\",\"id\":{id},\"result\":\"pong\"}}");
    }));
    var credentials = new KodiBasicCredentials("benutzer", "geheim");
    Check(!credentials.ToString().Contains("geheim") && !credentials.ToString().Contains("benutzer"));
    Check((await probe.ProbeAsync(Endpoint("https://example.test"), credentials)).State == KodiProbeState.Pong);
    Check((await probe.ProbeAsync(Endpoint("https://example.test"))).State == KodiProbeState.Pong);
    try { _ = new KodiBasicCredentials("user:other", "geheim"); throw new Exception("Doppelpunkt akzeptiert"); }
    catch (ArgumentException) { }
});

await Test("Fremder HTTP-Dienst und falsche Antwort-ID werden abgelehnt", async () =>
{
    using var wrong = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => Task.FromResult(Json("{\"jsonrpc\":\"2.0\",\"id\":123,\"result\":\"pong\"}"))));
    Check((await wrong.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.InvalidResponse);
    using var html = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => Task.FromResult(Json("<html>not kodi</html>"))));
    Check((await html.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.InvalidResponse);
});

await Test("Authentifizierung und Weiterleitung werden getrennt behandelt", async () =>
{
    using var auth = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))));
    Check((await auth.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.AuthenticationRequired);
    using var redirect = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Redirect))));
    Check((await redirect.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.HttpError);
});

await Test("Überlange Antwort wird begrenzt", async () =>
{
    using var probe = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => Task.FromResult(Json(new string('x', KodiJsonRpcProbe.MaximumResponseBytes + 1)))));
    Check((await probe.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.ResponseTooLarge);
});

await Test("Zeitlimit, Abbruch und Verbindungsfehler", async () =>
{
    using var timeout = new KodiJsonRpcProbe(TimeSpan.FromMilliseconds(20), new FakeHandler(async (_, token) => { await Task.Delay(-1, token); throw new Exception(); }));
    Check((await timeout.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.Timeout);
    using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
    try { await timeout.ProbeAsync(Endpoint("http://example.test"), cancellation.Token); throw new Exception("Abbruch fehlte."); }
    catch (OperationCanceledException) { }
    using var unavailable = new KodiJsonRpcProbe(handler: new FakeHandler((_, _) => throw new HttpRequestException("secret")));
    Check((await unavailable.ProbeAsync(Endpoint("http://example.test"))).State == KodiProbeState.Unreachable);
});

if (args.Length > 0 && string.Equals(args[0], "--live", StringComparison.Ordinal))
{
    var target = args.Length > 1 ? args[1] : "ws://127.0.0.1:9090";
    if (!KodiWebSocketEndpoint.TryCreate(target, out var liveEndpoint) || liveEndpoint is null)
    {
        Console.Error.WriteLine("FAIL Live-Ziel: Endpunkt wurde abgelehnt.");
        return 1;
    }

    var userName = args.Length > 2 && !args[2].StartsWith("--", StringComparison.Ordinal) ? args[2] : null;
    var password = userName is not null && args.Length > 3 && !args[3].StartsWith("--", StringComparison.Ordinal) ? args[3] : string.Empty;
    var credentials = userName is null ? null : new KodiBasicCredentials(userName, password);
    var httpUri = new UriBuilder(Uri.UriSchemeHttp, liveEndpoint.Uri.Host, liveEndpoint.Uri.Port, "/jsonrpc").Uri;
    var quitAfterwards = Array.IndexOf(args, "--quit") > 0;
    var rawTransport = Array.IndexOf(args, "--raw") > 0;
    var id = 0;
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

    // Kodi sendet JSON-Objekte ohne Trennzeichen; Objektgrenzen werden über Klammerzählung bestimmt.
    async Task<string?> ReadJsonObjectAsync(Stream stream)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[512];
        var depth = 0;
        var inString = false;
        var escape = false;
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var read = await stream.ReadAsync(chunk, limit.Token);
            if (read == 0) return null;
            for (var i = 0; i < read; i++)
            {
                var current = chunk[i];
                if (depth == 0 && current != (byte)'{') continue;
                buffer.WriteByte(current);
                var text = (char)current;
                if (inString)
                {
                    if (escape) escape = false;
                    else if (text == '\\') escape = true;
                    else if (text == '"') inString = false;
                    continue;
                }

                if (text == '"') inString = true;
                else if (text == '{') depth++;
                else if (text == '}')
                {
                    depth--;
                    if (depth == 0) return Encoding.UTF8.GetString(buffer.ToArray());
                }
            }
        }
    }

    async Task<string> CallAsync(string method, string parameters)
    {
        var requestId = ++id;
        var body = $"{{\"jsonrpc\":\"2.0\",\"id\":{requestId},\"method\":\"{method}\",\"params\":{parameters}}}";
        if (rawTransport)
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(liveEndpoint.Uri.Host, liveEndpoint.Uri.Port);
            using var stream = tcp.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes(body + "\n"));
            while (true)
            {
                var json = await ReadJsonObjectAsync(stream);
                if (json is null) throw new Exception("Verbindung ohne Antwort geschlossen.");
                using var reply = JsonDocument.Parse(json);
                if (!reply.RootElement.TryGetProperty("id", out var replyId) || replyId.GetInt32() != requestId) continue;
                return reply.RootElement.GetProperty("result").GetRawText();
            }
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, httpUri) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        if (userName is not null)
        {
            var raw = Encoding.UTF8.GetBytes(userName + ":" + password);
            try { request.Headers.TryAddWithoutValidation("Authorization", "Basic " + Convert.ToBase64String(raw)); }
            finally { System.Security.Cryptography.CryptographicOperations.ZeroMemory(raw); }
        }

        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) throw new Exception($"HTTP {(int)response.StatusCode} bei {method}.");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Check(document.RootElement.GetProperty("id").GetInt32() == requestId);
        Check(document.RootElement.GetProperty("jsonrpc").GetString() == "2.0");
        return document.RootElement.GetProperty("result").GetRawText();
    }

    await using var client = new KodiWebSocketNotificationClient(TimeSpan.FromSeconds(10));

    async Task<KodiNotification> WaitForAsync(string expectedMethod)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var received = await client.ReceiveAsync(limit.Token);
            if (received.Outcome != KodiNotificationReadOutcome.Notification)
                throw new Exception($"Leseergebnis {received.Outcome} statt Notification.");
            if (received.Notification!.Method == expectedMethod) return received.Notification;
            Console.WriteLine($"  Hinweis: weitere Notification {received.Notification.Method}");
        }

        throw new Exception($"Erwartete Notification {expectedMethod} nicht empfangen.");
    }

    await Test("Live: WebSocket-Verbindung zum ausdrücklich angegebenen Kodi", async () =>
    {
        var result = await client.ConnectAsync(liveEndpoint, credentials);
        if (result.Outcome != KodiWebSocketConnectOutcome.Connected) throw new Exception($"Verbindungsergebnis {result.Outcome}.");
        Check(client.IsConnected);
    });

    if (Array.IndexOf(args, "--ping") > 0)
    {
        await Test("Live: JSONRPC.Ping über die Sitzung liefert pong", async () =>
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var call = await client.SendRequestAsync("JSONRPC.Ping", limit.Token);
            Console.WriteLine($"  Ping: Ausgang {call.Outcome}, Text {(call.ResultText is null ? "keiner" : "vorhanden")}");
            Check(call.Outcome == KodiJsonRpcCallOutcome.Result);
            Check(string.Equals(call.ResultText, "pong", StringComparison.Ordinal));
            Check(client.IsConnected);
        });
    }

    if (Array.IndexOf(args, "--deny") > 0)
    {
        await Test("Live: Aufbau ohne gültige Anmeldung wird abgelehnt", async () =>
        {
            await using var rejected = new KodiWebSocketNotificationClient(TimeSpan.FromSeconds(10));
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var attempt = await rejected.ConnectAsync(liveEndpoint, null, limit.Token);
            Console.WriteLine($"  Aufbau ohne Anmeldung: {attempt.Outcome}");
            Check(attempt.Outcome is KodiWebSocketConnectOutcome.AuthenticationRequired or KodiWebSocketConnectOutcome.RejectedByServer);
            Check(!rejected.IsConnected);
        });
    }

    var listenIndex = Array.IndexOf(args, "--listen");
    var listenSeconds = listenIndex > 0 && args.Length > listenIndex + 1 && int.TryParse(args[listenIndex + 1], out var parsedSeconds) ? parsedSeconds : 0;

    if (listenSeconds > 0)
    {
        await Test($"Live: {listenSeconds} Sekunden echte Notifications mitschneiden", async () =>
        {
            var received = 0;
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(listenSeconds));
            while (true)
            {
                KodiNotificationReadResult item;
                try { item = await client.ReceiveAsync(limit.Token); }
                catch (OperationCanceledException) { break; }
                if (item.Outcome == KodiNotificationReadOutcome.Notification)
                {
                    received++;
                    Console.WriteLine($"  Echte Notification: {item.Notification!.Method}");
                    continue;
                }

                Console.WriteLine($"  Sitzung endete: {item.Outcome}");
                break;
            }

            Console.WriteLine($"  Mitschnitt beendet, {received} Notification(s).");
        });
    }
    else
    {
        await Test("Live: selbst ausgelöste NotifyAll erscheint als geprüfte Notification", async () =>
        {
            var result = await CallAsync("JSONRPC.NotifyAll", "{\"sender\":\"kodimans-live\",\"message\":\"live\"}");
            Console.WriteLine($"  Antwort auf NotifyAll: {result}");
            var notification = await WaitForAsync("Other.live");
            Check(notification.ToString() == "JSON-RPC-Notification" && !notification.ToString().Contains("live"));
        });

        await Test("Live: Mute-Änderung erzeugt Application.OnVolumeChanged", async () =>
        {
            var before = await CallAsync("Application.GetProperties", "{\"properties\":[\"muted\"]}");
            var mutedBefore = JsonDocument.Parse(before).RootElement.GetProperty("muted").GetBoolean();
            try
            {
                var switched = await CallAsync("Application.SetMute", "{\"mute\":\"toggle\"}");
                Console.WriteLine($"  Mute zuvor {mutedBefore}, Antwort auf Umschalten: {switched}");
                await WaitForAsync("Application.OnVolumeChanged");
            }
            finally
            {
                var restored = await CallAsync("Application.SetMute", mutedBefore ? "{\"mute\":true}" : "{\"mute\":false}");
                Console.WriteLine($"  Mute zurückgesetzt: {restored}");
            }

            await WaitForAsync("Application.OnVolumeChanged");
        });

        if (quitAfterwards)
        {
            await Test("Live: Kodi beendet die Sitzung beim Herunterfahren", async () =>
            {
                var result = await CallAsync("Application.Quit", "{}");
                Console.WriteLine($"  Antwort auf Quit: {result}");
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                    var received = await client.ReceiveAsync(limit.Token);
                    if (received.Outcome == KodiNotificationReadOutcome.Notification)
                    {
                        Console.WriteLine($"  Abschluss-Notification: {received.Notification!.Method}");
                        Check(received.Notification.Method == "System.OnQuit");
                        continue;
                    }

                    Console.WriteLine($"  Abschlussergebnis: {received.Outcome}");
                    Check(received.Outcome is KodiNotificationReadOutcome.ClosedByServer or KodiNotificationReadOutcome.TransportError);
                    return;
                }

                throw new Exception("Sitzung wurde nicht beendet.");
            });

            await Test("Live: Nach dem Kodi-Ende scheitert ein neuer Aufbau ohne Zugangsdaten", async () =>
            {
                await using var again = new KodiWebSocketNotificationClient(TimeSpan.FromSeconds(5));
                using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var attempt = await again.ConnectAsync(liveEndpoint, null, limit.Token);
                Console.WriteLine($"  Neuer Aufbau: {attempt.Outcome}");
                Check(attempt.Outcome != KodiWebSocketConnectOutcome.Connected);
                Check(!again.IsConnected);
            });
        }
    }
}

Console.WriteLine(failures == 0 ? "Alle Netzwerkgrundlagen-Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
}
