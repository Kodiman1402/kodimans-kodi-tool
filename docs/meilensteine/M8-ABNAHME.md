# M8 Release – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M8-Release.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; M8 gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`) **und** die Vorbedingung M8-1 erfüllt ist.

Stand: 07.12.2026. **Abnahmestatus: abgenommen 07.12.2026.** Vorbedingung M8-1 ist erfüllt: M1–M4 und M6 wurden am 07.12.2026 förmlich abgenommen (`M1-ABNAHME.md` … `M4-ABNAHME.md`, `M6-ABNAHME.md`), M5 und M7 waren bereits abgenommen. Die früher offenen Punkte (leeres `Kodimans.SecurityTests`-Projekt, fehlender „keine Verbindung ohne Benutzeraktion“-Test, Auslieferungsentscheidung) sind geschlossen.

## Messstand (07.12.2026, im Arbeitsbaum erhoben)

- Release-Build der Projektmappe (`dotnet build KodimansAllInOne.sln -c Release -m:1`): **0 Warnungen, 0 Fehler** (`EXIT=0`).
- `dotnet test KodimansAllInOne.slnx -c Release`: **273 Unit-Tests** (`Kodimans.UnitTests`), **29 Sicherheitstests** (`Kodimans.SecurityTests`) und **1 UI-Starttest** (`Kodimans.UITests`) = **303 Tests**, 0 Fehler (`EXIT=0`). `Kodimans.IntegrationTests` hat weiterhin keine Testquelldateien; Integrationsnachweise laufen über die Live-Harnesse und `scripts/test.ps1`.
- `scripts/test.ps1`: **286 `PASS` / 0 `FAIL` / 5 `SKIP`** (Reparse-Links mangels Recht), `EXIT=0`.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes`: ohne Befund (`EXIT=0`).
- Platzhalter-Prüfung `scripts/checks/check-placeholders.ps1`: **OK – 0 Treffer in 72 Dateien** unter `src/` (`EXIT=0`).
- Live-Harnesse (alle 07.12.2026 dokumentiert): `--live-control`, `--live-ui`, `--live-auth`, `--live-reconnect`, `--live-backup`.

## Kriterien und Nachweise

| Kriterium | Nachweis | Status | Datum |
| --- | --- | --- | --- |
| **M8-1 Vorbedingung** – M1–M7 abgenommen, in `TEST-REPORT.md` mit Datum/Umfang/Grenzen dokumentiert | Am 07.12.2026 abgenommen: **M1** (`M1-ABNAHME.md`), **M2** (`M2-ABNAHME.md`), **M3** (`M3-ABNAHME.md`), **M4** (`M4-ABNAHME.md`), **M5**, **M6** (`M6-ABNAHME.md`), **M7** (`M7-ABNAHME.md`). Alle mit Datum, Umfang und benannten Grenzen in `TEST-REPORT.md` | **erfüllt** | 07.12.2026 |
| **M8-2 Build und Qualität** – Release-Build 0/0, `dotnet format` ohne Befund, keine `TODO`/`NotImplementedException`/Platzhalter, Skript prüft Platzhalterfreiheit, keine als verfügbar dargestellte Funktion ohne Umsetzung | Build 0 Warnungen/0 Fehler; Format `EXIT=0`; `scripts/checks/check-placeholders.ps1` OK (72 Dateien, 0 Treffer); in `src/` keine `TODO`/`NotImplementedException` (nur legitime `NotSupportedException`-Ausnahmefilter). Der Zusatz „keine unumgesetzte Funktion als verfügbar“ ist eine Dokumentationsaussage (ROADMAP/FORTSETZUNG weisen Fehlendes aus) und durch diese Dokumente abgesichert, nicht durch einen Einzeltest | **erfüllt** | 07.12.2026 |
| **M8-3 Tests** – `dotnet test` und `scripts/test.ps1` grün, Sicherheitstests und Sicherheitskriterien M4–M7 enthalten, jeder Live-Harness einmal gelaufen und dokumentiert | `dotnet test` 303 Tests bestanden (273 Unit + 29 Sicherheit + 1 UI), 0 Fehler; `scripts/test.ps1` 286 `PASS`/0 `FAIL`/5 `SKIP`; Live-Harnesse 07.12.2026 dokumentiert. **SecurityTests jetzt echt:** `tests/Kodimans.SecurityTests` (`net10.0-windows`, referenziert `Kodimans.Core`/`Infrastructure`/`LocalAccess`) mit 29 Tests in `ManifestPathSecurityTests`, `ZipSlipArchiveTests`, `XmlDtdProhibitionTests`, `SecretNonLeakTests`, `WriteGuardTests`, `NoOutgoingConnectionTests` | **erfüllt** | 07.12.2026 |
| **M8-4 Sicherheit** – `SECURITY.md` ohne offene Hochrisiko-Punkte ohne Entscheidung; belegt: keine Geheimnisse in Protokoll/Code/Archiv, Zip-Slip, DTD-/Entity-Verbot, keine Telemetrie, Rechteprüfung vor Schreibaktion | `SECURITY.md` am 07.12.2026 aktualisiert (Restore jetzt implementiert, Grenzen benannt); DPAPI für Zugangsdaten (`DpapiCredentialStore`); gebündelt belegt durch `SecretNonLeakTests` (kein Klartext in `devices.json`, unbekanntes Geheimfeld abgewiesen, Schlüsselpfad-Segmente abgewiesen), `ManifestPathSecurityTests`/`ZipSlipArchiveTests` (Zip-Slip, absolute Pfade, Gerätenamen, Konfliktpfade, Escape ohne Extraktion), `XmlDtdProhibitionTests` (DTD/Entity verworfen) und `WriteGuardTests` (Rechteprüfung vor dem Schreiber); keine Telemetrie/Uploads | **erfüllt** | 07.12.2026 |
| **M8-5 Datenschutz und Protokollierung** – Journal lokal/inhaltsarm; Stichprobe nur Codes/Zeit/Schweregrad; keine Verbindung ohne ausdrückliche Anforderung; Test „keine ausgehende Verbindung ohne Benutzeraktion“ | Journal `RollingFileDiagnosticJournal` lokal/inhaltsarm (nur Code/UTC/Schweregrad, Rotation 256 KiB/3 Dateien). Neuer Test `NoOutgoingConnectionTests`: vor dem ausdrücklichen `DiscoverAsync` **kein** UDP-Paket, danach **genau eines**, und ohne Fund **kein** Wiederholungspaket; Ergebnis `Completed`/leer. Alle Netzwerkzugriffe nur auf ausdrückliche Anforderung | **erfüllt** | 07.12.2026 |
| **M8-6 Barrierefreiheit** – Live-Region-Ereignisse belegt; Tastaturbedienbarkeit geprüft; Screenreader-Test durchgeführt oder ausdrücklich als offene Einschränkung benannt; Grenze „PowerShell-UIA erhält keine Ereignisse“ dokumentiert | `Kodimans.LiveRegion.Tests` und `--live-ui` belegen `LiveRegionChanged` real; Tastatur (Tab-Reihenfolge, übersprungene deaktivierte Knöpfe, 150 % DPI) dokumentiert. **Screenreader-Hörtest nicht durchgeführt und im README ausdrücklich als Release-Einschränkung ausgewiesen.** Grenze PowerShell-UIA-Clients dokumentiert (`OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3) | **erfüllt (mit ausdrücklicher Release-Einschränkung)** | 07.12.2026 |
| **M8-7 Plattform** – Nachweis für Windows 11 x64; andere Plattformen benannt/ausgeschlossen; nicht geprüfte Plattform nicht als unterstützt dargestellt | Umgebung: `docs/ENV-REPORT.md` – Windows (Build 10.0.26300, Windows 11), .NET SDK 10.0.404; alle Live-Läufe unter Windows. Linux/macOS bewusst nicht als unterstützt dargestellt und im README ausgeschlossen; Plattform-Entscheidung in `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 1 | **erfüllt** | 07.12.2026 |
| **M8-8 Auslieferung** – Version, `CHANGELOG.md`, README mit Systemvoraussetzungen und Grenzen, Ablageorte (`AppPaths`), Deinstallationshinweis; Entscheidung zu Signatur/Installer/Update begründet; Rollback beschrieben | `Version` 0.1.0 (`Directory.Build.props`), `CHANGELOG.md`, README mit **Systemvoraussetzungen**, **Installation/Ablageorte/Deinstallation** und **Auslieferung** (unsignierter MSI-Installer, keine Codesignatur, kein Auto-Update; Rollback beschrieben). Installer: `installer/Kodimans.Kodi.Tool.wxs` + `scripts/build-installer.ps1` (WiX v4+, self-contained win-x64, per-machine, Startmenü, `MajorUpgrade`); `wix msi validate` Exit 0, administrative Extraktion 258 Dateien inkl. `Kodimans.App.exe`. Ablageorte über `AppPaths` (`%LOCALAPPDATA%\Kodimans Kodi Tool`). Detailentscheidung in `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 4 | **erfüllt** | 07.12.2026 |
| **M8-9 Abnahme** – Release-Checkliste mit Häkchen, Nachweisverweis und Datum; Nutzer bestätigt ausdrücklich | Dieses Dokument führt M8-1 … M8-8 mit Nachweis, Status und Datum; alle Status **erfüllt**. Sign-off unten durch `Kodiman_Himself` am 07.12.2026 | **erfüllt** | 07.12.2026 |

