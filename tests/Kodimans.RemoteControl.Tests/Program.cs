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
KodiHttpEndpoint Endpoint(string value) => KodiHttpEndpoint.TryCreate(value, out var endpoint) && endpoint is not null
    ? endpoint : throw new Exception("Ungültiger Endpunkt.");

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

await Test("Playback: kein aktiver Player ist kein Verbindungsfehler", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new PlaybackHandler((method, _, _) => method == "Player.GetActivePlayers" ? "[]" : throw new Exception("Unerwartete Methode"));
    using var client = new KodiPlaybackStatusClient(endpoint!, handler: fake);
    var result = await client.ReadAsync();
    Check(result.State == KodiPlaybackState.NoActivePlayers && result.Players.Count == 0 && fake.Calls == 1);
});

await Test("Playback: mehrere aktive Player mit typisierten Zeitwerten", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new PlaybackHandler((method, root, _) => method switch
    {
        "Player.GetActivePlayers" => "[{\"playerid\":0,\"type\":\"audio\"},{\"playerid\":1,\"type\":\"video\"}]",
        "Player.GetProperties" => root.GetProperty("params").GetProperty("playerid").GetInt32() switch
        {
            0 => "{\"speed\":1,\"percentage\":25.5,\"time\":{\"hours\":0,\"minutes\":1,\"seconds\":2,\"milliseconds\":3},\"totaltime\":{\"hours\":0,\"minutes\":4,\"seconds\":0,\"milliseconds\":0},\"url\":\"secret\"}",
            1 => "{\"speed\":0,\"percentage\":50,\"time\":{\"hours\":0,\"minutes\":3,\"seconds\":0,\"milliseconds\":0},\"totaltime\":{\"hours\":0,\"minutes\":6,\"seconds\":0,\"milliseconds\":0}}",
            _ => throw new Exception("Nicht angeforderter Player")
        },
        _ => throw new Exception("Unerwartete Methode")
    });
    using var client = new KodiPlaybackStatusClient(endpoint!, handler: fake);
    var result = await client.ReadAsync();
    Check(result.State == KodiPlaybackState.Available && result.Players.Count == 2 && fake.Calls == 3);
    Check(result.Players[0].Kind == KodiPlaybackKind.Audio && result.Players[0].Position == TimeSpan.FromMilliseconds(62003));
    Check(result.Players[1].Kind == KodiPlaybackKind.Video && result.Players[1].Speed == 0);
    Check(!result.ToString()!.Contains("secret", StringComparison.Ordinal));
});

await Test("Playback: fehlerhafte Detailwerte und Fehler bleiben unvollständig", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    var fake = new PlaybackHandler((method, _, _) => method == "Player.GetActivePlayers" ? "[{\"playerid\":0,\"type\":\"video\"}]" :
        "{\"speed\":999,\"percentage\":101,\"time\":{\"hours\":0,\"minutes\":99,\"seconds\":0,\"milliseconds\":0}}");
    using var client = new KodiPlaybackStatusClient(endpoint!, handler: fake);
    var result = await client.ReadAsync();
    Check(result.State == KodiPlaybackState.Partial && result.Players.Single().Speed is null && result.Players.Single().Position is null);
});

await Test("Playback: fehlerhafte ID, Authentifizierung und Abbruch bleiben getrennt", async () =>
{
    KodiHttpEndpoint.TryCreate("http://localhost", out var endpoint);
    using var wrong = new KodiPlaybackStatusClient(endpoint!, handler: new PlaybackHandler((_, _, _) => "[]") { WrongId = true });
    Check((await wrong.ReadAsync()).State == KodiPlaybackState.Unavailable);
    using var auth = new KodiPlaybackStatusClient(endpoint!, handler: new PlaybackHandler((_, _, _) => "[]") { Unauthorized = true });
    Check((await auth.ReadAsync()).State == KodiPlaybackState.AuthenticationRequired);
    using var cts = new CancellationTokenSource(); cts.Cancel();
    try { await auth.ReadAsync(cancellationToken: cts.Token); throw new Exception("Abbruch ignoriert"); }
    catch (OperationCanceledException) { }
});

