using System.Net;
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

Console.WriteLine(failures == 0 ? "Alle Netzwerkgrundlagen-Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
}
