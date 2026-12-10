# Sicherheit

Kodi-Dateien, XML, Protokolle, Archive und Netzwerkanfragen sind nicht vertrauenswürdig. Diagnosen arbeiten lesend. Netzwerkermittlung erfolgt nur auf ausdrückliche Anforderung und in freigegebenen Netzen. Zugangsdaten gehören nicht in Logs oder Quellcode. XML-Parser müssen DTD und externe Entitäten verbieten. Vor Restore sind Pfade, Reparse Points, Archivgrößen und Integrität zu prüfen; SHA-256 allein belegt keine Authentizität. Änderungen an produktiven Kodi-Daten erfordern eine ausdrücklich autorisierte Aktion. Keine Telemetrie oder Uploads ohne Einwilligung.

Ein Backup-Writer für ausdrücklich ausgewählte `addon.xml`-Dateien sowie ein `userdata`-Backup- und Wiederherstellungsdienst (`UserDataBackupWriter`/`UserDataBackupVerifier`/`UserDataRestoreService`) sind vorhanden. Die `userdata`-Wiederherstellung prüft **vor dem ersten Schreibvorgang** das gesamte Archiv (Pfade, Längen, SHA-256, UTC-Zeitstempel, Grenzen), bietet mit `InspectAsync` einen Trockenlauf ohne jede Schreibaktion und verlangt bei Konflikten eine ausdrückliche Bestätigung; Zip-Slip-Pfade werden getestet abgewiesen. Grenzen: der Add-on-Writer ist kein vollständiges Backup und prüft Inhalte nicht auf Geheimnisse; Reparse-Prüfungen sind nicht atomar; SHA-256 belegt Korruption, nicht Authentizität. Vor produktiver Einbindung bleiben Vertraulichkeitstests (keine Geheimnisse im Archiv) und einige Fehlerfälle nachzuweisen. Ein Release ist bis zum vollständigen Nachweis der Schutzmaßnahmen ausgeschlossen.

Die Anwendungsprotokollierung ist lokal und inhaltsarm: feste Codes, UTC-Zeitstempel und Schweregrad, keine Pfade, Benutzernamen, Endpunkte, Zugangsdaten oder Ausnahmetexte. Ablage ist `%LOCALAPPDATA%\Kodimans Kodi Tool\logs`, Rotation auf drei Dateien à 256 KiB, Reparse-Prüfung des Protokollverzeichnisses best effort. Das Protokoll ist keine Telemetrie, wird nicht übertragen und belegt keine Abnahme. Grenzen: kein prozessübergreifendes Schreibrecht, nicht atomare Rotation, und ein Journalausfall wird nur im Speicher vermerkt. Nicht behoben und offen sind Fehlerfälle der modalen Ordnerauswahl in Umgebungen ohne interaktiven Desktop.

Zugangsdaten des Kodi-Webservers (HTTP-Basic, Port 8080) liegen nur als DPAPI-Blob des angemeldeten Benutzers vor; Klartext existiert ausschließlich im Arbeitsspeicher. Am 08.12.2026 wurde ein exponiertes Webserver-Passwort rotiert: über `Settings.SetSettingValue` für `services.webserverpassword` mit einem zufällig erzeugten Wert, geprüft durch `HTTP 401` ohne und `HTTP 200` mit dem neuen Passwort (kein Kodi-Neustart nötig). Eine Gegenprobe bestätigt, dass keine Datei in `%LOCALAPPDATA%\Kodimans Kodi Tool` das Passwort im Klartext enthält. Grenze: Port 9090 prüft die Anmeldung bei Kodi 21.3 nicht — wer ihn im Netz erreicht, kann dort ohne Zugangsdaten JSON-RPC absetzen; das Rotieren des Webserver-Passworts ändert daran nichts. Ein Rotationswerkzeug gehört nicht ins Produkt: `Settings.SetSettingValue` für Zugangsdaten wird von der Anwendung bewusst nie aufgerufen, und die Freigabeliste der Live-Steuerung bleibt unverändert. Die Prüfwerkzeuge selbst liegen seit dem 08.12.2026 versioniert unter `scripts/live/` vor: ohne Geräteadresse als Vorgabewert (Ziel ist Pflichtparameter), ohne Passwort im Quelltext, und die Rotation legt den neuen Wert nur in die Zwischenablage und gibt ihn nicht auf der Konsole aus. Vor einer Veröffentlichung sind die privaten Geräteangaben (Adresse, Rechnername) zu entfernen — im Arbeitsstand **und** in der Historie; Prüfskript und Ablauf stehen in `docs/VOR-VEROEFFENTLICHUNG.md`.

