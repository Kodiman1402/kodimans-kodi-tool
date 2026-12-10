using System.IO.Compression;
using Kodimans.Core.Backup;
using Kodimans.Core.FireTv;

// Offline tests only: no device is contacted and no real adb process runs unless --live is given.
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

static void CheckThrows<T>(Action action, string message) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException(message);
}

const string Serial = "R51TESTDEVICE";
const string FireOsProperties = """
    [ro.build.version.sdk]: [28]
    [ro.product.manufacturer]: [Amazon]
    [ro.product.brand]: [Amazon]
    [ro.product.model]: [AFTMM]
    [ro.build.version.fireos]: [7.6.6.9]
    [ro.product.cpu.abilist]: [armeabi-v7a,armeabi]
    """;
const string AndroidProperties = """
    [ro.build.version.sdk]: [34]
    [ro.product.manufacturer]: [Google]
    [ro.product.brand]: [google]
    [ro.product.model]: [sdk_gphone64_x86_64]
    [ro.product.cpu.abilist]: [x86_64,x86]
    """;
const string VegaLikeProperties = """
    [ro.product.manufacturer]: [Amazon]
    [ro.product.model]: [AFTKA]
    """;

AdbProcessResult Ok(string output) => new(AdbProcessState.Completed, 0, output, string.Empty);
AdbProcessResult Fail(string output) => new(AdbProcessState.Failed, 1, string.Empty, output);

// Live diagnosis mode: reads the local adb version and device list. Serial numbers are masked.
if (args.Contains("--live"))
{
    var located = AdbToolLocator.Locate();
    Console.WriteLine($"adb-Werkzeug: {located.State} {located.ExecutablePath}");
    if (located.State != AdbToolState.Found || located.ExecutablePath is null) return 2;
    var live = new AdbSession(located.ExecutablePath, new SystemAdbProcessRunner());
    var version = await live.ReadVersionAsync();
    Console.WriteLine($"adb-Version: {version.State} {version.Version}");
    var list = await live.ListDevicesAsync();
    Console.WriteLine($"Geräte: {list.Devices.Count}");
    foreach (var device in list.Devices)
        Console.WriteLine($"  {Mask(device.Serial)} {device.State} {device.Model}");
    return 0;
}

static string Mask(string value) => value.Length <= 4 ? "…" : value[..4] + "…";

await Test("Werkzeugsuche akzeptiert nur vollständige adb.exe-Pfade und nutzt feste Orte", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "kodimans-adb-locator");
    var sdk = Path.Combine(root, "Android", "Sdk", "platform-tools");
    Directory.CreateDirectory(sdk);
    var executable = Path.Combine(sdk, AdbToolLocator.ExecutableName);
    File.WriteAllText(executable, string.Empty);
    try
    {
        var found = AdbToolLocator.Locate(null, root, string.Empty);
        Check(found.State == AdbToolState.Found && found.ExecutablePath == executable, "SDK-Ort wurde nicht erkannt.");
        Check(AdbToolLocator.Locate(executable, root, string.Empty).State == AdbToolState.Found, "Konfigurierter Pfad abgelehnt.");
        Check(AdbToolLocator.Locate("adb.exe", root, string.Empty).State == AdbToolState.InvalidPath, "Relativer Pfad akzeptiert.");
        Check(AdbToolLocator.Locate(Path.Combine(root, "adb.bat"), root, string.Empty).State == AdbToolState.InvalidPath,
            "Batchdatei akzeptiert.");
        Check(AdbToolLocator.Locate(Path.Combine(root, "missing", "adb.exe"), root, string.Empty).State == AdbToolState.InvalidPath,
            "Fehlende Datei akzeptiert.");
        Check(AdbToolLocator.Locate(null, Path.Combine(root, "leer"), string.Empty).State == AdbToolState.NotFound,
            "Nicht gefunden nicht gemeldet.");
        var pathOnly = AdbToolLocator.Locate(null, Path.Combine(root, "leer"), sdk);
        Check(pathOnly.State == AdbToolState.Found && pathOnly.ExecutablePath == executable, "PATH-Eintrag wurde nicht genutzt.");

        // Vom Installer mitgelieferte Platform-Tools liegen neben dem Programm und werden ohne
        // PATH-Eintrag gefunden; sie haben Vorrang vor einem Android-SDK im Benutzerprofil.
        var programDir = Path.Combine(root, "Programm");
        var bundled = Path.Combine(programDir, AdbToolLocator.BundledDirectoryName);
        Directory.CreateDirectory(bundled);
        var bundledAdb = Path.Combine(bundled, AdbToolLocator.ExecutableName);
        File.WriteAllText(bundledAdb, string.Empty);
        var fromProgram = AdbToolLocator.Locate(null, root, string.Empty, applicationDirectory: programDir);
        Check(fromProgram.State == AdbToolState.Found && fromProgram.ExecutablePath == bundledAdb,
            "Mitgelieferte Platform-Tools neben dem Programm wurden nicht gefunden.");
        Check(AdbToolLocator.Locate(null, root, string.Empty, applicationDirectory: Path.Combine(root, "ohne"))
            .State == AdbToolState.Found, "Ohne eigenen Ordner muss das SDK weiterhin gefunden werden.");
    }
    finally { Directory.Delete(root, recursive: true); }
    return Task.CompletedTask;
});

