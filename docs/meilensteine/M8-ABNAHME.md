# M8 Release – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M8-Release.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; M8 gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`) **und** die Vorbedingung M8-1 erfüllt ist.

Stand: 07.12.2026 (M8 begonnen). **Abnahmestatus: in Bearbeitung – M8 ist derzeit nicht abnehmbar.** Grund ist M8-1: Abgenommen sind nur M5 (07.12.2026) und M7 (Sign-off 07.12.2026); M1–M4 und M6 sind nachgewiesen bzw. in `M4-ABNAHME.md`/`M6-ABNAHME.md` vorbereitet, aber **noch nicht förmlich abgenommen**. Zusätzlich sind die unten ausgewiesenen offenen Punkte (u. a. leeres `Kodimans.SecurityTests`-Projekt, kein „keine Verbindung ohne Benutzeraktion“-Test, Auslieferungsentscheidung) zu schließen.

## Messstand (07.12.2026, im Arbeitsbaum erhoben)

- Release-Build der Projektmappe (`dotnet build KodimansAllInOne.sln -c Release -m:1`): **0 Warnungen, 0 Fehler** (`EXIT=0`).
- `dotnet test KodimansAllInOne.slnx -c Release`: **273 Unit-Tests** (`Kodimans.UnitTests`) und **1 UI-Starttest** (`Kodimans.UITests`), 0 Fehler (`EXIT=0`). `Kodimans.SecurityTests` und `Kodimans.IntegrationTests` melden keine Tests (keine Testquelldateien).
- `scripts/test.ps1`: **286 `PASS` / 0 `FAIL` / 5 `SKIP`** (Reparse-Links mangels Recht), `EXIT=0`.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes`: ohne Befund (`EXIT=0`).
- Platzhalter-Prüfung `scripts/checks/check-placeholders.ps1`: **OK – 0 Treffer in 72 Dateien** unter `src/` (`EXIT=0`).
- Live-Harnesse (alle 07.12.2026 dokumentiert): `--live-control`, `--live-ui`, `--live-auth`, `--live-reconnect`, `--live-backup`.

## Kriterien und Nachweise

| Kriterium | Nachweis | Status | Datum |
| --- | --- | --- | --- |
| **M8-1 Vorbedingung** – M1–M7 abgenommen, in `TEST-REPORT.md` mit Datum/Umfang/Grenzen dokumentiert | Abgenommen: **M5** (07.12.2026), **M7** (Sign-off 07.12.2026, `M7-ABNAHME.md`). Offen: **M1–M4** (`M4-ABNAHME.md` vorbereitet, Nutzerabnahme offen; M1–M3 ohne eigene Kriteriendatei) und **M6** (`M6-ABNAHME.md` vorbereitet, Nutzerabnahme offen) | **nicht erfüllt (blockiert)** | 07.12.2026 |
| **M8-2 Build und Qualität** – Release-Build 0/0, `dotnet format` ohne Befund, keine `TODO`/`NotImplementedException`/Platzhalter, Skript prüft Platzhalterfreiheit, keine als verfügbar dargestellte Funktion ohne Umsetzung | Build 0 Warnungen/0 Fehler; Format `EXIT=0`; `scripts/checks/check-placeholders.ps1` OK (72 Dateien, 0 Treffer); in `src/` keine `TODO`/`NotImplementedException` (nur legitime `NotSupportedException`-Ausnahmefilter). Der Zusatz „keine unumgesetzte Funktion als verfügbar“ ist eine Dokumentationsaussage (ROADMAP/FORTSETZUNG weisen Fehlendes aus) und nicht durch einen Einzeltest abgesichert | **teilweise** (technische Prüfungen grün) | 07.12.2026 |
| **M8-3 Tests** – `dotnet test` und `scripts/test.ps1` grün, Sicherheitstests und Sicherheitskriterien M4–M7 enthalten, jeder Live-Harness einmal gelaufen und dokumentiert | `dotnet test` 273+1 bestanden, 0 Fehler; `scripts/test.ps1` 286 `PASS`/0 `FAIL`/5 `SKIP`; Live-Harnesse 07.12.2026 dokumentiert. **Lücke:** `tests/Kodimans.SecurityTests` enthält **keine Testquelldateien** (nur `.csproj`); Sicherheitsprüfungen liegen verteilt in Modultests (Zip-Slip in `Kodimans.Backup.Tests`, DTD-Verbot in XML-Parsern), nicht gebündelt | **teilweise** | 07.12.2026 |
| **M8-4 Sicherheit** – `SECURITY.md` ohne offene Hochrisiko-Punkte ohne Entscheidung; belegt: keine Geheimnisse in Protokoll/Code/Archiv, Zip-Slip, DTD-/Entity-Verbot, keine Telemetrie, Rechteprüfung vor Schreibaktion | `SECURITY.md` am 07.12.2026 aktualisiert (Restore jetzt implementiert, Grenzen benannt); DPAPI für Zugangsdaten (`DpapiCredentialStore`); Zip-Slip-Abwehr getestet (`Kodimans.Backup.Tests`); DTD-/Entity-Verbot in den XML-Parsern; keine Telemetrie/Uploads. **Lücke:** kein gebündelter Geheimnis-Scan und keine dedizierten Sicherheitstests im `SecurityTests`-Projekt | **teilweise** | 07.12.2026 |
| **M8-5 Datenschutz und Protokollierung** – Journal lokal/inhaltsarm; Stichprobe nur Codes/Zeit/Schweregrad; keine Verbindung ohne ausdrückliche Anforderung; Test „keine ausgehende Verbindung ohne Benutzeraktion“ | Journal `RollingFileDiagnosticJournal` lokal/inhaltsarm (nur Code/UTC/Schweregrad); alle Netzwerkzugriffe nur auf ausdrückliche Anforderung (mDNS-Suche, Ping, Sitzung). **Offen:** ein dedizierter Test „ohne Benutzeraktion entsteht keine ausgehende Verbindung“ fehlt | **teilweise (Test offen)** | 07.12.2026 |
| **M8-6 Barrierefreiheit** – Live-Region-Ereignisse belegt; Tastaturbedienbarkeit geprüft; Screenreader-Test durchgeführt oder ausdrücklich als offene Einschränkung benannt; Grenze „PowerShell-UIA erhält keine Ereignisse“ dokumentiert | `Kodimans.LiveRegion.Tests` und `--live-ui` belegen `LiveRegionChanged` real; Tastatur (Tab-Reihenfolge, übersprungene deaktivierte Knöpfe, 150 % DPI) dokumentiert. **Screenreader-Test nicht durchgeführt – ausdrücklich als offene Einschränkung benannt.** Grenze PowerShell-UIA-Clients dokumentiert | **teilweise (Screenreader offen, benannt)** | 07.12.2026 |
| **M8-7 Plattform** – Nachweis für Windows 11 x64; andere Plattformen benannt/ausgeschlossen; nicht geprüfte Plattform nicht als unterstützt dargestellt | Umgebung: `docs/ENV-REPORT.md` – Windows (Build 10.0.26300, Windows 11), .NET SDK 10.0.404; alle Live-Läufe unter Windows. Linux/macOS bewusst nicht als unterstützt dargestellt; Plattform-Entscheidung in `OFFENE-ENTSCHEIDUNGEN.md`. Architektur x64 wird vorausgesetzt, nicht separat protokolliert | **teilweise (Windows belegt)** | 07.12.2026 |
| **M8-8 Auslieferung** – Version, `CHANGELOG.md`, README mit Systemvoraussetzungen und Grenzen, Ablageorte (`AppPaths`), Deinstallationshinweis; Entscheidung zu Signatur/Installer/Update begründet; Rollback beschrieben | Vorhanden: `Version` 0.1.0 (`Directory.Build.props`), `CHANGELOG.md`, `README.md` (Zielbild/Grenzen), Ablageorte über `AppPaths` (`%LOCALAPPDATA%\Kodimans Kodi Tool`, hier dokumentiert). **Offen:** README-Abschnitt „Systemvoraussetzungen/Deinstallation“ fehlt; **Signatur-/Installer-/Update-Entscheidung und Rollback-Weg sind nicht dokumentiert** | **offen** | 07.12.2026 |
| **M8-9 Abnahme** – Release-Checkliste mit Häkchen, Nachweisverweis und Datum; Nutzer bestätigt ausdrücklich | Dieses Dokument führt M8-1 … M8-8 mit Nachweis, Status und Datum. **Nutzerbestätigung offen; ohnehin erst nach M8-1 möglich** | **offen** | 07.12.2026 |

## Offene Punkte bis zur Abnahmefähigkeit (in dieser Reihenfolge zu schließen)

1. **M8-1:** M1–M4 und M6 förmlich abnehmen (Checklisten `M4-ABNAHME.md`/`M6-ABNAHME.md` bestätigen); für M1–M3 dieselbe Nachweisschärfe herstellen und dokumentieren.
2. **M8-3/M8-4:** `tests/Kodimans.SecurityTests` mit echten Tests füllen (Geheimnis-Scan, Pfadgrenzen/Zip-Slip, DTD-/Entity-Verbot, Rechteprüfung vor Schreibaktion).
3. **M8-5:** Test ergänzen, der belegt, dass ohne Benutzeraktion keine ausgehende Verbindung entsteht.
4. **M8-6:** Screenreader-Test durchführen oder endgültig als Release-Einschränkung akzeptieren und im README ausweisen.
5. **M8-8:** README um Systemvoraussetzungen und Deinstallationshinweis ergänzen; Entscheidung zu Signatur/Installer/Update begründen und Rollback-Weg beschreiben.
6. **M8-9:** Sign-off durch `Kodiman_Himself`, sobald alle Kriterien belegt sind.

## Was M8 nicht umfasst

Automatische Updates, Store-Verteilung, Lizenzierung und Preisgestaltung, Marketingtexte sowie jede Zusage über nicht geprüfte Plattformen oder Kodi-Versionen (siehe `M8-Release.md`).

## Sign-off

- [ ] Nutzer `Kodiman_Himself` bestätigt M8-1 bis M8-9 anhand der obigen Nachweise.
- [ ] Datum / Anmerkungen: __________________________ (erst nach Erfüllung von M8-1 und der offenen Punkte möglich)