await Test("Playback-Steuerung prüft Rechte, Methode und eindeutigen aktiven Player", async () =>
{
    Check(KodiHttpEndpoint.TryCreate("http://localhost:8080", out var endpoint));
    var sent = 0;
    var handler = new PlaybackHandler((method, request, _) => method switch
    {
        "JSONRPC.Permission" => "{\"ControlPlayback\":true}",
        "JSONRPC.Introspect" => "{\"methods\":{\"Player.PlayPause\":{\"type\":\"method\",\"permission\":\"ControlPlayback\"}}}",
        "Player.GetActivePlayers" => "[{\"playerid\":1,\"type\":\"video\"}]",
        "Player.PlayPause" => CheckAction(request),
        _ => throw new Exception("Unerwartete Methode")
    });
    string CheckAction(JsonElement request)
    {
        sent++;
        Check(request.GetProperty("params").GetProperty("playerid").GetInt32() == 1);
        return "{\"speed\":0}";
    }
    using var client = new KodiPlaybackControlClient(endpoint!, handler: handler);
    Check(await client.ExecuteAsync(KodiPlaybackAction.PlayPause, 1) == KodiPlaybackControlState.Accepted);
    Check(sent == 1);
    Check(await client.ExecuteAsync(KodiPlaybackAction.PlayPause, 2) == KodiPlaybackControlState.PlayerChanged);
    Check(sent == 1);
});

await Test("Playback-Steuerung rät weder Player noch Berechtigung", async () =>
{
    Check(KodiHttpEndpoint.TryCreate("http://localhost:8080", out var endpoint));
    var actions = 0;
    var handler = new PlaybackHandler((method, _, _) => method switch
    {
        "JSONRPC.Permission" => "{\"controlplayback\":true}",
        "JSONRPC.Introspect" => "{\"methods\":{\"Player.Stop\":{\"type\":\"method\",\"permission\":\"ControlPlayback\"}}}",
        "Player.GetActivePlayers" => "[{\"playerid\":0},{\"playerid\":1}]",
        _ => CountAction()
    });
    string CountAction() { actions++; return "\"OK\""; }
    using var client = new KodiPlaybackControlClient(endpoint!, handler: handler);
    Check(await client.ExecuteAsync(KodiPlaybackAction.Stop, 0) == KodiPlaybackControlState.AmbiguousPlayers);
    Check(actions == 0);
    using var denied = new KodiPlaybackControlClient(endpoint!, handler: new PlaybackHandler((_, _, _) => "{\"ControlPlayback\":true,\"controlplayback\":false}"));
    Check(await denied.ExecuteAsync(KodiPlaybackAction.Stop, 0) == KodiPlaybackControlState.Unavailable);
});

await Test("Playback-Steuerung akzeptiert Stop nur nach bestätigter Antwort", async () =>
{
    Check(KodiHttpEndpoint.TryCreate("http://localhost:8080", out var endpoint));
    var sent = 0;
    var handler = new PlaybackHandler((method, _, _) => method switch
    {
        "JSONRPC.Permission" => "{\"ControlPlayback\":true}",
        "JSONRPC.Introspect" => "{\"methods\":{\"Player.Stop\":{\"type\":\"method\",\"permission\":\"ControlPlayback\"}}}",
        "Player.GetActivePlayers" => "[{\"playerid\":0}]",
        "Player.Stop" => Stop(),
        _ => throw new Exception("Unerwartete Methode")
    });
    string Stop() { sent++; return "\"OK\""; }
    using var client = new KodiPlaybackControlClient(endpoint!, handler: handler);
    Check(await client.ExecuteAsync(KodiPlaybackAction.Stop, 0) == KodiPlaybackControlState.Accepted);
    Check(sent == 1);
});

