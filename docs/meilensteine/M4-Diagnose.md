# M4 Diagnose – Abnahmekriterien

Ziel: Aus einer vorhandenen Kodi-Installation einen belastbaren, ausschließlich lesenden Diagnosebefund erzeugen, der in der Oberfläche sichtbar ist und keine Rückschlüsse auf Ursachen behauptet, die nicht belegt sind.

Ausgangslage im Code: `Kodimans.Core.Diagnostics` enthält `DiagnosticEventLog` und `ApplicationErrorClassifier`, `Kodimans.Core.Health` die Regelwerke `LogObservationRules`, `LocalObservationRules` und den Leser `KodiLogDiagnosticsReader`. Seit dem 07.12.2026 ist der Leser über den lokalen Explorer an die Oberfläche angebunden (`ShellViewModel.DiagnoseLogCommand`), die Journal-Codes sind angeschlossen und es liegt ein Live-Nachweis gegen die portable Testinstallation vor.

## Kriterien

**M4-1 Logquelle.** Die Diagnose liest ausschließlich eine ausdrücklich ausgewählte Kodi-Protokolldatei (`kodi.log` im erkannten Benutzerdaten-Pfad). Die Datei wird nur gelesen, nie geschrieben, umbenannt oder gelöscht; ein Test prüft Zeitstempel und SHA-256 vor und nach dem Lauf.

**M4-2 Grenzen.** Lesemenge je Lauf ist begrenzt (Vorgabe 64 MiB; darüber wird der Rest verworfen und der Befund als „teilweise“ gekennzeichnet). Zeilenlänge, Zeilenzahl und Regelanzahl sind begrenzt; ein Überschreiten führt zu einem festen Teilbefund, nicht zu einer Ausnahme nach außen.

**M4-3 Unvertrauenswürdige Eingabe.** Für ungültiges UTF-8, Binärinhalt, abgeschnittene letzte Zeile, sehr lange Zeilen, gemischte Zeilenenden und eine leere Datei gibt es je einen Test mit definiertem Ergebnis. Es entstehen keine Ausnahmen, die die Oberfläche erreichen, und kein unbegrenzter Speicherverbrauch.

**M4-4 Regelausgabe.** Jeder Befund besteht ausschließlich aus festem Code, Schweregrad, Anzahl und einer festen Beschreibung aus der Anwendung. Es werden keine Zeilen aus der Logdatei, keine Pfade, Benutzernamen, Endpunkte oder Servertexte übernommen oder journalisiert; ein Test durchsucht die Ausgabe nach eingeschleusten Markern (`SEKRET_MARKER`, Dateipfad, Benutzername).

**M4-5 Oberfläche.** Die Diagnose ist über die Oberfläche auslösbar, zeigt höchstens eine feste Zeile je Befundcode, meldet den Zustand über die Live-Region (`LiveRegionTextBlock`) und behauptet keine Ursache. Während eines Laufs sind konkurrierende Aktionen gesperrt; die Aktion ist abbrechbar.

**M4-6 Journal.** Der Lauf erscheint im Diagnosejournal ausschließlich als feste Codes (Start, Ende, Teilbefund, Fehlschlag). Kein Dateipfad, keine Anzahl aus der Datei, keine Freitexte.

**M4-7 Tests.** Jede Regel hat mindestens einen Treffer- und einen Nichttreffer-Test; die Grenzfälle aus M4-2/M4-3 sind abgedeckt; Abbruch und fehlende Datei sind getestet. Die neuen Prüfungen laufen in `scripts/test.ps1` mit.

**M4-8 Live-Nachweis.** Ein Lauf gegen die portable Testinstallation mit einem echten `kodi.log` ist durchgeführt, das Ergebnis ist im `TEST-REPORT` dokumentiert (Anzahl Befunde je Code, Dauer, keine Änderung an der Datei). Ein Lauf gegen produktive Kodi-Daten erfolgt nur mit ausdrücklicher Autorisierung.

## Nicht Teil dieses Meilensteins

Automatische Ursachenanalyse, automatische Reparatur, Änderung von Kodi-Einstellungen, Übertragung oder Upload von Befunden, Telemetrie, Auswertung von `kodi.old.log` über die ausdrücklich gewählte Datei hinaus, Netzwerkdiagnose (gehört zu M3/M7).

