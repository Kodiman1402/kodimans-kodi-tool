# M12 – Vega Device Manager (Vorstudie)

Stand 09.12.2026. **Status: Vorstudie entschieden, Teil 1 umgesetzt (Kern-Diagnose), Teil 2 umgesetzt (Oberfläche in 0.3.7), am installierten Paket 0.3.8 abgenommen (ohne Gerät), Live-Nachweis gegen Hardware offen.**
`Kodiman_Himself` hat am 09.12.2026 **E1 = (a)** gewählt: auf Windows nur Diagnose und Abgrenzung,
VDA-Verbindung, VPKG-Installation und Protokolle bleiben gesperrt. Umgesetzt ist der Kern in
`src/Kodimans.Core/Vega/` mit eigenem Testprojekt `tests/Kodimans.Vega.Tests` (12 Prüfungen, alle
offline gegen Loopback-Listener). Oberfläche, MSI und Version folgten mit 0.3.7 (Teil 2, unten),
die Abnahme am installierten Paket mit 0.3.8; Kriterien mit Status „entfällt“ sind durch E1(a) aus
dem Umfang gefallen, nicht stillschweigend gestrichen.

## Auftrag (Wunsch vom 09.12.2026)

> Zusätzliches Modul „Vega Device Manager“: Vega-Geräte im Netzwerk erkennen, Fire OS und Vega OS
> unterscheiden, VDA-Verbindungen verwalten, VPKG-Dateien installieren, Kodi starten und beenden,
> Debug-Protokolle auslesen, Kodi-Versionen aktualisieren, Verbindungsprobleme diagnostizieren.

## Prüfstand der Primärquellen (gelesen am 09.12.2026)

| Aussage | Quelle | Stand der Quelle |
| --- | --- | --- |
| Vega SDK (VDT): „Supported operating systems: macOS 10.15+ or Ubuntu 20.4+“, 20 GB Platz; Abhängigkeiten Homebrew bzw. `apt`, Node.js 16+, KVM, `lz4`, `python3.8` | `developer.amazon.com/docs/vega/0.21/install-vega-sdk.html` | zuletzt geändert 06.10.2025 |
| VDA = **Vega Device Adapter**, „lets you interact with and debug Fire TV devices“; standardmäßig USB, über TCP/IP konfigurierbar; Voraussetzungen: Gerät eingerichtet, aktuelle OS-Version, Developer Mode, **gleiches Netz, Port 5555 (oder eigener Port) frei**, IP bekannt (`Settings > My Fire TV > About > Network`); Befehle `vega exec vda devices`, `vega exec vda connect <ip>:5555`, `-s`, `get-serialno`; Umstellen auch am Gerät (`Developer Options > Connection Mode`, Gerät startet neu) | `developer.amazon.com/docs/vega/0.24/vda-over-tcpip` | zuletzt geändert 20.11.2026 |
| Developer Mode: Freischaltung erfordert **Anmeldung mit einem Amazon-Developer-Konto** (Code mit 5-Minuten-Gültigkeit) und **startet das Gerät neu**; Zugang über Developer Shell und VDA (USB oder Netz); Werkzeuge für Paketverwaltung, Dateisystem, Debugging: `loggingctl log`, `vlcm list`, `ps -efZ` | `developer.amazon.com/docs/vega/0.24/developer-mode` | zuletzt geändert 13.10.2026 |
| Werkzeugliste des SDK: Vega CLI, **Package and Lifecycle Manager**, **VDA Utility** („command-line tool to install and run apps on Vega-supported devices“), Vega Virtual Device, Appium, Charles, Chrome DevTools | `developer.amazon.com/docs/vega/0.24/vega-overview` | zuletzt geändert 27.10.2026 |
| Apps laufen: `vega run-app <vpkg-path> <app-id> -d VirtualDevice`, `vega sdk list-installed`, `vega sdk use <version>` | `developer.amazon.com/docs/vega/0.24/install-vega-sdk` | zuletzt geändert 29.10.2026 |
| VPKG wird aus dem Projekt gebaut (`npm run build:app`), **architekturabhängig** (`armv7-release` für den Fire TV Stick, `x86_64`/`aarch64` für das virtuelle Gerät); ältere Fassung des Werkzeugs hieß `kepler`, Befehl `kepler run-kepler <vpkg>` installiert und startet | `github.com/AmazonAppDev/vega-epg-sample` (README) | Abruf 09.12.2026 |
| Vega OS führt **keine APKs** aus, Sideloading ist nicht vorgesehen, Kodi ist nicht im Appstore und nicht sideloadbar | Sekundärquellen (aftvnews, MUO, xda, tecnoyfoto) | Abruf 09.12.2026 – **vor einer Umsetzung am Gerät und im Appstore zu bestätigen** |