await Test("Playback-Steuerung meldet Antwortverlust nach Versand als ungewiss", async () =>
{
    Check(KodiHttpEndpoint.TryCreate("http://localhost:8080", out var endpoint));
    var handler = new PlaybackHandler((method, _, _) => method switch
    {
        "JSONRPC.Permission" => "{\"ControlPlayback\":true}",
        "JSONRPC.Introspect" => "{\"methods\":{\"Player.Stop\":{\"type\":\"method\",\"permission\":\"ControlPlayback\"}}}",
        "Player.GetActivePlayers" => "[{\"playerid\":0}]",
        "Player.Stop" => throw new HttpRequestException("synthetic secret"),
        _ => throw new Exception("Unerwartete Methode")
    });
    using var client = new KodiPlaybackControlClient(endpoint!, handler: handler);
    Check(await client.ExecuteAsync(KodiPlaybackAction.Stop, 0) == KodiPlaybackControlState.OutcomeUnknown);
    Check(handler.Calls == 4);
});

await Test("M7-1 Live Control sendet nur freigegebene Kommandos", async () =>
{
    var t = new FakeLiveTransport("device-a");
    using var c = new KodiLiveControl(t, () => true);
    try { await c.ExecuteAsync((KodiLiveControlCommand)999); throw new Exception("Unbekanntes Kommando akzeptiert"); }
    catch (ArgumentOutOfRangeException) { }
    Check((await c.ExecuteAsync(KodiLiveControlCommand.InputSelect, KodiVolumeArgument.Absolute(10))).State == KodiLiveControlState.InvalidParameter);
    Check((await c.ExecuteAsync(KodiLiveControlCommand.ApplicationSetVolume)).State == KodiLiveControlState.InvalidParameter);
    Check(t.Calls == 0);
    var ok = await c.ExecuteAsync(KodiLiveControlCommand.InputSelect);
    Check(ok.State == KodiLiveControlState.Accepted && t.Last == KodiLiveControlCommand.InputSelect && t.LastVolume is null);
});

await Test("M7-2 Volume akzeptiert nur 0–100 oder Schritt", async () =>
{
    try { KodiVolumeArgument.Absolute(-1); throw new Exception("negativ akzeptiert"); } catch (ArgumentOutOfRangeException) { }
    try { KodiVolumeArgument.Absolute(101); throw new Exception("101 akzeptiert"); } catch (ArgumentOutOfRangeException) { }
    Check(KodiVolumeArgument.Absolute(0).AbsoluteValue == 0 && KodiVolumeArgument.Absolute(100).IsAbsolute);
    Check(KodiVolumeArgument.Increment().Step == 1 && KodiVolumeArgument.Decrement().Step == -1 && !KodiVolumeArgument.Increment().IsAbsolute);
    var t = new FakeLiveTransport("device-a");
    using var c = new KodiLiveControl(t, () => true);
    Check((await c.ExecuteAsync(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Absolute(42))).State == KodiLiveControlState.Accepted);
    Check(t.LastVolume is { IsAbsolute: true } vol && vol.AbsoluteValue == 42);
});

await Test("M7-3 Live Control führt nur eine Aktion zur Zeit aus", async () =>
{
    var tcs = new TaskCompletionSource<KodiLiveControlTransportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    var t = new FakeLiveTransport("device-a") { OnSend = (_, _, _) => tcs.Task };
    using var c = new KodiLiveControl(t, () => true);
    var running = c.ExecuteAsync(KodiLiveControlCommand.InputUp);
    var second = await c.ExecuteAsync(KodiLiveControlCommand.InputDown);
    Check(second.State == KodiLiveControlState.Busy && t.Calls == 1);
    tcs.SetResult(KodiLiveControlTransportResult.Accepted);
    Check((await running).State == KodiLiveControlState.Accepted && t.Calls == 1);
});

