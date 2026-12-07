# M5 Add-ons – Abnahmekriterien

Ziel: Den lokalen Add-on-Bestand lesend erfassen, Versionen und Abhängigkeiten prüfen und Konflikte benennen, ohne Add-on-Code auszuführen und ohne den Bestand zu verändern.

Ausgangslage im Code: `AddonDependencyGraph`, `AddonMinimumVersion`, `AddonManifestBackupVerifier/Writer`, das lokale Inventar in `Kodimans.App` (direkte Unterordner des erkannten Benutzer-Add-on-Pfads, Anzeige höchstens 200 Datensätze). Kodi-kompatible Versionsregeln sind laut `ARCHITECTURE.md` noch nicht vollständig implementiert.

## Kriterien

**M5-1 Inventar.** Erfasst werden ausschließlich direkte Unterordner des über den erkannten Profilpfad bestimmten Benutzer-Add-on-Pfads. Jeder Eintrag nennt Add-on-ID, Version, Anzeigename und Zustand „nicht geprüft“ für Aktivierung und Kompatibilität. Es wird kein Add-on-Code geladen, ausgeführt oder als Python importiert.

**M5-2 Manifeste.** `addon.xml` wird mit einem begrenzten Parser ohne DTD und ohne externen Resolver gelesen. Fehlendes Manifest, Übergröße (Grenze 256 KiB), Rekursionstiefe über 8, fehlende oder ungültige `id`/`version` ergeben feste Fehlzustände je Eintrag, keine Ausnahme nach außen.

**M5-3 Versionsvergleich.** Der Vergleich folgt den Kodi-Regeln (Punktsegmente, numerisch, Suffixe). Tests decken Gleichheit, höher/tiefer, ungleiche Segmentzahl, Suffixe und ungültige Angaben ab. Ergebnis ist ein festes Urteil je Paar, kein Freitext.

**M5-4 Abhängigkeitsgraph.** Der Graph ist zyklenfest (Zyklen werden erkannt und benannt, nicht als Absturz behandelt), wird iterativ statt rekursiv aufgebaut und ist auf 2 000 Knoten und 10 000 Kanten begrenzt. Fehlende Abhängigkeiten und Unterschreitungen einer Mindestversion werden als Befund mit festem Code gemeldet.

**M5-5 Reparse und Pfadgrenzen.** Jeder untersuchte Pfad wird best effort auf Reparse Points geprüft; ein Fund wird als Einschränkung ausgewiesen. Die Prüfung ist als nicht atomar dokumentiert und führt nicht zu einer Freigabe.

**M5-6 Oberfläche.** Die Anzeige ist auf 200 Datensätze begrenzt und nennt die Begrenzung sichtbar („weitere Einträge nicht angezeigt“). Zustände ohne Datenpfad (`InstallationOnly`) zeigen keine datenbezogenen Fähigkeiten. Konflikte erscheinen als feste Texte; die Live-Region meldet den Status.

**M5-7 Unveränderlichkeit.** Ein Test belegt, dass ein Inventarlauf im Add-on-Verzeichnis keine Datei erzeugt, ändert oder löscht (Vergleich der Verzeichnisstruktur und Prüfsummen vor/nach). Schreibende Zugriffe auf Add-on-Daten sind in M5 nicht enthalten.

**M5-8 Live-Nachweis.** Ein Lauf gegen die portable Testinstallation ist dokumentiert: Anzahl erkannter Add-ons, Beispiel-IDs, fehlende Manifeste, Zyklenfunde, Dauer. Ein Lauf gegen produktive Kodi-Daten nur mit Autorisierung.

## Nicht Teil dieses Meilensteins

Installation, Deinstallation, Aktualisierung, Aktivierung oder Deaktivierung von Add-ons, Ausführung von Add-on-Code, Auswertung von Repositories oder Online-Quellen, Bewertung von Add-on-Sicherheit über die genannten Regeln hinaus.
