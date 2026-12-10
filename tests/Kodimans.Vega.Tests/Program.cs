using System.Net;
using System.Net.Sockets;
using System.Text;
using Kodimans.Core.Diagnostics;
using Kodimans.Core.Vega;

// Offline tests only: the probe is exercised against loopback listeners, never against a device.
var failures = 0;
var executed = 0;
async Task Test(string name, Func<Task> run)
{
    executed++;
    try { await run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception exception) { failures++; Console.Error.WriteLine($"FAIL {name}: {exception.Message}"); }
}

void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static string Port(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

static byte[] AdbGreeting()
{
    // CNXN header shape: command word, version, payload length, payload, checksum, magic.
    var buffer = new byte[24];
    Encoding.ASCII.GetBytes("CNXN").CopyTo(buffer, 0);
    BitConverter.GetBytes(0x01000001).CopyTo(buffer, 4);
    BitConverter.GetBytes(16).CopyTo(buffer, 8);
    return buffer;
}

await Test("Adresse und Port werden streng geprüft", () =>
{
    Check(VegaTarget.TryCreate("192.0.2.50", "5555", out var target, out var error) && error == VegaTargetError.None,
        "Gültige Adresse abgelehnt.");
    Check(target.Host == "192.0.2.50" && target.Port == 5555, "Adresse oder Port falsch übernommen.");
    Check(target.ToString() == "192.0.2.50:5555", "Darstellung weicht ab.");
    Check(VegaTarget.TryCreate(" firetv.lan ", " 5555 ", out var trimmed, out _) && trimmed.Host == "firetv.lan",
        "Leerzeichen wurden nicht entfernt.");
    Check(VegaTarget.TryCreate("firetv", "5555", out _, out _), "Einfacher Gerätename abgelehnt.");
    Check(VegaTarget.TryCreate("192.0.2.50", "65535", out _, out _), "Größter Port abgelehnt.");
    Check(VegaTarget.TryCreate("192.0.2.50", "1", out _, out _), "Kleinster Port abgelehnt.");

    var rejected = new (string? Host, string? Port, VegaTargetError Expected)[]
    {
        (null, "5555", VegaTargetError.MissingHost),
        ("", "5555", VegaTargetError.MissingHost),
        ("   ", "5555", VegaTargetError.MissingHost),
        ("192.0.2.50", null, VegaTargetError.MissingPort),
        ("192.0.2.50", "", VegaTargetError.MissingPort),
        ("192.0.2.50", "0", VegaTargetError.InvalidPort),
        ("192.0.2.50", "65536", VegaTargetError.InvalidPort),
        ("192.0.2.50", "-1", VegaTargetError.InvalidPort),
        ("192.0.2.50", "55 55", VegaTargetError.InvalidPort),
        ("192.0.2.50", "abc", VegaTargetError.InvalidPort),
        ("192.0.2.50:5555", "5555", VegaTargetError.InvalidHost),
        ("http://192.0.2.50", "5555", VegaTargetError.InvalidHost),
        ("192.0.2.50/24", "5555", VegaTargetError.InvalidHost),
        ("192.0.2.50\\x", "5555", VegaTargetError.InvalidHost),
        ("user@192.0.2.50", "5555", VegaTargetError.InvalidHost),
        ("192.0.2.50?x=1", "5555", VegaTargetError.InvalidHost),
        ("999.168.178.50", "5555", VegaTargetError.InvalidHost),
        ("192.0.2.050", "5555", VegaTargetError.InvalidHost),
        ("1.2.3", "5555", VegaTargetError.InvalidHost),
        ("fire tv", "5555", VegaTargetError.InvalidHost),
        ("-firetv", "5555", VegaTargetError.InvalidHost),
        ("firetv-", "5555", VegaTargetError.InvalidHost),
        (".firetv", "5555", VegaTargetError.InvalidHost),
        ("firetv..lan", "5555", VegaTargetError.InvalidHost),
        (new string('a', 64) + ".lan", "5555", VegaTargetError.InvalidHost),
        (new string('a', 250) + ".lan", "5555", VegaTargetError.InvalidHost)
    };
    foreach (var (host, port, expected) in rejected)
    {
        var accepted = VegaTarget.TryCreate(host, port, out _, out var actual);
        Check(!accepted, $"Ungültige Eingabe akzeptiert: {host}:{port}");
        Check(actual == expected, $"Falscher Fehler für {host}:{port}: {actual} statt {expected}.");
    }

    return Task.CompletedTask;
});

await Test("Ungültige Adresse löst keinen Verbindungsversuch aus", async () =>
{
    var probe = new CountingProbe();
    var report = await new VegaDiagnosisService(probe).DiagnoseAsync("http://x", "5555");
    Check(!report.IsValidTarget && report.Probe is null, "Ungültige Adresse als gültig gemeldet.");
    Check(probe.Calls == 0, "Trotz ungültiger Adresse wurde verbunden.");
    Check(report.Text == VegaDiagnosisText.Describe(VegaTargetError.InvalidHost), "Meldung weicht vom festen Text ab.");
});

await Test("ADB-Kennung belegt nur einen ADB-Dienst", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint(AdbGreeting());
    var probe = new TcpVegaProbe(readTimeout: TimeSpan.FromSeconds(2));
    var report = await new VegaDiagnosisService(probe).DiagnoseAsync("127.0.0.1", Port(endpoint.Port));
    Check(report.Probe?.State == VegaProbeState.Answered, "Antwort nicht als Antwort gemeldet.");
    Check(report.Probe?.Evidence == VegaEvidence.AdbGreeting, "ADB-Kennung nicht erkannt.");
    Check(report.Text.Contains("ADB-Kennung", StringComparison.Ordinal), "Meldung nennt die ADB-Kennung nicht.");
    // Am 10.12.2026 belegt: ein Vega-OS-Gerät antwortet auf ADB, hat aber kein Android.
    Check(!report.Text.Contains("Fire OS oder Android", StringComparison.Ordinal),
        "Meldung leitet aus der ADB-Kennung ein Betriebssystem ab.");
    Check(report.Text.Contains("kein Betriebssystem", StringComparison.Ordinal) &&
          report.Text.Contains("getprop", StringComparison.Ordinal),
        "Grenze der ADB-Kennung wird nicht genannt.");
    Check(!report.Text.Contains("127.0.0.1", StringComparison.Ordinal), "Meldung enthält die Adresse.");
    Check(!report.Text.Contains(Port(endpoint.Port), StringComparison.Ordinal), "Meldung enthält den Port.");
});

