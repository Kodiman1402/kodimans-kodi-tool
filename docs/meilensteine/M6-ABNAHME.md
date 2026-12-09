# M6 Backup & Recovery – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M6-Backup-Recovery.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; der Meilenstein gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`).

Stand: 07.12.2026. Die Nachweise sind in `docs/reports/TEST-REPORT.md` dokumentiert und wurden am 07.12.2026 erneut ausgeführt (Build, `dotnet test`, `scripts/test.ps1`, `dotnet format`). **Abnahme: abgenommen 07.12.2026** (M6-1 … M6-8 bestätigt; benannte Lücken unverändert).

## Messstand (07.12.2026, erneut ausgeführt)

- Release-Build der Projektmappe: 0 Warnungen, 0 Fehler.
- `dotnet test`: 273 Unit-Tests und 1 UI-Starttest, 0 Fehler.
- `scripts/test.ps1`: **271 `PASS` / 0 `FAIL`** (davon `Kodimans.Backup.Tests` 27 `PASS`).
- `dotnet format --verify-no-changes`: ohne Befund.
- Live `--live-backup` (`tests/Kodimans.App.Tests/LiveBackup.cs`, `EXIT=0`): Wegwerfkopie der portablen Testinstallation, 13 Dateien / 2 818 325 Bytes.

## Kriterien und Nachweise

Alle Tests in `tests/Kodimans.Backup.Tests` (`Program.cs`); Live-Lauf über `--live-backup`.

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M6-1 Umfang** – feste Liste innerhalb `userdata/` (ohne oberste `Cache`/`Thumbnails`), relative Archivnamen, Zip-Slip getestet | Tests „M6-1 Zip-Slip: mindestens vier Varianten werden abgelehnt“ (acht Varianten), „M6-2/M6-3 Userdata-Backup: fester Umfang, UTC je Datei, Quelle unverändert“ (erwartete fünf Pfade, `Cache`/`Thumbnails` ausgeschlossen, relative `userdata/`-Namen); Live: 13 Dateien ohne Caches | ja | ☑ |
| **M6-2 Quellort** – nur lesend, laufendes Kodi/gesperrte Datei verweigern den Start, Quell-Prüfsummen unverändert | Tests „M6-2 Vorprüfung verweigert Start bei laufendem Kodi und gesperrter Datei“ (`RefusedKodiRunning`/`RefusedSourceBusy`, Journal `UserDataBackupRefused`), „M6-2/M6-3 Userdata-Backup: … Quelle unverändert“ (SHA-256 vor=nach), „M6-2 Userdata-Backup bricht bei Grenzen ab …“, „… lehnt fehlende Quelle, unsichere Ziele und leeren Umfang ab“ | ja | ☑ |
| **M6-3 Archiv und Manifest** – ZIP mit Manifest (Pfad, Größe, SHA-256, UTC-Zeitstempel, Formatversion), harte Grenzen 50 000/2 GiB/20 GiB, strenges Lesen | Tests „M6-3 Manifest-Grenzen: 50 000 Einträge, 2 GiB je Datei, 20 GiB gesamt“, „M6-3 Zeitstempel: nur UTC-Offset wird akzeptiert …“, „M6-3 Userdata-Verifier: strikte Manifestfelder und UTC-Pflicht“, „M6-3 Userdata-Verifier: Manifestgrenze und Abbruch“, „M6-3 ZIP64: mehr als 65 535 Einträge …“ | ja | ☑ |
| **M6-4 Integrität vor dem Schreiben** – jede Datei gegen Manifestgröße und SHA-256, Abweichung bricht vor dem ersten Schreiben ab; SHA-256 ≠ Authentizität dokumentiert | Tests „M6-4 Userdata-Verifier: Manipulation, fehlende, überzählige und fremde Einträge abgelehnt“, „M6-4 Restore verweigert manipuliertes Archiv und Abbruch ohne Schreibaktion“ (`RefusedIntegrity`, keine Datei), „M6-4/M6-5 Restore: …“ (Verifikation vor jedem Schreibvorgang); Hinweis in `M6-Backup-Recovery.md`/`UserDataBackupVerifier` | ja | ☑ |
| **M6-5 Ziel und Bestätigung** – nur leeres Ziel oder ausdrückliche Bestätigung je Konflikt, Reparse best effort (dokumentiert), Trockenlauf ändert nichts | Test „M6-4/M6-5 Restore: Trockenlauf, Konfliktbestätigung je Datei, identische Dateien bleiben“ (`Inspect` ohne Schreiben, `RefusedConflicts` ohne/mit falscher Zahl, nur Konfliktdatei überschrieben, identische behalten Schreibzeit); Reparse-Grenze dokumentiert (im Test nicht erzeugbar) | ja | ☑ |
| **M6-6 Fehlerfälle** – fehlendes/korruptes Archiv, fehlender/zusätzlicher Eintrag, gesperrte Zieldatei, Abbruch; feste Texte; kein halb geschriebenes Ziel | Tests „M6-4 Userdata-Verifier: Manipulation, fehlende, überzählige und fremde Einträge abgelehnt“ (korrupt/fehlend/überzählig/Nicht-ZIP), „M6-4 Restore verweigert manipuliertes Archiv und Abbruch ohne Schreibaktion“, „M6-6 Restore verweigert gesperrte Zieldatei ohne Schreibaktion“ (`RefusedDestination`, Inhalt unverändert, Journal `UserDataRestoreRefused`). **Lücke: fehlender Speicherplatz ist nicht simuliert.** | ja (mit benannter Lücke) | ☑ |
| **M6-7 Journal und Oberfläche** – nur feste Codes/Zähler ohne Pfade; Oberfläche verlangt Bestätigung und zeigt Umfang | Zehn feste Codes in `DiagnosticEventLog`, belegt über „M6-2 Vorprüfung …“ (`UserDataBackupRefused/Completed`) und „M6-6 Restore …“ (`UserDataRestoreRefused`); Seite „Sicherung & Wiederherstellung“ mit Bestätigungsdialog und Umfangs-/Konfliktanzeige (Quelltext-/Logiktest, Live-Region-Sieben-Felder-Prüfung in `scripts/test.ps1`). **Grenze: Seite nicht interaktiv bedient.** | ja (Oberfläche quelltext-/logikgetestet) | ☑ |
| **M6-8 Live-Nachweis** – vollständiger Lauf (Backup → Manifestprüfung → Restore in leeres Verzeichnis) gegen Wegwerfkopie; produktive Daten unberührt | `--live-backup` (`EXIT=0`): 13 Dateien/2 818 325 Bytes, Sicherung `Completed`, Verifier `Verified`, Trockenlauf `Ready`, Wiederherstellung `Completed` (13 geschrieben), zweiter Lauf 0 geschrieben/13 identisch, SHA-256-Aggregat gleich, Quelle bytegenau unverändert, keine `*.tmp`; Journal `UserDataBackupStarted → Completed → UserDataRestoreStarted → Completed` | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, aber ehrlich benannt)