**Nicht belegt und deshalb offen:** der wörtliche VDA-Befehl zum Installieren einer VPKG-Datei
(`vega exec vda install …` o. ä.). Belegt ist nur `vega run-app <vpkg> <app-id>`, das installiert und
startet. Ebenso nicht belegt: ob VDA einen ADB-ähnlichen Handshake spricht (aus dem die Geräteart
ableitbar wäre) und ob Vega-OS-Geräte irgendeinen Dienst im Netz ankündigen (mDNS o. ä.).

## Vier harte Grenzen

1. **Die Werkzeugkette gibt es nicht für Windows.** AMD64/Windows ist in den Systemanforderungen des
   Vega SDK nicht enthalten (macOS 10.15+ oder Ubuntu 20.4+). Ein Windows-Programm kann `vega` und
   `vda` also nur benutzen, wenn ein passender Host daneben steht (siehe Entscheidung E1).
2. **VDA ist kein offener Dienst, sondern ein SDK-Werkzeug.** Ohne SDK gibt es keinen belegten Weg,
   VPKG zu installieren, Komponenten zu starten oder Protokolle zu lesen. Das Protokoll nachzubauen
   wäre ein ungeschriebenes, ungeprüftes Protokoll — das Werkzeug tut das nicht (Entscheidung E5).
3. **Port 5555 allein unterscheidet nichts.** Fire OS nutzt nach `adb tcpip` denselben Port wie VDA
   über TCP/IP (M10). Ohne ADB-Handshake ist „offener Port“ nur ein Verdacht, kein Beweis.
4. **Kodi existiert auf Vega OS nicht.** Vega OS führt keine APKs aus; Kodi ist weder im Appstore noch
   sideloadbar. „Kodi starten/beenden“, „Kodi-Versionen aktualisieren“ und „Debug-Protokolle von Kodi“
   setzen daher einen **eigenen Kodi-VPKG-Port** voraus (Entscheidung E3) — dieses Repository enthält
   keinen, und ein Port ist ein eigenes, deutlich größeres Vorhaben.

## Wunsch gegen Machbarkeit

| Wunsch | Auf Windows 11 x64 technisch … | Bedingung / Grenze |
| --- | --- | --- |
| Vega-Geräte im Netz erkennen | **teilweise** — ehrlich möglich ist die Prüfung einer **eingegebenen** Adresse (TCP-Verbindung auf den eingegebenen Port, Zeitlimit, ein Versuch). Ein Netz-Scan oder Broadcast widerspricht dem bisherigen Prinzip („keine Suche im Netz“, M10/SECURITY) | Entscheidung E2; ohne Scan keine „Erkennung“, sondern ein Test der eingegebenen Adresse |
| Fire OS und Vega OS unterscheiden | **nur als Verdacht** — gelingt ein ADB-Handshake, ist es Fire OS (belegt durch M9). Antwortet der Port ohne gültige ADB-Begrüßung, lautet das Ergebnis „möglicherweise Vega OS“, nie „Vega OS erkannt“ | Gerät zum Gegenprüfen nötig; Geräteklassifizierung aus M9 bleibt für Fire OS maßgeblich |
| VDA-Verbindungen verwalten | **nein, nicht nativ** — `vega exec vda connect/devices` braucht einen macOS-/Ubuntu-Host mit SDK | E1: ohne Brücken-Host bleibt es bei einer Anleitung und einer Diagnose |
| VPKG-Dateien installieren | **nein, nicht nativ** — Installation ist ein VDA-/SDK-Aufruf | E1; zusätzlich ABI-Prüfung der VPKG (armv7) analog `KodiApkInspector`, SHA-256, Größenlimit, keine Deinstallation |
| Kodi starten und beenden | **nicht möglich** — es gibt kein Kodi-VPKG | E3: erst nach einem eigenen Port; Start/Stop liefe über Package- und Lifecycle-Manager des SDK |
| Debug-Protokolle auslesen | **nein, nicht nativ** — `loggingctl log` läuft in der Developer Shell über VDA | E1; Inhalte sind personenbezogen, daher Schwärzung, Größengrenze und ausdrückliche Aktion nötig |
| Kodi-Versionen aktualisieren | **nicht möglich** — setzt Kodi-VPKG und Bezugsquelle voraus | E3; ein Update fremder Software lädt das Werkzeug nicht selbst herunter (bisherige Regel) |
| Verbindungsprobleme diagnostizieren | **teilweise** — ohne SDK möglich: Erreichbarkeit, Port, falscher Modus (USB statt TCP/IP), Hinweis auf `Connection Mode` am Gerät, fehlendes Werkzeug auf diesem Host; vollständige Diagnose nur mit SDK-Host | E1; jede Aussage bleibt auf die eingegebene Adresse und den geprüften Port begrenzt |

