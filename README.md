# Kodimans Kodi Tool

> ## ☕ Unterstützt meine Arbeit
>
> [![Ein Kaffee für Kodiman](https://img.shields.io/badge/Ko--fi-Ein%20Kaffee%20f%C3%BCr%20Kodiman-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/kodimanhimself)
>
> **Ein Kaffee für Kodiman:** **[ko-fi.com/kodimanhimself](https://ko-fi.com/kodimanhimself)**
>
> **Telegram-Kanal:** [t.me/Kodiman](https://t.me/Kodiman) · **Webseite:** [website.kodiman.uk](https://website.kodiman.uk)

**Alpha-Version:** Dieses Programm ist eine frühe Entwicklungsfassung. Es funktioniert, ist aber
weder vollständig abgenommen noch für den täglichen Einsatz gedacht; die Alpha-Kennzeichnung gilt
für Programm, Release und Doku.

Unabhängiges Windows-Werkzeug für Kodi. Dieses Projekt ist kein offizielles Produkt des Kodi-Projekts.

**Status: Alpha, Version 0.4.4 (Entwicklungsstand 11.12.2026).** Das Repository ist seit 09.12.2026 öffentlich; Messprotokolle und Tests nennen nur reservierte Beispielwerte (`192.0.2.0/24`, `kodi-beispiel.invalid`), siehe [docs/VOR-VEROEFFENTLICHUNG.md](docs/VOR-VEROEFFENTLICHUNG.md). Die Meilensteine M1–M7 und das Release-Paket M8 wurden am 07.12.2026 durch `Kodiman_Himself` abgenommen (Nachweise in `docs/meilensteine/M*-ABNAHME.md`). **M9 (Fire TV/ADB)**, **M10 (kabelloses ADB über WLAN)** und **M11 (Fire-TV-Fernbedienung)** sind umgesetzt, aber **nicht abgenommen**: Es war kein Fire-TV-Gerät angeschlossen, der Live-Nachweis fehlt (`docs/meilensteine/M9-FireTV-ADB.md`, `M10-WLAN-ADB.md`, `M11-FireTV-Fernbedienung.md`). **M12 (Vega OS)** ist seit 0.3.7 als reine Diagnose einer eingegebenen Adresse in der Oberfläche bedienbar (Entscheidung E1 = a); VDA, VPKG, Geräteprotokolle und Kodi-Aktionen bleiben gesperrt, ein Live-Nachweis fehlt. **Die 0.3.7-MSIs ließ sich nicht installieren:** Ihr Betriebssystem-Gatter verließ sich auf `VersionNT`/`WindowsBuild`, die Windows Installer auf einem Windows 11 als Windows 8.1 meldete (603/9600, auch bei fremden MSIs). 0.3.8 liest den Build deshalb aus der Registry und wurde am 09.12.2026 installiert und über die Oberfläche abgenommen (Fenstertitel, Seitenleiste „ALPHA · 0.3.8“, Vega-Seite samt Live-Region-Feld; `docs/releases/0.3.8.md`). Seit **0.3.9** legt der Installer zusätzlich eine **Desktop-Verknüpfung** an (`docs/releases/0.3.9.md`). Seit **0.4.0** sucht das Programm im **eigenen Subnetz** per SSDP nach Geräten, die den DIAL-Dienst ankündigen, und ordnet sie als „Fire OS vermutet“ oder „möglicherweise Vega OS – nicht bestätigt“ ein; es gibt dabei **keinen Portscan, kein automatisches Verbinden und keine Speicherung** (`docs/meilensteine/M13-Netz-Erkundung.md`). Seit **0.4.1** wird ein Gerät mit dem öffentlich belegten Vega-Modellcode `AFTCR…` (Fire TV Stick 4K, 3. Generation) als „Vega OS vermutet“ statt als Fire OS geführt (`docs/releases/0.4.1.md`). Seit **0.4.2** trägt die Anwendung das gelieferte Gecko-Logo als Fenster-, Taskleisten- und Installer-Symbol, heißt in der Oberfläche durchgängig **Kodimans Kodi Tool**, und die Seite „Über“ bietet vier Knöpfe zu **Ko-fi**, **Webseite**, **GitHub** und **Telegram** – geöffnet wird nur nach ausdrücklichem Klick im Standardbrowser (`docs/releases/0.4.2.md`). Seit **0.4.3** stehen dieselben vier Links zusätzlich direkt auf der Startseite, damit sie ohne Umweg über „Über das Programm“ sichtbar sind (`docs/releases/0.4.3.md`). Seit **0.4.4** zeigt die Seitenleiste über **KODIMANS** zusätzlich das Gecko-Markenzeichen im Fensterinhalt (`docs/releases/0.4.4.md`). Es gibt einen **unsignierten MSI-Installer** (Erstellungsweg im Abschnitt Installation), aber **keine Codesignatur und kein automatisches Update** (Entscheidung siehe unten). Für produktive Kodi-Daten gilt weiterhin: keine Änderung ohne ausdrückliche Bestätigung. Informationen zu Build und Projektstand stehen in [START.md](START.md) und [FORTSETZUNG.md](FORTSETZUNG.md).

## Was das Tool können soll

Das Zielbild umfasst sieben Funktionsbereiche. Diese Übersicht beschreibt den **geplanten** Umfang, nicht den Ist-Stand – was bereits läuft und was fehlt, steht in [ROADMAP.md](ROADMAP.md) und [FORTSETZUNG.md](FORTSETZUNG.md).

| Bereich | Zielbild |
|---|---|
| Grundgerüst | Windows-Oberfläche mit Einstellungen, hellem und dunklem Design, Fehlerpfad und Diagnosejournal |
| Lokaler Explorer | Kodi-Ordner auswählen und prüfen, Dateien und Ordner durchsuchen, nur gefahrlose Leseoperationen |
| Netzwerk | Kodi-Geräte im lokalen Netz finden (mDNS), verbinden (JSON-RPC über HTTP und WebSocket), Zugangsdaten sicher im Benutzerprofil ablegen (DPAPI), Live-Benachrichtigungen empfangen |
| Diagnose | Kodi-Protokolle einlesen und nach Regeln auswerten, Fehlerbilder verständlich zusammenfassen |
| Add-ons | Installierte Add-ons inventarisieren, Abhängigkeiten und Mehrfachinstallationen erkennen |
| Backup und Wiederherstellung | Konfiguration sichern und zurückspielen, mit Prüfung und Vorschau vor dem Schreiben |
| Live-Steuerung | Wiedergabe und grundlegende Aktionen aus der Oberfläche steuern |
| Fire TV / ADB | Fire-TV-Geräte mit Fire OS über eine vorhandene `adb.exe` prüfen, Kodi-APK installieren, Kodi-Benutzerdaten sichern und zurückspielen; Geräte mit Vega OS werden abgelehnt |

Vega OS wird nicht unterstützt: Es gibt kein VDA, keine VPKG-Installation, keine Geräteprotokolle und kein Kodi für Vega OS. Seit 0.3.7 gibt es die Seite **„Vega OS (Diagnose)“**: eine eingegebene Adresse wird genau einmal geprüft und Fire OS nur mit ADB-Beleg von „möglicherweise Vega OS – nicht bestätigt“ getrennt; alle weiteren Fähigkeiten sind mit genanntem Grund gesperrt, siehe [docs/meilensteine/M12-Vega-OS-Vorstudie.md](docs/meilensteine/M12-Vega-OS-Vorstudie.md).

Grundsatz: keine Änderung an produktiven Kodi-Daten ohne ausdrückliche Bestätigung. Verbindliche Grenzen und Schutzmaßnahmen stehen in [SECURITY.md](SECURITY.md).

## Systemvoraussetzungen

- **Betriebssystem:** Windows 10 ab Version 1607 (Build 14393) oder Windows 11, jeweils x64 (belegt: Windows 11 Build 10.0.26300). Der Installer prüft das und bricht auf älteren Systemen mit einer Meldung ab. Linux und macOS werden **nicht** unterstützt und nicht als unterstützt dargestellt. Im Repository entsteht seit 10.12.2026 zusätzlich eine **macOS-Vorschau** (`src/Kodimans.App.Cross`, Avalonia, Phase 1: Vega-Diagnose und Fähigkeitsliste); sie ist **nicht** Teil des Release-Pakets, und ein macOS-Lauf ist nicht belegt (`docs/meilensteine/M14-macOS-Oberflaeche.md`).
- **Laufzeit:** **keine separate Installation nötig.** MSI und portables ZIP enthalten die .NET-Desktop-Laufzeit 10 (WPF, `net10.0-windows`, self-contained `win-x64`); der Build bricht ab, wenn der Publish nicht self-contained ist. Eigene Builds brauchen das .NET SDK 10.0.404 oder neuer, für den Installer zusätzlich das WiX Toolset (`dotnet tool install --global wix`).
- **ADB (nur Fire TV):** optional. Ohne `adb.exe` bleiben alle Fire-TV-Aktionen gesperrt; gesucht wird in `platform-tools` neben dem Programm, im Android-SDK und im `PATH`. Die Standard-MSI enthält aus Lizenzgründen kein Google-Platform-Tools-Paket; ein eigener Build kann einen lokalen Platform-Tools-Ordner mit `scripts/build-installer.ps1 -AdbDirectory <Ordner>` einbetten, dann ist ADB mitinstalliert. Heruntergeladen wird dabei nichts.
- **Rechte:** keine Administratorrechte nötig; Zugangsdaten werden mit DPAPI im Benutzerprofil geschützt.
- **Kodi:** keine Installation erforderlich, Kodi-Daten werden rein lesend gelesen. Live-Funktionen wurden gegen portable Kodi 21.3 (JSON-RPC 13.5.0) und Kodi 20.5 belegt.
- **Netzwerk:** nur im lokalen Netz; mDNS (UDP 5353) und JSON-RPC (HTTP/WebSocket) müssen erreichbar sein.

## Installation, Ablageorte und Deinstallation

Zwei Wege stehen bereit. **Fertige Pakete:** die [Release-Seite](https://github.com/Kodiman1402/kodimans-kodi-tool/releases) enthält `Kodimans.Kodi.Tool-<Version>-x64.msi` (empfohlen) und `Kodimans.Kodi.Tool-<Version>-x64-portable.zip` samt `SHA256SUMS.txt`. Beide enthalten die .NET-Laufzeit; zusätzliche Downloads sind nicht nötig. **MSI-Installer (empfohlen):** self-contained (bringt die .NET-Laufzeit mit), installiert nach `C:\Program Files\Kodimans Kodi Tool` mit Verknüpfung im **gemeinsamen Startmenü** und auf dem **gemeinsamen Desktop** (alle Benutzer) und benötigt Administratorrechte. Selbst bauen mit `scripts/build-installer.ps1` (WiX Toolset erforderlich); Ergebnis `artifacts/installer/Kodimans.Kodi.Tool-<Version>-x64.msi` plus portables ZIP. Installieren über `pwsh -File scripts/install.ps1` (löst den absoluten Pfad auf und startet mit Admin-Abfrage) oder per Doppelklick auf die MSI; eine bereits installierte ältere Version wird dabei automatisch entfernt (`MajorUpgrade`, gleicher `UpgradeCode`). **Portabler Ordner:** Ergebnis von `dotnet publish` bzw. das ZIP, Start über `Kodimans.App.exe` ohne Installation. **Deinstallation:** beim Installer über *Einstellungen → Apps → Installierte Apps* (oder `msiexec /x "<Datei>.msi"`), beim portablen Ordner durch Löschen des Programmordners. Programmordner, Registry-Eintrag sowie Startmenü- und Desktop-Verknüpfung werden restlos entfernt; der Datenordner `%LOCALAPPDATA%\Kodimans Kodi Tool` bleibt mit Einstellungen und Protokollen erhalten.

- **Programmdaten** liegen unter `%LOCALAPPDATA%\Kodimans Kodi Tool` (siehe `AppPaths`): `logs` (Diagnosejournal, UTC, inhaltsarm) und `devices.json` (Geräteprofile **ohne** Geheimnisse). Zugangsdaten liegen ausschließlich als DPAPI-Chiffrat im Benutzerprofil.
- **Kein Dienst, kein Autostart.** Der Installer legt nur einen Deinstallationseintrag an; der portable Ordner hinterlässt keine Registry-Einträge. Das Löschen des Datenordners entfernt alle gespeicherten Profile und Zugangsdaten.
- **Kodi-Daten** werden nicht verändert; ausgenommen ist die ausdrücklich bestätigte Wiederherstellung aus einem Backup (M6), die jede Datei vor dem Schreiben prüft.

## Auslieferung: Signatur, Installer und Update (Entscheidung)

Entscheidung (seit Version 0.1.0 unverändert, gilt auch für 0.3.8): **MSI-Installer vorhanden, aber keine Codesignatur und kein automatisches Update.** Der Installer wird reproduzierbar aus dem Publish-Ordner gebaut (`scripts/build-installer.ps1`, self-contained `win-x64`); alternativ bleibt die Verteilung als ZIP des Publish-Ordners möglich. Begründung und Rollback-Weg stehen in [docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md](docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md), Abschnitt 4. Kurzfassung: Das Werkzeug ist für einzelne Arbeitsplätze gedacht (kein Store); ein Auto-Update birgt ohne Signatur ein Vertrauens- und Rollback-Risiko, und ein Zertifikat müsste beschafft und gepflegt werden. Der **Rollback** ist das Zurückkopieren der vorherigen Programm-ZIP bzw. das Neuinstallieren der vorherigen MSI; der Datenordner bleibt kompatibel (Geräteformat unverändert), notfalls durch Umbenennen des Datenordners als leerer Neustart.

## Barrierefreiheit: technisch belegt, Screenreader nicht erforderlich (Entscheidung 09.12.2026)

Gleitchreibung mit Live-Region: Das UIA-Ereignis `LiveRegionChanged` und der Text als Automationsname sind real belegt (siehe `Kodimans.LiveRegion.Tests` und `docs/meilensteine/M8-ABNAHME.md`, M8-6). Ein **Hörtest mit einer realen Sprachausgabe wurde nicht durchgeführt**; **seit 09.12.2026 ist er auch nicht mehr gefordert**: `Kodiman_Himself` hat entschieden, dass dieses Werkzeug keinen Screenreader braucht (`OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3, Nachtrag). Das ist eine **aufgehobene Anforderung**, kein bestandener Test — der technische Nachweis und die Barrierefreiheits-Merkmale bleiben unverändert im Programm.

## Bewusste Design-Grenzen

- **Eine Netzwerksitzung je Fenster:** Parallele Sitzungen zu mehreren Geräten in einem Fenster sind bewusst nicht vorgesehen; ein zweites Gerät wird über ein zweites Fenster bedient (Entscheidung in `docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 2).
- **Nur Windows 11 x64:** Linux/macOS sind ausgeschlossen und werden nicht als unterstützt dargestellt (Abschnitt 1 oben und `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 1). Ausnahme ist die unveröffentlichte macOS-Vorschau im Quellbaum (`src/Kodimans.App.Cross`, Phasen 1–3: Vega-Diagnose und ADB-Werkzeugsuche mit Geräteliste und Eigenschaften, unter Windows live belegt, macOS-Lauf offen; `M14`).
- **Keine Screenreader-Prüfung nötig (Entscheidung 09.12.2026):** Ein Screenreader ist für dieses Werkzeug nicht vorgesehen; der akustische Hörtest entfällt als Anforderung. Der technische Live-Region-Nachweis bleibt erbracht, Tastaturbedienung und benannte Knöpfe bleiben im Programm (Abschnitt 3 oben und `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3).
- **Backup-Archive sind unverschlüsselt (Entscheidung 09.12.2026):** Die Sicherung schreibt ein unverschlüsseltes ZIP der Kodi-Benutzerdaten in den gewählten Zielordner; wer dort lesen kann, liest die Daten im Klartext. Wer auf fremden Datenträgern, in Cloud-Ordnern oder auf Wechselmedien sichert, muss den Zielort selbst schützen. Zugangsdaten der Geräteprofile sind davon unabhängig weiterhin DPAPI-verschlüsselt (`OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 5).


## Branches: `master` ist der Auslieferungsstand, `alpha` die Werkbank

- **`master`** enthält genau den Stand, der veröffentlicht ist (derzeit **0.3.8**, Pre-Release
  `v0.3.8`). Auslieferungspakete und Tags (`v0.3.8`) hängen an diesem Stand; auf `master` landet nur,
  was geprüft und abgenommen ist.
- **`alpha`** ist der Arbeitsbranch für die nächste Version. Hier laufen die Änderungen mehrerer
  Arbeitspakete zusammen, bevor sie nach `master` übernommen werden. Angelegt am 09.12.2026 aus
  `master` (`adb44a1`), damals inhaltsgleich.
- **Ablauf je Release:** Arbeit auf `alpha` — für größere Pakete eigene Themen-Branches, die per
  Pull-Request nach `alpha` gehen —, Prüflauf `scripts/test.ps1`, dann `alpha` nach `master`
  übernehmen (Merge oder Fast-Forward), Version in `Directory.Build.props` erhöhen, Pakete bauen, Tag
  `v0.x.y` setzen und Release veröffentlichen.
- **Prüflauf:** `.github/workflows/dotnet-desktop.yml` baut `master` **und** `alpha` bei jedem Push und
  bei Pull-Requests gegen beide Branches. `.github/workflows/release.yml` hängt allein an Tags `v*`;
  der Auslieferungsweg ist damit unabhängig vom Branch-Modell.
- **Einordnung:** Ein dauerhafter Integrationsbranch neben dem Auslieferungsstand ist die übliche
  Variante von Git Flow (dort heißt er `develop`); werkzeugarm ist auch „nur Themen-Branches, direkt
  auf `master`“. Beides ist vertretbar. Solange das Programm selbst als Alpha läuft, heißt der Zweig
  hier `alpha`; wird das Projekt stabil, ist `develop` der passendere Name — das wäre eine Umbenennung,
  keine Historienänderung.
- **Verbindlich:** Der vollständige Ablauf mit den Befehlen (Arbeit auf `alpha`, Prüflauf, Merge nach
  `master`, Version/Paket/Tag/Release, Rückfluss `master` → `alpha`) steht in
  [CONTRIBUTING.md](CONTRIBUTING.md).

