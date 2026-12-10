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
| `Kodimans.Infrastructure` (DPAPI) | `net10.0-windows` | 365 Zeilen | auf macOS Keychain oder Datei nötig |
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

## Nächste Phasen (geplant, nicht umgesetzt)

1. **Geräteablage und Sicherung**: `LocalAccess`-Pfade je OS; statt DPAPI ein macOS-tauglicher
   Speicher (Keychain über `security` oder Datei mit klarer Grenze im Text).
2. **Kodi-Sitzung und Live-Steuerung** unverändert aus `Kodimans.Core`/`KodiClient`.
3. **macOS-Paketierung**: `.app`-Bundle, Start über Doppelklick, Hinweis auf benötigte .NET-10-Runtime;
   Codesignierung und Notarisierung bleiben offen (wie bei Windows die Signatur).
4. **Barrierefreiheit neu belegen**: Avalonia meldet Text über UI Automation, ein eigener
   `LiveRegion`-Nachweis wie in `LiveRegionTextBlock` (WPF) steht aus.

## Grenzen dieser Fassung (Stand 10.12.2026)

- **Kein macOS-Lauf nachgewiesen.** In der Nachweisumgebung gibt es kein macOS; belegt sind
  Kompilierung, Windows-Lauf und plattformneutrale Tests. Der Lauf auf dem MacBook ist offen.
- **Kein `osx-arm64`-Publish.** Im lokalen Paketcache liegen nur `win-x64`-Runtimes. Ausgeliefert
  wird deshalb ein RID-loser Build (`net10.0`). Seine Ausgabe enthält aber bereits die
  macOS-Bibliotheken unter `runtimes/osx/native` (`libAvaloniaNative`, `libSkiaSharp`,
  `libHarfBuzzSharp`) — geprüft am 10.12.2026 über den Mach-O-Kopf: alle drei melden `CAFEBABE`,
  sind also **Universal-Binaries für x64 und arm64**. Auf dem MacBook genügt damit eine installierte
  .NET-10-Runtime; Aufruf: Ordner kopieren und `dotnet Kodimans.App.Cross.dll` starten. **Nicht
  geprüft** ist genau dieser Lauf.
- **Kein Feature-Verlust behauptet.** Phasen 1–3 sind ein Ausschnitt: Netzwerk, Sicherung, Add-ons,
  Installation und Kodi-Steuerung fehlen in der neuen Fassung noch vollständig; ADB kann bisher nur
  suchen, auflisten und Eigenschaften lesen.
- **Zwei Oberflächen.** Solange beide bestehen, müssen Änderungen an der Kernbibliothek in beiden
  Oberflächen geprüft werden; die Testskripte decken weiterhin die WPF-Fassung ab.

## Offene Entscheidung

Soll die Windows-Fassung mittelfristig ebenfalls auf Avalonia wechseln (eine Oberfläche, ein
Testpfad) oder dauerhaft WPF bleiben (zwei Oberflächen, getrennte Abnahme)? Beides ist zulässig; die
Entscheidung ist offen und wird nicht vorweggenommen.