await Test("Werkzeugsuche kennt macOS und Linux, ohne den Windows-Zweig zu verändern", () =>
{
    Check(AdbToolLocator.ExecutableNameFor(AdbHostPlatform.Windows) == "adb.exe", "Windows-Dateiname falsch.");
    Check(AdbToolLocator.ExecutableNameFor(AdbHostPlatform.MacOs) == "adb", "macOS-Dateiname falsch.");
    Check(AdbToolLocator.ExecutableNameFor(AdbHostPlatform.Linux) == "adb", "Linux-Dateiname falsch.");
    Check(AdbToolLocator.ExecutableName == AdbToolLocator.ExecutableNameFor(AdbToolLocator.DetectPlatform()),
        "Dateiname des laufenden Systems weicht ab.");

    // macOS: Homebrew, Android Studio und die festen Systemorte; keine Windows- oder Linux-Orte.
    var mac = AdbToolLocator.CandidateDirectories(null, null, AdbHostPlatform.MacOs, "/Users/beispiel");
    Check(mac.Contains("/opt/homebrew/bin") && mac.Contains("/usr/local/bin"), "Homebrew-Orte fehlen auf macOS.");
    Check(mac.Contains(Path.Combine("/Users/beispiel", "Library", "Android", "sdk", "platform-tools")),
        "Android-Studio-Ort fehlt auf macOS.");
    Check(!mac.Contains("/usr/lib/android-sdk/platform-tools"), "macOS durchsucht Linux-Orte.");
    var linux = AdbToolLocator.CandidateDirectories(null, null, AdbHostPlatform.Linux, "/home/beispiel");
    Check(linux.Contains("/usr/lib/android-sdk/platform-tools") && linux.Contains("/opt/android-sdk/platform-tools"),
        "Linux-Orte fehlen.");
    Check(!linux.Contains("/opt/homebrew/bin") && !linux.Contains("/usr/local/bin"), "Linux durchsucht Homebrew-Orte.");

    // Windows: Reihenfolge und Inhalt wie bisher, weiterhin ohne Unix-Orte.
    var windows = AdbToolLocator.CandidateDirectories(@"C:\Daten", @"C:\Programm", AdbHostPlatform.Windows, @"C:\Benutzer");
    Check(windows[0] == Path.Combine(@"C:\Programm", AdbToolLocator.BundledDirectoryName),
        "Mitgelieferte Platform-Tools stehen nicht an erster Stelle.");
    Check(windows[1] == Path.Combine(@"C:\Daten", "Android", "Sdk", "platform-tools"),
        "SDK im Anwendungsdatenverzeichnis fehlt.");
    Check(windows.All(directory => !directory.StartsWith('/')), "Windows durchsucht Unix-Orte.");
    var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    if (!string.IsNullOrWhiteSpace(programFiles))
        Check(windows.Contains(Path.Combine(programFiles, "Android", "platform-tools")),
            "Program-Files-Ort fehlt auf Windows.");

    // Der macOS- und der Linux-Zweig werden nachgebildet: gesucht wird das Werkzeug ohne Endung,
    // der gefundene Pfad bleibt in Unix-Schreibweise.
    var homebrew = AdbToolLocator.Locate(null, null, string.Empty, path => path == "/opt/homebrew/bin/adb",
        platform: AdbHostPlatform.MacOs, homeDirectory: "/Users/beispiel");
    Check(homebrew.State == AdbToolState.Found && homebrew.ExecutablePath == "/opt/homebrew/bin/adb",
        "Homebrew-adb wurde auf macOS nicht gefunden.");
    var linuxPath = AdbToolLocator.Locate(null, null, "/usr/bin:/bin", path => path == "/usr/bin/adb",
        platform: AdbHostPlatform.Linux, homeDirectory: "/home/beispiel");
    Check(linuxPath.State == AdbToolState.Found && linuxPath.ExecutablePath == "/usr/bin/adb",
        "PATH-Eintrag wurde auf Linux nicht genutzt.");
    Check(AdbToolLocator.Locate(null, null, string.Empty, _ => false, platform: AdbHostPlatform.MacOs,
        homeDirectory: "/Users/beispiel").State == AdbToolState.NotFound, "Nicht gefunden nicht gemeldet (macOS).");

    // Windows-Endung und relative Pfade bleiben abgelehnt, Unix-Dateiname auch auf Windows-Regeln.
    Check(AdbToolLocator.Locate(Path.Combine("/opt/homebrew/bin", "adb.exe"), null, string.Empty, _ => true,
        platform: AdbHostPlatform.MacOs).State == AdbToolState.InvalidPath, "adb.exe wurde auf macOS akzeptiert.");
    Check(AdbToolLocator.Locate("opt/homebrew/bin/adb", null, string.Empty, _ => true,
        platform: AdbHostPlatform.MacOs).State == AdbToolState.InvalidPath, "Relativer Unix-Pfad wurde akzeptiert.");
    Check(AdbToolLocator.Locate("/usr/bin/adb", null, string.Empty, path => path == "/usr/bin/adb",
        platform: AdbHostPlatform.Windows).State == AdbToolState.InvalidPath, "Unix-Pfad wurde auf Windows akzeptiert.");
    Check(!AdbToolLocator.IsAcceptableExecutable("/usr/bin/ADB", AdbHostPlatform.Linux),
        "Großschreibung wurde auf Linux akzeptiert.");
    return Task.CompletedTask;
});

await Test("Versionsausgabe wird streng gelesen und auf Mindestversion geprüft", () =>
{
    var valid = AdbVersionParser.Parse("Android Debug Bridge version 1.0.41\nVersion 37.0.0-14910828");
    Check(valid.State == AdbVersionState.Valid && valid.Version == new Version(1, 0, 41), "Gültige Version abgelehnt.");
    Check(AdbVersionParser.Parse("Android Debug Bridge version 1.0.31").State == AdbVersionState.TooOld, "Alte Version akzeptiert.");
    Check(AdbVersionParser.Parse("irgendwas").State == AdbVersionState.Unreadable, "Müll akzeptiert.");
    Check(AdbVersionParser.Parse("").State == AdbVersionState.Unreadable, "Leere Ausgabe akzeptiert.");
    return Task.CompletedTask;
});

await Test("Geräteliste wird strikt gelesen und gibt Seriennummern nicht nach außen", () =>
{
    var devices = AdbDeviceListParser.Parse("""
        * daemon started successfully
        List of devices attached
        R51TESTDEVICE          device product:mantis model:AFTMM device:mantis transport_id:1
        192.0.2.50:5555      device product:mantis model:AFTMM device:mantis
        0123456789ABCDEF       unauthorized usb:1-1 transport_id:2
        emulator-5554          offline
        kaputt
        -bogus                 device
        """);
    Check(devices.Count == 4, $"Erwartet 4 Geräte, erhalten {devices.Count}.");
    Check(devices[0].State == AdbDeviceState.Device && devices[0].Model == "AFTMM", "USB-Gerät falsch gelesen.");
    Check(devices[1].Serial == "192.0.2.50:5555" && devices[1].IsUsable, "Netzgerät falsch gelesen.");
    Check(devices[2].State == AdbDeviceState.Unauthorized, "Zustand unauthorized nicht erkannt.");
    Check(devices[3].State == AdbDeviceState.Offline, "Zustand offline nicht erkannt.");
    foreach (var device in devices)
        Check(!device.ToString().Contains(device.Serial, StringComparison.Ordinal), "Seriennummer erscheint in ToString().");
    Check(AdbDeviceListParser.Parse(null).Count == 0 && AdbDeviceListParser.Parse("").Count == 0, "Leere Ausgabe nicht leer.");
    return Task.CompletedTask;
});

