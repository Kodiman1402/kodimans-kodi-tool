using System.Diagnostics;
using Kodimans.App.Cross;
using Kodimans.Core.FireTv;
using Kodimans.Core.Vega;
using Kodimans.Infrastructure.Cross;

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

static async Task Throws<T>(Func<Task> action, string message) where T : Exception
{
    try
    {
        await action();
    }
    catch (T)
    {
        return;
    }
    catch (Exception exception)
    {
        throw new InvalidOperationException(message + " Stattdessen: " + exception.GetType().Name + ".");
    }

    throw new InvalidOperationException(message + " Es wurde keine Ausnahme geworfen.");
}

static string NewTempDirectory()
{
    var path = Path.Combine(Path.GetTempPath(), "kodimans-cross-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(path);
    return path;
}

static void DeleteTempDirectory(string path)
{
    try { Directory.Delete(path, recursive: true); }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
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

static AdbProcessResult AdbOk(string output) => new(AdbProcessState.Completed, 0, output, "");

static AdbProcessResult AdbFail(string error) => new(AdbProcessState.Failed, 1, "", error);

// Der gefundene Pfad wird vorgegeben, damit die Prüfung kein echtes Werkzeug braucht. Er liegt im
// Temp-Ordner und ist damit ein vollständiger Pfad, wie ihn die Kernbibliothek verlangt.
static AdbViewModel AdbModel(IAdbProcessRunner runner) =>
    new(runner, _ => new AdbToolLocation(AdbToolState.Found,
        Path.Combine(Path.GetTempPath(), AdbToolLocator.ExecutableName)));

await Test("ADB-Werkzeugsuche übernimmt die Version der Kernbibliothek", async () =>
{
    var model = AdbModel(new StubRunner((arguments, _) => Task.FromResult(arguments.Contains("version")
        ? AdbOk("Android Debug Bridge version 1.0.41")
        : AdbFail("unerwarteter Befehl"))));
    Check(!model.HasSession, "Vor der Suche liegt bereits ein Werkzeug vor.");
    Check(!model.ListDevicesCommand.CanExecute(null), "Geräteliste ist ohne Werkzeug erlaubt.");
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.ToolStatus.Contains("1.0.41", StringComparison.Ordinal),
        "Die Version erscheint nicht im Text: " + model.ToolStatus);
    Check(model.HasSession, "Ein gültiges Werkzeug wurde nicht übernommen.");
    Check(model.ListDevicesCommand.CanExecute(null), "Geräteliste bleibt gesperrt.");
    Check(model.AdbPath == Path.Combine(Path.GetTempPath(), AdbToolLocator.ExecutableName),
        "Der gefundene Pfad wurde nicht eingetragen.");
    Check(!model.IsBusy, "Beschäftigt-Zustand blieb gesetzt.");
});

await Test("Zu altes ADB-Werkzeug wird nicht verwendet", async () =>
{
    var model = AdbModel(new StubRunner((_, _) =>
        Task.FromResult(AdbOk("Android Debug Bridge version 1.0.31"))));
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.ToolStatus.Contains("zu alt", StringComparison.Ordinal),
        "Das alte Werkzeug wurde nicht gemeldet: " + model.ToolStatus);
    Check(model.ToolStatus.Contains(AdbVersionParser.MinimumVersion.ToString(), StringComparison.Ordinal),
        "Die Mindestversion fehlt im Text.");
    Check(!model.HasSession && !model.ListDevicesCommand.CanExecute(null), "Das alte Werkzeug wurde verwendet.");
});

