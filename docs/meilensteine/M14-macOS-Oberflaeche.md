# M14 – Plattformübergreifende Oberfläche (macOS)

**Entscheidung vom 10.12.2026 (durch `Kodiman_Himself`):** Die Oberfläche wird zusätzlich für
macOS gebaut. Die Windows-Fassung (`Kodimans.App`, WPF) **bleibt unverändert** und vollständig.
Grund: Der Vega-Entwicklermodus läuft über das Vega SDK, das Amazon nur für **macOS 10.15+ und
Ubuntu 20.4+** anbietet (siehe `M12`); auf dem MacBook des Nutzers ist dieser Weg vorhanden, auf
Windows nicht. Damit wird die frühere Entscheidung E1(a) („auf Windows nur Diagnose, klare Sperre")
für macOS ergänzt, nicht ersetzt.

## Warum Avalonia

WPF läuft ausschließlich unter Windows; ein „Port" der bestehenden XAML-Dateien ist technisch
unmöglich. Avalonia ist eine XAML-Oberfläche für Windows, macOS und Linux und damit der einzige Weg,
den Aufbau (XAML + ViewModel + `INotifyPropertyChanged`) beizubehalten.

| Punkt | Befund |
|---|---|
| Lizenz | MIT (Avalonia UI Foundation), Prüfung vor Aufnahme: keine Copyleft-Pflicht, keine Laufzeitgebühr |
| Version | 12.2.1 – laut NuGet-Nuspec mit eigener `net10.0`-Zielgruppe, passt zu .NET 10 LTS |
| Pakete | `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent` (kein CommunityToolkit, kein DI-Container) |
| Projekt | `src/Kodimans.App.Cross`, `net10.0` (bewusst **ohne** `-windows`), `WinExe` |

## Gemessene Kopplung (10.12.2026, ohne `obj`/`bin`)

| Baustein | Zielplattform | Umfang | Folge |
|---|---|---|---|
| `Kodimans.App` (WPF, 2 XAML) | `net10.0-windows` | 4 850 Zeilen | nicht portierbar, bleibt Windows |
| `Kodimans.Core` | `net10.0` | 7 801 Zeilen | direkt wiederverwendbar |
| `Kodimans.LocalAccess` | `net10.0` | 1 045 Zeilen | wiederverwendbar, Pfade je OS zu setzen |
| `Kodimans.Infrastructure` (DPAPI) | `net10.0-windows` | 365 Zeilen | ersetzt durch `Kodimans.Infrastructure.Cross` (Phase 4: Keychain/Datei) |
| 22 von 27 Testprojekten | `net10.0` | – | laufen mit .NET 10 auf macOS |
| WPF-Bindungen in ViewModels | – | `CommandManager`, `Dispatcher`, `MessageBox` in 3 Dateien | in der neuen Fassung eigenes `RelayCommand` ohne `CommandManager` |

Der ADB-Aufruf ist bereits zentral und fast portabel: `AdbProcessRunner` startet Programme mit
Argumentliste und ohne Shell (auf macOS unverändert nutzbar); **nicht** portabel ist
`AdbToolLocator` mit `adb.exe`, `Program Files` und `LocalApplicationData`.

## Phase 1 – umgesetzt und belegt (10.12.2026)

Enthalten: Fenster mit Vega-Diagnose (`VegaDiagnosisService` + `TcpVegaProbe`), Fähigkeitsliste
(`VegaCapabilities.DescribeAll`), Plattformanzeige und Abgrenzungstext.

| Prüfung | Ergebnis |
|---|---|
| `dotnet build src\Kodimans.App.Cross -c Release` | 0 Warnungen, 0 Fehler (Avalonia 12 verlangt `PlaceholderText` statt `Watermark`) |
| Start und Darstellung unter Windows | Fenster „Kodimans Kodi Tool – plattformübergreifende Fassung", 22 Textknoten über UI Automation lesbar |
| Diagnose gegen geschlossenen Port (`127.0.0.1:9`) | „Verbindung abgelehnt: …" – fester Satz aus der Kernbibliothek |
| Diagnose gegen das echte Vega-Gerät (`192.168.178.124:5555`) | „Der Port antwortet, sendet aber nichts … Auch das ist kein Beweis." |
| Fähigkeitsliste | „Diagnose einer Adresse · verfügbar", alle übrigen „gesperrt" mit benanntem Grund |

Damit ist die Wiederverwendung der Kernbibliothek **live** belegt, nicht nur behauptet.

## Phase 2 – umgesetzt und belegt (10.12.2026): plattformfähiger `AdbToolLocator`

`AdbToolLocator` kennt jetzt `AdbHostPlatform` (`Windows`, `MacOs`, `Linux`), den Dateinamen je
System (`adb.exe` beziehungsweise `adb`) und je System feste Suchorte. Der Windows-Zweig ist
zeichengleich geblieben (gleiche Reihenfolge, gleicher Name, gleiche Normalisierung). Neu sind auf
macOS `~/Library/Android/sdk/platform-tools`, `~/Android/Sdk/platform-tools`, `/opt/homebrew/bin`,
`/usr/local/bin` und die beiden `android-commandlinetools`-Ordner, auf Linux
`~/Android/Sdk/platform-tools`, `/usr/lib/android-sdk/platform-tools` und
`/opt/android-sdk/platform-tools`. Unix-Pfade werden mit `/` gebaut und nur angenommen, wenn sie
absolut sind und der Dateiname exakt passt; der SDK-Ort im Anwendungsdatenverzeichnis bleibt auf
allen Systemen in der Liste.

| Prüfung | Ergebnis |
|---|---|
| `Kodimans.FireTv.Tests` | neuer Test „Werkzeugsuche kennt macOS und Linux, ohne den Windows-Zweig zu verändern": Name und Suchorte je System, Reihenfolge (mitgelieferte Tools zuerst), PATH-Trenner `;`/`:`, Ablehnung von `adb.exe` auf macOS, von relativen Unix-Pfaden und von Unix-Pfaden unter Windows-Regeln |
| Windows-Verhalten | der bestehende Test „Werkzeugsuche akzeptiert nur vollständige adb.exe-Pfade…" läuft unverändert grün — der Windows-Zweig ist zeichengleich |

## Phase 3 – umgesetzt und unter Windows belegt (10.12.2026): ADB-Ansicht

`AdbViewModel` nutzt ausschließlich `Kodimans.Core`: Werkzeugsuche (Pfad optional), Version über
`AdbSession.ReadVersionAsync`, Geräteliste über `ListDevicesAsync` und Geräteeigenschaften über
`ReadPropertiesAsync`. Die Ursache stammt aus `AdbFailureClassifier.DescribeWithFallback`, nennt also
auch `ShellCommandMissing` („Die Shell des Geräts läuft, kennt den Befehl aber nicht …"). Die
Geräteliste zeigt Seriennummern nur gekürzt (`ABC1…`); es gibt keinen Befehl ohne Klick, keinen
Download und keine Wiederholung, und ohne nutzbares Gerät bleibt „Geräteeigenschaften lesen" gesperrt.

| Prüfung | Ergebnis |
|---|---|
| `Kodimans.Cross.Tests` | **14** Prüfungen (vorher 7): Version, zu altes Werkzeug, gekürzte Seriennummern, Fire-OS-Eigenschaften, `ShellCommandMissing`-Ursache, gesperrte Eigenschaften ohne Gerät, Abbruch |
| Live unter Windows (UI Automation) | **27** Textknoten; „Werkzeug suchen" → „Werkzeug gefunden und verwendbar (Version 1.0.41)"; „Geräteliste lesen" → „Kein Gerät gemeldet …"; „Geräteeigenschaften lesen" korrekt **gesperrt** |
| Grenze | Es war kein Gerät angeschlossen: Eigenschaften und Ursachen sind gegen den Stub belegt, nicht an Hardware. |

## Phase 4 – umgesetzt und plattformneutral belegt (10.12.2026): Ablageorte und Schlüsselbund

`KodiHostPaths` (in `Kodimans.LocalAccess`) liefert je System die Kodi-Ordner und den Namen der
Programmdatei: Windows `%APPDATA%\Kodi`/`kodi.exe`, macOS
`~/Library/Application Support/Kodi` und `Kodi.app/Contents/MacOS/Kodi` (Erkennung über
`/Applications/Kodi.app`), Linux `~/.kodi`/`kodi`. `KodiInstallationDetector` nimmt die Pfade
injiziert an (Vorgabe `KodiHostPaths.Current`) und enthält kein `kodi.exe`-Literal mehr.

Für Geheimnisse gibt es `src/Kodimans.Infrastructure.Cross` (`net10.0`, ohne Paketabhängigkeit):

- `MacOsKeychainCredentialStore` ruft `security` mit `add-`/`find-`/`delete-generic-password` auf,
  Dienstname `Kodimans Kodi Tool/<Schlüssel>`. **Das Geheimnis geht über die Standardeingabe**, nie
  über die Argumentliste; Rückgabewert 44 heißt „nicht vorhanden". Ein `.key`-Marker im Datenordner
  führt den Index, weil der Schlüsselbund nicht nach Dienst filtern kann.
- `PlainFileCredentialStore` ist die ausdrückliche Ausnahme: Klartext, `0700`/`0600` auf Unix,
  Schreiben über temporäre Datei plus `File.Move(overwrite)`, Grenzen 4096 Zeichen/16 KiB.
- `CrossCredentialStoreFactory.Create` nimmt für Windows und Linux nur mit `allowPlaintext: true`
  eine Ablage an, sonst `NotSupportedException`; macOS nimmt den Schlüsselbund.

| Prüfung | Ergebnis |
|---|---|
| `Kodimans.Cross.Tests` | **20** Prüfungen (vorher 14): Standardeingabe statt Argument, fehlender Eintrag ohne Fehler, abgelehnter/unlesbarer/leerer Eintrag, Klartext-Rundlauf samt Index und Wiederanlage, Fabrik ohne und mit Erlaubnis, Pfadstil je System |
| `Kodimans.LocalAccess.Tests` | **+4**: Pfadstil je System, `.app`-Erkennung, abweichende Programmnamen |
| `scripts/test.ps1` | Exit 0, **366 `PASS`**/0 `FAIL`/1 `SKIP` (vorher 356) |
| Grenze | `security` wurde **nie ausgeführt**; kein macOS-Lauf, keine Unix-Dateirechte prüfbar. Die Geräteablage ist an keine Oberfläche angeschlossen – es wird weiterhin nichts gespeichert. |

## Phase 5 – umgesetzt und plattformneutral belegt (10.12.2026): Kodi-Sitzung und Live-Steuerung

Die Avalonia-Fassung kann eine Kodi-Verbindung aufbauen und steuern, ohne die Kernbibliothek zu
ändern. `src/Kodimans.App.Cross/KodiSessionViewModel.cs` kennt nur `IKodiSessionGateway`; die
produktive Umsetzung `KodiSessionGateway` verwendet unverändert `KodiJsonRpcProbe`,
`KodiPlaybackStatusClient` und `KodiLiveControlHttpTransport`.

- **Verbindung:** Adresse über `KodiHttpEndpoint.TryCreate` (nur http/https, Host, Port; keine
  eingebetteten Zugangsdaten, kein Pfadzusatz, keine Abfrage, keine Sprungmarke) → **genau ein**
  `JSONRPC.Ping` → Sitzung nur bei `Pong`. Jeder andere Zustand hat einen festen Satz
  („Zeitüberschreitung. Es wird nicht wiederholt.“, „Kodi verlangt Zugangsdaten …“). Nach Erfolg zeigt
  das Feld die geprüfte Form (Schema, Host, Port) ohne Pfad.
- **Steuerung:** eine `KodiLiveControl`-Instanz mit `isSessionActive: () => IsConnected`; damit gelten
  die vorhandenen Sperren (eine Aktion zur Zeit, `Busy` statt Warten, `SessionInactive`, feste
  Anzeigetexte, kein Freitext-Methodenname). Zwölf Knöpfe: die acht `Input.*`,
  `Player.PlayPause`, `Player.Stop`, `Application.SetVolume` als Schritt auf und ab
  (`KodiVolumeArgument.Increment()`/`Decrement()`).
- **Status:** getrennt und rein lesend; angezeigt werden nur Zahlen („1 Player aktiv: Video 42 %
  0:01:20/0:45:00“), keine Titel, Pfade, Adressen oder Servertexte.
- **Geheimnisse:** Adresse, Benutzername und Passwort stehen ausschließlich im Arbeitsspeicher der
  Sitzung; „Trennen“ verwirft die Sitzung und leert das Passwortfeld. Es wird nichts gespeichert und
  nichts protokolliert.

| Prüfung | Ergebnis |
|---|---|
| `Kodimans.Cross.Tests` | **32** Prüfungen (vorher 20): Aktionen ohne Sitzung gesperrt, ungültige und nicht erreichbare Adresse ohne Sitzung, Ping setzt Sitzung und normalisiert die Adresse, genau eine gesendete Aktion samt festem Satz, gegenläufige Volume-Schritte, Status ohne Titel, Trennen sperrt und leert das Passwort, Ablage gesperrt/erlaubt/speichert/validiert/löscht |
| `scripts/test.ps1` | Exit 0, **378 `PASS`**/0 `FAIL`/1 `SKIP` (vorher 366) |
| Rauchprobe | Avalonia-Fassung gestartet: Fenster bleibt über 8 Sekunden offen, keine Fehlerausgabe |
| Grenze | Kein Kodi in der Nachweisumgebung: alle Prüfungen nutzen Stubs. Die Ping-Sperre des Core ist belegt, die Netzantwort gegen echte Hardware nicht. |

## Phase 6 – umgesetzt und unter Windows belegt (10.12.2026): `.app`-Bündel

`scripts/macos/make-app-bundle.ps1` (PowerShell 7, läuft unter Windows und macOS) publiziert
`Kodimans.App.Cross` und baut daraus ein Bündel:

```
Kodimans Kodi Tool.app/
  Contents/Info.plist          Name, Kennung, Version aus Directory.Build.props, LSMinimumSystemVersion
  Contents/MacOS/launcher      CFBundleExecutable, Shell-Start (LF, ausführbar)
  Contents/MacOS/app/          der veröffentlichte Programmordner
  Contents/Resources/          frei für Symbole
```

- **Warum ein Launcher:** Ein Start aus dem Finder hat nicht den Bündelordner als Arbeitsverzeichnis.
  Der Launcher berechnet seinen Ort aus `$0` und startet zuerst ein eigenständiges Programm
  (`app/Kodimans.App.Cross`), sonst `dotnet app/Kodimans.App.Cross.dll`.
- **Zeilenenden:** Der Launcher wird bewusst mit LF geschrieben; ein Shebang mit CR scheitert auf macOS
  als „bad interpreter“. Geprüft: die erzeugte Datei enthält **kein einziges CR**.
- **Optionen:** `-Runtime osx-arm64` (self-contained), `-AdHocSign` (`codesign --force --deep --sign -`),
  `-SkipPublish`, `-OutputDirectory`, `-BundleName`, `-BundleIdentifier`, `-MinimumSystemVersion`.
- **Selbstprüfung:** Das Skript bricht ab, wenn `Info.plist`, Launcher oder
  `Kodimans.App.Cross.dll` fehlen oder die Plist den Launcher nicht nennt.
- **Anleitung für den Umzug:** `scripts/macos/README.md` beschreibt Bauen, Starten und die ersten
  Prüfungen auf dem Mac (Schlüsselbund, Kodi-Sitzung) samt Stolperfallen wie Zeilenenden,
  Gatekeeper und fehlender .NET-Laufzeit.

| Prüfung | Ergebnis |
|---|---|
| Lauf unter Windows | Bündel unter `artifacts/macos/Kodimans Kodi Tool.app` angelegt, Version 0.4.1, alle vier Teile vorhanden |
| Launcher | LF geprüft (0 CR); Startlogik für apphost und `dotnet`-Fallback |
| Eigenständig | `-Runtime osx-arm64` ergibt ein Bündel mit 224 Dateien; apphost-Kopf `cffaedfe` = ARM64, also ohne .NET-Installation startbar |
| Grenze | **Nicht** auf macOS gestartet, **nicht** signiert. Der framework-dependent Lauf unter Windows enthält einen `win-x64`-apphost und ist auf macOS nicht startfähig; dort ist ein frischer Publish nötig. |

## Phase 4c – Ablage in der Oberfläche (10.12.2026)

Der Abschnitt „Ablage auf diesem Rechner“ (`CredentialStoreViewModel`) ist die erste Stelle, an der
die neue Fassung überhaupt etwas speichern kann. Er arbeitet über `CrossCredentialStoreFactory`, zeigt
ausschließlich Schlüsselnamen, prüft Schlüssel mit `CredentialKey.IsValid`, speichert erst auf Klick,
leert das Eingabefeld danach und löscht genau einen ausgewählten Eintrag. Ohne geschützte Ablage bleibt
die Seite gesperrt und nennt den Grund; die Klartextvariante öffnet sie nur nach ausdrücklicher
Checkbox mit sichtbarer Warnung. Auf macOS ist der Schlüsselbund voreingestellt.

## Nächste Phasen (geplant, nicht umgesetzt)

1. **Lauf auf dem MacBook**: `dotnet publish` (optional `-Runtime osx-arm64`), Bündel mit
   `make-app-bundle.ps1` erzeugen, über den Finder starten; dabei `security` erstmals wirklich ausführen.
2. **Kodi-Sitzung gegen echte Hardware belegen**: Ping, Status und je eine Aktion gegen ein laufendes
   Kodi, samt Verhalten bei aktivierter HTTP-Anmeldung.
3. **Sicherung** mit macOS-Pfaden (die Pfadgrundlage steht seit Phase 4).
4. **Barrierefreiheit neu belegen**: Avalonia meldet Text über UI Automation, ein eigener
   `LiveRegion`-Nachweis wie in `LiveRegionTextBlock` (WPF) steht aus.
5. **Signatur und Notarisierung** des Bündels (wie bei Windows die Signatur offen).

## Grenzen dieser Fassung (Stand 10.12.2026)

- **Kein macOS-Lauf nachgewiesen.** In der Nachweisumgebung gibt es kein macOS; belegt sind
  Kompilierung, Windows-Lauf und plattformneutrale Tests. Weder Schlüsselbund noch `.app`-Start sind
  auf einem Mac ausgeführt; die Kodi-Sitzung ist nur gegen Stubs belegt.
- **`osx-arm64` gebaut, aber nicht gestartet.** Am 10.12.2026 gelang ein echter Publish für macOS:
  `dotnet publish -r osx-arm64 --self-contained true` erzeugt 224 Dateien, der apphost
  `Kodimans.App.Cross` meldet im Mach-O-Kopf `cffaedfe`/ARM64. Daraus wurde
  `artifacts/macos/osx-arm64/Kodimans Kodi Tool.app` gebaut – startbar ohne installierte
  .NET-Laufzeit, aber **nicht auf einem Mac gestartet**. Der RID-lose, framework-dependent Build
  bleibt der Windows-Weg; seine Ausgabe enthält die macOS-Bibliotheken unter `runtimes/osx/native`
  (`libAvaloniaNative`, `libSkiaSharp`, `libHarfBuzzSharp`) als Universal-Binaries (`CAFEBABE`).
  Signatur und Notarisierung fehlen weiterhin.
- **Kein Feature-Verlust behauptet.** Phasen 1–6 sind ein Ausschnitt: Netzwerk, Sicherung, Add-ons und
  Installation fehlen in der neuen Fassung weiterhin; ADB kann suchen, auflisten und Eigenschaften
  lesen; Kodi lässt sich verbinden und steuern, aber nur gegen Stubs belegt. Gespeichert wird nur,
  was auf der Ablage-Seite ausdrücklich gespeichert wird.
- **Zwei Oberflächen.** Solange beide bestehen, müssen Änderungen an der Kernbibliothek in beiden
  Oberflächen geprüft werden; die Testskripte decken weiterhin die WPF-Fassung ab.

## Offene Entscheidung

Soll die Windows-Fassung mittelfristig ebenfalls auf Avalonia wechseln (eine Oberfläche, ein
Testpfad) oder dauerhaft WPF bleiben (zwei Oberflächen, getrennte Abnahme)? Beides ist zulässig; die
Entscheidung ist offen und wird nicht vorweggenommen.