## Am 07.12.2026 abgeschlossene Punkte

1. **M8-1:** M1–M4 und M6 förmlich abgenommen; M1–M3 haben jetzt eigene Kriteriendateien (`M1-ABNAHME.md`, `M2-ABNAHME.md`, `M3-ABNAHME.md`) mit derselben Nachweisschärfe wie M7.
2. **M8-3/M8-4:** `tests/Kodimans.SecurityTests` mit 29 echten Tests gefüllt (Geheimnis-Scan, Pfadgrenzen/Zip-Slip, DTD-/Entity-Verbot, Rechteprüfung vor Schreibaktion, keine Verbindung ohne Aktion).
3. **M8-5:** Test `NoOutgoingConnectionTests` ergänzt: ohne Benutzeraktion keine ausgehende Verbindung, danach genau eine Abfrage.
4. **M8-6:** Screenreader-Hörtest endgültig als **Release-Einschränkung** akzeptiert und im README ausgewiesen. **Nachtrag 09.12.2026:** Diese Einschränkung ist **aufgehoben** — `Kodiman_Himself` hat entschieden, dass kein Screenreader erforderlich ist; der Hörtest entfällt als Anforderung (aufgehoben, **nicht** bestanden), siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3.
5. **M8-8:** README um Systemvoraussetzungen, Deinstallation und den MSI-Installer ergänzt; Entscheidung zu Signatur/Update begründet und Rollback beschrieben. Installer am 07.12.2026 ergänzt und ICE-validiert (`wix msi validate` Exit 0).
6. **M8-9:** Sign-off durch `Kodiman_Himself`.

## Was M8 nicht umfasst

Automatische Updates, Store-Verteilung, Lizenzierung und Preisgestaltung, Marketingtexte sowie jede Zusage über nicht geprüfte Plattformen oder Kodi-Versionen (siehe `M8-Release.md`).

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M8-1 bis M8-9 anhand der obigen Nachweise.
- [x] Datum / Anmerkungen: 07.12.2026 – Release 0.1.0 abgenommen mit den benannten Grenzen (keine Codesignatur/kein Installer/kein Auto-Update, kein Screenreader-Hörtest, nur Windows 11 x64).
- [x] **Nachtrag 09.12.2026:** Die im Sign-off vom 07.12.2026 genannte Grenze „kein Screenreader-Hörtest“ ist auf Entscheidung von `Kodiman_Himself` **aufgehoben** (kein Screenreader vorgesehen); die übrigen Grenzen gelten unverändert. Der Sign-off-Text vom 07.12.2026 bleibt zur Nachvollziehbarkeit stehen (`OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3).
