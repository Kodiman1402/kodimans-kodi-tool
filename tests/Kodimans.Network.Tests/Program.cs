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
HttpResponseMessage Xml(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, "application/xml") };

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

await Test("SSDP-Anfrage ist fest und sucht ausschließlich DIAL", () =>
{
    var request = Encoding.ASCII.GetString(MediaDeviceDiscovery.BuildSearchRequest());
    Check(request.StartsWith("M-SEARCH * HTTP/1.1\r\n", StringComparison.Ordinal));
    Check(request.Contains("MAN: \"ssdp:discover\"", StringComparison.Ordinal));
    Check(request.Contains("ST: " + MediaDeviceDiscovery.DialServiceType + "\r\n", StringComparison.Ordinal));
    Check(request.EndsWith("\r\n\r\n", StringComparison.Ordinal));
    Check(!request.Contains("AFT", StringComparison.Ordinal) && !request.Contains("5555", StringComparison.Ordinal));
    return Task.CompletedTask;
});

await Test("SSDP-Antwort wird streng gelesen", () =>
{
    var valid = Encoding.ASCII.GetBytes(
        "HTTP/1.1 200 OK\r\nST: urn:dial-multiscreen-org:service:dial:1\r\n" +
        "SERVER: Linux/4.14 UPnP/1.0\r\nUSN: uuid:abc\r\nLOCATION: http://192.0.2.10:60000/dd.xml\r\n\r\n");
    Check(SsdpResponseParser.TryParse(valid, out var parsed) && parsed is not null);
    Check(parsed!.ServiceType == MediaDeviceDiscovery.DialServiceType);
    Check(parsed.Location == "http://192.0.2.10:60000/dd.xml" && parsed.Usn == "uuid:abc");
    Check(!SsdpResponseParser.TryParse(Encoding.ASCII.GetBytes("NOTIFY * HTTP/1.1\r\nST: x\r\n\r\n"), out _));
    Check(!SsdpResponseParser.TryParse(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nSERVER: x\r\n\r\n"), out _));
    Check(!SsdpResponseParser.TryParse(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nST: x\u0001y\r\n\r\n"), out _));
    Check(!SsdpResponseParser.TryParse(new byte[SsdpResponseParser.MaximumDatagramBytes + 1], out _));
    return Task.CompletedTask;
});

await Test("Suche meldet Kandidaten einmal und verbindet nichts", async () =>
{
    const string response =
        "HTTP/1.1 200 OK\r\nST: urn:dial-multiscreen-org:service:dial:1\r\nSERVER: Linux/4.14\r\n" +
        "USN: uuid:1\r\nLOCATION: http://192.0.2.10:60000/dd.xml\r\n\r\n";
    using var server = new FakeSsdpResponder(response, copies: 2);
    var discovery = new MediaDeviceDiscovery(new IPEndPoint(IPAddress.Loopback, server.Port), TimeSpan.FromMilliseconds(600));
    var result = await discovery.DiscoverAsync();
    Check(result.State == MediaDeviceDiscoveryState.Completed);
    Check(result.Candidates.Count == 1);
    Check(result.Candidates[0].Address.Equals(IPAddress.Loopback));
    Check(result.Candidates[0].Kind == MediaDeviceKind.Unknown);
});

await Test("Nur DIAL-Antworten werden übernommen", async () =>
{
    using var server = new FakeSsdpResponder("HTTP/1.1 200 OK\r\nST: upnp:rootdevice\r\n\r\n");
    var discovery = new MediaDeviceDiscovery(new IPEndPoint(IPAddress.Loopback, server.Port), TimeSpan.FromMilliseconds(400));
    var result = await discovery.DiscoverAsync();
    Check(result.State == MediaDeviceDiscoveryState.Completed && result.Candidates.Count == 0);
});

await Test("Klassifizierer: Modellcode vor Hersteller vor Serverkopf", () =>
{
    Check(MediaDeviceClassifier.Classify("AFTMM", "Amazon") == MediaDeviceKind.FireOs);
    Check(MediaDeviceClassifier.Classify("AFTR", "Amazon") == MediaDeviceKind.FireOs);
    Check(MediaDeviceClassifier.Classify("Stick 4K Select", "Amazon") == MediaDeviceKind.VegaSuspected);
    Check(MediaDeviceClassifier.Classify(null, null, "Linux/4.14 UPnP/1.0") == MediaDeviceKind.Unknown);
    Check(MediaDeviceClassifier.Classify(null, null, "FireOS/8") == MediaDeviceKind.FireOs);
    Check(MediaDeviceClassifier.Classify(null, "Sony") == MediaDeviceKind.Unknown);
    return Task.CompletedTask;
});

await Test("Klassifizierer: belegter Vega-Modellcode schlägt das AFT-Muster", () =>
{
    // Amazon führt Vega OS unter demselben AFT-Präfix: AFTCR001 = Fire TV Stick 4K, 3. Gen (2026).
    Check(MediaDeviceClassifier.IsKnownVegaModel("AFTCR001"));
    Check(MediaDeviceClassifier.IsKnownVegaModel(" aftcr001 "));
    Check(!MediaDeviceClassifier.IsKnownVegaModel("AFTCR"));
    Check(!MediaDeviceClassifier.IsKnownVegaModel("AFTMM"));
    Check(!MediaDeviceClassifier.IsKnownVegaModel(null));
    Check(MediaDeviceClassifier.Classify("AFTCR001", "Amazon") == MediaDeviceKind.VegaSuspected);
    Check(MediaDeviceClassifier.Classify("AFTCR001", "Amazon", "FireOS/8") == MediaDeviceKind.VegaSuspected);
    var vega = new MediaDeviceCandidate
    {
        Address = IPAddress.Loopback,
        ModelName = "AFTCR001",
        Kind = MediaDeviceKind.VegaSuspected,
    };
    Check(vega.KindText.Contains("Vega OS vermutet", StringComparison.Ordinal));
    var suspected = vega with { ModelName = null };
    Check(suspected.KindText.Contains("nicht bestätigt", StringComparison.Ordinal));
    var fire = vega with { ModelName = "AFTR", Kind = MediaDeviceKind.FireOs };
    Check(fire.KindText.Contains("Fire OS vermutet", StringComparison.Ordinal));
    return Task.CompletedTask;
});

await Test("Fremde Beschreibungsadressen werden abgelehnt", () =>
{
    Check(MediaDeviceDescriptionReader.IsAllowedLocation("http://192.0.2.10:60000/dd.xml", out _));
    Check(!MediaDeviceDescriptionReader.IsAllowedLocation("https://192.0.2.10:60000/dd.xml", out _));
    Check(!MediaDeviceDescriptionReader.IsAllowedLocation("http://firetv.local:60000/dd.xml", out _));
    Check(!MediaDeviceDescriptionReader.IsAllowedLocation("http://benutzer:geheim@192.0.2.10:60000/dd.xml", out _));
    Check(!MediaDeviceDescriptionReader.IsAllowedLocation("http://192.0.2.10/dd.xml", out _));
    Check(!MediaDeviceDescriptionReader.IsAllowedLocation("", out _));
    return Task.CompletedTask;
});

await Test("Gerätebeschreibung trennt Fire OS von Vega-Verdacht", async () =>
{
    using var fire = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(Xml(
        "<root><device><friendlyName>Wohnzimmer</friendlyName><modelName>AFTMM</modelName><manufacturer>Amazon</manufacturer></device></root>"))));
    var fireOs = await fire.ReadAsync("http://192.0.2.10:60000/dd.xml");
    Check(fireOs.State == MediaDeviceDescriptionState.Loaded);
    Check(fireOs.FriendlyName == "Wohnzimmer" && fireOs.ModelName == "AFTMM");
    Check(fireOs.Kind == MediaDeviceKind.FireOs);

    using var vega = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(Xml(
        "<root><device><friendlyName>Stick</friendlyName><modelName>Stick 4K Select</modelName><manufacturer>Amazon</manufacturer></device></root>"))));
    var suspected = await vega.ReadAsync("http://192.0.2.10:60000/dd.xml");
    Check(suspected.State == MediaDeviceDescriptionState.Loaded && suspected.Kind == MediaDeviceKind.VegaSuspected);

    using var foreign = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(Xml(
        "<root><device><friendlyName>Fernseher</friendlyName><modelName>KD-55</modelName><manufacturer>Sony</manufacturer></device></root>"))));
    var unknown = await foreign.ReadAsync("http://192.0.2.10:60000/dd.xml");
    Check(unknown.State == MediaDeviceDescriptionState.Loaded && unknown.Kind == MediaDeviceKind.Unknown);
});

