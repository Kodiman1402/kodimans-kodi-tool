using Kodimans.Core.RemoteControl;
using Kodimans.Core.Networking;
using System.Net;
using System.Text;
using System.Text.Json;

var failures = 0;
async Task Test(string name, Func<Task> run)
{
    try { await run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }

await Test("Nur bestätigte Aktion für das gebundene Gerät wird gesendet", async () =>
{
    var transport = new FakeTransport("device-a");
    var controller = new KodiNavigationController(transport);
    var source = new List<KodiNavigationAction> { KodiNavigationAction.Up };
    var caps = new KodiNavigationCapabilities("device-a", source);
    source.Add(KodiNavigationAction.Down);
    Check(await controller.ExecuteAsync(KodiNavigationAction.Down, caps) == KodiNavigationState.NotVerified);
    Check(await controller.ExecuteAsync(KodiNavigationAction.Up, new("device-b", source)) == KodiNavigationState.NotVerified);
    Check(transport.Calls == 0);
    Check(await controller.ExecuteAsync(KodiNavigationAction.Up, caps) == KodiNavigationState.Accepted);
    Check(transport.Calls == 1 && transport.Last == KodiNavigationAction.Up);
});

await Test("Ungültige Aktionen gelangen nicht zum Transport", async () =>
{
    var transport = new FakeTransport("device-a");
    var controller = new KodiNavigationController(transport);
    try { await controller.ExecuteAsync((KodiNavigationAction)999, new("device-a", [])); throw new Exception("Aktion akzeptiert"); }
    catch (ArgumentOutOfRangeException) { }
    try { _ = new KodiNavigationCapabilities("device-a", [(KodiNavigationAction)999]); throw new Exception("Capability akzeptiert"); }
    catch (ArgumentOutOfRangeException) { }
    Check(transport.Calls == 0);
});

await Test("Ablehnung und Nichterreichbarkeit werden nicht als Erfolg gemeldet", async () =>
{
    var t = new FakeTransport("device-a"); var c = new KodiNavigationController(t);
    var caps = new KodiNavigationCapabilities("device-a", [KodiNavigationAction.Back]);
    t.Result = KodiNavigationTransportResult.Rejected;
    Check(await c.ExecuteAsync(KodiNavigationAction.Back, caps) == KodiNavigationState.Rejected);
    t.Result = KodiNavigationTransportResult.Unavailable;
    Check(await c.ExecuteAsync(KodiNavigationAction.Back, caps) == KodiNavigationState.Unavailable);
    t.Result = (KodiNavigationTransportResult)999;
    Check(await c.ExecuteAsync(KodiNavigationAction.Back, caps) == KodiNavigationState.OutcomeUnknown);
});

await Test("Abbruch vor Versand und ungewisser Zustand nach Versand", async () =>
{
    var t = new FakeTransport("device-a"); var c = new KodiNavigationController(t);
    var caps = new KodiNavigationCapabilities("device-a", [KodiNavigationAction.Select]);
    using var pre = new CancellationTokenSource(); pre.Cancel();
    try { await c.ExecuteAsync(KodiNavigationAction.Select, caps, pre.Token); throw new Exception("Abbruch ignoriert"); }
    catch (OperationCanceledException) { }
    Check(t.Calls == 0);
    using var running = new CancellationTokenSource();
    t.OnSend = token => { running.Cancel(); return Task.FromCanceled<KodiNavigationTransportResult>(token); };
    Check(await c.ExecuteAsync(KodiNavigationAction.Select, caps, running.Token) == KodiNavigationState.OutcomeUnknown);
    Check(t.Calls == 1);
});

await Test("Transportfehler verrät keine Einzelheiten und führt keinen Wiederholungsversuch aus", async () =>
{
    var t = new FakeTransport("device-a") { OnSend = _ => throw new InvalidOperationException("synthetic secret") };
    var c = new KodiNavigationController(t);
    Check(await c.ExecuteAsync(KodiNavigationAction.Home, new("device-a", [KodiNavigationAction.Home])) == KodiNavigationState.OutcomeUnknown);
    Check(t.Calls == 1);
});

await Test("HTTP prüft Methoden und Navigate-Berechtigung getrennt und sendet nur festes Input", async () =>
{
    Check(KodiHttpEndpoint.TryCreate("http://localhost:8080", out var endpoint));
    var fake = new RpcHandler();
    using var t = new KodiNavigationHttpTransport("device-a", endpoint!, handler: fake);
    var discovery = await t.DiscoverAsync();
    Check(discovery.Permission == KodiNavigationPermission.Granted);
    Check(discovery.Methods[KodiNavigationAction.Up] == KodiNavigationMethodState.Described);
    Check(discovery.Methods[KodiNavigationAction.Down] == KodiNavigationMethodState.NotDescribed);
    var controller = new KodiNavigationController(t);
    Check(await controller.ExecuteAsync(KodiNavigationAction.Down, discovery.Capabilities) == KodiNavigationState.NotVerified);
    Check(fake.Actions == 0);
    Check(await controller.ExecuteAsync(KodiNavigationAction.Up, discovery.Capabilities) == KodiNavigationState.Accepted);
    Check(fake.Actions == 1);
    fake.AllowNavigation = false;
    Check(await controller.ExecuteAsync(KodiNavigationAction.Up, discovery.Capabilities) == KodiNavigationState.Unavailable);
    Check(fake.Actions == 1);
});

await Test("Falsche RPC-ID oder fehlende Berechtigung gibt Aktion nicht frei", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new RpcHandler { WrongId = true };
    using var t = new KodiNavigationHttpTransport("device-a", endpoint!, handler: fake);
    var result = await t.DiscoverAsync();
    Check(result.Permission == KodiNavigationPermission.Unknown);
    Check(result.Methods[KodiNavigationAction.Up] == KodiNavigationMethodState.Unknown);
    Check(await new KodiNavigationController(t).ExecuteAsync(KodiNavigationAction.Up, result.Capabilities) == KodiNavigationState.NotVerified);
    Check(fake.Actions == 0);
});