await Test("Geräteeigenschaften unterscheiden Fire OS, Android und Vega OS", () =>
{
    var fire = AdbDeviceClassifier.ParseProperties(FireOsProperties);
    Check(fire.SdkLevel == 28 && fire.FireOsVersion == "7.6.6.9" && fire.Model == "AFTMM", "Fire-OS-Eigenschaften falsch.");
    Check(fire.SupportedAbis.SequenceEqual(new[] { "armeabi-v7a", "armeabi" }), "ABI-Liste falsch.");
    Check(AdbDeviceClassifier.Classify(fire) == FireTvDeviceKind.FireOs, "Fire OS nicht erkannt.");
    Check(AdbDeviceClassifier.Classify(AdbDeviceClassifier.ParseProperties(AndroidProperties)) == FireTvDeviceKind.Android,
        "Android nicht erkannt.");
    Check(AdbDeviceClassifier.Classify(AdbDeviceClassifier.ParseProperties(VegaLikeProperties)) == FireTvDeviceKind.Unsupported,
        "Vega-OS-Gerät nicht als nicht unterstützt gemeldet.");
    Check(AdbDeviceClassifier.Classify(AdbDeviceProperties.Empty) == FireTvDeviceKind.Unknown, "Leere Eigenschaften nicht unbekannt.");
    var longValue = "[ro.product.model]: [" + new string('a', 200) + "]";
    Check(AdbDeviceClassifier.ParseProperties(longValue).Model?.Length == 96, "Überlange Werte nicht begrenzt.");
    return Task.CompletedTask;
});

await Test("Fire OS wird über den Amazon-Modellcode erkannt, Vega bleibt abgelehnt", () =>
{
    const string codeOnly = """
        [ro.build.version.sdk]: [28]
        [ro.product.model]: [AFTMM]
        """;
    Check(AdbDeviceClassifier.Classify(AdbDeviceClassifier.ParseProperties(codeOnly)) == FireTvDeviceKind.FireOs,
        "Amazon-Modellcode ohne Herstellerangabe nicht als Fire OS erkannt.");

    const string vegaMarked = """
        [ro.build.version.sdk]: [30]
        [ro.product.manufacturer]: [Amazon]
        [ro.product.model]: [AFTXYZ]
        [ro.build.characteristics]: [vega]
        """;
    var marked = AdbDeviceClassifier.ParseProperties(vegaMarked);
    Check(marked.Characteristics == "vega", "characteristics nicht gelesen.");
    Check(AdbDeviceClassifier.Classify(marked) == FireTvDeviceKind.Unsupported,
        "Vega-Kennzeichnung trotz Android-Property nicht abgelehnt.");

    const string plainAndroid = """
        [ro.build.version.sdk]: [34]
        [ro.build.characteristics]: [default]
        [ro.product.model]: [Pixel]
        """;
    Check(AdbDeviceClassifier.Classify(AdbDeviceClassifier.ParseProperties(plainAndroid)) == FireTvDeviceKind.Android,
        "Android-Gerät mit characteristics falsch eingeordnet.");
    return Task.CompletedTask;
});

await Test("Fehlerursachen werden aus der adb-Antwort fest zugeordnet", () =>
{
    Check(AdbFailureClassifier.Classify(Ok("alles gut")) == AdbFailureReason.None, "Erfolg nicht als kein Fehler gewertet.");
    Check(AdbFailureClassifier.Classify(new(AdbProcessState.TimedOut, -1, "", "")) == AdbFailureReason.TimedOut,
        "Zeitlimit nicht erkannt.");
    Check(AdbFailureClassifier.Classify(new(AdbProcessState.NotStarted, -1, "", "")) == AdbFailureReason.Unknown,
        "Nicht gestartet falsch eingeordnet.");
    var cases = new (string Text, AdbFailureReason Expected)[]
    {
        ("error: device unauthorized. Please check the confirmation dialog.", AdbFailureReason.DeviceUnauthorized),
        ("error: device offline", AdbFailureReason.DeviceOffline),
        ("adb: error: failed to copy 'x': remote Permission denied", AdbFailureReason.PermissionDenied),
        ("ls: /sdcard/x: No such file or directory", AdbFailureReason.RemotePathMissing),
        ("adb: error: failed to write; No space left on device", AdbFailureReason.InsufficientStorage),
        ("adb server version (41) doesn't match this client (39); killing...", AdbFailureReason.ServerProblem),
        ("failed to connect to '192.0.2.7:5555': Connection refused", AdbFailureReason.ConnectionFailed),
        ("error: no devices/emulators found", AdbFailureReason.DeviceNotFound),
        ("/bin/sh: getprop: command not found", AdbFailureReason.ShellCommandMissing),
        ("/system/bin/sh: pm: inaccessible or not found", AdbFailureReason.ShellCommandMissing),
        ("irgendetwas anderes", AdbFailureReason.Unknown)
    };
    foreach (var (text, expected) in cases)
        Check(AdbFailureClassifier.Classify(Fail(text)) == expected, $"Falsche Ursache für: {text}");

    foreach (var reason in Enum.GetValues<AdbFailureReason>())
        Check(AdbFailureClassifier.Describe(reason).Length > 4, $"Keine Beschreibung für {reason}.");

    var shellMissing = AdbFailureClassifier.Describe(AdbFailureReason.ShellCommandMissing);
    Check(shellMissing.Contains("Vega", StringComparison.Ordinal) && shellMissing.Contains("getprop", StringComparison.Ordinal),
        "Ursache „Befehl fehlt“ nennt weder Vega OS noch getprop.");

    var described = AdbFailureClassifier.DescribeWithFallback(AdbFailureReason.PermissionDenied, "Der Transfer ist fehlgeschlagen.");
    Check(described.StartsWith("Der Transfer ist fehlgeschlagen.", StringComparison.Ordinal) &&
          described.Contains("Scoped Storage", StringComparison.Ordinal), "Ursache wird nicht angehängt.");
    Check(AdbFailureClassifier.DescribeWithFallback(AdbFailureReason.None, "unverändert") == "unverändert",
        "Fallback ohne Ursache verändert.");
    Check(!AdbFailureClassifier.Describe(AdbFailureReason.PermissionDenied).Contains("/sdcard", StringComparison.Ordinal),
        "Beschreibung enthält Gerätepfad.");
    return Task.CompletedTask;
});