await Test("Fremde Antwort ergibt nur einen Verdacht", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint(Encoding.ASCII.GetBytes("HTTP/1.1 400 Bad Request\r\n"));
    var probe = new TcpVegaProbe(readTimeout: TimeSpan.FromSeconds(2));
    var report = await new VegaDiagnosisService(probe).DiagnoseAsync("127.0.0.1", Port(endpoint.Port));
    Check(report.Probe?.Evidence == VegaEvidence.NotAdb, "Fremde Antwort nicht als solche erkannt.");
    Check(report.Text.Contains("möglicherweise Vega OS", StringComparison.Ordinal), "Verdacht nicht benannt.");
    Check(report.Text.Contains("nicht bestätigt", StringComparison.Ordinal), "Verdacht nicht als unbestätigt gekennzeichnet.");
    Check(!report.Text.Contains("erkannt.", StringComparison.Ordinal), "Verdacht wird als Beweis formuliert.");
});

await Test("Stiller Port ergibt keine Aussage", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint();
    var probe = new TcpVegaProbe(readTimeout: TimeSpan.FromMilliseconds(400));
    var report = await new VegaDiagnosisService(probe).DiagnoseAsync("127.0.0.1", Port(endpoint.Port));
    Check(report.Probe?.State == VegaProbeState.Answered, "Stiller Port nicht als Antwort gemeldet.");
    Check(report.Probe?.Evidence == VegaEvidence.NoGreeting, "Stille nicht als Stille erkannt.");
    Check(report.Text.Contains("keine Aussage", StringComparison.Ordinal), "Fehlende Aussage nicht benannt.");
    // Beobachtet am 10.12.2026 an einem Vega-OS-Gerät: auch Stille ist kein Beweis.
    Check(report.Text.Contains("kein Beweis", StringComparison.Ordinal) &&
          report.Text.Contains("Vega-OS-Gerät", StringComparison.Ordinal),
        "Grenze der stillen Antwort wird nicht benannt.");
});