await Test("Ungültige oder überlange Beschreibung ergibt keine Zuordnung", async () =>
{
    using var broken = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(Xml("kein xml"))));
    Check((await broken.ReadAsync("http://192.0.2.10:60000/dd.xml")).State == MediaDeviceDescriptionState.Unreadable);

    using var huge = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(
        new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string('x', MediaDeviceDescriptionReader.MaximumBytes + 1)) })));
    Check((await huge.ReadAsync("http://192.0.2.10:60000/dd.xml")).State == MediaDeviceDescriptionState.TooLarge);

    using var refused = new MediaDeviceDescriptionReader(new FakeHandler((_, _) => Task.FromResult(Xml("<root/>"))));
    Check((await refused.ReadAsync("https://192.0.2.10:60000/dd.xml")).State == MediaDeviceDescriptionState.RefusedTarget);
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

/// <summary>
/// Antwortet auf jede empfangene Anfrage mit derselben SSDP-Antwort. Dient ausschließlich der
/// Prüfung ohne echtes Netz; es wird kein Broadcast gesendet und nichts gespeichert.
/// </summary>
sealed class FakeSsdpResponder : IDisposable
{
    private readonly UdpClient server = new(new IPEndPoint(IPAddress.Loopback, 0));
    private readonly CancellationTokenSource stop = new();
    private readonly Task loop;

    public FakeSsdpResponder(string response, int copies = 1)
    {
        var payload = Encoding.ASCII.GetBytes(response);
        loop = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                UdpReceiveResult received;
                try
                {
                    received = await server.ReceiveAsync(stop.Token);
                }
                catch (OperationCanceledException) { return; }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }

                for (var copy = 0; copy < copies; copy++)
                {
                    try
                    {
                        await server.SendAsync(payload, received.RemoteEndPoint, stop.Token);
                    }
                    catch (OperationCanceledException) { return; }
                    catch (SocketException) { return; }
                    catch (ObjectDisposedException) { return; }
                }
            }
        });
    }

    public int Port => ((IPEndPoint)server.Client.LocalEndPoint!).Port;

    public void Dispose()
    {
        stop.Cancel();
        server.Dispose();
        try
        {
            loop.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }

        stop.Dispose();
    }
}