## Architekturentwurf (nur die Diagnose ist gebaut)

Damit eine spätere Umsetzung nicht gegen die bestehenden Vertrauensgrenzen läuft, folgt der Entwurf
denselben drei Schichten wie M9 – Befehlsbau, Ausführung, Auswertung:

- **Neues Paket** `src/Kodimans.Core/Vega/` (Namespace `Kodimans.Core.Vega`), Dateien analog zu
  `src/Kodimans.Core/FireTv/`:
  - `VegaToolLocator` – findet `vega`/`vda` nur an festen, dokumentierten Orten und nur als echte
    ausführbare Datei (keine `.bat`, keine relativen Pfade, kein Verzeichnisdurchlauf); auf Windows
    lautet das feste Ergebnis „Werkzeug auf dieser Plattform nicht verfügbar“.
  - `VegaVersionParser` – liest `vega --version` streng (Format wie im SDK belegt:
    `Active SDK Version: …`, `Vega CLI Version: …`), sonst fester Fehlerzustand.
  - `VegaCommands` – feste Argumentlisten (`exec vda devices`, `exec vda connect <host>:<port>`,
    `exec vda -s <ziel> shell …` nur für eine **geschlossene** Befehlsliste, `run-app <vpkg> <app-id>`),
    Ziel über feste Muster validiert (IPv4 oder Hostname, Port 1–65535, `..` unzulässig).
  - `IVegaProcessRunner`/`SystemVegaProcessRunner` – `ArgumentList`, `UseShellExecute = false`,
    Zeitlimits, Ausgabegrenze, `Kill(entireProcessTree: true)`.
  - `VegaDeviceKind` – **drei** Werte: `FireOs` (nur mit ADB-Beleg), `VegaOsVermutet` (Port antwortet,
    kein ADB-Handshake), `Unbekannt`. Kein Wert „Vega OS bestätigt“ ohne SDK-Beleg.
    **Korrektur 10.12.2026:** Ein ADB-Handshake **schließt Vega OS nicht aus** — ein Vega-OS-Gerät
    (`AFTCR001`) antwortet auf ADB und führt eine Linux-Shell, kennt aber `getprop`, `pm` und `input`
    nicht (Nachtrag in `M13-Netz-Erkundung.md`). `FireOs` darf deshalb nicht aus dem Handshake allein
    folgen, sondern erst aus erfolgreich gelesenen Android-Eigenschaften.
  - `VegaFailureClassifier` – feste Ursachen mit je genau einem deutschen Text (kein Werkzeug,
    Zeitlimit, Verbindung verweigert, Gerät im USB-Modus, falscher Port, Kontoanmeldung fehlt,
    Paket abgelehnt, unbekannt).
  - `VegaLogReader` – liest `loggingctl log` **einmalig**, größenbegrenzt, mit fester Schwärzung und
    ohne Rohausgabe in Status oder Journal.
  - `KodiVpkgInspector` – Endung, Größe, lesbares Containerformat, Architektur (armv7/x86_64/aarch64),
    SHA-256; Installation nur bei passender Architektur.
- **Oberfläche (in 0.3.7 umgesetzt):** `src/Kodimans.App/VegaViewModel.cs` als eigenes ViewModel, Seite
  „Vega OS (Diagnose)“ in `MainWindow.xaml`, Live-Region-Feld `VegaDiagnosisStatus`, Eintrag in
  `ShellViewModel.DashboardItems`. Von den fünf Fähigkeiten ist nur die Diagnose frei; die übrigen
  vier bleiben gesperrt und nennen in der Oberfläche ihren Grund (Muster von `FireTvViewModel`).