await Test("Geräteliste kürzt Seriennummern und wählt das nutzbare Gerät", async () =>
{
    var model = AdbModel(new StubRunner((arguments, _) => Task.FromResult(arguments.Contains("version")
        ? AdbOk("Android Debug Bridge version 1.0.41")
        : AdbOk("List of devices attached\nABC123456789   device model:AFTMM product:mantis device:mantis\n192.0.2.50:5555   unauthorized\n"))));
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.HasSession, "Werkzeug wurde nicht übernommen.");
    model.ListDevicesCommand.Execute(null);
    await WaitFor(() => model.Devices.Count == 2, "Geräteliste wurde nicht gelesen: " + model.DeviceStatus);
    Check(model.Devices[0].Headline.StartsWith("ABC1…", StringComparison.Ordinal),
        "Die Seriennummer ist nicht gekürzt: " + model.Devices[0].Headline);
    Check(model.Devices.All(row => !row.Headline.Contains("ABC123456789", StringComparison.Ordinal)),
        "Eine vollständige Seriennummer steht in der Liste.");
    Check(!model.DeviceStatus.Contains("ABC123456789", StringComparison.Ordinal), "Seriennummer steht im Statustext.");
    Check(model.SelectedDevice is { IsUsable: true }, "Das nutzbare Gerät wurde nicht gewählt.");
    Check(model.PropertiesCommand.CanExecute(null), "Eigenschaften bleiben trotz Auswahl gesperrt.");
});

await Test("Eigenschaften werden als Fire OS mit festen Angaben gelesen", async () =>
{
    const string properties =
        "[ro.product.manufacturer]: [Amazon]\n[ro.product.model]: [AFTMM]\n[ro.build.version.sdk]: [28]\n";
    var model = AdbModel(new StubRunner((arguments, _) => Task.FromResult(arguments.Contains("getprop")
        ? AdbOk(properties)
        : arguments.Contains("devices")
            ? AdbOk("List of devices attached\nABC123456789   device model:AFTMM\n")
            : AdbOk("Android Debug Bridge version 1.0.41"))));
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.HasSession, "Werkzeug fehlt.");
    model.ListDevicesCommand.Execute(null);
    await WaitFor(() => model.Devices.Count == 1, "Gerät fehlt.");
    model.PropertiesCommand.Execute(null);
    await WaitFor(() => model.PropertiesText.Contains("Fire OS", StringComparison.Ordinal),
        "Fire OS wurde nicht erkannt: " + model.PropertiesText);
    Check(model.PropertiesText.Contains("AFTMM", StringComparison.Ordinal), "Das Modell fehlt.");
    Check(model.PropertiesText.Contains("Android-SDK 28", StringComparison.Ordinal), "Die SDK-Stufe fehlt.");
    Check(!model.PropertiesText.Contains("ABC123456789", StringComparison.Ordinal), "Seriennummer steht im Text.");
});

await Test("Fehlendes getprop wird als Ursache benannt", async () =>
{
    var model = AdbModel(new StubRunner((arguments, _) => Task.FromResult(arguments.Contains("getprop")
        ? AdbFail("/system/bin/sh: getprop: inaccessible or not found\n")
        : arguments.Contains("devices")
            ? AdbOk("List of devices attached\nABC123456789   device model:VegaTest\n")
            : AdbOk("Android Debug Bridge version 1.0.41"))));
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.HasSession, "Werkzeug fehlt.");
    model.ListDevicesCommand.Execute(null);
    await WaitFor(() => model.Devices.Count == 1, "Gerät fehlt.");
    model.PropertiesCommand.Execute(null);
    await WaitFor(() => model.PropertiesText.Contains("kennt den Befehl aber nicht", StringComparison.Ordinal),
        "Die Ursache fehlt: " + model.PropertiesText);
    Check(model.PropertiesText.Contains("Vega OS", StringComparison.Ordinal), "Der Vega-Hinweis fehlt.");
    Check(model.PropertiesText.Contains("nichts installiert", StringComparison.Ordinal), "Der Grenz-Hinweis fehlt.");
    Check(!model.PropertiesText.Contains("inaccessible", StringComparison.Ordinal), "Die Rohantwort steht im Text.");
});

await Test("Ohne Gerät bleibt das Lesen der Eigenschaften gesperrt", async () =>
{
    var model = AdbModel(new StubRunner((_, _) =>
        Task.FromResult(AdbOk("Android Debug Bridge version 1.0.41"))));
    Check(!model.PropertiesCommand.CanExecute(null), "Eigenschaften sind ohne Gerät erlaubt.");
    model.PropertiesCommand.Execute(null);
    Check(model.PropertiesText == "Noch keine Eigenschaften gelesen.",
        "Der Text wurde ohne Ausführung verändert: " + model.PropertiesText);
    await Task.CompletedTask;
});