## Umsetzungsstand (07.12.2026)

| Kriterium | Stand | Nachweis |
| --- | --- | --- |
| M4-1 Logquelle | umgesetzt für den Leser (Datei wird ausdrücklich übergeben) | SHA-256- und Schreibzeitpunktvergleich in `Kodimans.Health.Tests` |
| M4-2 Grenzen | umgesetzt (64 MiB / 500 000 Zeilen / 8 192 Zeichen, harte Obergrenzen, injizierbar) | Tests „Überlange Zeilen und ein Zeilenlimit“ und „ungültige Grenzen“ |
| M4-3 Unvertrauenswürdige Eingabe | umgesetzt für UTF-8, Binärinhalt, Überlänge, Limit, abgeschnittene letzte Zeile, leere Datei, einen gleichzeitig offenen Schreiber, fortlaufende Dauerlast sowie ein Umbenennen (Rotation) während des offenen Lesehandles | Tests in `Kodimans.Health.Tests`, u. a. „Ein gleichzeitig offener Schreiber blockiert die Diagnose nicht“, „Eine mitten im Schreiben endende Datei ergibt einen Teilbefund“, „Ein Umbenennen während eines offenen Lesehandles gelingt (Rotation)“ und „Dauerlast: gleichzeitiges Anhängen während wiederholter Läufe bleibt konsistent“ |
| M4-4 Regelausgabe | umgesetzt (nur Enum und Zahl, Reflexionstest auf Inhaltsfreiheit) | Test „Diagnoseergebnis führt keine Zeichenketten“ |
| M4-5 Oberfläche | umgesetzt: Befehl „Kodi-Log diagnostizieren“ im lokalen Explorer (`ShellViewModel.DiagnoseLogCommand`, Button in `MainWindow.xaml`), höchstens eine feste Befundzeile je Code, Zustand über die Live-Region (`ScanStatus` als `LiveRegionTextBlock`), Abbruch über „Prüfung abbrechen“, während des Laufs sind alle übrigen Aktionen gesperrt | App-Diensttests „Kodi-Log-Diagnose meldet feste Befunde ohne Pfade oder Logzeilen“ und „Kodi-Log-Diagnose ist während des Laufs gesperrt und abbrechbar“; Live-Durchklick im laufenden Fenster per UI Automation (Button vorhanden, ohne Fund gesperrt → nach Fund aktiv, Klick liest rein lesend und setzt den Live-Status) im `TEST-REPORT.md` |
| M4-6 Journal | an die Aktion angeschlossen: `KodiLogDiagnosticsStarted` vor dem Lauf, genau ein Abschluss (`Completed`/`Partial`/`Failed`), Abbruch nur mit `Started`, keine Pfade, Zahlen oder Freitexte | App-Diensttests „…feste Befunde…“ (Start+Completed), „…Teilbefund…“, „…fehlende Datei als Fehlschlag“, „…Dienstfehler ohne Geheimnisse“ |
| M4-7 Tests | erfüllt: Kernregeln (Health) plus Oberflächen-/Journalfälle (App); Treffer/Nichttreffer, Grenzfälle, Abbruch, fehlende Datei, Dienstfehler, Sperre, Geheimnisschutz sowie Rotation und Dauerlast abgedeckt | `scripts/test.ps1` **254 `PASS`/0 `FAIL`** |
| M4-8 Live-Nachweis | erfüllt: Lauf gegen die portable Testinstallation `test-environment/Kodi` (Kodi 21.3), zusätzlich `test-environment/Kodi-20.5`; dazu Live-Durchklick in der laufenden WPF-App gegen die erkannte echte `kodi.log` (552 Zeilen, 547 Marker, 4 Warnungen, Datei bytegenau unverändert) | TEST-REPORT, Abschnitt „M4 Diagnose — Oberfläche, Journal und Live-Nachweis“ |

M4 gilt damit mit den genannten Nachweisen als erfüllt; die förmliche Abnahme bleibt ein eigener Schritt. Netzwerkdiagnose bleibt gemäß Abgrenzung bei M3/M7.