- **Journal:** neue feste Codes `VegaProbe*`, `VegaConnect*`, `VegaInstall*` mit fester
  Schweregradzuordnung; keine Adressen, keine Ports, keine Rohausgaben, keine Protokollinhalte.
- **Wiederverwendung:** `AdbProcessRunner` ist ADB-benannt und startet `adb.exe`; ein gemeinsamer
  Läufer wäre sauberer, ändert aber M9-Code. Das ist Entscheidung E4 und nicht stillschweigend zu tun.

## Kriterien (M12-1 … M12-8)

Die Kriterien sind geschärft; „erfüllt im Kern“ heißt: durch Tests in `tests/Kodimans.Vega.Tests`
und `tests/Kodimans.App.Tests` belegt, in 0.3.7 auch über die Oberfläche erreichbar — aber ohne
Live-Nachweis gegen echte Hardware.

| Nr. | Kriterium (Vorschlag) | Status |
| --- | --- | --- |
| M12-1 | Ein Ziel wird ausschließlich als eingegebene Adresse geprüft (IPv4/Hostname, Port 1–65535), je Aktion ein Verbindungsversuch mit Zeitlimit; kein Scan, kein Broadcast, keine Wiederholung ohne neue Nutzeraktion. | **erfüllt im Kern 09.12.2026** – `VegaTarget`/`TcpVegaProbe`; Test belegt eine Verbindung und null gesendete Bytes. Seit 0.3.7 auch über die Oberfläche bedienbar (App-Diensttest) |
| M12-2 | Die Geräteart wird nie behauptet: Fire OS nur mit gültigem ADB-Beleg, sonst höchstens „Vega OS vermutet“ mit benanntem Grund; kein Text „Vega OS erkannt“. | **erfüllt im Kern 09.12.2026** – Beleg ist nur `CNXN`, sonst „möglicherweise Vega OS – nicht bestätigt“ (Test) |
| M12-3 | Fehlt das Vega-Werkzeug (Regelfall auf Windows), ist das Modul gesperrt und nennt die Ursache samt Plattformgrenze; es gibt keinen Ersatzweg und keinen Nachbau des Protokolls. | **erfüllt im Kern 09.12.2026** – `VegaCapabilities` sperrt VDA, VPKG, Protokolle und Kodi mit festem Grund; seit 0.3.7 steht jede Sperre samt Grund in der Oberfläche (App-Test) |
| M12-4 | Werkzeugsuche nur an festen Orten, nur echte ausführbare Dateien, Version streng gelesen; Ausführung ausschließlich über `ArgumentList`, ohne Shell, mit Zeitlimit und begrenzter Ausgabe. | **entfällt durch E1(a)** – gehört zum VDA-Umfang, nicht gebaut |
| M12-5 | Eine VPKG wird vor jeder Installation geprüft (Endung, Größe, Container, Architektur, SHA-256); Installation nur nach ausdrücklicher Bestätigung, nie Deinstallation, nie erzwungenes Downgrade. | **entfällt durch E1(a)** – es wird keine VPKG installiert |
| M12-6 | Protokolle werden nur auf ausdrückliche Aktion gelesen, größenbegrenzt, geschwärzt und nie automatisch übertragen oder journalisiert. | **entfällt durch E1(a)** – es werden keine Geräteprotokolle gelesen |
| M12-7 | Adressen, Ports und Protokollinhalte erscheinen in keiner Datei und in keinem Journalcode; das Diagnosejournal trägt nur feste Codes. | **erfüllt im Kern und über die Oberfläche 09.12.2026** – Meldungen ohne Adresse/Port, Journal nur mit festen Codes; der App-Diensttest prüft, dass der angezeigte Statustext weder Adresse noch Port enthält. Offen: Nachweis an der Journaldatei einer installierten Version |
| M12-8 | Live-Nachweis gegen echte Vega-Hardware (Developer Mode, TCP/IP-Modus, Verbindung, Diagnose). | **nicht möglich** in der heutigen Umgebung (kein Gerät, kein Linux-/macOS-Host) |

## Umsetzungsstand Teil 1 (09.12.2026): Kern-Diagnose