- **Reales ZIP64-Archiv über 4 GiB**: nicht erzeugt; der ZIP64-Lesepfad ist nur über ein Archiv mit 65 600 Einträgen belegt (ZIP64-Endstruktur vorhanden, danach `LimitExceeded`).
- **Fehlender Speicherplatz**: nicht simuliert; ein fehlendes Archiv auf Dateisystemebene meldet der Aufrufer (der Dienst erhält einen Stream).
- **Reparse Points als Ziel**: Zielprüfung ist best effort und nicht atomar; im Test nicht erzeugbar.
- **Interaktive Bedienung der Seite**: nur Logik- und Quelltexttests; die Oberfläche wurde nicht durchgeklickt.
- **Produktive Kodi-Daten**: bewusst unberührt; ein Lauf gegen echte produktive `userdata` nur mit ausdrücklicher Autorisierung.

## Was M6 nicht umfasst

Cloud-/Netzwerkziele, automatische oder zeitgesteuerte Backups, inkrementelle Sicherungen, Verschlüsselung des Archivs (entschieden 09.12.2026: **nicht** umgesetzt — siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 5), Wiederherstellung in eine laufende Kodi-Instanz, Migration zwischen Kodi-Versionen.

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M6-1 bis M6-8 anhand der obigen Nachweise (Abnahme am 07.12.2026 autorisiert).
- [x] Datum / Anmerkungen: 07.12.2026 – Abnahme mit den oben benannten Lücken (kein ZIP64-Mehrdateien-Livefall, Konfliktbestätigung nur logikgetestet, keine Cloud-/Zeitpläne).