await Test("Abbrechen beendet die Geräteliste mit festem Text", async () =>
{
    var model = AdbModel(new StubRunner(async (arguments, token) =>
    {
        if (arguments.Contains("version")) return AdbOk("Android Debug Bridge version 1.0.41");
        await Task.Delay(Timeout.Infinite, token);
        return AdbFail("nie erreicht");
    }));
    model.LocateCommand.Execute(null);
    await WaitFor(() => model.HasSession, "Werkzeug fehlt.");
    model.ListDevicesCommand.Execute(null);
    await WaitFor(() => model.IsBusy, "Die Geräteliste startet nicht.");
    Check(model.CancelCommand.CanExecute(null), "Abbrechen ist gesperrt.");
    model.CancelCommand.Execute(null);
    await WaitFor(() => !model.IsBusy, "Der Abbruch beendet den Befehl nicht.");
    Check(model.DeviceStatus == "Abgebrochen; es wurde nichts verändert.", "Abbruchtext weicht ab: " + model.DeviceStatus);
});

await Test("Ablageorte je System bleiben im Pfadstil des Systems", async () =>
{
    var windows = CrossAppPaths.ForPlatform(CrossHostPlatform.Windows,
        localApplicationData: @"C:\Users\test\AppData\Local");
    Check(windows.DataDirectory == @"C:\Users\test\AppData\Local\Kodimans Kodi Tool",
        "Windows-Ordner weicht ab: " + windows.DataDirectory);
    Check(windows.SettingsPath == Path.Combine(windows.DataDirectory, "settings.json"),
        "Windows-Einstellungen weichen ab: " + windows.SettingsPath);
    Check(windows.CredentialsDirectory == Path.Combine(windows.DataDirectory, "credentials"),
        "Windows-Zugangsdaten weichen ab: " + windows.CredentialsDirectory);

    var mac = CrossAppPaths.ForPlatform(CrossHostPlatform.MacOs, homeDirectory: "/Users/test");
    Check(mac.DataDirectory == "/Users/test/Library/Application Support/Kodimans Kodi Tool",
        "macOS-Ordner weicht ab: " + mac.DataDirectory);
    Check(mac.LogDirectory == "/Users/test/Library/Application Support/Kodimans Kodi Tool/logs",
        "macOS-Protokollordner weicht ab: " + mac.LogDirectory);
    Check(!mac.DataDirectory.Contains('\\') && !mac.CredentialsDirectory.Contains('\\'),
        "macOS-Pfad enthält einen Rückwärtsschrägstrich.");

    var linux = CrossAppPaths.ForPlatform(CrossHostPlatform.Linux, homeDirectory: "/home/test");
    Check(linux.DataDirectory == "/home/test/.local/share/Kodimans Kodi Tool",
        "Linux-Ordner weicht ab: " + linux.DataDirectory);
    var xdg = CrossAppPaths.ForPlatform(CrossHostPlatform.Linux, homeDirectory: "/home/test",
        xdgDataHome: "/opt/daten");
    Check(xdg.DataDirectory == "/opt/daten/Kodimans Kodi Tool", "XDG-Ordner weicht ab: " + xdg.DataDirectory);
    var relativeXdg = CrossAppPaths.ForPlatform(CrossHostPlatform.Linux, homeDirectory: "/home/test",
        xdgDataHome: "relativ");
    Check(relativeXdg.DataDirectory == "/home/test/.local/share/Kodimans Kodi Tool",
        "Relativer XDG-Wert wurde übernommen: " + relativeXdg.DataDirectory);
    await Task.CompletedTask;
});

