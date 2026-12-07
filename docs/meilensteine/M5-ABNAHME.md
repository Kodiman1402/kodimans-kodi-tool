# M5 Add-ons – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M5-Addons.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; der Meilenstein gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`).

Stand: 07.12.2026. **Abnahme: bestätigt am 07.12.2026 durch `Kodiman_Himself`.** Alle Nachweise sind in `docs/reports/TEST-REPORT.md` dokumentiert.

## Messstand

- Release-Build der Projektmappe: 0 Warnungen, 0 Fehler.
- `scripts/test.ps1`: **256 `PASS` / 0 `FAIL`** (vorher 254).
- `dotnet format --verify-no-changes`: ohne Befund.
- Live `--live-addons` gegen `test-environment/Kodi/addons`: 55 Manifeste → `Complete`, 55 Add-ons, 0 ausgelassen, 0 ohne Version, 62 Abhängigkeiten; `addon.xml`-SHA-256 vor=nach.

## Kriterien und Nachweise

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M5-1 Inventar** – direkte Unterordner, `id`, `version`, Anzeigename, `requires/import`, kein Add-on-Code | `KodiAddonInventoryAnalyzer`; LocalAccess-Tests „Pflicht- und optionale Abhängigkeiten“, „Anzeigename gelesen und unzulässige Namen verworfen“, „fehlende Manifeste und Versionen werden eingeordnet“ | ja | ☑ |
| **M5-2 Manifeste** – begrenzter Parser ohne DTD/Resolver, 256 KiB, fehlend/ungültig/übergroß → Auslass | LocalAccess-Tests „DTD und externe Entitäten verboten“, „Größenlimit“, „fehlerhaftes XML und Geheimnis“, „fehlender Pfad“ | ja | ☑ |
| **M5-3 Versionsvergleich** – Kodi-Regeln (numerische Segmente, `~`-Suffix, `:`-Epoche, `-`-Revision), ungültig → `Unknown` | Addons-Tests „numerisch und unterschiedliche Komponentenlänge“, „Suffixe, Epoche und Revision“, „Ungültige oder nicht abbildbare Kodi-Versionen bleiben unbekannt“ | ja | ☑ |
| **M5-4 Abhängigkeitsgraph** – iterativ, Zyklen als Fund, doppelte IDs mehrdeutig, 2 000 Knoten/10 000 Kanten, feste Befunde | Addons-Tests „Tiefe Kette“, Zyklen, Grenzen (2 000/1 999); App-Test „Add-on-Graph zeigt Inventarlücken und Zyklen mit Einschränkung“ | ja | ☑ |
| **M5-5 Reparse** – best effort Vorfahren + Kind, als nicht atomar dokumentiert | LocalAccess-Reparse-Tests (ohne Recht teils übersprungen) | ja | ☑ |
| **M5-6 Oberfläche** – 200er-Grenze mit sichtbarem Hinweis, `InstallationOnly`/`SubProfile` ohne Datenpfad ausgeblendet, feste Konflikttexte, Status über Live-Region | `ShellViewModel.AnalyzeAddonsAsync`; App-Tests „Add-on-Inventar zeigt begrenzte Metadaten“, „…meldet Dienstfehler ohne alte Ergebnisse“ | ja | ☑ |
| **M5-7 Unveränderlichkeit** – kein Schreiben/Ändern/Löschen im Add-on-Verzeichnis | LocalAccess-Tests „… verändert“; Live-SHA-256 der `addon.xml` vor=nach (`PASS`) | ja | ☑ |
| **M5-8 Live-Nachweis** – Lauf gegen portable Testinstallation, dokumentiert | `--live-addons` (`tests/Kodimans.App.Tests/LiveAddons.cs`): 55 Manifeste `Complete`, 0 ausgelassen, 62 Abhängigkeiten | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, aber ehrlich benannt)

- **Produktive Kodi-Add-ons**: Lauf gegen echte produktive Add-ons nur mit ausdrücklicher Autorisierung; es existiert genau eine produktive Installation.
- **Repositories/Online-Zyklen**: nicht geprüft; Zyklen nur über das synthetische `AddonDependencyGraph`-Modell belegt.
- **Reparse-Tests**: ohne Symbolic-Link-Berechtigung teils übersprungen (Umgebungsgrenze, kein Produktfehler).
- **Akustische Live-Region-Ansage**: UIA-Ereignis und Text als Automationsname belegt, hörbare Sprachausgabe nicht (siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3).
- **Plattformen außerhalb Windows**: kein Linux-/macOS-Host vorhanden.

## Was M5 nicht umfasst

Installation, Deinstallation, Aktualisierung, Aktivierung oder Deaktivierung von Add-ons, Ausführung von Add-on-Code, Auswertung von Repositories oder Online-Quellen, Bewertung von Add-on-Sicherheit über die genannten Regeln hinaus.

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M5-1 bis M5-8 anhand der obigen Nachweise (Freigabe 07.12.2026).
- [x] Datum / Anmerkungen: 07.12.2026 — Abnahme im Gespräch bestätigt; die oben benannten offenen Punkte sind dokumentiert und keine Blocker.