await Test("Navigate-Varianten und widersprüchliche Berechtigungen bleiben konservativ", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new RpcHandler { PermissionJson = "{\"Navigate\":true}" };
    using var t = new KodiNavigationHttpTransport("device-a", endpoint!, handler: fake);
    var valid = await t.DiscoverAsync();
    Check(valid.Permission == KodiNavigationPermission.Granted);
    Check(await new KodiNavigationController(t).ExecuteAsync(KodiNavigationAction.Up, valid.Capabilities) == KodiNavigationState.Accepted);
    fake.PermissionJson = "{\"Navigate\":true,\"navigate\":false}";
    var conflicting = await t.DiscoverAsync();
    Check(conflicting.Permission == KodiNavigationPermission.Unknown);
    Check(await new KodiNavigationController(t).ExecuteAsync(KodiNavigationAction.Up, conflicting.Capabilities) == KodiNavigationState.NotVerified);
    Check(fake.Actions == 1);
    fake.PermissionJson = "{\"Navigate\":true,\"Navigate\":false}";
    Check((await t.DiscoverAsync()).Permission == KodiNavigationPermission.Unknown);
    fake.PermissionJson = "{\"Navigate\":true,\"navigate\":true}";
    Check((await t.DiscoverAsync()).Permission == KodiNavigationPermission.Granted);
    fake.PermissionJson = "{\"Navigate\":true,\"navigate\":\"true\"}";
    Check((await t.DiscoverAsync()).Permission == KodiNavigationPermission.Unknown);
});

await Test("Nach dem Versand ist ein Antwortfehler kein nachgewiesener Misserfolg", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new RpcHandler();
    using var t = new KodiNavigationHttpTransport("device-a", endpoint!, handler: fake);
    var result = await t.DiscoverAsync();
    fake.BadActionResult = true;
    Check(await new KodiNavigationController(t).ExecuteAsync(KodiNavigationAction.Up, result.Capabilities) == KodiNavigationState.OutcomeUnknown);
    Check(fake.Actions == 1);
});

await Test("Zugangsdaten gelten nur für den jeweils übergebenen Aufruf", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new RpcHandler();
    using var t = new KodiNavigationHttpTransport("device-a", endpoint!, handler: fake);
    var credentials = new KodiBasicCredentials("synthetic-user", "synthetic-password");
    var result = await t.DiscoverAsync(credentials);
    Check(fake.AuthorizationFlags.All(x => x));
    fake.AuthorizationFlags.Clear();
    Check(await new KodiNavigationController(t).ExecuteAsync(KodiNavigationAction.Up, result.Capabilities) == KodiNavigationState.Accepted);
    Check(fake.AuthorizationFlags.Count == 3 && fake.AuthorizationFlags.All(x => !x));
});

Console.WriteLine(failures == 0 ? "Alle Fernbedienungskern-Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

sealed class FakeTransport(string deviceId) : IKodiNavigationTransport
{
    public string DeviceId => deviceId;
    public int Calls { get; private set; }
    public KodiNavigationAction? Last { get; private set; }
    public KodiNavigationTransportResult Result { get; set; } = KodiNavigationTransportResult.Accepted;
    public Func<CancellationToken, Task<KodiNavigationTransportResult>>? OnSend { get; set; }
    public Task<KodiNavigationTransportResult> SendAsync(KodiNavigationAction action, KodiBasicCredentials? credentials, CancellationToken cancellationToken)
    { Calls++; Last = action; return OnSend is null ? Task.FromResult(Result) : OnSend(cancellationToken); }
}

sealed class RpcHandler : HttpMessageHandler
{
    public bool AllowNavigation { get; set; } = true;
    public bool WrongId { get; set; }
    public bool BadActionResult { get; set; }
    public string? PermissionJson { get; set; }
    public int Actions { get; private set; }
    public List<bool> AuthorizationFlags { get; } = new();
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        AuthorizationFlags.Add(request.Headers.Authorization?.Scheme == "Basic");
        using var requestJson = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var root = requestJson.RootElement;
        var method = root.GetProperty("method").GetString();
        var id = root.GetProperty("id").GetInt64() + (WrongId ? 1 : 0);
        string result;
        if (method == "JSONRPC.Permission") result = PermissionJson ?? $"{{\"navigate\":{(AllowNavigation ? "true" : "false")}}}";
        else if (method == "JSONRPC.Introspect")
        {
            var name = root.GetProperty("params").GetProperty("filter").GetProperty("id").GetString();
            result = name == "Input.Up" ? "{\"methods\":{\"Input.Up\":{\"type\":\"method\",\"permission\":\"Navigate\"}}}" : "{\"methods\":{}}";
        }
        else if (method == "Input.Up") { Actions++; result = BadActionResult ? "null" : "\"OK\""; }
        else throw new Exception("Nicht erlaubte Methode.");
        return new(HttpStatusCode.OK) { Content = new StringContent($"{{\"jsonrpc\":\"2.0\",\"id\":{id},\"result\":{result}}}", Encoding.UTF8, "application/json") };
    }
}