await Test("Befehlslisten sind fest, validiert und ohne Shell", () =>
{
    Check(AdbCommands.Devices().SequenceEqual(new[] { "devices", "-l" }), "devices falsch.");
    Check(AdbCommands.GetProperties(Serial).SequenceEqual(new[] { "-s", Serial, "shell", "getprop" }), "getprop falsch.");
    Check(AdbCommands.DirectoryExists(Serial, "/sdcard/x").SequenceEqual(new[] { "-s", Serial, "shell", "ls", "-d", "/sdcard/x" }),
        "ls falsch.");
    Check(AdbCommands.PackagePath(Serial, "org.xbmc.kodi").SequenceEqual(new[] { "-s", Serial, "shell", "pm", "path", "org.xbmc.kodi" }),
        "pm path falsch.");
    Check(AdbCommands.Connect(new AdbWirelessTarget("192.0.2.7", 5555)).SequenceEqual(new[] { "connect", "192.0.2.7:5555" }),
        "connect falsch.");
    Check(AdbCommands.Pair(new AdbWirelessTarget("192.0.2.7", 41234), "123456")
        .SequenceEqual(new[] { "pair", "192.0.2.7:41234", "123456" }), "pair falsch.");
    Check(AdbCommands.Disconnect(new AdbWirelessTarget("192.0.2.7", 5555)).SequenceEqual(new[] { "disconnect", "192.0.2.7:5555" }),
        "disconnect falsch.");
    foreach (var arguments in new[] { AdbCommands.Devices(), AdbCommands.GetProperties(Serial), AdbCommands.PackagePath(Serial, "org.xbmc.kodi") })
        Check(arguments.All(argument => !argument.Contains('&') && !argument.Contains(';') && !argument.Contains('|')),
            "Shell-Zeichen in Argumenten.");
    CheckThrows<ArgumentException>(() => AdbCommands.GetProperties("-s"), "Führender Bindestrich akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.GetProperties("serie mit leerzeichen"), "Leerzeichen akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.DirectoryExists(Serial, "/sdcard/../../etc"), "Pfadwechsel akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.DirectoryExists(Serial, "sdcard/ohne/slash"), "Relativer Gerätepfad akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.Pair(new AdbWirelessTarget("host", 5555), "12345"), "Kurzer Code akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.Pair(new AdbWirelessTarget("host", 5555), "abcdef"), "Buchstaben im Code akzeptiert.");
    Check(!AdbWirelessTarget.TryCreate("192.0.2.7;rm -rf /", 5555, out _), "Injektions-Host akzeptiert.");
    Check(!AdbWirelessTarget.TryCreate("-host", 5555, out _), "Bindestrich-Host akzeptiert.");
    Check(!AdbWirelessTarget.TryCreate("host", 0, out _), "Port 0 akzeptiert.");
    Check(!AdbWirelessTarget.TryCreate("host", 70000, out _), "Port 70000 akzeptiert.");
    Check(AdbWirelessTarget.TryCreate("[fe80::1]", 5555, out var ipv6) && ipv6!.Endpoint == "[fe80::1]:5555", "IPv6-Ziel abgelehnt.");
    return Task.CompletedTask;
});

await Test("APK-Prüfung liest Architekturen, Hash und Grenzen ohne Entpacken", async () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "kodimans-apk-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try
    {
        var apk = Path.Combine(directory, "kodi-test.apk");
        using (var zip = ZipFile.Open(apk, ZipArchiveMode.Create))
        {
            zip.CreateEntry("AndroidManifest.xml");
            zip.CreateEntry("lib/arm64-v8a/libkodi.so");
            zip.CreateEntry("lib/armeabi-v7a/libkodi.so");
            zip.CreateEntry("lib/x86/libkodi.so");
        }
        var inspection = await KodiApkInspector.InspectAsync(apk);
        Check(inspection.State == ApkInspectionState.Valid, "Gültige APK abgelehnt.");
        Check(inspection.SupportedAbis.SequenceEqual(new[] { "arm64-v8a", "armeabi-v7a", "x86" }), "ABIs falsch gelesen.");
        Check(inspection.Sha256 is { Length: 64 } && inspection.Length > 0, "Hash oder Länge fehlt.");
        Check(KodiApkInspector.IsCompatible(inspection, new[] { "armeabi-v7a" }), "Kompatible APK abgelehnt.");
        Check(!KodiApkInspector.IsCompatible(inspection, new[] { "mips" }), "Inkompatible APK akzeptiert.");
        var noLibraries = Path.Combine(directory, "ohne-libs.apk");
        using (var zip = ZipFile.Open(noLibraries, ZipArchiveMode.Create)) zip.CreateEntry("AndroidManifest.xml");
        Check(KodiApkInspector.IsCompatible(await KodiApkInspector.InspectAsync(noLibraries), Array.Empty<string>()),
            "APK ohne Bibliotheken nicht als geräteunabhängig erkannt.");
        var broken = Path.Combine(directory, "kaputt.apk");
        await File.WriteAllTextAsync(broken, "kein zip");
        Check((await KodiApkInspector.InspectAsync(broken)).State == ApkInspectionState.NotAnApk, "Nicht-ZIP akzeptiert.");
        Check((await KodiApkInspector.InspectAsync(Path.Combine(directory, "fehlt.apk"))).State == ApkInspectionState.NotFound,
            "Fehlende Datei nicht gemeldet.");
        Check((await KodiApkInspector.InspectAsync(Path.Combine(directory, "kodi.apk.txt"))).State == ApkInspectionState.NotAnApk,
            "Falsche Endung akzeptiert.");
    }
    finally { Directory.Delete(directory, recursive: true); }
});

await Test("Installationsausgabe wird auf feste Zustände abgebildet", () =>
{
    Check(AdbInstallEvaluator.Evaluate(Ok("Success")) == AdbInstallStatus.Installed, "Success nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("adb: failed to install base.apk: Failure [INSTALL_FAILED_INSUFFICIENT_STORAGE]"))
        == AdbInstallStatus.FailedInsufficientStorage, "Speicherfehler nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("Failure [INSTALL_FAILED_NO_MATCHING_ABIS: Failed to extract native libraries]"))
        == AdbInstallStatus.FailedIncompatible, "ABI-Fehler nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("Failure [INSTALL_PARSE_FAILED_NOT_APK]")) == AdbInstallStatus.FailedParse,
        "Parse-Fehler nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: signatures do not match]"))
        == AdbInstallStatus.FailedSignature, "Signaturfehler nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("error: device unauthorized")) == AdbInstallStatus.RefusedNotAuthorized,
        "Autorisierung nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("error: no devices/emulators found")) == AdbInstallStatus.FailedNoDevice,
        "Fehlendes Gerät nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(new(AdbProcessState.TimedOut, -1, "", "")) == AdbInstallStatus.TimedOut,
        "Zeitlimit nicht erkannt.");
    Check(AdbInstallEvaluator.Evaluate(Fail("irgendetwas anderes")) == AdbInstallStatus.FailedUnknown, "Unbekannter Fehler falsch.");
    Check(AdbInstallEvaluator.Describe(AdbInstallStatus.RefusedUnsupportedDevice).Contains("Vega", StringComparison.Ordinal),
        "Vega-Hinweis fehlt.");
    return Task.CompletedTask;
});