## ADB und Fire TV (M9, WLAN-Stufen M10)

ADB wird **nicht heruntergeladen und nicht installiert**: verwendet wird ausschließlich eine vorhandene `adb.exe` aus dem Android SDK (Platform-Tools), dem `PATH` oder aus einem `platform-tools`-Ordner direkt neben dem Programm, Mindestversion 1.0.39. Die veröffentlichte MSI enthält aus Lizenzgründen kein Google-Platform-Tools-Paket; wer ADB mitinstallieren will, bettet beim eigenen Build mit `scripts/build-installer.ps1 -AdbDirectory <Ordner>` einen lokalen Platform-Tools-Ordner ein (Kopie aus dem eigenen SDK, kein Download). Nur Fire OS (Android-basiert) und Android unterstützen ADB; Fire-TV-Geräte mit **Vega OS** (z. B. Fire TV Stick 4K Select) bieten kein ADB, werden als „nicht unterstützt“ gemeldet und erhalten keine Umgehung.

Schutzmaßnahmen: Aufrufe erfolgen ausschließlich über `ProcessStartInfo.ArgumentList` (`UseShellExecute = false`), also ohne Shell und ohne Befehlszeilen-Verkettung; Seriennummern, Hosts, Paketnamen und Gerätepfade werden gegen feste Muster geprüft (`..` unzulässig). Je Aktion genau ein Aufruf ohne Wiederholung oder Polling; Zeitlimits 30 s (Kommando), 30 min (Transfer), 10 min (Installation); erfasste Ausgabe auf 64 KiB begrenzt; bei Abbruch wird der Prozessbaum beendet. Schreibende Aktionen (Installation, Wiederherstellung) sind an eine ausdrückliche Nutzeraktion gebunden; die Wiederherstellung zusätzlich an die geprüfte Dateizahl und eine vorherige Sicherung des Gerätestands. Seriennummern werden nur gekürzt angezeigt; Adressen, Pairing-Codes und Rohausgaben von `adb` gelangen nicht in das Journal (feste Codes `AdbBackup*`, `AdbRestore*`, `AdbInstall*`).

Grenzen: kabelloses ADB über IP und Port ist im lokalen Netz unverschlüsselt; die Oberfläche weist darauf hin. Es gibt kein `force-stop` (Kodi am Gerät schließen), keine Konflikterkennung je Datei und keinen Rollback jenseits der angelegten Sicherung. Scoped Storage neuerer Fire-OS-Versionen kann das Schreiben ablehnen (`FailedPush`) oder schon den Lesezugriff verweigern; beides wird als feste Ursache (`AdbFailureReason.PermissionDenied`) gemeldet und nicht als „Ordner fehlt“ ausgegeben. Die Prüfsumme einer APK belegt Unversehrtheit, nicht Herkunft oder Signatur. Ohne angeschlossenes Gerät ist keine Aussage über echte Hardware möglich.

## Kabelloses ADB über WLAN (M10)

Drei getrennte Stufen, jede nur auf ausdrückliche Nutzeraktion und je einmal: `adb tcpip` (nur bei über USB autorisiertem, ausgewähltem Gerät), `adb pair` (sechsstelliger Code als eigenes Argument, Port 1–65535) und `adb connect`/`adb disconnect`. Es gibt kein automatisches Verbinden, kein Wiederverbinden, keine Portfreigabe und keinen Broadcast. Die seit M13 eigenständige Gerätesuche im lokalen Netz ist ein **eigener** Vorgang: Sie verbindet nichts und ist im Abschnitt „Gerätesuche im lokalen Netz“ beschrieben.

