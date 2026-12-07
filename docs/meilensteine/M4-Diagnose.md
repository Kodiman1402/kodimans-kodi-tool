# M4 Diagnose – Abnahmekriterien

Ziel: Aus einer vorhandenen Kodi-Installation einen belastbaren, ausschließlich lesenden Diagnosebefund erzeugen, der in der Oberfläche sichtbar ist und keine Rückschlüsse auf Ursachen behauptet, die nicht belegt sind.

Ausgangslage im Code: `Kodimans.Core.Diagnostics` enthält `DiagnosticEventLog` und `ApplicationErrorClassifier`, `Kodimans.Core.Health` die Regelwerke `LogObservationRules` und `LocalObservationRules`. Die Regeln verarbeiten typisierte Logzähler und sind laut `ARCHITECTURE.md` noch nicht in die Oberfläche integriert.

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
| M4-3 Unvertrauenswürdige Eingabe | umgesetzt für UTF-8, Binärinhalt, Überlänge, Limit, abgeschnittene letzte Zeile, leere Datei | vier Tests in `Kodimans.Health.Tests` |
| M4-4 Regelausgabe | umgesetzt (nur Enum und Zahl, Reflexionstest auf Inhaltsfreiheit) | Test „Diagnoseergebnis führt keine Zeichenketten“ |
| M4-5 Oberfläche | **offen** — keine Aktion, keine Anzeige, keine Live-Region | – |
| M4-6 Journal | Codes vorhanden und mit festen Schweregraden geprüft, **nicht** an eine Aktion angeschlossen | Test „Journalcodes der Log-Diagnose haben feste Schweregrade“ |
| M4-7 Tests | teilweise erfüllt: Treffer/Nichttreffer, Grenzfälle, Abbruch, fehlende Datei; Oberflächen- und Journalfälle fehlen | `scripts/test.ps1` 245 `PASS`/0 `FAIL` |
| M4-8 Live-Nachweis | **offen** — in diesem Inkrement kein Lauf gegen eine echte `kodi.log` | – |

M4 ist damit **nicht** abgenommen. Es fehlen M4-5, der Anschluss von M4-6 an eine Aktion und M4-8.
