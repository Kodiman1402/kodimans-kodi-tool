# M9 Fire TV / ADB – Abnahmekriterien

Ziel: Fire-TV-Geräte mit **Fire OS (Android)** per ADB bedienen – Gerät finden und autorisieren, Kodi-APK installieren, Kodi-`userdata` sichern und zurückspielen. Alles ohne mitgeliefertes ADB, ohne Shell und ohne Schreibzugriff ohne ausdrückliche Bestätigung.

Ausgangslage und harte Grenze (geprüft am 08.12.2026 an Primärquellen):

- **Fire OS** (z. B. Fire TV Stick 4K Max, Cube) ist Android-basiert: Developer Mode + ADB + APK-Installation funktionieren.
- **Vega OS** (Fire TV Stick 4K Select, Stick HD 2026) ist **Linux-basiert und bietet kein Android**. APK-Sideloading ist dort nicht möglich; Amazons Weg ist der Vega CLI/VDA mit VPKG. Für diese Geräte gibt es **keine** Unterstützung und keine Umgehung – das Werkzeug meldet sie als nicht unterstützt. **Berichtigung 10.12.2026:** „bietet kein ADB“ war falsch. Ein Vega-OS-Gerät (`AFTCR001`) nimmt ADB über das Netz an (`adb devices` → `device`, Shell antwortet), es fehlen aber `getprop`, `pm`, `input` und `am`, und `/system/bin` existiert nicht. Die Ablehnung bleibt, weil ohne Android-Werkzeuge weder APK-Installation noch Fernbedienung möglich ist; Belege im Nachtrag von `M13-Netz-Erkundung.md`.
- ADB wird **nicht gebündelt** und nicht heruntergeladen. Das Werkzeug nutzt eine vorhandene `adb.exe` aus dem Android SDK oder dem PATH (Android SDK Platform-Tools, Mindestversion 1.0.39).

## Kriterien

**M9-1 Werkzeug und Geräte.** Die vorhandene `adb.exe` wird über feste, dokumentierte Orte gefunden (konfigurierter Pfad, Android-SDK-Orte, PATH); nur echte `adb.exe`-Dateien werden akzeptiert, keine Batchdateien, keine relativen Pfade, kein Verzeichnisdurchlauf. Die Version wird gelesen und gegen die Mindestversion geprüft. Die Geräteliste wird gelesen und in feste Zustände (`device`, `unauthorized`, `offline`, unbekannt) übersetzt. Seriennummern erscheinen weder im Journal noch in den Anzeigetexten ohne ausdrückliche Anzeige.

**M9-2 Geräteart und Vega-Abgrenzung.** Über `getprop` werden SDK-Level, Hersteller, Modell, Fire-OS-Version und ABI-Liste gelesen und auf eine feste Geräteart abgebildet: Fire OS, Android, **nicht unterstützt** (kein `ro.build.version.sdk`, typisch Vega OS) oder unbekannt. Ein nicht unterstütztes Gerät wird vor jedem Transfer abgelehnt, mit benanntem Grund.

**M9-3 Installation.** Eine Kodi-APK wird vor der Übertragung als ZIP-Container geprüft: Endung, Größe (≤ 512 MiB), lesbares Zentralverzeichnis, gepackte ABIs, SHA-256. Passt die ABI nicht zum Gerät, wird nicht installiert. Die Ausgabe von `adb install` wird auf feste Statuscodes abgebildet (u. a. zu wenig Speicher, inkompatible ABI, Signaturkonflikt, nicht autorisiert, kein Gerät, Zeitlimit). Es wird weder deinstalliert noch ein Downgrade erzwungen.

**M9-4 Sicherung.** Die Kodi-`userdata` wird von einem festen Kandidatenpfad gepullt, in einen temporären Ordner gelegt und anschließend mit dem bestehenden `UserDataBackupWriter` archiviert (Manifest, SHA-256 je Datei, Grenzen 50 000 Dateien / 2 GiB je Datei / 20 GiB gesamt). Ein vorhandenes Ziel wird nie überschrieben, ein fehlgeschlagener Pull hinterlässt kein Archiv, der temporäre Ordner wird entfernt. Kodi muss auf dem Gerät geschlossen sein; es gibt **kein** `force-stop`.

**M9-5 Wiederherstellung.** Vor jedem Schreibzugriff auf das Gerät gilt diese Reihenfolge: vollständige Archivprüfung (`UserDataBackupVerifier`), Bestätigung mit exakt der geprüften Dateizahl, erneute Geräte- und Pfadprüfung, **Sicherung des aktuellen Gerätestands**, danach Entpacken in einen temporären Ordner mit Pfadgrenze und `adb push`. Ein abweichender oder manipulierter Archiveintrag führt zum Abbruch ohne Gerätezugriff. Kein Rollback jenseits der Sicherung; Konflikte je Datei werden nicht erkannt und nicht gemeldet.

## Sicherheitsplan