Schutzmaßnahmen: IP-Adresse, Port und Kopplungscode liegen ausschließlich im Arbeitsspeicher des Fensters; sie werden nicht gespeichert, nicht in Dateien geschrieben und nicht journalisiert (keine Journalcodes für Netzstufen). Der Kopplungscode wird nach dem Versuch aus dem Feld entfernt. Eine bestätigte Verbindung (`connected to …`) belegt nur die Antwort des ADB-Dienstes auf der eingegebenen Adresse, nicht Identität oder Echtheit des Geräts.

Grenzen: ADB über TCP ist unverschlüsselt und unauthentifiziert; wer den Port im selben Netz erreichen kann, kann Befehle absetzen. Die Umstellung per `tcpip` endet in der Regel mit einem Neustart des Geräts. Koppeln setzt Android 11 oder neuer voraus (Fire OS 8); Fire OS 7 kennt nur den Weg über Kabel. Ein Live-Nachweis gegen echte Hardware steht aus.

## Fernbedienung über ADB (M11)

Ein Tastendruck am Fire TV ist Fernsteuerung: er kann alles auslösen, was ein Mensch am Gerät auslösen könnte — Käufe bestätigen, Einstellungen ändern, Anwendungen starten. Deshalb ist die Tastenliste **geschlossen** (`AdbKey` mit 14 Einträgen und festen Android-Keycodes) und enthält bewusst **kein** `Power`, kein Zurücksetzen, kein Entsperren und kein Tippen auf Koordinaten. Eine freie Zahl, ein Tastenname aus einer Datei oder eine Zeichenkette aus der Oberfläche wird nie zu einem Argument; ein undefinierter Aufzählungswert wirft.

Schutzmaßnahmen: ein Aufruf = genau ein Prozessstart ohne Shell, ohne Wiederholung, ohne Halten und ohne Makro, mit dem Zeitlimit für Einzelbefehle (30 s) und begrenzter Ausgabe. Erfolg gilt nur bei Rückgabewert 0 **und** ohne Fehlermarker in der Ausgabe; Rohausgaben werden nie angezeigt. Texteingabe: 1–64 Zeichen druckbares ASCII **ohne** `%`, Leerzeichen wird als `%s` übergeben (so erwartet es `adb shell input text`), alles andere wird abgelehnt statt bereinigt. Der Text ist flüchtig: kein Verlauf, keine Datei, kein Journal, keine Wiederholung; das Feld wird nach dem Versuch geleert, und der Status nennt nur „Text gesendet“. Die Fernbedienung ist ausschließlich bei gefundenem `adb.exe` und autorisiertem, ausgewähltem Gerät aktiv.

Grenzen: ein angenommener Befehl belegt nicht, dass eine Anwendung reagiert hat — Bildschirminhalt und Rückmeldung fehlen. Bei kabellosem ADB (M10) ist jeder Tastendruck im lokalen Netz mitlesbar. Kodi selbst wird weiterhin über die JSON-RPC-Sitzung gesteuert (M7), nicht über Tastendrücke. Ein Live-Nachweis gegen echte Hardware steht aus.

## Vega-Diagnose (M12, Entscheidung E1 = a)

Die Diagnose ist **passiv**: Sie öffnet zu genau der ausdrücklich eingegebenen Adresse und dem eingegebenen Port **eine** TCP-Verbindung mit Zeitlimit (4 s Verbindung, 750 ms Lesen), sendet **kein Byte** und liest höchstens 24 Byte. Die Prüfung selbst sucht nicht im Netz; es gibt keinen Broadcast, keine Portspanne, keine Wiederholung ohne neue Nutzeraktion und keinen Standardport — fehlt der Port, wird nichts geprüft.