await Test("Sitzung liest Version, Geräte, Eigenschaften und Benutzerdaten", async () =>
{
    var adb = Path.Combine(Path.GetTempPath(), "adb.exe");
    var fake = FireOsRunner();
    var live = new AdbSession(adb, fake);
    var version = await live.ReadVersionAsync();
    Check(version.State == AdbVersionState.Valid, "Version nicht gelesen.");
    var devices = await live.ListDevicesAsync();
    Check(devices.Succeeded && devices.Devices.Count == 1 && devices.Devices[0].Serial == Serial, "Gerät nicht gelesen.");
    var properties = await live.ReadPropertiesAsync(Serial);
    Check(properties.Succeeded && properties.Kind == FireTvDeviceKind.FireOs, "Eigenschaften nicht gelesen.");
    // Vega OS am 10.12.2026 belegt: adb erreicht das Gerät, die Shell kennt aber kein getprop.
    // Die Ursache muss bis zur Oberfläche erhalten bleiben statt in einem Sammelsatz zu enden.
    var withoutAndroid = await new AdbSession(adb, new FakeRunner
    {
        Responder = _ => Fail("/bin/sh: getprop: command not found")
    }).ReadPropertiesAsync(Serial);
    Check(!withoutAndroid.Succeeded && withoutAndroid.Kind == FireTvDeviceKind.Unknown,
        "Gerät ohne getprop fälschlich als Android eingeordnet.");
    Check(withoutAndroid.Failure == AdbFailureReason.ShellCommandMissing,
        "Ursache der fehlgeschlagenen Eigenschaften-Abfrage geht verloren.");
    Check(AdbFailureClassifier.DescribeWithFallback(withoutAndroid.Failure, "allgemein")
            .Contains("getprop", StringComparison.Ordinal),
        "Ursache wird für die Oberfläche nicht benannt.");
    var userData = await live.FindKodiUserDataAsync(Serial);
    Check(userData.Found && userData.RemotePath == AdbKodiDataPaths.PrimaryUserData && userData.PackageInstalled,
        "Benutzerdaten nicht gefunden.");
    Check(fake.Calls[0].SequenceEqual(new[] { "version" }), "Version nicht als erster Aufruf.");
    Check(fake.Calls.All(call => call[0] is "-s" or "devices" or "version"), "Aufruf ohne Gerätebindung.");
    Check(fake.Calls.Where(call => call[0] == "-s").All(call => call[1] == Serial), "Falsches Gerät angesprochen.");
    var empty = await new AdbSession(adb, FireOsRunner(devicePresent: false)).ListDevicesAsync();
    Check(empty.Succeeded && empty.Devices.Count == 0, "Leere Geräteliste falsch.");
    var missingData = await new AdbSession(adb, FireOsRunner(userData: false)).FindKodiUserDataAsync(Serial);
    Check(!missingData.Found && missingData.RemotePath is null && missingData.PackageInstalled, "Fehlende Daten falsch gemeldet.");
});

await Test("Gerätesicherung verweigert unsichere Fälle und schreibt ein prüfbares Archiv", async () =>
{
    var root = TemporaryRoot();
    var adb = Path.Combine(Path.GetTempPath(), "adb.exe");
    try
    {
        var target = Path.Combine(root, "sicherung.zip");
        AdbSession Session(FakeRunner runner) => new(adb, runner);
        Task<AdbKodiBackupResult> Attempt(FakeRunner runner, string archive) =>
            new AdbKodiBackupService(Session(runner), temporaryRoot: () => root).CreateAsync(Serial, archive);

        Check((await Attempt(FireOsRunner(devicePresent: false), target)).Status == AdbBackupStatus.RefusedNoDevice,
            "Fehlendes Gerät nicht verweigert.");
        Check((await Attempt(FireOsRunner(userData: false), target)).Status == AdbBackupStatus.RefusedNoKodiData,
            "Fehlende Kodi-Daten nicht verweigert.");
        Check((await Attempt(FireOsRunner(properties: VegaLikeProperties), target)).Status == AdbBackupStatus.RefusedUnsupportedDevice,
            "Vega-Gerät nicht verweigert.");
        Check((await Attempt(FireOsRunner(pullWorks: false), target)).Status == AdbBackupStatus.FailedPull,
            "Fehlgeschlagener Pull nicht gemeldet.");
        Check(!File.Exists(target), "Fehlversuch hat ein Archiv hinterlassen.");

        var completed = await Attempt(FireOsRunner(), target);
        Check(completed.Status == AdbBackupStatus.Completed && completed.Backup?.FileCount == 2,
            $"Sicherung fehlgeschlagen: {completed.Status}");
        await using (var stream = File.OpenRead(target))
            Check((await new UserDataBackupVerifier().VerifyAsync(stream)).State == UserDataBackupVerificationState.Verified,
                "Archiv ist nicht verifizierbar.");
        Check(!Directory.EnumerateDirectories(root, "kodimans-adb-*").Any(), "Temporärer Ordner wurde nicht entfernt.");
        Check((await Attempt(FireOsRunner(), target)).Status == AdbBackupStatus.RefusedTargetExists,
            "Vorhandenes Ziel wurde überschrieben.");
    }
    finally { Directory.Delete(root, recursive: true); }
});

