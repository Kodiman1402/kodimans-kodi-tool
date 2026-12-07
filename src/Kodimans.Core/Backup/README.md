# Backup-Kern – Entwicklungsgrundlage

## Manifestvalidierung

Die vorgeschlagene Formatversion 1 akzeptiert ausschließlich Dateieinträge mit relativen, NFC-normalisierten Pfaden und `/` als Trennzeichen. Der Validator begrenzt Anzahl, Länge und Dateigrößen (50 000 Einträge, 2 GiB je Datei, 20 GiB gesamt), prüft Windows-Gerätenamen, doppelte Ziele und Konflikte zwischen Datei- und Verzeichnispfaden und kontrolliert die syntaktische Form von SHA-256-Werten. Leere Dateien sind erlaubt. Ein optionaler Zeitstempel wird nur als UTC-Zeitpunkt (`Offset == 00:00`) akzeptiert; lokale Offsets werden abgelehnt statt umgerechnet (`InvalidTimestamp`).

Die Prüfung arbeitet ausschließlich mit bereits bereitgestellten Objekten. Sie liest und erzeugt keine Archive oder Dateien und prüft weder Dateiinhalte und Prüfsummen noch ZIP-Header, Kompressionsverhältnisse, Links, Reparse Points, Zielverzeichnisse oder konkurrierende Änderungen. SHA-256 belegt keine Authentizität.

## Vollständiges `userdata`-Backup

`UserDataBackupWriter.CreateAsync(userDataDirectory, destinationPath, cancellationToken)` erzeugt ein ZIP mit Manifest; Rückgabe ist `UserDataBackupResult` (Manifest plus Zähler: Dateien, Bytes, übersprungene Verweise — keine Pfade).

- **Fester Umfang:** alle regulären Dateien unterhalb des übergebenen `userdata`-Verzeichnisses, rekursiv. Ausgeschlossen sind ausschließlich die **obersten** Verzeichnisse `Cache` und `Thumbnails` (Vergleich ohne Groß-/Kleinschreibung); ein gleichnamiges Verzeichnis tiefer in der Struktur bleibt enthalten. Reparse Points werden nicht verfolgt und nicht aufgeführt (`SkippedEntries`); eine Wurzel, die selbst ein Verweis ist, wird abgelehnt, ebenso Verweise in den Elternpfaden von Quelle und Ziel (best effort, nicht atomar).
- **Pfade:** Archivnamen sind relativ und beginnen immer mit `userdata/` (`ArchivePrefix`), getrennt durch `/`, ordinal sortiert (stabile Reihenfolge). Absolute Pfade, Laufwerksangaben, `..`-Segmente, Rückwärts-Schrägstriche und Windows-Gerätenamen lehnt der Validator ab, **bevor** die erste Datei geschrieben wird (Zip-Slip-Abwehr).
- **Manifest** `manifest.json` als letzter Eintrag: Formatversion 1, je Datei relativer Pfad, Größe, SHA-256 und der **UTC-Zeitstempel der Quelldatei** (`TimestampUtc`). Der ZIP-DOS-Zeitstempel ist zeitzonenlos und daher nicht normativ.
- **Grenzen:** 50 000 Dateien, 2 GiB je Datei, 20 GiB gesamt; nach unten injizierbar, nie darüber. Die Anzahl wird beim Sammeln geprüft, die Größe vor und während des Lesens. Abbruchtexte sind fest und enthalten keine Pfade.
- **Quellen** werden ausschließlich lesend geöffnet (`FileAccess.Read`, `FileShare.Read`); Größe und Schreibzeit werden vor und nach dem Lesen verglichen, eine Änderung bricht ab.
- **Schreiben:** temporäre Nachbardatei `.kodiman-userdata-backup-<guid>.tmp`, Veröffentlichung erst nach dem Schließen über `File.Move(..., overwrite: false)`. Eine vorhandene Zieldatei wird nie überschrieben; Fehler und Abbruch löschen die temporäre Datei. Ein Ziel innerhalb des gesicherten Verzeichnisses und ein fehlender Umfang (nur `Cache`/`Thumbnails`) werden abgelehnt.

Nicht enthalten: Kodi-Prozess- und Sperrerkennung, Restore, Oberfläche, Journal oder Statusdatei, Verschlüsselung. Dateiinhalte werden nicht auf Geheimnisse geprüft; SHA-256 belegt keine Authentizität. Das Ergebnis ist keine Freigabe zur Wiederherstellung.

## Strenger `userdata`-Verifier

`UserDataBackupVerifier.VerifyAsync(stream, cancellationToken)` liest ein mit `UserDataBackupWriter` erzeugtes Archiv **ohne Extraktion** und prüft es streng gegen das Writer-Format. Rückgabe ist `UserDataBackupVerification` mit einem festen Status (`Verified`, `Invalid`, `LimitExceeded`, `Unavailable`) und der Anzahl geprüfter Dateien — **keine** Archivnamen, Inhalte oder Ausnahmetexte.

- **Form:** Das Archiv muss genau `manifest.json` enthalten (`ManifestEntryName`), jeder Archivname muss mit `userdata/` beginnen (`ArchivePrefix`) und exakt der Manifest-Schreibweise entsprechen. Der Nachschlag ist ohne Groß-/Kleinschreibung, ein Alias wie `Manifest.json` oder `userdata/X` wird aber abgelehnt, nicht stillschweigend zugeordnet.
- **Manifest:** Das Wurzelobjekt enthält exakt `FormatVersion` und `Entries`; jeder Eintrag exakt `Path`, `SizeBytes`, `Sha256` und `TimestampUtc`. Unbekannte Felder, doppelte Felder, fehlende Pflichtfelder und falsche Typen ergeben `Invalid`. `TimestampUtc` muss ein expliziter UTC-Zeitpunkt sein (`Z` oder `+00:00`, Offset null); lokale Offsets werden abgelehnt statt umgerechnet. Der `BackupManifestValidator` prüft zusätzlich Pfade, Duplikate und SHA-256-Format.
- **Inhalt:** Für jeden Manifesteintrag müssen ein passender Archiveintrag mit gleicher Länge existieren und der per `IncrementalHash` (SHA-256) berechnete Hash muss übereinstimmen (`CryptographicOperations.FixedTimeEquals`). Größe, Dateizahl und Gesamtumfang werden gegen die M6-Grenzen geprüft.
- **Grenzen:** Manifest ≤ 16 MiB (`MaximumManifestBytes`), Archiv ≤ Gesamtgrenze + 64 MiB (`MaximumArchiveBytes`), Erweiterungsverhältnis ≤ 1000 (`MaximumExpansionRatio`), 50 000 Einträge, 2 GiB je Datei, 20 GiB gesamt. ZIP64 ist **erlaubt** (anders als beim Add-on-Verifier, weil ein legitimes `userdata`-Archiv über 4 GiB ZIP64 benötigt); symbolische Links werden über die externen Attribute abgelehnt.
- **Aufrufer:** Ein Stream, der nicht lesbar oder nicht suchbar ist, ergibt `Unavailable`; Abbruch wird weitergereicht. Der Aufrufer öffnet den Stream sicher und sorgt für einen stabilen Schnappschuss. SHA-256 belegt Korruption, nicht Authentizität.