Schutzmaßnahmen: Beleg für ADB (Fire OS/Android) ist ausschließlich das dokumentierte Kommandowort `CNXN` am Anfang der Antwort; jeder andere Inhalt bleibt „möglicherweise Vega OS – nicht bestätigt“. Adresse, Port, Empfangsbytes und Gerätekennungen gelangen weder in die Anzeige noch in das Journal (feste Codes `VegaProbe*`); das ViewModel hält die Eingabe nur im Arbeitsspeicher. VDA-Verbindungen, VPKG-Installation, Debug-Protokolle und Kodi-Aktionen sind gesperrt und nennen ihren Grund; das Vega SDK (laut Amazon nur macOS/Ubuntu) wird weder gebündelt noch nachgebaut.

Grenzen: VDA und ADB über TCP nutzen denselben Port (üblicherweise 5555) — ein offener Port beweist kein Vega OS, und eine Antwort belegt keine Geräteidentität. Die Verbindung ist unverschlüsselt. Ohne Vega-Gerät und ohne macOS-/Ubuntu-SDK-Host gibt es keinen Live-Nachweis (M12-8).

## Gerätesuche im lokalen Netz (M13, Entscheidung E2 = b1)

Die Suche ist **eine** Anfrage auf ausdrückliche Aktion: ein UDP-Datagramm `M-SEARCH` an die
SSDP-Gruppe `239.255.255.250:1900` mit `ST: urn:dial-multiscreen-org:service:dial:1`
(Multicast-TTL 2), danach ein festes Zeitfenster von 3 Sekunden. Sie ist **kein** Portscan: es wird
keine Adresse aus einer Spanne ausprobiert, nichts wiederholt, nichts nachgeholt und mit keinem
gefundenen Gerät eine Verbindung aufgebaut.

Schutzmaßnahmen: Antworten werden streng gelesen (höchstens 2048 Byte, 32 Kopfzeilen, keine
Steuerzeichen, Pflichtfeld `ST`), höchstens 32 Kandidaten, doppelte Antworten je Adresse und
Diensttyp werden zusammengefasst. Die Gerätebeschreibung wird **nur auf eigenen Klick** und genau
einmal geladen: ausschließlich `http`, ausschließlich IP-Literal mit ausdrücklichem Port, ohne
Zugangsdaten in der Adresse, ohne Weiterleitung, ohne Cookies, ohne Proxy, höchstens 64 KiB in 4 s.
Übernommen werden nur `friendlyName`, `modelName` und `manufacturer`; DTDs sind verboten, der
XML-Resolver ist abgeschaltet. Adressen, Namen und Modelle werden **nicht gespeichert** und gelangen
**nicht** in das Journal; dort stehen nur die festen Codes `DeviceDiscoveryStarted`,
`DeviceDiscoveryCompleted`, `DeviceDiscoveryCancelled`, `DeviceDiscoveryFailed`,
`DeviceDescriptionLoaded` und `DeviceDescriptionFailed` mit fester Schweregradzuordnung. Die
Übernahme in ein Adressfeld ist ein eigener Befehl; Verbinden und Prüfen bleiben eigene Aktionen.

Grenzen: SSDP bleibt im eigenen Subnetz — eine leere Liste ist kein Beweis für „kein Gerät“.
Adresse, Name und Modell sind Angaben des Absenders und fälschbar; ein Fund ist keine Identität.
DIAL ist bei Fire-TV-Geräten üblich, aber von Amazon nicht als Erkennungsweg dokumentiert: Ein
Gerät ohne DIAL-Ankündigung (möglicherweise Vega OS) wird nicht gefunden. `AFT…`-Modellcode belegt
Fire OS nur als Vermutung; „möglicherweise Vega OS“ bleibt ein Verdacht, weil Windows keine
VDA-Werkzeugkette hat (E1 = a, E5). Ein Live-Nachweis gegen echte Hardware fehlt (M13-8).