await Test("Abgelehnter Port wird benannt", async () =>
{
    var port = FreePort();
    var result = await new TcpVegaProbe().ProbeAsync(new VegaTarget("127.0.0.1", port));
    Check(result.State == VegaProbeState.Refused, $"Abgelehnter Port als {result.State} gemeldet.");
    Check(VegaDiagnosisText.Describe(result).Contains("abgelehnt", StringComparison.Ordinal), "Meldung nennt die Ablehnung nicht.");
});

await Test("Es wird genau einmal verbunden und nichts gesendet", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint();
    var probe = new TcpVegaProbe(readTimeout: TimeSpan.FromMilliseconds(300));
    await new VegaDiagnosisService(probe).DiagnoseAsync("127.0.0.1", Port(endpoint.Port));
    await Task.Delay(200);
    Check(endpoint.AcceptCount == 1, $"Es wurde {endpoint.AcceptCount}× verbunden statt einmal.");
    Check(endpoint.ReceivedBytes == 0, "Die Diagnose hat Daten gesendet.");
});

await Test("Abbruch vor dem Versuch wird gemeldet", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint();
    using var cancellation = new CancellationTokenSource();
    await cancellation.CancelAsync();
    var probe = new TcpVegaProbe();
    var report = await new VegaDiagnosisService(probe).DiagnoseAsync("127.0.0.1", Port(endpoint.Port), cancellation.Token);
    Check(report.Probe?.State == VegaProbeState.Cancelled, $"Abbruch als {report.Probe?.State} gemeldet.");
    Check(endpoint.AcceptCount == 0, "Trotz Abbruch wurde verbunden.");
});

await Test("Zeitlimits werden geprüft", () =>
{
    CheckThrows<ArgumentOutOfRangeException>(() => new TcpVegaProbe(TimeSpan.Zero), "Null als Verbindungszeitlimit akzeptiert.");
    CheckThrows<ArgumentOutOfRangeException>(() => new TcpVegaProbe(readTimeout: TimeSpan.FromSeconds(31)),
        "Zu großes Lesezeitlimit akzeptiert.");
    CheckThrows<ArgumentOutOfRangeException>(() => new TcpVegaProbe(TimeSpan.FromSeconds(-1), TimeSpan.FromSeconds(1)),
        "Negatives Zeitlimit akzeptiert.");
    return Task.CompletedTask;
});

await Test("Fähigkeiten: nur die Diagnose ist verfügbar", () =>
{
    foreach (var platform in Enum.GetValues<VegaHostPlatform>())
    {
        var all = VegaCapabilities.DescribeAll(platform);
        Check(all.Count == Enum.GetValues<VegaCapability>().Length, "Nicht jede Fähigkeit wird beschrieben.");
        var diagnosis = all.Single(status => status.Capability == VegaCapability.Diagnosis);
        Check(diagnosis.IsAvailable, $"Diagnose auf {platform} gesperrt.");
        foreach (var status in all.Where(status => status.Capability != VegaCapability.Diagnosis))
        {
            Check(!status.IsAvailable, $"{status.Capability} auf {platform} als verfügbar gemeldet.");
            Check(status.Reason.Contains("nicht", StringComparison.Ordinal), $"Grund für {status.Capability} nennt die Sperre nicht.");
            Check(!status.Reason.Contains("192.0.2", StringComparison.Ordinal), $"Grund für {status.Capability} enthält eine Adresse.");
        }
    }

    var windows = VegaCapabilities.Describe(VegaCapability.VdaConnection, VegaHostPlatform.Windows);
    Check(windows.Reason.Contains("macOS", StringComparison.Ordinal) && windows.Reason.Contains("Windows", StringComparison.Ordinal),
        "Windows-Grund nennt die Plattformgrenze nicht.");
    Check(VegaCapabilities.DetectPlatform() == (OperatingSystem.IsWindows() ? VegaHostPlatform.Windows
        : OperatingSystem.IsMacOS() ? VegaHostPlatform.MacOs : VegaHostPlatform.Linux), "Plattform falsch erkannt.");
    return Task.CompletedTask;
});