await Test("Gerätewiederherstellung verlangt Bestätigung, sichert vorher und überträgt danach", async () =>
{
    var root = TemporaryRoot();
    var adb = Path.Combine(Path.GetTempPath(), "adb.exe");
    try
    {
        var source = Path.Combine(root, "quelle");
        Directory.CreateDirectory(Path.Combine(source, "addon_data"));
        await File.WriteAllTextAsync(Path.Combine(source, "guisettings.xml"), "<settings/>");
        await File.WriteAllTextAsync(Path.Combine(source, "addon_data", "a.xml"), "x");
        var archive = Path.Combine(root, "archiv.zip");
        var written = await new UserDataBackupWriter().CreateAsync(source, archive);
        Check(written.FileCount == 2, "Testarchiv hat eine unerwartete Dateizahl.");

        AdbKodiRestoreService Service(FakeRunner runner, string safety) =>
            new(new AdbSession(adb, runner), temporaryRoot: () => root);

        var safety = Path.Combine(root, "sicherung.zip");
        var unconfirmed = FireOsRunner();
        var refused = await Service(unconfirmed, safety).RestoreAsync(Serial, archive, safety, written.FileCount - 1);
        Check(refused.Status == AdbRestoreStatus.RefusedNotConfirmed && refused.FilesVerified == written.FileCount,
            $"Falsche Bestätigung nicht verweigert: {refused.Status}");
        Check(!File.Exists(safety), "Sicherung trotz fehlender Bestätigung angelegt.");
        Check(!unconfirmed.Calls.Any(call => call.Contains("push")), "Push ohne Bestätigung.");

        var confirmed = FireOsRunner();
        var completed = await Service(confirmed, safety).RestoreAsync(Serial, archive, safety, written.FileCount);
        Check(completed.Status == AdbRestoreStatus.Completed && completed.FilesPushed == written.FileCount,
            $"Wiederherstellung fehlgeschlagen: {completed.Status}");
        Check(File.Exists(safety), "Sicherung vor dem Schreiben fehlt.");
        Check(confirmed.Calls.Any(call => call.Contains("push")), "Es wurde nichts übertragen.");
        Check(confirmed.Calls.Any(call => call.Contains("pull")), "Vor dem Schreiben wurde nicht gesichert.");

        var failing = FireOsRunner(pushSucceeds: false);
        var failed = await Service(failing, Path.Combine(root, "sicherung2.zip"))
            .RestoreAsync(Serial, archive, Path.Combine(root, "sicherung2.zip"), written.FileCount);
        Check(failed.Status == AdbRestoreStatus.FailedPush, $"Push-Fehler nicht gemeldet: {failed.Status}");
    }
    finally { Directory.Delete(root, recursive: true); }
});

await Test("Manipuliertes oder nicht bestätigtes Archiv löst keinen Gerätezugriff aus", async () =>
{
    var root = TemporaryRoot();
    var adb = Path.Combine(Path.GetTempPath(), "adb.exe");
    try
    {
        var source = Path.Combine(root, "quelle");
        Directory.CreateDirectory(source);
        await File.WriteAllTextAsync(Path.Combine(source, "guisettings.xml"), "<settings/>");
        var archive = Path.Combine(root, "archiv.zip");
        var written = await new UserDataBackupWriter().CreateAsync(source, archive);
        using (var zip = ZipFile.Open(archive, ZipArchiveMode.Update))
        {
            zip.GetEntry(UserDataBackupWriter.ArchivePrefix + "guisettings.xml")!.Delete();
            using var writer = new StreamWriter(zip.CreateEntry(UserDataBackupWriter.ArchivePrefix + "guisettings.xml").Open());
            writer.Write("<settings>manipuliert</settings>");
        }
        var fake = FireOsRunner();
        var safety = Path.Combine(root, "sicherung.zip");
        var result = await new AdbKodiRestoreService(new AdbSession(adb, fake), temporaryRoot: () => root)
            .RestoreAsync(Serial, archive, safety, written.FileCount);
        Check(result.Status == AdbRestoreStatus.RefusedIntegrity, $"Manipulation nicht erkannt: {result.Status}");
        Check(fake.Calls.Count == 0, "Gerät wurde trotz ungültigem Archiv angesprochen.");
        Check(!File.Exists(safety), "Sicherung trotz ungültigem Archiv angelegt.");
    }
    finally { Directory.Delete(root, recursive: true); }
});

await Test("Prozessläufer begrenzt Laufzeit, Ausgabe und meldet fehlende Programme", async () =>
{
    var processRunner = new SystemAdbProcessRunner();
    var missing = await processRunner.RunAsync(Path.Combine(Path.GetTempPath(), "kodimans-gibt-es-nicht.exe"),
        Array.Empty<string>(), TimeSpan.FromSeconds(5));
    Check(missing.State == AdbProcessState.NotStarted, $"Fehlendes Programm nicht gemeldet: {missing.State}");
    var ping = Path.Combine(Environment.SystemDirectory, "ping.exe");
    if (!File.Exists(ping)) return;
    var timedOut = await processRunner.RunAsync(ping, new[] { "-n", "6", "127.0.0.1" }, TimeSpan.FromMilliseconds(200));
    Check(timedOut.State == AdbProcessState.TimedOut, $"Zeitlimit nicht gemeldet: {timedOut.State}");
    var quick = await processRunner.RunAsync(ping, new[] { "-n", "1", "127.0.0.1" }, TimeSpan.FromSeconds(30));
    Check(quick.State == AdbProcessState.Completed && quick.StandardOutput.Length > 0, "Ausgabe nicht erfasst.");
    Check(quick.StandardOutput.Length <= SystemAdbProcessRunner.MaximumCapturedCharacters, "Ausgabe nicht begrenzt.");
});