Gebaut ist ausschließlich der Umfang von E1(a). Vier Dateien in `src/Kodimans.Core/Vega/`:

| Datei | Inhalt |
| --- | --- |
| `VegaTarget.cs` | `VegaTarget.TryCreate` prüft Adresse und Port streng: IPv4 nur als vier blanke Dezimalteile ohne führende Null, sonst DNS-Name (Labels 1–63, gesamt ≤ 253, Buchstaben/Ziffern/Bindestrich, kein führender oder endender Bindestrich); `:`, `/`, `\`, `@`, `?`, `#`, `%`, Klammern, Leerzeichen und rein numerische Namen werden abgewiesen; Port ganzzahlig 1–65535, **kein Standardport**. Feste Fehlerzustände `MissingHost`, `MissingPort`, `InvalidHost`, `InvalidPort`. |
| `VegaProbe.cs` | `IVegaProbe`/`TcpVegaProbe`: **genau ein** Verbindungsversuch mit eigenem Zeitlimit (Standard 4 s), danach höchstens 24 Byte lesen (Standard 750 ms). Der Test sendet **nichts**. Beleg ist ausschließlich das dokumentierte ADB-Kommando `CNXN` am Anfang der Antwort; alles andere ist `NotAdb`, Schweigen ist `NoGreeting`. Zustände: `Answered`, `Refused`, `Unreachable`, `TimedOut`, `Unresolved`, `Cancelled`. Namensauflösung nur bei eingegebenem Namen (IPv4 umgeht sie). |
| `VegaDiagnosisService.cs` | `DiagnoseAsync(host, port)` verbindet Prüfung und Auswertung; je Aufruf genau ein Versuch, optionaler `DiagnosticEventLog`. `VegaDiagnosisText` liefert je Ergebnis **genau einen** festen deutschen Satz, der die eingegebene Adresse und den Port nie wiederholt. |
| `VegaCapabilities.cs` | Fähigkeitsgatter `Diagnosis` (frei), `VdaConnection`, `PackageInstall`, `DebugLogs`, `KodiControl` (gesperrt mit benanntem Grund, Plattformgrenze macOS/Ubuntu ausdrücklich genannt). `DetectPlatform` liefert `Windows`/`MacOs`/`Linux`. |

Journal: fünf neue feste Codes `VegaProbeStarted`, `VegaProbeAnswered`, `VegaProbeCancelled`
(Information), `VegaProbeUnanswered` (Warnung), `VegaProbeFailed` (Fehler) — ohne Adresse, Port,
Gerätekennung oder Protokollinhalt.

**Belegt (`tests/Kodimans.Vega.Tests`, 12/12, offline):** Ablehnung von 25 ungültigen Eingaben mit
dem jeweils erwarteten Fehler; ungültige Adresse löst **keinen** Verbindungsversuch aus; Loopback
mit `CNXN`-Kopf gilt als ADB-Beleg; fremde Antwort (`HTTP/1.1 400 …`) ergibt genau „möglicherweise
Vega OS – nicht bestätigt“; stiller Port ergibt „keine Aussage“; abgelehnter Port wird benannt;
**eine** Verbindung und **null gesendete Bytes**; Abbruch verbindet nicht; Zeitlimits außerhalb
0–30 s werden abgewiesen; nur die Diagnose ist verfügbar (alle drei Plattformen); Journalcodes
tragen die festen Schweregrade; Meldungen enthalten weder `127.0.0.1` noch den Port.

**Damals nicht gebaut (in Teil 2 nachgeholt):** Oberfläche (`VegaViewModel`, Seite, Dashboard-Zeile,
Live-Region-Feld) und Version samt MSI — siehe unten.

## Umsetzungsstand Teil 2 (09.12.2026): Oberfläche und Version 0.3.7

