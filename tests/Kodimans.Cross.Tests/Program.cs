using System.Diagnostics;
using Kodimans.App.Cross;
using Kodimans.Core.Vega;

// Offline tests only: jede Prüfung liefert ihre Antwort über einen Stub, nie über ein Gerät.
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

static async Task WaitFor(Func<bool> condition, string message)
{
    var watch = Stopwatch.StartNew();
    while (watch.Elapsed < TimeSpan.FromSeconds(5))
    {
        if (condition()) return;
        await Task.Delay(20);
    }
    throw new InvalidOperationException(message);
}

static VegaPreviewViewModel Model(IVegaProbe probe, string host = "192.0.2.50", string port = "5555") =>
    new(probe) { Host = host, Port = port };

await Test("Ergebnis der Kerndiagnose erscheint unverändert", async () =>
{
    var answer = new VegaProbeResult(VegaProbeState.Answered, VegaEvidence.NoGreeting, 0);
    var model = Model(new StubProbe((_, _) => Task.FromResult(answer)));
    model.ProbeCommand.Execute(null);
    await WaitFor(() => model.Status != VegaDiagnosisText.NotProbed, "Kein Statustext nach der Prüfung.");
    Check(model.Status == VegaDiagnosisText.Describe(answer), "Statustext weicht von der Kernbibliothek ab.");
    Check(!model.Status.Contains("192.0.2.50", StringComparison.Ordinal) &&
          !model.Status.Contains("5555", StringComparison.Ordinal), "Adresse oder Port steht im Statustext.");
    Check(!model.IsBusy, "Beschäftigt-Zustand blieb nach dem Ende gesetzt.");
});

await Test("Während der Prüfung ist der Knopf gesperrt", async () =>
{
    var gate = new TaskCompletionSource<VegaProbeResult>();
    var entered = new TaskCompletionSource();
    var model = Model(new StubProbe(async (_, _) =>
    {
        entered.TrySetResult();
        return await gate.Task;
    }));
    model.ProbeCommand.Execute(null);
    await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    Check(model.IsBusy, "Beschäftigt-Zustand fehlt.");
    Check(model.BusyText.Length > 0, "Kein Hinweis während der Prüfung.");
    Check(!model.ProbeCommand.CanExecute(null), "Zweiter Klick wäre möglich.");
    gate.SetResult(new VegaProbeResult(VegaProbeState.Refused, VegaEvidence.None, 0));
    await WaitFor(() => !model.IsBusy, "Beschäftigt-Zustand endet nicht.");
    Check(model.ProbeCommand.CanExecute(null), "Knopf bleibt nach dem Ende gesperrt.");
});

await Test("Abbrechen endet mit festem Text", async () =>
{
    var model = Model(new StubProbe(async (_, token) =>
    {
        await Task.Delay(Timeout.Infinite, token);
        return VegaProbeResult.Cancelled;
    }));
    model.ProbeCommand.Execute(null);
    await WaitFor(() => model.IsBusy, "Prüfung startet nicht.");
    Check(model.CancelCommand.CanExecute(null), "Abbrechen ist gesperrt.");
    model.CancelCommand.Execute(null);
    await WaitFor(() => !model.IsBusy, "Abbruch beendet die Prüfung nicht.");
    Check(model.Status == "Abgebrochen; es wurde nichts verändert.", "Abbruchtext weicht ab: " + model.Status);
});

await Test("Ausnahme der Prüfung ergibt festen Fehlertext", async () =>
{
    var model = Model(new StubProbe((_, _) => throw new InvalidOperationException("roh")));
    model.ProbeCommand.Execute(null);
    await WaitFor(() => model.Status != VegaDiagnosisText.NotProbed, "Kein Statustext nach dem Fehler.");
    Check(model.Status == "Die Prüfung ist unerwartet fehlgeschlagen; es wurde nichts verändert.",
        "Fehlertext weicht ab: " + model.Status);
    Check(!model.Status.Contains("roh", StringComparison.Ordinal), "Rohe Ausnahme steht im Text.");
});

await Test("Ungültige Adresse wird ohne Verbindung gemeldet", async () =>
{
    var calls = 0;
    var model = Model(new StubProbe((_, _) => { calls++; return Task.FromResult(VegaProbeResult.Cancelled); }), "", "5555");
    model.ProbeCommand.Execute(null);
    await WaitFor(() => model.Status != VegaDiagnosisText.NotProbed, "Kein Statustext.");
    Check(calls == 0, "Es wurde trotz ungültiger Adresse verbunden.");
    Check(model.Status == VegaDiagnosisText.Describe(VegaTargetError.MissingHost), "Text weicht ab: " + model.Status);
});

await Test("Fähigkeitsliste stimmt mit der Kernbibliothek überein", async () =>
{
    var model = Model(new StubProbe((_, _) => Task.FromResult(VegaProbeResult.Cancelled)));
    var expected = VegaCapabilities.DescribeAll(VegaCapabilities.DetectPlatform());
    Check(model.Capabilities.Count == expected.Count, "Anzahl der Fähigkeiten weicht ab.");
    Check(model.Capabilities.Count(row => row.StateText == "verfügbar") == expected.Count(status => status.IsAvailable),
        "Zahl der verfügbaren Fähigkeiten weicht ab.");
    Check(model.Capabilities.All(row => row.Reason.Length > 0), "Ein Grund fehlt.");
    Check(model.PlatformText.Contains("Betriebssystem", StringComparison.Ordinal), "Plattform wird nicht benannt.");
    await Task.CompletedTask;
});

await Test("Hinweis- und Über-Text nennen die echten Grenzen", async () =>
{
    var model = Model(new StubProbe((_, _) => Task.FromResult(VegaProbeResult.Cancelled)));
    Check(model.AboutText.Contains("getprop", StringComparison.Ordinal), "Fehlende Android-Werkzeuge nicht genannt.");
    Check(model.AboutText.Contains("macOS", StringComparison.Ordinal) &&
          model.AboutText.Contains("Ubuntu", StringComparison.Ordinal), "SDK-Plattformen nicht genannt.");
    Check(!model.AboutText.Contains("ADB gibt es dort nicht", StringComparison.Ordinal), "Alte Falschaussage steht noch im Text.");
    Check(model.ScopeHint.Contains("WPF", StringComparison.Ordinal), "Abgrenzung zur Windows-Fassung fehlt.");
    await Task.CompletedTask;
});

Console.WriteLine($"{executed - failures} von {executed} Prüfungen bestanden.");
return failures == 0 ? 0 : 1;

sealed class StubProbe(Func<VegaTarget, CancellationToken, Task<VegaProbeResult>> run) : IVegaProbe
{
    public Task<VegaProbeResult> ProbeAsync(VegaTarget target, CancellationToken cancellationToken = default) =>
        run(target, cancellationToken);
}