await Test("M7-5 Live Control verweigert Aktionen ohne aktive Sitzung", async () =>
{
    var t = new FakeLiveTransport("device-a");
    var active = false;
    using var c = new KodiLiveControl(t, () => active);
    Check((await c.ExecuteAsync(KodiLiveControlCommand.PlayerPlayPause)).State == KodiLiveControlState.SessionInactive);
    Check(t.Calls == 0);
    active = true;
    Check((await c.ExecuteAsync(KodiLiveControlCommand.PlayerPlayPause)).State == KodiLiveControlState.Accepted && t.Calls == 1);
});

await Test("M7-4/M7-6 Live Control meldet feste Texte und keine Serverantwort", async () =>
{
    var t = new FakeLiveTransport("device-a") { Result = KodiLiveControlTransportResult.Rejected };
    using var c = new KodiLiveControl(t, () => true);
    var rejected = await c.ExecuteAsync(KodiLiveControlCommand.PlayerStop);
    Check(rejected.State == KodiLiveControlState.Rejected && rejected.DisplayText == "Kodi hat die Aktion abgelehnt.");
    t.Result = KodiLiveControlTransportResult.Accepted;
    var query = await c.ExecuteAsync(KodiLiveControlCommand.ApplicationGetVolume);
    Check(query.State == KodiLiveControlState.Accepted && query.DisplayText == "Antwort erhalten.");
    t.Result = KodiLiveControlTransportResult.Unavailable;
    var unanswered = await c.ExecuteAsync(KodiLiveControlCommand.PlayerGetActivePlayers);
    Check(unanswered.DisplayText == "keine Antwort." && !unanswered.DisplayText.Contains("synthetic", StringComparison.Ordinal));
});

await Test("M7 Live Control meldet Abbruch vor Versand und Verlust nach Versand getrennt", async () =>
{
    var t = new FakeLiveTransport("device-a");
    using var c = new KodiLiveControl(t, () => true);
    using var pre = new CancellationTokenSource(); pre.Cancel();
    try { await c.ExecuteAsync(KodiLiveControlCommand.InputBack, cancellationToken: pre.Token); throw new Exception("Abbruch ignoriert"); }
    catch (OperationCanceledException) { }
    Check(t.Calls == 0);
    using var run = new CancellationTokenSource();
    t.OnSend = (_, _, tok) => { run.Cancel(); return Task.FromCanceled<KodiLiveControlTransportResult>(tok); };
    Check((await c.ExecuteAsync(KodiLiveControlCommand.InputBack, cancellationToken: run.Token)).State == KodiLiveControlState.OutcomeUnknown && t.Calls == 1);
});

await Test("M7 Live Control wiederholt Fehler nicht und verrät keine Einzelheiten", async () =>
{
    var t = new FakeLiveTransport("device-a") { OnSend = (_, _, _) => throw new InvalidOperationException("synthetic secret") };
    using var c = new KodiLiveControl(t, () => true);
    var result = await c.ExecuteAsync(KodiLiveControlCommand.InputHome);
    Check(result.State == KodiLiveControlState.OutcomeUnknown && t.Calls == 1);
    Check(!result.DisplayText.Contains("synthetic", StringComparison.Ordinal));
});