| Datei | Inhalt |
| --- | --- |
| `src/Kodimans.App/VegaViewModel.cs` | Adress- und Portfeld **ohne Vorbelegung**, `DiagnoseCommand` (genau ein Versuch je Klick, eigener Abbrechpunkt, feste Fehlertexte), `CancelCommand`, `Status` aus `VegaDiagnosisText`; `VegaCapabilityItem` je Fähigkeit mit Titel, Zustand und Grund aus `VegaCapabilities`, `ToString()` liefert die Anzeige |
| `src/Kodimans.App/ShellViewModel.cs` | `Vega`, `ShowVegaCommand`, `IsVega` (in `SetPage` benachrichtigt), Seitentexte „Vega OS (Diagnose)“, Zeile in `DashboardItems` mit `Vega.Status` (jetzt 7 Einträge) |
| `src/Kodimans.App/MainWindow.xaml` | Seitenleisten-Knopf „Vega OS (Diagnose)“, Seite mit Adresse/Port, „Adresse prüfen“, „Abbrechen“, Fortschrittsbalken, Fähigkeitsliste, Live-Region-Feld `VegaDiagnosisStatus` (jetzt 19 Statusfelder) |
| `tests/Kodimans.App.Tests`, `tests/Kodimans.LiveRegion.Tests` | neuer Diensttest „Vega-Seite prüft genau eine Adresse und nennt jede Sperre mit Grund“; Live-Region-Zählung auf 19; Übersicht auf 7 Einträge |

**Belegt (offline):** Nur `Diagnosis` ist verfügbar; jede der vier gesperrten Fähigkeiten nennt einen
Grund, und kein Listeneintrag liest den technischen Datensatz vor. Eine leere Eingabe meldet „Bitte
die Adresse …“ und erzeugt genau einen Journalcode. Eine Loopback-Antwort mit `CNXN` erscheint als
„Antwort mit ADB-Kennung …“; der angezeigte Text enthält weder `127.0.0.1` noch den Port. Eine
gültige Eingabe erzeugt Start- und Ergebnis-Code im Journal.

**Paket:** `Directory.Build.props` auf **0.3.7**; MSI
`artifacts/installer/Kodimans.Kodi.Tool-0.3.7-x64.msi` (**49,18 MB**), `wix msi validate` Exit 0 mit
dem bekannten `ICE61`-Hinweis, Publish `FileVersion 0.3.7.0`. **Nicht installiert** und damit nicht am
Paket abgenommen.

> **Nachtrag 09.12.2026:** Diese MSI ließ sich **nicht installieren** (Exit 1603,
> `LaunchConditions` Rückgabewert 3). Ursache war die `Launch Condition` auf
> `VersionNT`/`WindowsBuild`, die Windows Installer auf dem Prüfrechner als 603/9600 meldete.
> Behoben in **0.3.8** (Registry-Wert `CurrentBuildNumber`); Belege in `docs/releases/0.3.8.md`
> und im Messstand „siebzehnter Teil“ von `docs/reports/TEST-REPORT.md`. Die Oberfläche der
> Vega-Seite wurde am installierten 0.3.8 abgenommen.

**Nicht gebaut (bewusst):** Werkzeugsuche nach `vega`/`vda`, VDA-Verbindung, VPKG-Installation,
Protokollesen, Kodi-Aktionen, Netzwerksuche. Der Umfang bleibt E1(a).

## Sicherheitsplan (Entwurf)

- **Kein Amazon-Konto im Werkzeug:** Developer Mode setzt eine Anmeldung mit einem Amazon-Developer-
  Konto am Gerät voraus. Das Programm führt diese Anmeldung nicht durch, speichert keine
  Amazon-Zugangsdaten und öffnet keinen Anmeldefluss; der Schritt bleibt eine Anleitung am Gerät.
- **Kein Nachbau des VDA-Protokolls:** ein nicht dokumentiertes Protokoll nachzubauen wäre ungeprüft,
  unwartbar und rechtlich unklar. Ohne SDK-Werkzeug gibt es keine Verbindung — das wird gesagt, nicht
  umgangen (E5).
- **Keine Shell-Durchreichung:** nur eine geschlossene Befehlsliste; Ziele, Paket-IDs und Pfade werden
  gegen feste Muster geprüft, `..` ist unzulässig; alle Argumente über `ArgumentList`.
- **Begrenzte Ausführung:** ein Aufruf je Aktion, Zeitlimits, Ausgabegrenze, Prozessbaum-Abbruch,
  keine Wiederholung, kein Polling.
- **Lesen vor Schreiben:** Diagnose zuerst; Installation, Start/Stop und Updates nur als ausdrückliche,
  einzeln bestätigte Aktionen mit vorheriger Paketprüfung. Ein Rollback jenseits einer vorhandenen
  Sicherung gibt es nicht.