await Test("Journalcodes tragen feste Schweregrade", () =>
{
    var log = new DiagnosticEventLog(capacity: 16);
    (DiagnosticEventCode Code, DiagnosticSeverity Expected)[] expected =
    [
        (DiagnosticEventCode.VegaProbeStarted, DiagnosticSeverity.Information),
        (DiagnosticEventCode.VegaProbeAnswered, DiagnosticSeverity.Information),
        (DiagnosticEventCode.VegaProbeCancelled, DiagnosticSeverity.Information),
        (DiagnosticEventCode.VegaProbeUnanswered, DiagnosticSeverity.Warning),
        (DiagnosticEventCode.VegaProbeFailed, DiagnosticSeverity.Error)
    ];
    foreach (var (code, severity) in expected) log.Record(code);
    var recorded = log.Snapshot();
    Check(recorded.Count == expected.Length, "Nicht jeder Code wurde aufgenommen.");
    for (var index = 0; index < expected.Length; index++)
        Check(recorded[index].Code == expected[index].Code && recorded[index].Severity == expected[index].Expected,
            $"Schweregrad für {expected[index].Code} weicht ab.");
    return Task.CompletedTask;
});

await Test("Diagnose journalisiert Start und Ergebnis", async () =>
{
    using var endpoint = new LoopbackVegaEndpoint();
    var log = new DiagnosticEventLog(capacity: 16);
    var probe = new TcpVegaProbe(readTimeout: TimeSpan.FromMilliseconds(300));
    await new VegaDiagnosisService(probe, log).DiagnoseAsync("127.0.0.1", Port(endpoint.Port));
    var codes = log.Snapshot().Select(entry => entry.Code).ToArray();
    Check(codes.Length == 2 && codes[0] == DiagnosticEventCode.VegaProbeStarted &&
          codes[1] == DiagnosticEventCode.VegaProbeAnswered, "Start und Ergebnis wurden nicht journalisiert.");

    var invalid = new DiagnosticEventLog(capacity: 16);
    await new VegaDiagnosisService(new CountingProbe(), invalid).DiagnoseAsync("192.0.2.50", "0");
    var invalidCodes = invalid.Snapshot().Select(entry => entry.Code).ToArray();
    Check(invalidCodes.Length == 1 && invalidCodes[0] == DiagnosticEventCode.VegaProbeFailed,
        "Ungültiges Ziel wurde nicht als Fehler journalisiert.");
    Check(invalid.Snapshot()[0].Severity == DiagnosticSeverity.Error, "Fehlerhafter Code trägt nicht den Schweregrad Fehler.");
});

var summary = $"{executed - failures}/{executed} Prüfungen bestanden, {failures} fehlgeschlagen.";
Console.WriteLine(summary);
return failures == 0 ? 0 : 1;

static int FreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return port;
}

static void CheckThrows<T>(Action action, string message) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException(message);
}

/// <summary>Probe that must not be called; counts calls so a validation test can prove it stays silent.</summary>
sealed class CountingProbe : IVegaProbe
{
    public int Calls { get; private set; }

    public Task<VegaProbeResult> ProbeAsync(VegaTarget target, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(new VegaProbeResult(VegaProbeState.Cancelled, VegaEvidence.None, 0));
    }
}

/// <summary>
/// Loopback listener that counts connections and received bytes. It can answer with a fixed
/// greeting or stay silent; nothing is ever sent back unless a greeting was configured.
/// </summary>
sealed class LoopbackVegaEndpoint : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stop = new();
    private readonly byte[] greeting;
    private readonly Task loop;
    private int accepts;
    private int receivedBytes;

    public LoopbackVegaEndpoint(byte[]? greeting = null)
    {
        this.greeting = greeting ?? [];
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        loop = RunAsync();
    }

    public int Port { get; }

    public int AcceptCount => Volatile.Read(ref accepts);

    public int ReceivedBytes => Volatile.Read(ref receivedBytes);

    public void Dispose()
    {
        stop.Cancel();
        listener.Stop();
        try { loop.Wait(TimeSpan.FromSeconds(2)); } catch (AggregateException) { }
        stop.Dispose();
    }

    private async Task RunAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(stop.Token); }
            catch (OperationCanceledException) { return; }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { return; }
            Interlocked.Increment(ref accepts);
            _ = HandleAsync(client);
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using (client)
        {
            var buffer = new byte[128];
            try
            {
                if (greeting.Length > 0) await client.GetStream().WriteAsync(greeting, stop.Token);
                using var read = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                read.CancelAfter(TimeSpan.FromSeconds(2));
                while (true)
                {
                    var count = await client.GetStream().ReadAsync(buffer, read.Token);
                    if (count == 0) return;
                    Interlocked.Add(ref receivedBytes, count);
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }
    }
}