await Test("Schlüsselbund bekommt das Geheimnis über die Standardeingabe", async () =>
{
    var directory = NewTempDirectory();
    try
    {
        var runner = new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(0, "", "")));
        var store = new MacOsKeychainCredentialStore(directory, "kodi", runner: runner);
        await store.StoreAsync("cred-1", "s3cret-Wert");
        Check(runner.Calls.Count == 1, "Es wurde nicht genau ein Aufruf ausgeführt: " + runner.Calls.Count);
        var call = runner.Calls[0];
        Check(call.Arguments.Contains("add-generic-password"), "Der Unterbefehl fehlt.");
        Check(call.Arguments.Contains("Kodimans Kodi Tool/cred-1"), "Der Dienstname weicht ab.");
        Check(call.Arguments.Contains("kodi"), "Das Konto fehlt.");
        Check(call.Arguments[^1] == "-w", "Das Geheimnis wurde nicht über die Eingabe erwartet.");
        Check(call.Arguments.All(argument => !argument.Contains("s3cret-Wert", StringComparison.Ordinal)),
            "Das Geheimnis steht in der Argumentliste.");
        Check(call.Input == "s3cret-Wert", "Die Standardeingabe enthält nicht das Geheimnis.");
        Check(File.Exists(Path.Combine(directory, "cred-1.key")), "Der Indexmarker fehlt.");
        var keys = await store.ListKeysAsync();
        Check(keys.SequenceEqual(["cred-1"]), "Der Index meldet andere Schlüssel: " + string.Join(",", keys));
    }
    finally
    {
        DeleteTempDirectory(directory);
    }
});

await Test("Schlüsselbund: fehlender Eintrag ist kein Fehler", async () =>
{
    var directory = NewTempDirectory();
    try
    {
        var runner = new StubSecurity((arguments, _) => Task.FromResult(
            arguments.Contains("find-generic-password") || arguments.Contains("delete-generic-password")
                ? new ProcessRunResult(MacOsKeychainCredentialStore.ItemNotFoundExitCode, "", "")
                : new ProcessRunResult(0, "", "")));
        var store = new MacOsKeychainCredentialStore(directory, "kodi", runner: runner);
        Check(await store.RetrieveAsync("cred-unbekannt") is null, "Ein fehlender Eintrag ergab einen Text.");
        Check(!await store.RemoveAsync("cred-unbekannt"), "Ein fehlender Eintrag galt als entfernt.");
        await store.StoreAsync("cred-1", "geheim");
        var removing = new MacOsKeychainCredentialStore(directory, "kodi",
            runner: new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(0, "", ""))));
        Check(await removing.RemoveAsync("cred-1"), "Ein vorhandener Eintrag galt nicht als entfernt.");
        Check(!File.Exists(Path.Combine(directory, "cred-1.key")), "Der Indexmarker blieb liegen.");
    }
    finally
    {
        DeleteTempDirectory(directory);
    }
});

await Test("Schlüsselbund: abgelehnter und unlesbarer Eintrag werden gemeldet", async () =>
{
    var directory = NewTempDirectory();
    try
    {
        var rejected = new MacOsKeychainCredentialStore(directory, "kodi",
            runner: new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(1, "", "Fehler"))));
        await Throws<InvalidOperationException>(() => rejected.StoreAsync("cred-1", "geheim"),
            "Ein abgelehnter Eintrag galt als gespeichert.");
        Check(!File.Exists(Path.Combine(directory, "cred-1.key")), "Ein abgelehnter Eintrag steht im Index.");
        var unreadable = new MacOsKeychainCredentialStore(directory, "kodi",
            runner: new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(51, "", "Fehler"))));
        await Throws<InvalidDataException>(() => unreadable.RetrieveAsync("cred-1"),
            "Ein unlesbarer Eintrag galt als nicht vorhanden.");
        var empty = new MacOsKeychainCredentialStore(directory, "kodi",
            runner: new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(0, "\n", ""))));
        await Throws<InvalidDataException>(() => empty.RetrieveAsync("cred-1"),
            "Eine leere Antwort wurde als Geheimnis ausgegeben.");
        await Throws<ArgumentException>(() => rejected.StoreAsync("cred schlecht", "geheim"),
            "Ein ungültiger Schlüssel wurde angenommen.");
        await Throws<ArgumentException>(() => rejected.StoreAsync("cred-1", string.Empty),
            "Ein leeres Geheimnis wurde angenommen.");
    }
    finally
    {
        DeleteTempDirectory(directory);
    }
});