- **Inhaltsarme Protokollierung:** nur feste Codes, UTC-Zeit, Schweregrad; keine Adressen, keine
  Gerätekennungen, keine Protokollzeilen, keine Paketnamen.
- **Grenze der Aussage:** VDA über TCP ist unverschlüsselt; eine bestätigte Verbindung belegt die
  Antwort auf der eingegebenen Adresse, nicht Identität oder Echtheit des Geräts.

## Nicht umgesetzt (Stand 09.12.2026)

- **Kein Live-Nachweis gegen Hardware:** Die Seite wurde am installierten Paket 0.3.8 am 09.12.2026
  abgenommen (ohne Gerät, Adresse aus dem reservierten TEST-NET-1-Bereich); M12-8 bleibt ohne
  Vega-Gerät und ohne macOS-/Ubuntu-SDK-Host nicht möglich.
- **Kein VDA, kein VPKG, keine Geräteprotokolle, keine Kodi-Aktionen** – durch E1(a) gesperrt und im
  Code als gesperrt benannt (`VegaCapabilities`).
- Kein Kodi-Port für Vega OS und keine Aussage über dessen Machbarkeit (E3 offen).
- Keine Umgehung von Appstore- oder Sideloading-Beschränkungen.
- Keine Netzwerksuche, keine Portfreigabe, kein Broadcast: geprüft wird ausschließlich die
  eingegebene Adresse, ein Versuch je Nutzeraktion.
- Keine Anmeldung an Amazon-Konten, keine Übernahme von Kontodaten.

## Offene Entscheidungen (für `Kodiman_Himself`)

| Nr. | Frage | Stand 09.12.2026 |
| --- | --- | --- |
| E1 | Wie soll das Modul mit der fehlenden Windows-Werkzeugkette umgehen? (a) nur Diagnose auf Windows, klare Sperre für alles Weitere; (b) Brücke zu einem Linux-/macOS-Host mit SDK; (c) zurückstellen | **entschieden: (a)** durch `Kodiman_Himself`; Teil 1 umgesetzt |
| E2 | Geräteerkennung: eingegebene Adresse oder begrenzter Scan? | **durch E1(a) festgelegt:** nur eingegebene Adresse; ein Scan wäre eine neue, ausdrücklich zu genehmigende Fähigkeit und ist nicht gebaut |
| E3 | Gibt es einen eigenen Kodi-VPKG-Port? Ohne ihn entfallen „Kodi starten/beenden/aktualisieren“ und Kodi-Protokolle | **offen**; bis dahin im Modul als nicht verfügbar benannt (`KodiControl`), nichts gebaut |
| E4 | Gemeinsamer Prozessläufer für ADB und VDA oder getrennte Läufer? | **derzeit gegenstandslos** – es gibt keinen VDA-Läufer; M9-Code unverändert |
| E5 | Soll ein nicht dokumentiertes VDA-Protokoll nachgebaut werden? | **nein** – umgesetzt als ausdrückliche Sperre; die Diagnose sendet nichts und deutet nur Empfangenes |

## Nächster Schritt

1. **Oberfläche (erledigt 09.12.2026):** `VegaViewModel`, Seite „Vega OS (Diagnose)“, Eintrag in
   `DashboardItems`, Live-Region-Feld `VegaDiagnosisStatus` (19 Statusfelder); Zählungen in
   `Kodimans.LiveRegion.Tests` und `Kodimans.App.Tests` nachgezogen.
2. **Version und Release (erledigt 09.12.2026):** 0.3.7 samt CHANGELOG-Eintrag, Release-Notiz
   (`docs/releases/0.3.7.md`) und MSI; diese MSI war **nicht installierbar**, 0.3.8 behebt das
   (`docs/releases/0.3.8.md`) und wurde installiert und abgenommen. Veröffentlicht als Pre-Release
   `v0.3.8` am 09.12.2026.
3. **E3** bleibt zu entscheiden, falls Kodi auf Vega OS je ein Thema wird; ohne Kodi-VPKG gibt es
   dafür keinen Ansatzpunkt.
4. Ein Live-Nachweis braucht Vega-Hardware **und** einen macOS-/Ubuntu-Host mit Vega SDK; beides ist
   heute nicht vorhanden und bleibt wie bei M9/M10 ausdrücklich zurückgestellt, nicht zu erfinden.
