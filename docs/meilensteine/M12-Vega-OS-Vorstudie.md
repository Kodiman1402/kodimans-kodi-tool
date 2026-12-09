# M12 – Vega Device Manager (Vorstudie)

Stand 09.12.2026. **Status: Vorstudie, nichts umgesetzt.** Es gibt keinen Code, keine Version, keine
Abnahme und keinen Eintrag in einem Release. Diese Datei hält fest, was der Wunsch „Vega Device
Manager“ technisch bedeuten würde, was davon auf Windows 11 x64 möglich ist und welche Entscheidungen
`Kodiman_Himself` vor einer Umsetzung treffen muss. Sie ersetzt keine Kriterien mit Nachweis; die
Statusspalte nennt ausschließlich „geplant“, „nicht entschieden“ oder „nicht möglich“.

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

## Architekturentwurf (nur Entwurf, nicht gebaut)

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
  - `VegaFailureClassifier` – feste Ursachen mit je genau einem deutschen Text (kein Werkzeug,
    Zeitlimit, Verbindung verweigert, Gerät im USB-Modus, falscher Port, Kontoanmeldung fehlt,
    Paket abgelehnt, unbekannt).
  - `VegaLogReader` – liest `loggingctl log` **einmalig**, größenbegrenzt, mit fester Schwärzung und
    ohne Rohausgabe in Status oder Journal.
  - `KodiVpkgInspector` – Endung, Größe, lesbares Containerformat, Architektur (armv7/x86_64/aarch64),
    SHA-256; Installation nur bei passender Architektur.
- **Oberfläche:** `src/Kodimans.App/VegaViewModel.cs` als eigenes ViewModel, Seite „Vega OS (VDA)“ in
  `MainWindow.xaml`, ein Live-Region-Feld `VegaStatus`, ein Eintrag in `ShellViewModel.DashboardItems`.
  Ohne Werkzeug und ohne gültiges Ziel bleiben alle Aktionen gesperrt (Muster von `FireTvViewModel`).
- **Journal:** neue feste Codes `VegaProbe*`, `VegaConnect*`, `VegaInstall*` mit fester
  Schweregradzuordnung; keine Adressen, keine Ports, keine Rohausgaben, keine Protokollinhalte.
- **Wiederverwendung:** `AdbProcessRunner` ist ADB-benannt und startet `adb.exe`; ein gemeinsamer
  Läufer wäre sauberer, ändert aber M9-Code. Das ist Entscheidung E4 und nicht stillschweigend zu tun.

## Kriterien-Entwurf (M12-1 … M12-8)

Alle Zeilen sind **Vorschläge**. Kein Kriterium ist erfüllt; es existiert kein Nachweis.

| Nr. | Kriterium (Vorschlag) | Status |
| --- | --- | --- |
| M12-1 | Ein Ziel wird ausschließlich als eingegebene Adresse geprüft (IPv4/Hostname, Port 1–65535), je Aktion ein Verbindungsversuch mit Zeitlimit; kein Scan, kein Broadcast, keine Wiederholung ohne neue Nutzeraktion. | nicht entschieden (E2) |
| M12-2 | Die Geräteart wird nie behauptet: Fire OS nur mit gültigem ADB-Beleg, sonst höchstens „Vega OS vermutet“ mit benanntem Grund; kein Text „Vega OS erkannt“. | geplant |
| M12-3 | Fehlt das Vega-Werkzeug (Regelfall auf Windows), ist das Modul gesperrt und nennt die Ursache samt Plattformgrenze; es gibt keinen Ersatzweg und keinen Nachbau des Protokolls. | geplant |
| M12-4 | Werkzeugsuche nur an festen Orten, nur echte ausführbare Dateien, Version streng gelesen; Ausführung ausschließlich über `ArgumentList`, ohne Shell, mit Zeitlimit und begrenzter Ausgabe. | geplant |
| M12-5 | Eine VPKG wird vor jeder Installation geprüft (Endung, Größe, Container, Architektur, SHA-256); Installation nur nach ausdrücklicher Bestätigung, nie Deinstallation, nie erzwungenes Downgrade. | nicht entschieden (E1/E3) |
| M12-6 | Protokolle werden nur auf ausdrückliche Aktion gelesen, größenbegrenzt, geschwärzt und nie automatisch übertragen oder journalisiert. | nicht entschieden (E1) |
| M12-7 | Adressen, Ports und Protokollinhalte erscheinen in keiner Datei und in keinem Journalcode; das Diagnosejournal trägt nur feste Codes. | geplant |
| M12-8 | Live-Nachweis gegen echte Vega-Hardware (Developer Mode, TCP/IP-Modus, Verbindung, Diagnose). | **nicht möglich** in der heutigen Umgebung (kein Gerät, kein Linux-/macOS-Host) |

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

## Nicht Teil dieser Vorstudie

- Kein Code, keine Version, kein MSI, keine Änderung an `src/` oder `tests/`.
- Kein Kodi-Port für Vega OS und keine Aussage über dessen Machbarkeit.
- Keine Umgehung von Appstore- oder Sideloading-Beschränkungen.
- Keine Netzwerksuche, keine Portfreigabe, kein Broadcast.
- Keine Anmeldung an Amazon-Konten, keine Übernahme von Kontodaten.

## Offene Entscheidungen (für `Kodiman_Himself`)

| Nr. | Frage | Vorschlag |
| --- | --- | --- |
| E1 | Wie soll das Modul mit der fehlenden Windows-Werkzeugkette umgehen? (a) nur Diagnose auf Windows, klare Sperre für alles Weitere; (b) Brücke zu einem Linux-/macOS-Host mit SDK; (c) zurückstellen | **(a)**, weil belegbar und ohne neue Vertrauensgrenze; (b) bräuchte einen eigenen Entscheid (SSH/WSL = fremder Host, heute nicht Teil der Nachweisumgebung) |
| E2 | Geräteerkennung: eingegebene Adresse oder begrenzter Scan? | **eingegebene Adresse**, konsistent zu M10 und SECURITY; ein Scan wäre eine neue, ausdrücklich zu genehmigende Fähigkeit |
| E3 | Gibt es einen eigenen Kodi-VPKG-Port? Ohne ihn entfallen „Kodi starten/beenden/aktualisieren“ und Kodi-Protokolle | erst nach Vorliegen eines VPKG; bis dahin im Modul als nicht verfügbar benennen |
| E4 | Gemeinsamer Prozessläufer für ADB und VDA oder getrennte Läufer? | getrennt beginnen (kein Eingriff in M9), Zusammenführung nur mit eigenem Testlauf |
| E5 | Soll ein nicht dokumentiertes VDA-Protokoll nachgebaut werden? | **nein**; nur das dokumentierte SDK-Werkzeug benutzen |

## Nächster Schritt

1. Entscheidung **E1–E3** durch `Kodiman_Himself`; ohne E3 ist der Kodi-Teil nicht planbar.
2. Erst danach Kriterien schärfen (M12-1 … M12-8) und ein Testprojekt `tests/Kodimans.Vega.Tests`
   nach dem Muster von `tests/Kodimans.FireTv.Tests` vorsehen.
3. Ein Live-Nachweis braucht Vega-Hardware **und** einen macOS-/Ubuntu-Host mit Vega SDK; beides ist
   heute nicht vorhanden und wäre wie bei M9/M10 ausdrücklich zurückzustellen, nicht zu erfinden.