string TemporaryRoot()
{
    var path = Path.Combine(Path.GetTempPath(), "kodimans-firetvtests-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(path);
    return path;
}

FakeRunner FireOsRunner(bool devicePresent = true, bool userData = true, bool pullWorks = true,
    bool pushSucceeds = true, string properties = FireOsProperties, string userDataFailure = "ls: No such file or directory",
    string pullFailure = "adb: error: failed to stat remote object", string pushFailure = "adb: error: failed to copy")
{
    var fake = new FakeRunner();
    fake.Responder = arguments =>
    {
        var list = arguments.ToArray();
        if (list[0] == "version") return Ok("Android Debug Bridge version 1.0.41");
        if (list[0] == "devices")
            return Ok(devicePresent
                ? "List of devices attached\n" + Serial + "   device product:mantis model:AFTMM device:mantis\n"
                : "List of devices attached\n");
        if (list[0] != "-s" || list.Length < 4) return Fail("unbekannter Aufruf");
        const int offset = 2;
        if (list[offset] == "shell")
        {
            if (list[offset + 1] == "getprop") return Ok(properties);
            if (list[offset + 1] == "pm") return Ok("package:/data/app/org.xbmc.kodi-1/base.apk");
            if (list[offset + 1] == "ls") return userData ? Ok(list[offset + 3]) : Fail(userDataFailure);
            return Fail("unbekannter Shell-Aufruf");
        }
        if (list[offset] == "pull")
        {
            if (!pullWorks) return Fail(pullFailure);

            var local = list[offset + 2];
            Directory.CreateDirectory(local);
            File.WriteAllText(Path.Combine(local, "guisettings.xml"), "<settings/>");
            Directory.CreateDirectory(Path.Combine(local, "addon_data"));
            File.WriteAllText(Path.Combine(local, "addon_data", "a.xml"), "x");
            return Ok("2 files pulled.");
        }
        if (list[offset] == "push") return pushSucceeds ? Ok("2 files pushed.") : Fail(pushFailure);

        return Fail("unbekannter Aufruf");
    };
    return fake;
}

await Test("Kabelloses ADB wird über feste Befehle mit festen Zuständen abgewickelt", async () =>
{
    const string target = "192.0.2.7";
    var adb = Path.Combine(TemporaryRoot(), AdbToolLocator.ExecutableName);
    File.WriteAllText(adb, string.Empty);

    Check(AdbCommands.TcpIp(Serial, 5555).SequenceEqual(new[] { "-s", Serial, "tcpip", "5555" }), "tcpip falsch.");
    CheckThrows<ArgumentOutOfRangeException>(() => AdbCommands.TcpIp(Serial, 0), "Port 0 für tcpip akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.TcpIp("-bogus", 5555), "Ungültige Seriennummer für tcpip akzeptiert.");

    var runner = new FakeRunner
    {
        Responder = arguments =>
        {
            var list = arguments.ToArray();
            var command = list.Length > 2 && list[0] == "-s" ? list[2] : list[0];
            return command switch
            {
                "tcpip" => Ok("restarting in TCP mode port: 5555"),
                "pair" => Ok("Successfully paired to 192.0.2.7:41234 [guid=adb-R51TESTDEVICE]"),
                "connect" => Ok("connected to 192.0.2.7:5555"),
                "disconnect" => Ok("disconnected 192.0.2.7:5555"),
                _ => Fail("unbekannter Aufruf")
            };
        }
    };
    var session = new AdbSession(adb, runner);
    Check(await session.EnableTcpIpAsync(Serial, 5555) == AdbTcpIpStatus.Enabled, "tcpip nicht bestätigt.");
    Check(AdbWirelessTarget.TryCreate(target, 41234, out var pairTarget), "Kopplungsziel abgelehnt.");
    Check(await session.PairAsync(pairTarget!, "123456") == AdbPairStatus.Paired, "Kopplung nicht bestätigt.");
    Check(await session.ConnectAsync(pairTarget!) == AdbConnectStatus.Connected, "Verbindung nicht bestätigt.");
    Check((await session.DisconnectAsync(pairTarget!)).Succeeded, "Trennen nicht bestätigt.");
    Check(runner.Calls.Any(call => call.SequenceEqual(new[] { "pair", "192.0.2.7:41234", "123456" })),
        "Kopplungscode nicht als eigenes Argument übergeben.");

    var failing = new FakeRunner
    {
        Responder = arguments =>
        {
            var list = arguments.ToArray();
            var command = list.Length > 2 && list[0] == "-s" ? list[2] : list[0];
            return command switch
            {
                "tcpip" => Ok("error: device not found"),
                "pair" => Fail("Failed: Wrong password or connection was dropped."),
                "connect" => Fail("failed to connect to '192.0.2.7:5555': Connection refused"),
                _ => Fail("error: no devices/emulators found")
            };
        }
    };
    var offline = new AdbSession(adb, failing);
    Check(await offline.EnableTcpIpAsync(Serial, 5555) == AdbTcpIpStatus.Failed, "Fehlgeschlagenes tcpip nicht gemeldet.");
    Check(await offline.PairAsync(pairTarget!, "000000") == AdbPairStatus.Failed, "Fehlgeschlagene Kopplung nicht gemeldet.");
    Check(await offline.ConnectAsync(pairTarget!) == AdbConnectStatus.Failed, "Fehlgeschlagene Verbindung nicht gemeldet.");
    var disconnected = await offline.DisconnectAsync(pairTarget!);
    Check(!disconnected.Succeeded && AdbFailureClassifier.Classify(disconnected) == AdbFailureReason.DeviceNotFound,
        "Fehler beim Trennen nicht eingeordnet.");
});

await Test("Verweigerter Zugriff wird bei Sicherung und Wiederherstellung als Ursache gemeldet", async () =>
{
    var root = TemporaryRoot();
    var adb = Path.Combine(root, AdbToolLocator.ExecutableName);
    File.WriteAllText(adb, string.Empty);
    const string denied = "adb: error: remote Permission denied";
    try
    {
        var backupTarget = Path.Combine(root, "scoped.zip");
        var backup = await new AdbKodiBackupService(new AdbSession(adb, FireOsRunner(userData: false, userDataFailure: denied)),
            temporaryRoot: () => root).CreateAsync(Serial, backupTarget);
        Check(backup.Status == AdbBackupStatus.RefusedNoKodiData, $"Sicherung: {backup.Status}.");
        Check(backup.Failure == AdbFailureReason.PermissionDenied, $"Sicherung ohne Ursache: {backup.Failure}.");

        var pull = await new AdbKodiBackupService(new AdbSession(adb, FireOsRunner(pullWorks: false, pullFailure: denied)),
            temporaryRoot: () => root).CreateAsync(Serial, backupTarget);
        Check(pull.Status == AdbBackupStatus.FailedPull && pull.Failure == AdbFailureReason.PermissionDenied,
            $"Pull-Fehler ohne Ursache: {pull.Status}/{pull.Failure}.");

        var userdata = Path.Combine(root, "quelle", "userdata");
        Directory.CreateDirectory(Path.Combine(userdata, "addon_data"));
        await File.WriteAllTextAsync(Path.Combine(userdata, "guisettings.xml"), "<settings/>");
        await File.WriteAllTextAsync(Path.Combine(userdata, "addon_data", "a.xml"), "x");
        var archive = Path.Combine(root, "quelle.zip");
        var written = await new UserDataBackupWriter().CreateAsync(userdata, archive);
        var safety = Path.Combine(root, "sicherung.zip");
        var restore = await new AdbKodiRestoreService(new AdbSession(adb, FireOsRunner(pushSucceeds: false, pushFailure: denied)),
            temporaryRoot: () => root).RestoreAsync(Serial, archive, safety, written.FileCount);
        Check(restore.Status == AdbRestoreStatus.FailedPush, $"Wiederherstellung: {restore.Status}.");
        Check(restore.Failure == AdbFailureReason.PermissionDenied, $"Push-Fehler ohne Ursache: {restore.Failure}.");
        Check(File.Exists(safety), "Sicherung vor dem Schreiben fehlt.");
    }
    finally { Directory.Delete(root, recursive: true); }
});

await Test("Fernbedienung sendet nur feste Tasten mit festen Keycodes", async () =>
{
    var adb = Path.Combine(TemporaryRoot(), AdbToolLocator.ExecutableName);
    File.WriteAllText(adb, string.Empty);
    Check(AdbKeys.All.Count == 14, $"Tastenliste: {AdbKeys.All.Count}.");
    Check(AdbKeys.ToKeyCode(AdbKey.Home) == 3 && AdbKeys.ToKeyCode(AdbKey.Back) == 4 && AdbKeys.ToKeyCode(AdbKey.Center) == 23 &&
          AdbKeys.ToKeyCode(AdbKey.VolumeMute) == 164, "Keycodes weichen ab.");
    Check(AdbKeys.All.All(key => key != AdbKey.Home || AdbKeys.ToKeyCode(key) == 3), "Home nicht fest zugeordnet.");
    Check(AdbCommands.KeyEvent(Serial, AdbKey.Home).SequenceEqual(new[] { "-s", Serial, "shell", "input", "keyevent", "3" }),
        "Tastenaufruf falsch.");
    CheckThrows<ArgumentOutOfRangeException>(() => AdbCommands.KeyEvent(Serial, (AdbKey)26), "Freier Keycode wurde akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.KeyEvent("-bogus", AdbKey.Home), "Ungültige Seriennummer wurde akzeptiert.");

    var runner = new FakeRunner { Responder = _ => Ok(string.Empty) };
    var sent = await new AdbSession(adb, runner).SendKeyAsync(Serial, AdbKey.PlayPause);
    Check(sent.Sent && sent.Failure == AdbFailureReason.None, $"Tastendruck: {sent.Status}/{sent.Failure}.");
    Check(runner.Calls.Count == 1 &&
          runner.Calls[0].SequenceEqual(new[] { "-s", Serial, "shell", "input", "keyevent", "85" }),
        "Genau ein Aufruf mit festem Code erwartet.");

    var offline = await new AdbSession(adb, new FakeRunner { Responder = _ => Fail("error: device offline") })
        .SendKeyAsync(Serial, AdbKey.Home);
    Check(offline.Status == AdbRemoteStatus.Failed && offline.Failure == AdbFailureReason.DeviceOffline,
        $"Offline nicht eingeordnet: {offline.Status}/{offline.Failure}.");

    var closed = await new AdbSession(adb, new FakeRunner { Responder = _ => Ok("Error: closed") })
        .SendKeyAsync(Serial, AdbKey.Home);
    Check(closed.Status == AdbRemoteStatus.Failed && closed.Failure == AdbFailureReason.Unknown,
        $"Rückgabewert 0 mit Fehlertext wurde als Erfolg gewertet: {closed.Status}/{closed.Failure}.");

    var timedOut = await new AdbSession(adb, new FakeRunner
    {
        Responder = _ => new AdbProcessResult(AdbProcessState.TimedOut, -1, string.Empty, string.Empty)
    }).SendKeyAsync(Serial, AdbKey.Home);
    Check(timedOut.Status == AdbRemoteStatus.TimedOut && timedOut.Failure == AdbFailureReason.TimedOut,
        $"Zeitlimit nicht gemeldet: {timedOut.Status}/{timedOut.Failure}.");
});

await Test("Texteingabe ist begrenzt, kodiert Leerzeichen und gibt den Text nie zurück", async () =>
{
    var adb = Path.Combine(TemporaryRoot(), AdbToolLocator.ExecutableName);
    File.WriteAllText(adb, string.Empty);
    Check(AdbCommands.IsValidInputText("Kodi 21"), "Gültiger Text abgelehnt.");
    Check(!AdbCommands.IsValidInputText(string.Empty) && !AdbCommands.IsValidInputText(null) &&
          !AdbCommands.IsValidInputText("100%") && !AdbCommands.IsValidInputText("a\nb") &&
          !AdbCommands.IsValidInputText("ä") && !AdbCommands.IsValidInputText(new string('a', 65)),
        "Ungültiger Text wurde akzeptiert.");
    Check(AdbCommands.EncodeInputText("Kodi 21") == "Kodi%s21", "Leerzeichen nicht als %s kodiert.");
    Check(AdbCommands.TextInput(Serial, "Kodi 21")
            .SequenceEqual(new[] { "-s", Serial, "shell", "input", "text", "Kodi%s21" }),
        "Textaufruf falsch.");
    CheckThrows<ArgumentException>(() => AdbCommands.TextInput(Serial, "geheim%"), "Prozentzeichen wurde akzeptiert.");
    CheckThrows<ArgumentException>(() => AdbCommands.TextInput("-bogus", "Kodi"), "Ungültige Seriennummer wurde akzeptiert.");

    var runner = new FakeRunner { Responder = _ => Ok(string.Empty) };
    var result = await new AdbSession(adb, runner).SendTextAsync(Serial, "geheimerSuchbegriff");
    Check(result.Sent, $"Texteingabe: {result.Status}/{result.Failure}.");
    Check(!result.ToString().Contains("geheimer", StringComparison.Ordinal), "Text erscheint im Ergebnis.");
    Check(runner.Calls.Count == 1 && runner.Calls[0][^1] == "geheimerSuchbegriff",
        "Text wurde nicht als ein Argument übergeben.");
});

Console.WriteLine($"{executed - failures}/{executed} Tests bestanden.");
return failures == 0 ? 0 : 1;

/// <summary>Deterministic stand-in for adb; records every argument list for later assertions.</summary>
internal sealed class FakeRunner : IAdbProcessRunner
{
    public List<IReadOnlyList<string>> Calls { get; } = new();

    public Func<IReadOnlyList<string>, AdbProcessResult>? Responder { get; set; }

    public Task<AdbProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls.Add(arguments.ToArray());
        return Task.FromResult(Responder?.Invoke(arguments.ToArray())
            ?? new AdbProcessResult(AdbProcessState.Failed, 1, string.Empty, "unerwartet"));
    }
}

