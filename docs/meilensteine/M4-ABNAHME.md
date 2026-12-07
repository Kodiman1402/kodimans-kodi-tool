# M4 Diagnose – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M4-Diagnose.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; der Meilenstein gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`).

Stand: 07.12.2026. Alle Nachweise sind in `docs/reports/TEST-REPORT.md` dokumentiert und wurden am 07.12.2026 erneut ausgeführt (Build, `dotnet test`, `scripts/test.ps1`, `dotnet format`). **Abnahme: abgenommen 07.12.2026** (M4-1 … M4-8 bestätigt; benannte Grenzen unverändert).

## Messstand

- Release-Build der Projektmappe: 0 Warnungen, 0 Fehler.
- `dotnet test`: 273 Unit-Tests und 1 UI-Starttest, 0 Fehler.
- `scripts/test.ps1`: **254 `PASS` / 0 `FAIL`** (davon `Kodimans.Health.Tests` 21 `PASS`).
- `dotnet format --verify-no-changes`: ohne Befund.

## Kriterien und Nachweise

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M4-1 Logquelle** – nur die ausdrücklich gewählte `kodi.log`, nie schreibend | Test „Diagnose liest die Logdatei nur und lässt sie bytegenau unverändert“ (SHA-256 + Schreibzeitpunkt); Live-Durchklick: SHA-256 `1F81DF33…F8BB76A` vor=nach | ja | ☑ |
| **M4-2 Grenzen** – 64 MiB / 500 000 Zeilen / 8 192 Zeichen, harte Obergrenzen, Teilbefund statt Ausnahme | Tests „Überlange Zeilen und ein Zeilenlimit ergeben einen Teilbefund“ und „…ungültige Grenzen werden abgelehnt“ | ja | ☑ |
| **M4-3 Unvertrauenswürdige Eingabe** – UTF-8, Binärinhalt, abgeschnittene Zeile, lange Zeilen, gleichzeitiger Schreiber, Dauerlast, Rotation | Tests „Ungültiges UTF-8 …“, „…mitten im Schreiben …“, „Ein gleichzeitig offener Schreiber …“, „Ein Umbenennen während eines offenen Lesehandles gelingt (Rotation)“, „Dauerlast: gleichzeitiges Anhängen … bleibt konsistent“ | ja | ☑ |
| **M4-4 Regelausgabe** – nur Code/Schweregrad/Anzahl/feste Beschreibung, keine Logzeilen/Pfade/Geheimnisse | Test „Diagnoseergebnis führt keine Zeichenketten und damit keine Logtexte“ (Reflexion, `SEKRET_MARKER`); App-Test „…feste Befunde ohne Pfade oder Logzeilen“ | ja | ☑ |
| **M4-5 Oberfläche** – auslösbar, höchstens eine feste Zeile je Code, Live-Region, Sperre, Abbruch | App-Tests „Kodi-Log-Diagnose meldet feste Befunde …“ und „…ist während des Laufs gesperrt und abbrechbar“; Live-Durchklick (Button gesperrt→aktiv, Status über `ScanStatus`/`LiveRegionTextBlock`); `Kodimans.LiveRegion.Tests` (UIA-Ereignis + Text als Automationsname) | ja | ☑ |
| **M4-6 Journal** – feste Codes (Start/Completed/Partial/Failed), keine Pfade/Zahlen/Freitexte | App-Tests zu Start→Completed, Teilbefund→`Partial`, fehlende Datei→`Failed`, Sperre/Abbruch nur `Started`, Dienstfehler ohne Geheimnisse | ja | ☑ |
| **M4-7 Tests** – Treffer/Nichttreffer je Regel, Grenzfälle, Abbruch, fehlende Datei | `scripts/test.ps1` **254 `PASS` / 0 `FAIL`**; Health-Programm allein 21 `PASS` | ja | ☑ |
| **M4-8 Live-Nachweis** – Lauf gegen portable Testinstallation und (autorisiert) echte `kodi.log`, Doku im TEST-REPORT | Testinstallation `test-environment/Kodi` (Kodi 21.3) und `Kodi-20.5`; Live-Durchklick der WPF-App gegen echte `kodi.log` (66 482 Bytes, 552 Zeilen, 547 Marker, 4 Warnungen, Datei unverändert) | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, aber ehrlich benannt)

- **Live-Abbruch am laufenden Fenster**: nicht reproduzierbar, weil die echte `kodi.log` in < 0,5 s gelesen ist. Abbruch ist doppelt durch Tests belegt (Reader-`Cancelled`, `ShellViewModel` mit blockierendem Dienst). Für einen Live-Beleg wäre eine künstlich große, langsame Datei nötig (Testdaten), nicht Teil der bisherigen Autorisierung.
- **Akustische Live-Region-Ansage**: UIA-`LiveRegionChanged` und Text als Automationsname sind belegt; eine reale Sprachausgabe ist nicht automatisiert prüfbar und PowerShell-UIA-Clients erhalten hier keine Ereignisse (siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3).
- **Plattformen außerhalb Windows**: kein Linux-/macOS-Host vorhanden. Der Core ist per statischer Prüfung plattformneutral (einziger Treffer `Path.DirectorySeparatorChar`).
- **Weitere produktive Kodi-Daten**: nur mit erneuter ausdrücklicher Autorisierung; es existiert genau eine produktive Installation.

## Was M4 nicht umfasst

Automatische Ursachenanalyse, Reparatur, Änderung von Kodi-Einstellungen, Upload/Telemetrie, Auswertung von `kodi.old.log` über die gewählte Datei hinaus, Netzwerkdiagnose (M3/M7).

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M4-1 bis M4-8 anhand der obigen Nachweise (Abnahme am 07.12.2026 autorisiert).
- [x] Datum / Anmerkungen: 07.12.2026 – Abnahme mit den oben benannten Grenzen (keine automatische Ursachenanalyse, keine Reparatur, kein `kodi.old.log` über die gewählte Datei hinaus).