await Test("M7-8 Live-Control sendet je Navigationskommando genau die zugeordnete Aktion", async () =>
{
    var handler = new LiveHandler();
    using var transport = new KodiLiveControlHttpTransport("device-a", Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    var expected = new Dictionary<KodiLiveControlCommand, string>
    {
        [KodiLiveControlCommand.InputLeft] = "Input.Left",
        [KodiLiveControlCommand.InputRight] = "Input.Right",
        [KodiLiveControlCommand.InputUp] = "Input.Up",
        [KodiLiveControlCommand.InputDown] = "Input.Down",
        [KodiLiveControlCommand.InputSelect] = "Input.Select",
        [KodiLiveControlCommand.InputBack] = "Input.Back",
        [KodiLiveControlCommand.InputHome] = "Input.Home",
        [KodiLiveControlCommand.InputContextMenu] = "Input.ContextMenu",
    };
    foreach (var (command, method) in expected)
    {
        handler.Methods.Clear();
        Check(await transport.SendAsync(command, null, default) == KodiLiveControlTransportResult.Accepted);
        Check(handler.Methods.Count(name => name == method) == 1);
        Check(handler.Methods.Count == 3);
    }
});

await Test("M7-8 Live-Control prüft Player vor Wiedergabebefehlen und sendet nicht blind", async () =>
{
    var handler = new LiveHandler { Players = 0 };
    using var transport = new KodiLiveControlHttpTransport("device-a", Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    Check(await transport.SendAsync(KodiLiveControlCommand.PlayerPlayPause, null, default) == KodiLiveControlTransportResult.NoActivePlayer);
    handler.Methods.Clear(); handler.Players = 2;
    Check(await transport.SendAsync(KodiLiveControlCommand.PlayerStop, null, default) == KodiLiveControlTransportResult.AmbiguousPlayers);
    Check(handler.Methods.All(name => name is not ("Player.PlayPause" or "Player.Stop")));
    handler.Methods.Clear(); handler.Players = 1;
    Check(await transport.SendAsync(KodiLiveControlCommand.PlayerStop, null, default) == KodiLiveControlTransportResult.Accepted);
    Check(handler.Methods.Count(name => name == "Player.Stop") == 1);
    Check(handler.LastPlayerId == 1);
});

await Test("M7-8 Live-Control überträgt Lautstärke nur für Application.SetVolume", async () =>
{
    var handler = new LiveHandler();
    using var transport = new KodiLiveControlHttpTransport("device-a", Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    Check(await transport.SendAsync(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Absolute(42), default) == KodiLiveControlTransportResult.Accepted);
    Check(handler.Methods.Count(name => name == "Application.SetVolume") == 1 && handler.LastAbsoluteVolume == 42);
    handler.Methods.Clear();
    Check(await transport.SendAsync(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Decrement(), default) == KodiLiveControlTransportResult.Accepted);
    Check(handler.LastVolumeToken == "decrement");
    handler.Methods.Clear();
    Check(await transport.SendAsync(KodiLiveControlCommand.ApplicationGetVolume, null, default) == KodiLiveControlTransportResult.Accepted);
    Check(handler.Methods.Count(name => name == "Application.GetProperties") == 1 &&
        handler.Methods.All(name => name != "Application.GetVolume"));
    handler.Methods.Clear();
    try { await transport.SendAsync(KodiLiveControlCommand.InputUp, KodiVolumeArgument.Absolute(10), default); throw new Exception("Volume an Navigation akzeptiert"); }
    catch (ArgumentException) { }
    try { await transport.SendAsync(KodiLiveControlCommand.ApplicationSetVolume, null, default); throw new Exception("SetVolume ohne Angabe akzeptiert"); }
    catch (ArgumentException) { }
    Check(handler.Methods.Count == 0);
});

await Test("M7-8 Live-Control meldet fehlende Berechtigung ohne Aktion", async () =>
{
    var handler = new LiveHandler { DenyPermission = true };
    using var transport = new KodiLiveControlHttpTransport("device-a", Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    Check(await transport.SendAsync(KodiLiveControlCommand.InputHome, null, default) == KodiLiveControlTransportResult.Unavailable);
    Check(await transport.SendAsync(KodiLiveControlCommand.ApplicationSetVolume, KodiVolumeArgument.Absolute(5), default) == KodiLiveControlTransportResult.Unavailable);
    Check(await transport.SendAsync(KodiLiveControlCommand.ApplicationGetVolume, null, default) == KodiLiveControlTransportResult.Unavailable);
    Check(handler.Methods.All(name => name == "JSONRPC.Permission"));
});

await Test("M7-8 VolumeClient liest nur bestätigte Werte zwischen 0 und 100", async () =>
{
    var handler = new LiveHandler();
    using var client = new KodiVolumeControlClient(Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    var read = await client.ReadAsync();
    Check(read.State == KodiVolumeControlState.Accepted && read.Volume == 42);
    // Regression: Kodi 21 kennt Application.GetVolume nicht; gelesen wird Application.GetProperties.
    Check(handler.Methods.Count(name => name == "Application.GetProperties") == 1);
    Check(handler.Methods.All(name => name != "Application.GetVolume"));
    Check(handler.LastReadProperties is { Count: 1 } requested && requested[0] == "volume");
    handler.ReadVolumeResult = "{\"volume\":101}";
    var outOfRange = await client.ReadAsync();
    Check(outOfRange.State == KodiVolumeControlState.OutcomeUnknown && outOfRange.Volume is null);
    handler.ReadVolumeResult = "{\"volume\":\"laut\"}";
    Check((await client.ReadAsync()).State == KodiVolumeControlState.OutcomeUnknown);
    handler.ReadVolumeResult = "{\"muted\":false}";
    Check((await client.ReadAsync()).State == KodiVolumeControlState.OutcomeUnknown);
    handler.ReadVolumeResult = "42";
    Check((await client.ReadAsync()).State == KodiVolumeControlState.OutcomeUnknown);
    handler.Methods.Clear(); handler.DenyPermission = true;
    Check((await client.ReadAsync()).State == KodiVolumeControlState.Unavailable);
    Check(handler.Methods.Count(name => name == "Application.GetProperties") == 0);
});

await Test("M7-8 VolumeClient setzt absolute Werte und Schritte, ohne Berechtigung nicht", async () =>
{
    var handler = new LiveHandler();
    using var client = new KodiVolumeControlClient(Endpoint("http://192.0.2.20:8080"), TimeSpan.FromSeconds(2), handler);
    Check(await client.SetAsync(KodiVolumeArgument.Absolute(30)) == KodiVolumeControlState.Accepted);
    Check(handler.LastAbsoluteVolume == 30);
    Check(await client.SetAsync(KodiVolumeArgument.Increment()) == KodiVolumeControlState.Accepted);
    Check(handler.LastVolumeToken == "increment");
    Check(await client.SetAsync(KodiVolumeArgument.Decrement()) == KodiVolumeControlState.Accepted);
    Check(handler.LastVolumeToken == "decrement");
    handler.Methods.Clear(); handler.DenyPermission = true;
    Check(await client.SetAsync(KodiVolumeArgument.Absolute(10)) == KodiVolumeControlState.Unavailable);
    Check(handler.Methods.Count(name => name == "Application.SetVolume") == 0);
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

sealed class PlaybackHandler(Func<string, JsonElement, CancellationToken, string> result) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public bool WrongId { get; init; }
    public bool Unauthorized { get; init; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        if (Unauthorized) return new(HttpStatusCode.Unauthorized);
        using var doc = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var root = doc.RootElement;
        var id = root.GetProperty("id").GetInt64() + (WrongId ? 1 : 0);
        var method = root.GetProperty("method").GetString()!;
        var json = result(method, root, token);
        return new(HttpStatusCode.OK) { Content = new StringContent($"{{\"jsonrpc\":\"2.0\",\"id\":{id},\"result\":{json}}}", Encoding.UTF8, "application/json") };
    }
}

sealed class LiveHandler : HttpMessageHandler
{
    public int Players { get; set; } = 1;
    public int PlayerId { get; set; } = 1;
    public bool DenyPermission { get; set; }
    public string VolumeResult { get; set; } = "42";
    public string ReadVolumeResult { get; set; } = "{\"volume\":42}";
    public List<string> Methods { get; } = new();
    public IReadOnlyList<string>? LastReadProperties { get; private set; }
    public int? LastAbsoluteVolume { get; private set; }
    public string? LastVolumeToken { get; private set; }
    public int? LastPlayerId { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        using var doc = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var root = doc.RootElement;
        var method = root.GetProperty("method").GetString()!;
        Methods.Add(method);
        var id = root.GetProperty("id").GetInt64();
        string result = method switch
        {
            "JSONRPC.Permission" => DenyPermission
                ? "{\"navigate\":false,\"controlplayback\":false,\"readdata\":false}"
                : "{\"navigate\":true,\"controlplayback\":true,\"readdata\":true}",
            "JSONRPC.Introspect" => Introspect(root),
            "Player.GetActivePlayers" => "[" + string.Join(",", Enumerable.Range(0, Players)
                .Select(index => $"{{\"playerid\":{PlayerId + index},\"type\":\"video\"}}")) + "]",
            "Player.GetProperties" => "{\"speed\":1,\"percentage\":10.5,\"time\":{\"hours\":0,\"minutes\":0,\"seconds\":5,\"milliseconds\":0},\"totaltime\":{\"hours\":0,\"minutes\":1,\"seconds\":0,\"milliseconds\":0}}",
            "Player.PlayPause" => Record($"{{\"speed\":0}}", root),
            "Player.Stop" => Record("\"OK\"", root),
            "Application.GetVolume" => VolumeResult,
            "Application.GetProperties" => RecordReadVolume(root),
            "Application.SetVolume" => RecordVolume(VolumeResult, root),
            _ => "\"OK\"",
        };
        return new(HttpStatusCode.OK)
        {
            Content = new StringContent($"{{\"jsonrpc\":\"2.0\",\"id\":{id},\"result\":{result}}}", Encoding.UTF8, "application/json")
        };
    }

    private static string Introspect(JsonElement root)
    {
        var name = root.GetProperty("params").GetProperty("filter").GetProperty("id").GetString();
        var permission = name == "Application.GetProperties" ? "ReadData"
            : name is "Application.SetVolume" or "Player.PlayPause" or "Player.Stop" ? "ControlPlayback"
            : "Navigate";
        return $"{{\"methods\":{{\"{name}\":{{\"type\":\"method\",\"permission\":\"{permission}\"}}}}}}";
    }

    /// <summary>Zeichnet die abgefragten Felder auf und beantwortet die Lautstärkeabfrage.</summary>
    private string RecordReadVolume(JsonElement root)
    {
        if (root.TryGetProperty("params", out var parameters) && parameters.TryGetProperty("properties", out var properties) &&
            properties.ValueKind == JsonValueKind.Array)
            LastReadProperties = properties.EnumerateArray().Select(item => item.GetString() ?? "").ToArray();
        return ReadVolumeResult;
    }

    private string Record(string result, JsonElement root)
    {
        if (root.TryGetProperty("params", out var parameters) && parameters.TryGetProperty("playerid", out var id) &&
            id.TryGetInt32(out var playerId))
            LastPlayerId = playerId;
        return result;
    }

    private string RecordVolume(string result, JsonElement root)
    {
        if (root.TryGetProperty("params", out var parameters) && parameters.TryGetProperty("volume", out var volume))
        {
            if (volume.ValueKind == JsonValueKind.Number && volume.TryGetInt32(out var absolute)) LastAbsoluteVolume = absolute;
            else if (volume.ValueKind == JsonValueKind.String) LastVolumeToken = volume.GetString();
        }
        return result;
    }
}

sealed class FakeLiveTransport(string deviceId) : IKodiLiveControlTransport
{
    public string DeviceId => deviceId;
    public int Calls { get; private set; }
    public KodiLiveControlCommand? Last { get; private set; }
    public KodiVolumeArgument? LastVolume { get; private set; }
    public KodiLiveControlTransportResult Result { get; set; } = KodiLiveControlTransportResult.Accepted;
    public Func<KodiLiveControlCommand, KodiVolumeArgument?, CancellationToken, Task<KodiLiveControlTransportResult>>? OnSend { get; set; }
    public Task<KodiLiveControlTransportResult> SendAsync(KodiLiveControlCommand command, KodiVolumeArgument? volume, CancellationToken cancellationToken)
    {
        Calls++;
        Last = command;
        LastVolume = volume;
        return OnSend is null ? Task.FromResult(Result) : OnSend(command, volume, cancellationToken);
    }
}