- **Keine Shell:** Argumente werden ausschließlich über `ProcessStartInfo.ArgumentList` übergeben (`UseShellExecute = false`), nie über eine Befehlszeile. Seriennummern, Hosts, Paketnamen und Gerätepfade werden vorher gegen feste Muster geprüft; `..`-Segmente sind unzulässig.
- **Kein Polling, keine Wiederholung:** genau ein Aufruf je Aktion; `adb start-server`/`kill-server` werden nicht verwendet.
- **Begrenzte Laufzeit und Ausgabe:** 30 s je Kommando, 30 min je Transfer, 10 min je Installation; maximal 64 KiB erfasste Ausgabe; bei Abbruch oder Zeitüberschreitung wird der Prozessbaum beendet (`Kill(entireProcessTree: true)`).
- **Kein mitgeliefertes ADB, kein Download, keine Installation** von Fremdsoftware durch das Werkzeug.
- **TCP-ADB-Warnung:** kabelloses ADB (Pairing-Code, Ports 5555/41234) ist im lokalen Netz unverschlüsselt; die Oberfläche weist darauf hin und verlangt eine bewusste Aktion.
- **Bestätigung vor Schreiben:** Installation, Wiederherstellung und jede Überschreibung sind an eine ausdrückliche Nutzeraktion gebunden; die Wiederherstellung zusätzlich an die geprüfte Dateizahl und eine Sicherung.
- **Inhaltsarme Protokollierung:** das Journal erhält nur feste Codes (`AdbBackup*`, `AdbRestore*`, `AdbInstall*`) mit UTC-Zeit und Schweregrad – keine Seriennummern, IP-Adressen, Pairing-Codes oder Rohausgaben von `adb`.
- **Schutz der lokalen Ablage:** Archive landen nur an vom Nutzer gewählten, absolut angegebenen `.zip`-Pfaden; ein vorhandenes Ziel wird nicht überschrieben.

## Nachweisstand (08.12.2026)

| Kriterium | Nachweis | Status |
| --- | --- | --- |
| M9-1 | `tests/Kodimans.FireTv.Tests`: Werkzeugsuche (gültig/relativ/Batch/fehlend/PATH), Versionsparser, Geräteliste, `ToString()` ohne Seriennummer; Live-Lauf `-- --live` findet `adb.exe`, Version 1.0.41, 0 Geräte | **erfüllt (ohne Gerät)** |
| M9-2 | Klassifizierungstests für Fire OS, Android, Vega-verdächtig (ohne SDK-Level) und leere Eigenschaften; Wertbegrenzung überlanger Eigenschaften | **erfüllt (ohne Gerät)** |
| M9-3 | APK-Inspektor (ABIs, Hash, Nicht-ZIP, fehlende Datei, falsche Endung); Auswertung aller dokumentierten `adb install`-Marker | **erfüllt (ohne Gerät)** |
| M9-4 | Sicherung mit simuliertem Pull: Archiv verifizierbar, Ziel nicht überschrieben, kein Archiv nach Fehlversuch, temporärer Ordner entfernt | **erfüllt (ohne Gerät)** |
| M9-5 | Wiederherstellung: Ablehnung ohne passende Bestätigung, Ablehnung manipulierter Archive ohne Gerätezugriff, Sicherung vor Push, Push-Fehler gemeldet | **erfüllt (ohne Gerät)** |

**Offene Einschränkung:** Am 08.12.2026 war **kein Fire-TV-Gerät angeschlossen** (`adb devices` leer). Paarung, Installation, Pull und Push sind daher nur gegen den deterministischen Testrunner belegt, **nicht** gegen echte Hardware. Diese Lücke wird nicht als Erfolg dargestellt; sie ist in `FORTSETZUNG.md` als nächster Live-Nachweis geführt. Am 08.12.2026 von `Kodiman_Himself` ausdrücklich **zeitlich zurückgestellt, nicht gestrichen**; der vorbereitete Ablauf liegt in `FORTSETZUNG.md` unter „Gemerkt: Fire-TV-Hardware-Abnahme".

## Nachtrag 08.12.2026: Härtung nach der Umsetzung

- **Feste Fehlerursachen:** `AdbFailureClassifier` ordnet die begrenzte `adb`-Ausgabe in fester Reihenfolge einem `AdbFailureReason` zu (unter anderem `DeviceUnauthorized`, `DeviceOffline`, `PermissionDenied`, `RemotePathMissing`, `InsufficientStorage`, `ServerProblem`, `ConnectionFailed`, `TimedOut`). Je Ursache gibt es genau einen festen deutschen Text; Geräteausgaben werden nicht durchgereicht und nicht journalisiert.
- **Scoped Storage wird benannt:** `AdbUserDataResult`, `AdbKodiBackupResult` und `AdbKodiRestoreResult` tragen die Ursache mit. Verweigert das Gerät den Zugriff auf den Kodi-Ordner, steht in der Oberfläche „Zugriff verweigert“ samt Hinweis auf Scoped Storage – bisher war das fälschlich „Ordner nicht gefunden“.
- **Geräteklassifizierung:** Fire OS wird zusätzlich über den Amazon-Modellcode (`AFT…`) erkannt, wenn Hersteller- und Markenangabe fehlen. Eine Vega-Kennzeichnung (`ro.build.characteristics` oder Modellname) führt auch dann zu „nicht unterstützt“, wenn Android-Eigenschaften vorhanden sind – die Ablehnung hat Vorrang.
- **Tests:** `tests/Kodimans.FireTv.Tests` wuchs von 12 auf 16 Tests (Fehlerursachen, Klassifizierungshärtung, Zugriffsverweigerung bei Sicherung und Wiederherstellung, kabelloses ADB). Die WLAN-Stufen selbst sind in `M10-WLAN-ADB.md` beschrieben.
