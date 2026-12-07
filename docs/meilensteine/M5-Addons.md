# M5 Add-ons – Abnahmekriterien

Ziel: Den lokalen Add-on-Bestand lesend erfassen, Versionen und Abhängigkeiten prüfen und Konflikte benennen, ohne Add-on-Code auszuführen und ohne den Bestand zu verändern.

Ausgangslage im Code: `KodiAddonInventoryAnalyzer` (`Kodimans.LocalAccess`) liest direkte Unterordner des erkannten Add-on-Pfads und wertet `addon.xml` mit einem begrenzten Parser aus; `AddonDependencyGraph` und `AddonMinimumVersion` (`Kodimans.Core.Addons`) prüfen Abhängigkeiten und Mindestversionen; die Oberfläche (`ShellViewModel.AnalyzeAddonsAsync`) zeigt höchstens 200 Datensätze mit sichtbarem Hinweis. Die Versionsregeln sind bewusst konservativ (siehe Umsetzungsstand).

## Kriterien

**M5-1 Inventar.** Erfasst werden ausschließlich direkte Unterordner des über den erkannten Profilpfad bestimmten Benutzer-Add-on-Pfads. Jeder Eintrag nennt Add-on-ID, Version, Anzeigename und Zustand „nicht geprüft“ für Aktivierung und Kompatibilität. Es wird kein Add-on-Code geladen, ausgeführt oder als Python importiert.

**M5-2 Manifeste.** `addon.xml` wird mit einem begrenzten Parser ohne DTD und ohne externen Resolver gelesen. Fehlendes Manifest, Übergröße (Grenze 256 KiB), Rekursionstiefe über 8, fehlende oder ungültige `id`/`version` ergeben feste Fehlzustände je Eintrag, keine Ausnahme nach außen.

**M5-3 Versionsvergleich.** Der Vergleich folgt den Kodi-Regeln (Punktsegmente, numerisch, Suffixe). Tests decken Gleichheit, höher/tiefer, ungleiche Segmentzahl, Suffixe und ungültige Angaben ab. Ergebnis ist ein festes Urteil je Paar, kein Freitext.

**M5-4 Abhängigkeitsgraph.** Der Graph ist zyklenfest (Zyklen werden erkannt und benannt, nicht als Absturz behandelt), wird iterativ statt rekursiv aufgebaut und ist auf 2 000 Knoten und 10 000 Kanten begrenzt. Fehlende Abhängigkeiten und Unterschreitungen einer Mindestversion werden als Befund mit festem Code gemeldet.

**M5-5 Reparse und Pfadgrenzen.** Jeder untersuchte Pfad wird best effort auf Reparse Points geprüft; ein Fund wird als Einschränkung ausgewiesen. Die Prüfung ist als nicht atomar dokumentiert und führt nicht zu einer Freigabe.

**M5-6 Oberfläche.** Die Anzeige ist auf 200 Datensätze begrenzt und nennt die Begrenzung sichtbar („weitere Einträge nicht angezeigt“). Zustände ohne Datenpfad (`InstallationOnly`) zeigen keine datenbezogenen Fähigkeiten. Konflikte erscheinen als feste Texte; die Live-Region meldet den Status.

**M5-7 Unveränderlichkeit.** Ein Test belegt, dass ein Inventarlauf im Add-on-Verzeichnis keine Datei erzeugt, ändert oder löscht (Vergleich der Verzeichnisstruktur und Prüfsummen vor/nach). Schreibende Zugriffe auf Add-on-Daten sind in M5 nicht enthalten.

**M5-8 Live-Nachweis.** Ein Lauf gegen die portable Testinstallation ist dokumentiert: Anzahl erkannter Add-ons, Beispiel-IDs, fehlende Manifeste, Zyklenfunde, Dauer. Ein Lauf gegen produktive Kodi-Daten nur mit Autorisierung.

## Umsetzungsstand (07.12.2026)

| Kriterium | Stand | Nachweis / Lücke |
| --- | --- | --- |
| M5-1 Inventar | umgesetzt: direkte Unterordner, `id` und `version`, `requires/import`; kein Add-on-Code geladen/ausgeführt | `KodiAddonInventoryAnalyzer`; **Lücke: Anzeigename wird nicht gelesen** |
| M5-2 Manifeste | umgesetzt: begrenzter `XmlReader` (DTD prohibiert, kein Resolver), fehlend/ungültig/übergroß → Auslass mit Hinweis, keine Ausnahme | Tests in `Kodimans.LocalAccess.Tests` (DTD/Entity, übergroß, fehlendes Manifest). **Abweichung: Grenze 1 MiB statt 256 KiB; Tiefe > 8 nicht explizit geprüft (iterativer Reader ignoriert alles unterhalb `depth 2`, daher rekursionsfrei)** |
| M5-3 Versionsvergleich | teilweise: numerischer Segmentvergleich, ungleiche Segmentzahl streng, Suffixe → `Unknown` | `AddonMinimumVersion` (2 Tests). **Lücke: Kodi-Sonderregeln für Suffixe (`~`, `:`) fehlen** |
| M5-4 Abhängigkeitsgraph | umgesetzt: iterativ (Kosaraju), Zyklen als Fund, doppelte IDs mehrdeutig, optionale Kanten, Grenzen; UI meldet „unter Mindestversion“ | `AddonDependencyGraph` (5000-Kette, Zyklen, Grenzen). **Abweichung: 5 000/100 000 statt 2 000/10 000** |
| M5-5 Reparse | umgesetzt best effort (Vorfahren + Kind), als nicht atomar dokumentiert | Reparse-Tests in `Kodimans.LocalAccess.Tests` (ohne Recht teils übersprungen) |
| M5-6 Oberfläche | umgesetzt: 200er-Grenze mit sichtbarem Hinweis „Anzeige auf 200 Add-ons begrenzt.“, `InstallationOnly`/`SubProfile` ohne Datenpfad ausgeblendet, feste Konflikttexte, Status über Live-Region | `ShellViewModel.AnalyzeAddonsAsync`; App-Tests |
| M5-7 Unveränderlichkeit | umgesetzt: SHA-256 vor/nach für Manifeste, Profile und Logs | Tests in `Kodimans.LocalAccess.Tests` („… verändert“) |
| M5-8 Live-Nachweis | **durchgeführt 07.12.2026** gegen `test-environment/Kodi/addons`: 55 Manifeste → `Complete`, 55 Add-ons, 0 ausgelassen, 0 ohne Version, 62 Abhängigkeiten; `addon.xml` bytegenau unverändert | Harness `--live-addons` (`tests/Kodimans.App.Tests/LiveAddons.cs`), Ergebnis in `TEST-REPORT.md` |

Damit sind M5-1 bis M5-8 im Kern belegt. Offen sind die drei oben benannten Abweichungen (Anzeigename, Versions-Suffixe, Grenzwerte); sie sind vor der förmlichen Abnahme anzugleichen.

## Nicht Teil dieses Meilensteins

Installation, Deinstallation, Aktualisierung, Aktivierung oder Deaktivierung von Add-ons, Ausführung von Add-on-Code, Auswertung von Repositories oder Online-Quellen, Bewertung von Add-on-Sicherheit über die genannten Regeln hinaus.
