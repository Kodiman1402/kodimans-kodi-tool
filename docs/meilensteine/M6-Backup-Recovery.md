# M6 Backup & Recovery – Abnahmekriterien

Ziel: Ein nachvollziehbares Backup der ausdrücklich gewählten Kodi-Benutzerdaten erzeugen und in ein ausdrücklich bestätigtes Ziel wiederherstellen, mit Pfad-, Größen- und Integritätsprüfungen vor jedem Schreiben.

Ausgangslage im Code: `BackupManifestValidator`, `RestorePreview`, `AddonManifestBackupWriter/Verifier` (eingeschränkter Writer für ausgewählte `addon.xml`, kein vollständiges Backup, **kein Restore**), keine Oberflächenanbindung. `SECURITY.md` schließt ein Release bis zum Nachweis der Schutzmaßnahmen aus.

## Kriterien

**M6-1 Umfang.** Der Backup-Umfang ist eine feste, dokumentierte Liste innerhalb des Benutzerdatenverzeichnisses (Vorgabe: `userdata/` ohne Caches und ohne `Thumbnails/`, plus ausgewählte Einstellungsdateien). Jede Datei im Archiv ist relativ zum Wurzelverzeichnis; absolute Pfade, Laufwerksangaben, `..`-Segmente und Pfade außerhalb der Wurzel werden abgelehnt (Zip-Slip-Test mit mindestens vier Varianten).

**M6-2 Quellort.** Der Quellort wird ausschließlich lesend behandelt; laufende Kodi-Prozesse werden erkannt und der Start des Backups wird mit festem Hinweis verweigert, solange Kodi läuft oder die Datei gesperrt ist. Ein Test belegt unveränderte Prüfsummen der Quellen.

**M6-3 Archiv und Manifest.** Das Archiv ist eine ZIP-Datei mit Manifest: relativer Pfad, Größe, SHA-256 je Datei, Zeitstempel (UTC), Formatversion. Dateien über 2 GiB, mehr als 50 000 Dateien oder ein Gesamtumfang über 20 GiB führen zu einem festen Abbruch. Das Manifest wird beim Lesen streng geprüft (unbekannte Felder, doppelte Einträge, Zeichen außerhalb des erlaubten Satzes werden abgelehnt).

**M6-4 Integrität vor dem Schreiben.** Beim Wiederherstellen wird jede Datei gegen Manifestgröße und SHA-256 geprüft; eine Abweichung bricht vor dem ersten Schreibvorgang ab. Es wird ausdrücklich festgehalten, dass SHA-256 allein keine Authentizität belegt.

**M6-5 Ziel und Bestätigung.** Wiederhergestellt wird nur in ein leeres Ziel oder nach ausdrücklicher Bestätigung je Konflikt; Zielpfade werden auf Reparse Points geprüft (best effort, nicht atomar — als Grenze dokumentiert). Ein Trockenlauf (`RestorePreview`) zeigt vor jedem Schreibvorgang die geplanten Änderungen ohne zu schreiben; ein Test belegt, dass der Trockenlauf nichts ändert.

**M6-6 Fehlerfälle.** Abgedeckt und getestet: fehlendes Archiv, beschädigtes ZIP, fehlender Manifesteintrag, zusätzliche Datei im Archiv ohne Manifesteintrag, gesperrte Zieldatei, fehlender Speicherplatz (simuliert), Abbruch durch Benutzer. Jeder Fall hat einen festen Text; kein Fall hinterlässt ein halb geschriebenes Ziel ohne Kennzeichnung (Statusdatei oder Journaleintrag).

**M6-7 Journal und Oberfläche.** Journal und Statusmeldungen nennen nur feste Codes und Zähler, keine Pfade. Die Oberfläche verlangt für das Wiederherstellen eine ausdrückliche Bestätigung und zeigt den Umfang vor der Ausführung.

**M6-8 Live-Nachweis.** Ein vollständiger Lauf (Backup → Manifest-Prüfung → Wiederherstellung in ein leeres Verzeichnis) gegen eine Wegwerfkopie der portablen Testinstallation ist dokumentiert. Produktive Kodi-Daten werden ausschließlich mit ausdrücklicher Autorisierung berührt; ohne Autorisierung ist der Nachweis auf die Wegwerfkopie beschränkt und wird so benannt.

## Nicht Teil dieses Meilensteins

Cloud-/Netzwerkziele, automatische oder zeitgesteuerte Backups, inkrementelle Sicherungen, Verschlüsselung des Archivs (offene Entscheidung für die Release-Planung), Wiederherstellung in eine laufende Kodi-Instanz, Migration zwischen Kodi-Versionen.