await Test("Klartextablage schreibt, liest, entfernt und sortiert", async () =>
{
    var directory = NewTempDirectory();
    try
    {
        var store = new PlainFileCredentialStore(Path.Combine(directory, "credentials"));
        Check((await store.ListKeysAsync()).Count == 0, "Eine leere Ablage meldet Schlüssel.");
        await store.StoreAsync("cred-b", "geheim-b");
        await store.StoreAsync("cred-a", "geheim-a");
        Check(await store.RetrieveAsync("cred-b") == "geheim-b", "Ein Eintrag ist nicht lesbar.");
        var file = Path.Combine(store.DirectoryPath, "cred-a.secret");
        Check(File.Exists(file), "Die Datei des Eintrags fehlt.");
        Check(File.ReadAllText(file) == "geheim-a", "Der gespeicherte Inhalt weicht ab.");
        var keys = await store.ListKeysAsync();
        Check(keys.SequenceEqual(["cred-a", "cred-b"]), "Die Reihenfolge weicht ab: " + string.Join(",", keys));
        Check(await store.RetrieveAsync("cred-fehlt") is null, "Ein fehlender Eintrag ergab einen Text.");
        Check(await store.RemoveAsync("cred-a"), "Das Entfernen meldete false.");
        Check(!await store.RemoveAsync("cred-a"), "Das zweite Entfernen meldete true.");
        File.WriteAllText(Path.Combine(store.DirectoryPath, "cred-kaputt" + PlainFileCredentialStore.FileExtension), "");
        await Throws<InvalidDataException>(() => store.RetrieveAsync("cred-kaputt"),
            "Eine leere Datei galt als gültiger Eintrag.");
        File.WriteAllText(Path.Combine(store.DirectoryPath, "fremd.txt"), "x");
        Check(!(await store.ListKeysAsync()).Contains("fremd"), "Eine fremde Datei erscheint in der Liste.");
        Directory.Delete(store.DirectoryPath, recursive: true);
        Check(!Directory.Exists(store.DirectoryPath), "Die Ablage liegt noch auf der Platte.");
        await store.StoreAsync("cred-a", "geheim-a");
        Check(Directory.Exists(store.DirectoryPath), "Die Ablage wurde nach dem Löschen nicht neu angelegt.");
    }
    finally
    {
        DeleteTempDirectory(directory);
    }
});

await Test("Die Fabrik verlangt ausdrückliche Erlaubnis für Klartext", async () =>
{
    var windows = CrossAppPaths.ForPlatform(CrossHostPlatform.Windows,
        localApplicationData: @"C:\Users\test\AppData\Local");
    await Throws<NotSupportedException>(() =>
    {
        CrossCredentialStoreFactory.Create(windows);
        return Task.CompletedTask;
    }, "Ohne Erlaubnis wurde eine Ablage gewählt.");
    Check(CrossCredentialStoreFactory.Create(windows, allowPlaintext: true) is PlainFileCredentialStore,
        "Die ausdrücklich erlaubte Klartextablage wurde nicht gewählt.");
    var mac = CrossAppPaths.ForPlatform(CrossHostPlatform.MacOs, homeDirectory: "/Users/test");
    var keychain = CrossCredentialStoreFactory.Create(mac, keychainAccount: "kodi",
        runner: new StubSecurity((_, _) => Task.FromResult(new ProcessRunResult(0, "", ""))));
    Check(keychain is MacOsKeychainCredentialStore, "Der Schlüsselbund wurde für macOS nicht gewählt.");
});

Console.WriteLine($"{executed - failures} von {executed} Prüfungen bestanden.");
return failures == 0 ? 0 : 1;

sealed class StubRunner(Func<IReadOnlyList<string>, CancellationToken, Task<AdbProcessResult>> run) : IAdbProcessRunner
{
    public Task<AdbProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, TimeSpan timeout,
        CancellationToken cancellationToken = default) => run(arguments, cancellationToken);
}

sealed class StubProbe(Func<VegaTarget, CancellationToken, Task<VegaProbeResult>> run) : IVegaProbe
{
    public Task<VegaProbeResult> ProbeAsync(VegaTarget target, CancellationToken cancellationToken = default) =>
        run(target, cancellationToken);
}

sealed class StubSecurity(Func<IReadOnlyList<string>, string?, Task<ProcessRunResult>> run) : IProcessRunner
{
    public List<(IReadOnlyList<string> Arguments, string? Input)> Calls { get; } = [];

    public Task<ProcessRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string? standardInput,
        CancellationToken cancellationToken)
    {
        Calls.Add((arguments.ToArray(), standardInput));
        return run(arguments, standardInput);
    }
}
