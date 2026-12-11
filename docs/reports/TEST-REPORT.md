# Testbericht – Entwicklungsstand

> **Standhinweis (11.12.2026):** Dieser Bericht wird chronologisch fortgeschrieben; die letzte
> Ergänzung ist „Messstand 11.12.2026 (fünfunddreißigster Teil) – 0.4.4 mit Markenzeichen im
> Fensterinhalt“. Die Zeilen direkt unter dieser Überschrift geben ausschließlich den **ersten**
> Messstand vom 05.12.2026
> wieder und sind seither überholt: Eine Kodi-Instanz wurde inzwischen vielfach live geprüft, und
> die Bewertung „Release blockiert“ gilt nicht mehr. Aktueller Messstand: Version **0.4.4**
> (`README.md`, `CHANGELOG.md`, `docs/releases/0.4.4.md`).

Datum: 05.12.2026. Windows, .NET SDK 10.0.404. Keine Kodi-Version und keine weitere Zielplattform getestet.

- Solution-Release-Build seriell: bestanden, 0 Warnungen, 0 Fehler.
- Lokale Erkennung: sieben automatisierte Prüfungen mit isolierten synthetischen Dateien bestanden; siehe tests/Kodimans.LocalAccess.Tests.
- UI-Interaktion, Netzwerk und echte Kodi-Instanz: nicht durchgeführt.
- Backup, Wiederherstellung, Sicherheits- und vollständige Regressionstests: nicht durchgeführt; Funktionalität fehlt größtenteils.
- Release-Bewertung: blockiert; 0.1.0 ist nicht abnahmefähig.

## Ergänzung: echte portable Testinstallation

05.12.2026: Eine vom Benutzer bereitgestellte portable Windows-Testinstallation unter `test-environment/Kodi` wurde lesend mit `KodiInstallationDetector.DetectAsync` und ausdrücklich ausgewähltem Pfad geprüft. Ergebnis: bestanden; Kodi 21.3 wurde als portable Installation erkannt, einschließlich portablem Userdata-, Add-on- und Datenbankverzeichnis sowie einer Logdatei. Es wurden keine Kodi-Dateien geändert. Geprüft wurde die Detector-API; ein interaktiver UI-Test, JSON-RPC, Fernsteuerung, Sicherung und Wiederherstellung bleiben nicht durchgeführt. Der Testordner ist durch .gitignore ausgeschlossen. Releasebewertung weiterhin blockiert.

## Ergänzung: M1/M2-Arbeitspaket

05.12.2026: Serieller Release-Build bestanden, 0 Warnungen und Fehler; elf isolierte automatisierte Tests bestanden. Diese decken auch unabhängige Fähigkeitszustände, direkte userdata-Auswahl und Konfigurationszeitstempel ab. Bei einem interaktiven Starttest wurde ein Absturz durch eine WPF-TwoWay-Bindung an eine schreibgeschützte Eigenschaft festgestellt und durch OneWay-Bindung behoben. Anschließend wurden Fensterstart und Navigation zum lokalen Explorer per Tastatur beobachtet. Ordnerauswahl, angezeigte echte Scanergebnisse, Abbruch, DPI und vollständiger UI-Test wurden nicht nachgewiesen. Keine neue Kodi-End-to-End-Prüfung. Release weiterhin blockiert.

## Ergänzung: Größen und Themes

05.12.2026: Solution-Release-Build erfolgreich, 0 Warnungen/Fehler. Vierzehn synthetische Tests bestanden; zwei Reparse-Tests wegen fehlender Berechtigung zur Link-Erstellung übersprungen. Vorab-Abbruch geprüft, Abbruch während Dateiarbeit nicht geprüft. Isolierter temporärer Theme-Harness für Standard, Persistenz und ungültige Werte bestanden; nicht dauerhaft im Testprojekt. App-Start und Explorer-Navigation beobachtet, Größenaktion vor Erkennung deaktiviert. Interaktive Auswahl, Größenausgabe, Theme-Umschaltung, DPI und Kontrast nicht geprüft. Release weiterhin blockiert.

## Ergänzung: Store, Theme und echte Oberfläche

05.12.2026: Solution-Release-Build und beide Test-Harnesses bestanden; 25 Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Vier Store-Fälle sind synthetisch; reale Store-App nicht getestet. Der Theme-Harness prüft u. a. Default, Persistenz, ungültige Daten und Abbruch an temporären Dateien. Die WPF-Oberfläche hat die portable Kodi-21.3-Testinstallation über die Ordnerwahl erkannt und die Größenanalyse ausgeführt. Die nachfolgende Korrektur für wiederholte Größenanalysen ist gebaut, aber interaktiv nicht erneut geprüft. UI-Abbruch, Theme-Wechsel, DPI und Kontrast bleiben offen. Release weiterhin blockiert.

## Ergänzung: Profile und Komposition

05.12.2026: Serieller Solution-Build und automatisierte Tests bestanden: 33 Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Berechtigung übersprungen. Sieben Profiltests prüfen gültige/ungültige XML, DTD/XXE, Größenlimit, fehlende Datei, Abbruch und Vertraulichkeit synthetischer Sperrdaten. Ein weiterer Theme-Test prüft Abbruch bei fehlender Datei. App-Build nach deutscher Statusbezeichnung erfolgreich, 0 Warnungen/Fehler. Die WPF-Oberfläche hat die portable Kodi-21.3-Testinstallation erkannt und das Standardprofil lesend angezeigt; die danach geänderte Statusübersetzung ist nicht erneut interaktiv geprüft. UI-Abbruch, echte Store-Daten und Reparse-Tests bleiben offen. Release weiterhin blockiert.

## Ergänzung: XML-Syntax und App-Dienste

05.12.2026: Solution-Release-Build und drei automatisierte Test-Harnesses bestanden: 43 Prüfungen bestanden, zwei Reparse-Link-Fälle mangels Berechtigung übersprungen. Tests beinhalten fehlerhafte/zu große XML, DTD/XXE, Geheimnisschutz, verschachtelte Sperrdaten in Profilnamen und App-Testdoubles für laufenden Abbruch. Die XML-Syntaxprüfung wurde über die Oberfläche mit der portablen Kodi-21.3-Testinstallation lesend ausgeführt. Syntaxprüfung belegt keine Kodi-semantische Gültigkeit. Release weiterhin blockiert.

## Ergänzung: Add-on-Inventar und UI

05.12.2026: Serieller Solution-Build bestanden, 0 Warnungen/Fehler; 51 automatisierte Prüfungen bestanden, zwei symbolische-Link-Tests mangels Berechtigung übersprungen. UI-Test: aus portabler Kodi-21.3-Testinstallation wurden acht lokale Add-on-Manifeste lesend inventarisiert. Hell-/Dunkelumschaltung visuell ausgeführt, Fokusrahmen beobachtet; gekürzte Theme-Beschriftung danach gebaut, nicht erneut visuell geprüft. DPI, kleines Fenster, echte Store-Installation und interaktiver Abbruch bleiben offen. Release blockiert.

## Ergänzung: InstallationOnly und Fehlerpfade

05.12.2026: Solution-Release-Build und drei Test-Harnesses bestanden, 58 Prüfungen bestanden, zwei Reparse-Link-Fälle mangels Berechtigung übersprungen. Synthetische Tests prüfen manuell gewähltes Programmverzeichnis und direkte EXE, getrenntes Profil, fehlende Manifeste/Versionsangaben und datenabhängige UI-Sperren. App-Testdoubles prüfen Abbruch und Fehler für XML und Add-ons. Kein neuer echter Kodi- oder UI-End-to-End-Test in diesem Arbeitspaket. Release weiterhin blockiert.

## Ergänzung: Fähigkeiten und Mehrfachinstallationen

05.12.2026: Solution-Release-Build und drei Harnesses bestanden, 66 Prüfungen bestanden, zwei Reparse-Link-Fälle mangels Berechtigung übersprungen. Synthetische Fälle decken mehrere portable Installationen, Datenpfad-Deduplizierung in beiden Reihenfolgen, mehrere Standardprogramme mit gemeinsamem Profil und einmalige Folgeprüfung ab. Die vorsichtige Fähigkeitsansicht wurde in der WPF-Oberfläche mit der portablen Kodi-21.3-Testinstallation angezeigt. Keine RPC- oder Gerätefähigkeiten getestet. Release weiterhin blockiert.

## Ergänzung: Unterprofile und Separatoren

05.12.2026: Solution-Release-Build erfolgreich, 0 Warnungen/Fehler. Erster Testlauf hatte zwei fehlschlagende synthetische Fixture-Vergleiche durch gemischte Pfadtrenner; nach Korrektur der Fixture-Pfade wurden alle drei Test-Harnesses erneut ausgeführt: 73 bestanden, zwei Reparse-Link-Fälle mangels Berechtigung übersprungen. Unterprofile, Status und deduplizierte Folgeaktionen ausschließlich mit synthetischen Testdaten geprüft; keine echte Unterprofil- oder UI-Prüfung für diese Änderung. Release weiterhin blockiert.

## Ergänzung: Pfadverweise und UI-Status

05.12.2026: Serieller Solution-Build erfolgreich, 0 Warnungen/Fehler; 73 Prüfungen bestanden, fünf Reparse-Link-Fälle mangels Link-Erstellungsrecht übersprungen. Der Ausgangsstatus ist im UI-Automation-Baum sichtbar. Screenreader, kleines Fenster, hohe DPI und Windows-Hochkontrast nicht nachgewiesen; Verkleinerungsversuch hat die Größe nicht nachweislich geändert. Keine neue echte Kodi-End-to-End-Prüfung. Release blockiert.

## Ergänzung: Mehrfachauswahl und Pfadprüfung

06.12.2026: Serieller Solution-Release-Build und alle drei Test-Harnesses bestanden; 0 Build-Warnungen und -Fehler. Neue synthetische Tests prüfen mehrere ausgewählte Wurzeln, fehlende Pfade, Abbruch, Deduplizierung, Entfernen und Leeren sowie veraltete Ergebnisse. Fünf Reparse-Tests wurden übersprungen, weil symbolische Links in dieser Umgebung nicht erstellt werden konnten. Die neue Oberfläche wurde nicht interaktiv geprüft; die Reparse-Prüfung bleibt nicht atomar. Release weiterhin blockiert.

## Ergänzung: Quellenstruktur

06.12.2026: Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests konnten nicht ausgeführt werden. Synthetische Fälle decken direkte Kategorienzählung, unbekannte und doppelte Kategorien, sensible Inhalte, ungültiges XML, DTD, Größenlimit, fehlende Datei, Abbruch, Profil-Deduplizierung und Dienstfehler ab. Interaktiver Test am portablen Kodi-Testprofil: Quellenaktion meldet fehlende sources.xml korrekt; keine echte vorhandene Quelldatei interaktiv geprüft. Mehrfachauswahl wurde mit zwei Ordnern desselben Testprofils interaktiv geprüft. Release blockiert.

## Ergänzung: Logübersicht

06.12.2026: Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests konnten nicht ausgeführt werden. Synthetische Tests prüfen beide festen Logdateien, Kodi-21-Präfixe, sensible Inhalte, Lesegrenzen, fehlende Dateien, Abbruch, Deduplizierung und Dienstfehler. Interaktiver Test am portablen Kodi-Testprofil: kodi.log ausgewertet, kodi.old.log als fehlend gemeldet; nur Zählwerte ausgegeben. Andere Formate und Dateiteile über den Grenzen bleiben unberücksichtigt; gleichzeitige Änderungen sind nicht vollständig erkennbar. Release blockiert.

## Ergänzung: Ereignisprotokoll, Verbindung und Diagnosegrundlage

06.12.2026: Erster Solution-Build scheiterte an gesperrten DLLs im regulären Ausgabeordner. Nach Umstellung des Testskripts auf den isolierten Git-ignorierten Artefaktordner bestanden serieller Release-Build und sechs Testprogramme mit 0 Warnungen/Fehlern. Fünf symbolische Linktests wurden übersprungen. Neue Tests decken feste Ereigniscodes, Begrenzung und Nebenläufigkeit, JSON-RPC-Ping/ID/Timeout/Abbruch/Antwortgröße und URL-Validierung sowie unsichere beziehungsweise unvollständige Logbeobachtungen ab. Netzwerkfälle nutzen ausschließlich HTTP-Doubles, kein echter Kodi-Endpunkt wurde geprüft. Interaktiv wurde die neue Verbindungsseite und die Ablehnung einer leeren Adresse überprüft; kein Netzwerkzugriff. Health-Regeln bislang ohne UI-Integration. Release blockiert.

## Ergänzung: Dateisystem-Provider, Add-on-Graph und Manifest

06.12.2026: Isolierter serieller Release-Build und acht Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Neue synthetische Tests decken Provider-Zugriffsfehler, Reparse-Vorfahren, Logbeobachtungen, begrenzte Abhängigkeitsgraphen inklusive optionaler Kanten und Zyklen sowie restriktive Manifestpfade, Größen und SHA-256-Format ab. Graph- und Logansicht wurden per App-Diensttests, nicht interaktiv gegen Kodi überprüft. Die Manifestprüfung öffnet keine Archive und beweist weder Hashinhalt noch Authentizität oder sichere Extraktion. Release blockiert.

## Ergänzung: Authentifizierung und lokaler Kodi-Test

06.12.2026: Isolierter Release-Build und acht Testprogramme bestanden; 0 Warnungen/Fehler, fünf symbolische Linktests übersprungen. Neue Tests decken einmalige HTTP-Basic-Anmeldung, Passwortfeld, Mindestversions-Teilmengen und eingeschränkte addon.xml-Sicherung inklusive SHA-256 und Überschreibschutz ab. Echter Test mit temporär konfigurierter portabler Kodi-21.3-Installation über 127.0.0.1: Zugriff ohne bzw. mit falschen Testdaten verweigert, mit temporären Testdaten Pong. Kodi beendet, ursprüngliche guisettings.xml wiederhergestellt und deaktivierter Webserver überprüft. Beschränkte Security-Quellprüfung (Scan 652a3933-d710-4281-98ef-f82709f0e944) ist keine vollständige Sicherheits- oder Releaseabnahme; Backup-Writer benötigt vor Einbindung eine sichere Pfadgrenze.

## Ergänzung: Archivprüfung und Navigation

06.12.2026: Isolierter Release-Build und neun Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests übersprungen. Synthetische Fälle decken Archivmanipulation, Grenzen, Mehrdeutigkeiten, Providerfehler, bereinigte Ausnahmeausgaben und Navigationsberechtigungen einschließlich widersprüchlicher JSON-Felder ab. Ein erster echter Kodi-21.3-Test sendete keinen Befehl, weil das Berechtigungsfeld unerwartet großgeschrieben war. Nach Korrektur bestätigte Kodi die `Input.Up`-RPC-Anfrage mit `OK`; keine visuelle Bedienwirkung geprüft. Temporäre Testeinstellungen wurden wiederhergestellt, Kodi beendet und Webserver deaktiviert. Sicherheits- und Releaseabnahme bleiben offen.

Die Navigationsoberfläche wurde später mit App-Diensttests und im Ausgangszustand visuell geprüft: Aktionen vor Fähigkeitenprüfung deaktiviert. Eine zunächst schlecht lesbare Anmeldebeschriftung wurde korrigiert, der App-Build erneut ohne Warnungen/Fehler ausgeführt und die Beschriftung visuell überprüft. Kein UI-Ende-zu-Ende-Test mit Kodi; die reale `Input.Up`-Prüfung erfolgte direkt über den Transport.

## Ergänzung: Geräteprofile und Wiedergabe

06.12.2026: Erster Build durch Compilerfehler in neuem Profiltest fehlgeschlagen; nach Korrektur isolierter Release-Build und zehn Testprogramme erfolgreich, 0 Warnungen/Fehler; fünf symbolische Linktests übersprungen. Synthetische Tests prüfen Profilpersistenz, Validierung/Abbruch, Wechsel, Wiedergabezustände und reine Restore-Vorschaumetadaten. Echter Kodi-21.3-Test: keine aktiven Player korrekt gemeldet, Ping/Authentifizierung und Input.Up erneut bestätigt; keine Wiedergabe mit aktivem Medium geprüft. Die Netzwerkseite wurde im Ausgangszustand visuell betrachtet, aber nicht mit Kodi Ende zu Ende bedient. Kodi beendet und ursprüngliche Testeinstellungen wiederhergestellt. Release blockiert.

## Ergänzung: M1-Fehlerpfad und Diagnosejournal (06.12.2026)

06.12.2026: Der globale Fehlerpfad der Oberfläche und ein persistentes, inhaltsarmes Diagnosejournal wurden ergänzt (Ausnahmen aus Dispatcher, nicht beobachteten Aufgaben und AppDomain auf feste Codes; Dateijournal mit UTC-Zeitstempel, Schweregrad und Code, Rotation 256 KiB auf drei Dateien). Gemessene Prüfungen: Solution-Release-Build 0 Warnungen/0 Fehler; `dotnet test tests/Kodimans.UnitTests -c Release` 100 Tests, 100 erfolgreich, 0 fehlgeschlagen (25 neue Tests für Fehlerklassifikation, Journalanbindung und Dateijournal inklusive Rotation, Parallelschreiben und Grenzwerten); `scripts/test.ps1` Exit 0 mit 184 PASS und 0 FAIL; `dotnet format --verify-no-changes` ohne Befund.

Live-Prüfung der laufenden Anwendung (Release-Build, Benutzerprofil): Der Start erzeugte `2026-12-06T15:07:31.872Z INFORMATION ApplicationStarted`; ein per UI-Automation ausgelöster Klick auf „Bekannte Orte und Auswahl prüfen“ erzeugte `LocalScanStarted` und `LocalScanCompleted` (Status „Prüfung abgeschlossen: 0 Ergebnis(se), 2 Hinweis(e)“); sauberes Schließen erzeugte `ApplicationStopped`. Datei: `%LOCALAPPDATA%\Kodimans All In One Tool\logs\diagnostics.log`, Inhalt ausschließlich Code, Zeitstempel und Schweregrad.

Befund und offener Fehlerfall: Die modale Ordnerauswahl (`OpenFolderDialog`) blockiert in dieser Automationssitzung den Oberflächenthread; das Hauptfenster ließ sich danach nicht mehr über `CloseMainWindow` schließen, es entstand kein `ApplicationStopped`, und die Instanz musste mit `Stop-Process -Force` beendet werden. Der Dialog war weder sichtbar noch als Fenster automatisierbar. Anschließend wurde das Hauptfenster als Besitzer gesetzt (kleine Korrektur); das Blockieren blieb in dieser Sitzung reproduzierbar. Die Ursache ist nicht abschließend geklärt (Common-Item-Dialog ohne interaktive Desktop-Interaktion); eine interaktive Prüfung durch Kodiman_Himself steht aus.

Nicht geprüft: Auslösen einer echten unbehandelten UI-Ausnahme im laufenden Prozess (nur durch Unit-Tests belegt), Screenreader-/Barrierefreiheitsprüfung, Journalausfall im laufenden Prozess. Die Kodi-Testinstallation `test-environment/Kodi` wurde in diesem Arbeitspaket nicht geöffnet; es wurden keine Kodi-Daten gelesen oder verändert. Release-Bewertung bleibt blockiert.

## Ergänzung: WebSocket-Notifications als M3-Grundlage (06.12.2026)

06.12.2026: Ein begrenzter Lesesaustausch für JSON-RPC-Notifications wurde ergänzt (`KodiWebSocketEndpoint`, `KodiNotificationParser`, `KodiNotification`, `KodiWebSocketNotificationClient`); es gibt weiterhin keine Discovery, keinen Verbindungsaufbau aus der Oberfläche und keine Geräteverwaltung im Betrieb. Gemessene Prüfungen: `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler; `dotnet test tests\Kodimans.UnitTests -c Release` → 171 Tests, 171 erfolgreich, 0 fehlgeschlagen (71 neue Tests); `dotnet test KodimansAllInOne.slnx -c Release` → 171 Unit- und 1 UI-Test erfolgreich; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet format KodimansAllInOne.slnx --verify-no-changes` → ohne Befund.

Nachweisart: Alle neuen Tests laufen gegen echte TCP- und WebSocket-Sitzungen auf `127.0.0.1`. Der Helfer `LoopbackWebSocketServer` führt den HTTP-Upgrade-Handshake mit eigener `Sec-WebSocket-Accept`-Berechnung und stellt die serverseitige Sitzung über `WebSocket.CreateFromStream` bereit; damit werden Fragmentierung, mehrere Nachrichten, Binärframes, Größenüberschreitung, Schließen durch den Server, Basic-Kopfzeile, fehlende Kopfzeile, 401-Handshake, verweigerter Port und Zeitlimit geprüft. Es wurde kein echtes Kodi-Gerät kontaktiert.

Befund: `System.Text.Json` beendet die Verarbeitung ungültiger UTF-8-Folgen in Feldnamen mit `InvalidOperationException` (`DecoderFallbackException`) statt mit `JsonException`; der erste Testlauf schlug dadurch fehl. Der Parser behandelt nun beide Fälle als Ablehnung, ohne Ausnahme nach außen. Zweiter Fehlgriff im Test selbst: ein als „nicht ASCII“ gedachter Methodenname enthielt nur ASCII-Zeichen; der Fall nutzt jetzt „Spieler.Ändern“.

Nicht geprüft: Verhalten von Kodi 21.3 bei echten Notifications, Verhalten gegenüber Add-ons mit `params: null`, zusätzlichen Feldern oder Nicht-ASCII-Methodennamen, Wiederaufbau nach Verbindungsabbruch, Gleichzeitigkeit mehrerer Sitzungen. Die Kodi-Testinstallation wurde nicht geöffnet; es wurden keine Kodi-Daten berührt. M3 bleibt offen, Release-Bewertung bleibt blockiert.

## Ergänzung: Live-Verifikation der WebSocket-Grundlage gegen Kodi 21.3 (06.12.2026)

Vorgehen: Die portable Testinstallation `test-environment/Kodi` (Kodi 21.3) wurde mit `kodi.exe -p` gestartet; ausschließlich über `portable_data/userdata` gearbeitet. `guisettings.xml` wurde vor jedem Eingriff bytegenau gesichert und nach dem Lauf aus dieser Sicherung zurückgeschrieben (SHA-256 vorher und nachher `4A8993D6…13E0D6`), Mute wurde auf den Ausgangswert zurückgesetzt und Kodi über `Application.Quit` beendet. Es wurden keine produktiven Kodi-Daten verändert. Der Live-Lauf erfolgte über den manuellen Harness `dotnet run --project tests\Kodimans.Network.Tests -- --live ws://127.0.0.1:9090 --raw`.

Befunde zur Testumgebung: Kodi ignoriert `portable_data` ohne den Schalter `-p` und legt dann ein Profil unter `%APPDATA%\Kodi` an (in dieser Sitzung versehentlich geschehen, Verzeichnis blieb nach dem Umbau auf `-p` ungenutzt stehen). In `guisettings.xml` bedeutet `default="true"` „Wert entspricht dem Standard“; der Elementinhalt wird dann ignoriert, ein direktes Eintragen von `services.webserver` ist deshalb wirkungslos. Der HTTP-Webserver (Port 8080) blieb in dieser Sitzung aus: Das Aktivieren über `Settings.SetSettingValue` löst einen modalen Bestätigungsdialog aus, der in der Automationssitzung nicht bedienbar war (Tastatureingaben erreichten Kodi nicht). Der Dienst auf Port 9090 bietet dagegen beides: rohes JSON-RPC (JSON-Zeile mit `\n`, Antworten ohne Trennzeichen) und einen echten WebSocket-Upgrade (`101 Switching Protocols` mit korrektem `Sec-WebSocket-Accept`).

Ergebnis des Live-Laufs: Verbindungsaufbau `Connected`; selbst ausgelöste Notification `Other.live` (aus `JSONRPC.NotifyAll`) wurde als gültige Notification übernommen; `Application.SetMute` erzeugte zweimal `Application.OnVolumeChanged` (`muted: true`, danach `false`); `Application.Quit` lieferte zuerst `System.OnQuit` und beendete danach die Sitzung (`TransportError`). Alle Live-Prüfungen bestanden.

Gefundene und behobene Fehler: (1) Der Harness las Rohantworten zeilenweise, Kodi sendet sie jedoch ohne Zeilenumbruch – ersetzt durch einen Reader mit Klammerzählung. (2) `Other.a3-live` aus `JSONRPC.NotifyAll` ist ein formal ungültiger Methodenname (Bindestrich); der Client brach daraufhin die Sitzung ab. Da Kodi solche freien Namen legitim erzeugt, werden formal unpassende Textnachrichten jetzt verworfen, ohne die Sitzung zu beenden; Binärframes, Übergröße und Transportfehler beenden sie weiterhin. Der zugehörige Unit-Test wurde auf das neue Verhalten umgestellt und um einen Fall mit freiem Methodennamen ergänzt. (3) Der Live-Test zum Herunterfahren war zu streng und erwartete das Sitzungsende ohne die vorangehende `System.OnQuit`-Notification.

Messstand nach dem Live-Lauf: `dotnet test tests\Kodimans.UnitTests -c Release` → 172 Tests, 172 erfolgreich; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund.

Nicht geprüft: WebSocket und Basic-Authentifizierung gegen den Kodi-HTTP-Webserver (`ws://…:8080/jsonrpc`), weil sich der Webserver in dieser Sitzung nicht aktivieren ließ; Verhalten von Add-ons mit `params: null`, zusätzlichen Feldern oder Nicht-ASCII-Methodennamen; Wiederaufbau nach Abbruch, mehrere gleichzeitige Sitzungen, Anbindung an `DeviceStore` oder Oberfläche. M3 bleibt fachlich offen, die Netzwerkebene ist nun aber gegen ein echtes Kodi belegt.


## Ergänzung: mDNS-Ergebnisse in der Oberfläche

06.12.2026: Die Netzwerkseite bietet eine ausdrücklich gestartete, abbrechbare mDNS-Suche mit Trefferliste und einer Adressübernahme nur auf Befehl. Geprüft wurde ausschließlich mit Testdoubles: `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test KodimansAllInOne.sln -c Release --no-build` → 223 Unit-Tests und 1 UI-Test erfolgreich, 0 Fehler; `scripts\test.ps1` → Exit 0, 189 `PASS`, 0 `FAIL` (fünf neue App-Diensttests); `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund. Kein Test sendet Multicast oder spricht ein externes Netzwerkziel an.

Der erste Testlauf schlug einmal fehl, weil eine Prüfung den früheren Statustext erwartete („Verbindung testen“ statt „Verbindungstest starten“); nach Anpassung der Erwartung an den tatsächlichen Text bestanden alle Prüfungen. Ein fehlerhafter Schreibvorgang eines Werkzeugs zerstörte zwischenzeitlich die Zeilenenden von `tests/Kodimans.App.Tests/Program.cs`; die Datei wurde aus dem letzten Commit wiederhergestellt und die Testfälle erneut eingefügt, anschließend erneut gebaut und geprüft.

Nicht geprüft: interaktive Bedienung der neuen Schaltflächen, Auswahlliste, Fokusführung, Live-Region für Screenreader, kleines Fenster und hohe DPI; ein Bildschirmfoto wurde aufgenommen, aber nicht ausgewertet. Die Release-Anwendung startete und lief ohne Absturz, die Seite wurde dabei nicht gezielt bedient. Ebenso ungeprüft bleiben eine echte mDNS-Antwort eines Kodi-Geräts (die portable Kodi-21.3-Testinstallation meldet keinen Dienst), IPv6-Multicast, TXT-Auswertung, die Übernahme von Treffern in `DeviceStore` oder Geräteprofile sowie jede automatische Verbindung. Ein Fund belegt weiterhin nur die Meldung im Netz. M3 bleibt offen, kein Release.


## 07.12.2026: Umbenennung auf „Kodimans Kodi Tool“ samt Übernahme des Altbestands

Geprüft wurde die Umbenennung des sichtbaren Produktnamens und die einmalige Übernahme des Datenverzeichnisses im Benutzerprofil. Neue Quelle `src/Kodimans.App/AppPaths.cs` (Anzeigename, Ordnername, alter Ordnername, Einstellungs-, Geräteprofil- und Protokollpfad); `App.DefaultLogDirectory`, `ThemeSettings` und `KodiProfileStorage` nutzen sie statt eigener Pfadzusammenbauten. `App.OnStartup` ruft `AppPaths.EnsureLocalDataDirectory()` nach `base.OnStartup(e)` und damit vor dem ersten Dateizugriff auf. Geändert wurden Fenstertitel, Seitenleistenkopf, Untertitel der Über-Seite, `<Product>` in `Directory.Build.props`, README sowie die Pfadangaben in `ARCHITECTURE.md` und `SECURITY.md`; Solution-Dateien, Namespaces, Assemblynamen und die DPAPI-Entropie bleiben bewusst unverändert.

Neuer Harness `tests/Kodimans.AppPaths.Tests` mit 9 Prüfungen: Name und Ablagepfade, vollständige Übernahme (Einstellung, Geräteprofile, Protokoll), keine zweite Übernahme bei vorhandenem Ziel, folgenlose fehlende Quelle, kein Datenverlust bei gesperrter Datei (Kopier-Rückfall), Benutzbarkeit des übernommenen Verzeichnisses, Aufruf im Startpfad vor dem ersten Dateizugriff, keine Namensreste in Quellen und Projektdateien, formale Prüfung des Anzeigenamens. Der Harness ist in `scripts/test.ps1` und in `KodimansAllInOne.sln`/`.slnx` eingetragen; `tests/Kodimans.Theme.Tests` kompiliert `AppPaths.cs` mit. Der UI-Test prüft zusätzlich, dass der Fenstertitel „Kodimans Kodi Tool“ enthält.

Messstand: `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test KodimansAllInOne.sln -c Release` → 223 Unit-Tests und 1 UI-Test bestanden, 0 Fehler; `scripts\test.ps1` → Exit 0 mit 214 `PASS`, 0 `FAIL` (vorher 205); `dotnet format KodimansAllInOne.sln --verify-no-changes` ohne Befund.

Live-Prüfung in der Benutzerumgebung: Vor dem Lauf vorhanden war `%LOCALAPPDATA%\Kodimans All In One Tool` mit einer Datei `logs\diagnostics.log` (1 026 Byte; Sicherung in `artifacts\migration-backup`, nach der Prüfung gelöscht). Nach dem realen Start der Release-Anwendung war der alte Ordner nicht mehr vorhanden, der neue Ordner `%LOCALAPPDATA%\Kodimans Kodi Tool` enthielt `logs\diagnostics.log` mit 1 197 Byte; der Altinhalt war vollständig enthalten (erste Zeile `2026-12-06T16:42:42.276Z INFORMATION ApplicationStarted`), die neue Instanz schrieb daran weiter (letzte Zeile `2026-12-07T04:08:01.843Z ApplicationStopped`, 21 Zeilen). Der Fenstertitel der laufenden Anwendung lautete `Kodimans Kodi Tool – Development`.

Fehlschlag und Ursache: Der erste `dotnet test`-Lauf meldete einen Fehler, weil der UI-Test per `FindAppExecutable` die erste gefundene `Kodimans.App.exe` startete — die Debug-Ausgabe von 04:48 Uhr, also einen Stand vor der Umbenennung — und der frische Release-Build von 05:01 Uhr ungenutzt blieb. Der Test prüfte damit veralteten Code; die gestartete Alt-Anwendung blieb als Prozess zurück. Behoben durch Auswahl der jüngsten `Kodimans.App.exe` in allen Kandidatenverzeichnissen; der anschließende Lauf bestand.

Nicht geprüft: Fehlerfälle der Übernahme bei fehlenden Rechten oder Reparse Points im Altordner, gleichzeitiger Zugriff eines zweiten Prozesses, Aufräumen eines liegen gebliebenen Altordners sowie die tatsächliche Anzeige der Dateieigenschaften der Exe im Explorer. Die akustische Live-Region-Prüfung, die interaktive Abnahme mit einem mDNS-fähigen Kodi und die verbleibenden M3-Punkte bleiben offen. Kein Release.


## 07.12.2026: Sitzungsereignisse im Journal und erfolgreicher Wiederaufbau (A15)

Geprüft wurden drei Punkte aus dem offenen Stand von A15: das Protokollieren von Sitzungsereignissen, der Wiederaufbau, der tatsächlich wieder verbindet, und genau eine Sitzung je Fenster.

Synthetisch (Testdoubles): Neun feste `DiagnosticEventCode`-Werte mit Schweregradzuordnung (`NetworkSessionConnected/Disconnected/ReconnectSucceeded/PingAnswered` = `Information`, `NetworkSessionEnded/ConnectFailed/ReconnectFailed/PingEnded` = `Warning`, `NetworkSessionProtocolFailure` = `Error`); `NetworkViewModel` schreibt sie über einen optionalen `DiagnosticEventLog`, den `ShellViewModel` übergibt. Ein xUnit-Test prüft die Zuordnung (273 Unit-Tests gesamt), vier App-Diensttests prüfen Codefolge, Aufbaufehler mit Protokollfehler ohne Wiederaufbau, erfolglosen Wiederaufbau und unbeantworteten Ping als Warnungen sowie die Sperre weiterer Sitzungen je Fenster (77 App-Diensttests).

Live (portable Testinstallation, Kodi 21.3, Windows): Der neue Harness `dotnet run --project tests\Kodimans.App.Tests -c Debug -- --live-reconnect` startete Kodi portabel, verband `ws://127.0.0.1:9090/jsonrpc`, prüfte einen Ping, beendete Kodi hart und startete es erneut. Drei Läufe bestanden mit `EXIT=0`: Kodi war nach 2,1 s, 1,5 s und 2,0 s wieder bereit, die Anwendung meldete jeweils „Wiederaufbau bestätigt: Sitzung wieder aufgebaut (Versuch 1 von 3, ohne Anmeldung)“, beantwortete anschließend einen Ping und protokollierte `NetworkSessionConnected, NetworkSessionPingAnswered, NetworkSessionEnded, NetworkSessionReconnectSucceeded, NetworkSessionPingAnswered, NetworkSessionDisconnected`. Es gelten die Standardabstände 1 s/2 s/4 s. `guisettings.xml` wurde vor jedem Lauf bytegenau gesichert und danach zurückgeschrieben; SHA-256 war jedes Mal gleich, produktive Kodi-Daten wurden nicht verändert. Der Harness verweigert den Lauf bei fremdem `kodi.exe` oder belegten Ports 8080/9090.

Messstand: `scripts\test.ps1` → Release-Build mit 0 Warnungen und 0 Fehlern, 234 `PASS`, 0 `FAIL` (vorher 230); `dotnet test KodimansAllInOne.sln -c Release` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `dotnet format KodimansAllInOne.sln --verify-no-changes` ohne Befund.

Nicht geprüft: Wiederaufbau gegen einen zweiten Kodi-Build oder eine andere Plattform, mehrere gleichzeitige Sitzungen über ein Fenster hinaus (bewusst eine je Fenster, jetzt durch einen Test abgesichert), Authentifizierung über die WebSocket-Sitzung, Anbindung der Sitzung an `DeviceStore`, Protokollpfad im Dauerbetrieb sowie M4–M8. Das Journal belegt nur Übergänge im ViewModel, nicht den Erfolg am Gerät. Kein Release.

## 07.12.2026: Abschluss der offenen A15-Punkte

Geprüft wurden die vier im vorigen Abschnitt offenen Punkte: Anbindung der Sitzung an `DeviceStore`, Anmeldung über die Sitzung, Protokollpfad im Dauerbetrieb und ein zweiter Kodi-Build.

Synthetisch (Testdoubles): Neuer App-Diensttest für die direkte Ableitung der Sitzungsadresse aus einem Profil der Ablage `devices.json` — `wss://kodi.example.test:9090/jsonrpc` aus `https://kodi.example.test:8443/jsonrpc`, HTTP-Adresse aus dem Profil übernommen, Benutzername und Anmeldehinweis geleert, keine Sitzung aufgebaut, Statustext ohne Zugangsdaten; ohne Profilwahl und während einer Sitzung ist der Befehl gesperrt (bestehender Sperrtest erweitert). Neuer App-Diensttest für den Protokollpfad im Dauerbetrieb: 200 Einträge in ein `RollingFileDiagnosticJournal` mit 1 KiB und drei Dateien — genau drei Dateien, keine über dem Limit, jede Zeile im festen Format, jüngster Eintrag in der aktiven Datei, ausschließlich der geschriebene Code, ältere Einträge beim Rotieren verworfen, ungültige Grenzen abgelehnt. Damit 79 App-Diensttests (vorher 77), `scripts/test.ps1` 236 `PASS`, 0 `FAIL` (vorher 234).

Live (portable Testinstallationen, Windows x64): Zwei Builds im Einsatz — Kodi 21.3 „Omega“ (bestehend) und Kodi 20.5 „Nexus“ (neu installiert nach `test-environment\Kodi-20.5`, einmal portabel gestartet, damit `guisettings.xml` im gleichen Format entsteht). Beide Harnesses wählen die Installation über `--kodi-dir`, prüfen ausschließlich Pfade innerhalb von `test-environment` und stellen `guisettings.xml` bytegenau wieder her.

- `--live-reconnect`: Kodi 20.5 — Kodi nach 2,0 s wieder bereit, „Sitzung wieder aufgebaut (Versuch 1 von 3, ohne Anmeldung)“, anschließend Ping beantwortet, Codefolge `NetworkSessionConnected, NetworkSessionPingAnswered, NetworkSessionEnded, NetworkSessionReconnectSucceeded, NetworkSessionPingAnswered, NetworkSessionDisconnected`, `guisettings.xml` bytegenau, `EXIT=0`. Danach erneut gegen 21.3: gleicher Ablauf, `EXIT=0`.
- `--live-auth` (neu): In der Kopie von `guisettings.xml` wurden `services.webserver=true`, `services.webserverauthentication=true`, `services.webserverusername=SYNTHETIC_KODI_USER` und ein Passwort gesetzt. Ergebnis auf 21.3 und 20.5 identisch: Der Aufbau von `ws://127.0.0.1:9090/jsonrpc` wurde ohne Zugangsdaten, mit falschem und mit richtigem Passwort jeweils angenommen und mit `pong` beantwortet. Gegenprobe am HTTP-Dienst (Port 8080) mit denselben Daten: ohne Kopfzeile `AuthenticationRequired`, mit gültiger Kopfzeile `Pong`. Belegt ist damit: Die Zugangsdaten wirken am HTTP-Dienst, der WebSocket-Dienst auf Port 9090 prüft sie nicht; die App kann Zugangsdaten übergeben, der Dienst unterscheidet die Fälle dort aber nicht. Beide Läufe `EXIT=0`, `guisettings.xml` bytegenau, kein Passwort im Sitzungsstatus.

Messstand: Release-Build mit 0 Warnungen und 0 Fehlern; `dotnet test` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` → 236 `PASS`, 0 `FAIL`; `dotnet format --verify-no-changes` ohne Befund; vier Live-Läufe (Wiederaufbau und Anmeldung je Build) mit `EXIT=0`.

Nicht geprüft: andere Plattformen (Linux/macOS mit Avahi/Bonjour), eine zweite gleichzeitige Sitzung je Fenster (bewusst ausgeschlossen, nicht nur ungetestet), Wiederaufbau nach einem Neustart des Rechners, Protokollrotation über Prozessgrenzen hinweg sowie M4–M8, deren Akzeptanzkriterien im Repository nicht vorliegen. Der zweite Build lief auf derselben Windows-Installation und ist kein Plattformnachweis. Das Journal belegt nur Übergänge im ViewModel, nicht den Erfolg am Gerät. Kein Release.



## M4 Diagnose — Analyse-Kern (07.12.2026)

Umfang: M4-1 bis M4-4 sowie M4-6 (Journalcodes) und der auf den Kern bezogene Teil von M4-7. **Nicht** enthalten: Oberflächenanbindung (M4-5) und Live-Lauf (M4-8) — beide bleiben offen und werden hier nicht als erledigt geführt.

Neu im Produktionscode: `Kodimans.Core.Health.KodiLogDiagnosticsReader` liest genau eine ausdrücklich genannte Datei mit `FileMode.Open`, `FileAccess.Read` und `FileShare.ReadWrite` (eine laufende Kodi-Instanz wird also nicht blockiert), dekodiert zeilenweise strikt als UTF-8 und erkennt ausschließlich das dokumentierte Kodi-Präfix `yyyy-MM-dd HH:mm:ss.fff T:thread level`. Grenzen sind als `KodiLogDiagnosticsOptions` injizierbar: Standard 64 MiB, 500 000 Zeilen, 8 192 Zeichen je Zeile, harte Obergrenzen 512 MiB, 5 000 000 Zeilen, 65 536 Zeichen. `LogObservationState` hat den zusätzlichen Wert `Cancelled` erhalten; die bestehenden Regeln bleiben unverändert gültig, weil nur `NotChecked`, `Missing` und `Unavailable` Zähler ausschließen. Neu sind die Journalcodes `KodiLogDiagnosticsStarted`/`KodiLogDiagnosticsCompleted` (`Information`) und `KodiLogDiagnosticsPartial`/`KodiLogDiagnosticsFailed` (`Warning`).

Synthetisch (`tests/Kodimans.Health.Tests`, jetzt 15 Prüfungen statt 8, alle `PASS`):

- Unveränderlichkeit: SHA-256 und Schreibzeitpunkt der Logdatei sind vor und nach dem Lauf identisch; Zähler und Befund exakt.
- Nur Kodi-Prefixe zählen: `ERROR something`, Stacktrace-Zeilen und ein unbekanntes Level `verbose` ergeben keinen Befund, `warning` und `debug` werden gezählt (5 Zeilen, 2 erkannt, 1 Warnbefund).
- Ungültiges UTF-8 (`0xFF 0xFE`) und Binärinhalt (NUL) ergeben `PartiallyRead` mit zwei übersprungenen Zeilen und **keine** Ausnahme.
- Eine Zeile über der Längengrenze wird gezählt, aber nicht ausgewertet (`PartiallyRead`); ein Zeilenlimit von 2 beendet den Lauf mit `LimitReached` und 2 untersuchten Zeilen.
- Fehlende Datei → `Missing` ohne Zähler; leerer Pfad → `ArgumentException`; `null`-Optionen → `ArgumentNullException`; sechs ungültige Grenzwerte (0 sowie je ein Wert über dem harten Maximum) → `ArgumentOutOfRangeException`.
- Leere Datei → `Read` ohne Befund. Abgebrochenes Token → `Cancelled` mit 0 Bytes, keine Ausnahme; `Cancelled` mit Zählern wird von den Regeln akzeptiert.
- Strukturprüfung auf Inhaltsfreiheit: Alle Eigenschaften von Ergebnis, Bewertung, Befund und Grenzen sind reflexionsbasiert ohne `string`, `char[]` und `byte[]`; eine Logzeile mit `SEKRET_MARKER` und Pfad ändert daran nichts.
- Journalcodes: vier neue Codes mit den festen Schweregraden `Information`, `Information`, `Warning`, `Warning`.

Messstand nach diesem Inkrement: Release-Build 0 Warnungen/0 Fehler; `dotnet test` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` → **245 `PASS`, 0 `FAIL`** (vorher 236); `dotnet format --verify-no-changes` ohne Befund.

Nicht geprüft: Verhalten gegen eine echte `kodi.log` (kein Live-Lauf in diesem Inkrement), Oberflächen- und Journal-Anbindung im laufenden Programm, Rotation und Teilreads einer gleichzeitig von Kodi beschriebenen Datei über längere Zeit, Plattformen außerhalb Windows.


## M4 Diagnose — Oberfläche, Journal und Live-Nachweis (07.12.2026)

Umfang: M4-5 (Oberfläche, Live-Region, Sperre, Abbruch), M4-6 (Journal-Anbindung an eine ausdrückliche Aktion) und M4-8 (Live-Nachweis gegen eine echte `kodi.log`). Die Kernregeln M4-1 bis M4-4 und die Journalcodes waren bereits im vorigen Inkrement belegt.

Oberfläche: Neuer Befehl `ShellViewModel.DiagnoseLogCommand` (Button „Kodi-Log diagnostizieren“ im lokalen Explorer, neben „Logübersicht anzeigen“). Er liest je erkanntem Benutzerdaten-Pfad ausschließlich `kodi.log` über `KodiLogDiagnosticsReader` rein lesend; der synchrone Leser läuft über `Task.Run`, damit die Oberfläche bedienbar und abbrechbar bleibt. Die Ausgabe fasst Befunde je Code zu **höchstens einer** festen Zeile zusammen (`Befund Fatalmarker/Fehlermarker/Warnungsmarker (Schweregrad): Anzahl.`), zeigt keine Pfade, Logzeilen oder Ursachen und kennzeichnet Teilbefunde sowie fehlende Dateien mit fester Formulierung. Der Zustand läuft über `ScanStatus`, das als `LiveRegionTextBlock` mit `AutomationProperties.LiveSetting="Polite"` eingebunden ist. Während des Laufs sind alle konkurrierenden Befehle gesperrt (`IsScanning`); „Prüfung abbrechen“ (`CancelScanCommand`) bricht ab. Ein einfacher Nullbefund wird ausdrücklich nicht als Gesundmeldung ausgegeben.

Journal: `DiagnoseLogCommand` schreibt `KodiLogDiagnosticsStarted` vor dem Lauf und danach genau einen festen Abschluss — `KodiLogDiagnosticsCompleted`, `KodiLogDiagnosticsPartial` (nur Teilbefund) oder `KodiLogDiagnosticsFailed` (fehlende/nicht lesbare Datei oder Dienstfehler). Ein Abbruch hinterlässt nur `KodiLogDiagnosticsStarted` ohne Abschluss; Pfade, Anzahlen aus der Datei und Freitexte werden nicht journalisiert.

Synthetisch (fünf neue App-Diensttests, alle `PASS`):

- Feste Befundzeilen ohne Pfad-/Logzeilenleck: Der Befehl liest genau `<Datenstamm>\kodi.log`, fasst 2 Fatal-, 4 Fehler- und 3 Warnungsmarker zu je einer festen Zeile zusammen, gibt den vollen Protokollpfad nicht aus; Journalfolge `KodiLogDiagnosticsStarted, KodiLogDiagnosticsCompleted`.
- Teilbefund: `PartiallyRead` mit übersprungenen Zeilen und Lesegrenze erzeugt „Teilbefund: … Zeile(n) übersprungen, Lesegrenze erreicht.“ und den Code `KodiLogDiagnosticsPartial`.
- Fehlende Datei: `Missing` → „Kodi-Log 1: nicht vorhanden; keine Diagnose.“, keine erfundenen Befunde, Code `KodiLogDiagnosticsFailed`.
- Sperre/Abbruch: Während des Laufs sind `DiagnoseLogCommand`, `AnalyzeLogsCommand` und `ScanCommand` gesperrt; nach `CancelScan` Status „… abgebrochen“, keine Befunde übernommen, nur `KodiLogDiagnosticsStarted` journalisiert.
- Dienstfehler: Eine Ausnahme aus dem Leser ergibt „Kodi-Log-Diagnose fehlgeschlagen.“, Code `KodiLogDiagnosticsFailed`; Ausnahme- und Geheimnistexte erscheinen weder in Ausgabe noch Journal, der Befehl bleibt danach nutzbar.

Live (nur ausdrücklich bereitgestellte Testordner gelesen, Öffnen ausschließlich lesend über `FileAccess.Read`/`FileShare.ReadWrite`): `KodiLogDiagnosticsReader.Read` gegen

- `test-environment/Kodi/portable_data/kodi.log` (Kodi 21.3, 65 766 Bytes): `Read`, 542 Zeilen, 537 erkannte Marker, Befunde `WarningMarkers: 4` (keine Fehler-/Fatalmarker), 0 übersprungene Zeilen, Lesegrenze nicht erreicht.
- `test-environment/Kodi-20.5/portable_data/kodi.log` (Kodi 20.5, 66 692 Bytes): `Read`, 541 Zeilen, 540 erkannte Marker, Befunde `WarningMarkers: 2`, 0 übersprungene Zeilen, Lesegrenze nicht erreicht.

Beide Läufe lesen die Datei vollständig (`BytesExamined` = Dateigröße); der Leser öffnet rein lesend und schreibt, benennt oder löscht nichts. Die Auswertung erfolgte über den unveränderten Produktionsleser; der interaktive Klicktest in der WPF-Oberfläche folgt weiter unten (Live-Durchklick).

Ergänzung zu gleichzeitig beschriebenen Dateien: Vier `Kodimans.Health.Tests` decken die Nebenläufigkeit ab — „Ein gleichzeitig offener Schreiber blockiert die Diagnose nicht“ (ein Schreiber hält die Datei offen, hängt vollständige Zeilen an; der Leser liest vier Zeilen und drei Befunde, weiteres Anhängen bleibt möglich), „Eine mitten im Schreiben endende Datei ergibt einen Teilbefund“ (abgeschnittene letzte Zeile → `PartiallyRead`, genau eine übersprungene Zeile, keine Ausnahme), „Ein Umbenennen während eines offenen Lesehandles gelingt (Rotation)“ (mit der Freigabe des Lesers bleibt ein Umbenennen trotz offenem Lesehandle möglich) und „Dauerlast: gleichzeitiges Anhängen während wiederholter Läufe bleibt konsistent“ (rund 1,5 s fortlaufendes Anhängen bei vielen Läufen: nie eine Ausnahme, `SkippedLines` ≤ 1, wachsende Zeilenzahl). Dafür gibt der Leser jetzt zusätzlich `FileShare.Delete` frei (`FileShare.ReadWrite | FileShare.Delete`), damit eine laufende Kodi-Instanz die Datei trotz offenem Lesehandle rotieren (umbenennen) kann, ohne den Nachweis zu blockieren. Das Health-Programm meldet 21 `PASS`.

Messstand nach diesem Inkrement: Release-Build 0 Warnungen/0 Fehler; `dotnet test` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` → **254 `PASS`, 0 `FAIL`** (vorher 252); `dotnet format --verify-no-changes` ohne Befund.

Nicht geprüft: Live-Abbruch am laufenden Programm (Lauf blieb unter 0,5 s; das Abbruchverhalten ist doppelt durch Tests belegt — Reader-`Cancelled` und `ShellViewModel` mit blockierendem Dienst), weitere produktive Kodi-Daten über das einmal autorisierte Lesen hinaus (nur mit ausdrücklicher Autorisierung; es gibt genau eine produktive Installation), Plattformen außerhalb Windows (kein Linux-/macOS-Host vorhanden; der Core ist per statischer Prüfung plattformneutral, einziger Treffer ist `Path.DirectorySeparatorChar`), akustische Live-Region-Ansage durch eine reale Sprachausgabe (das UIA-Ereignis und der Text als Automationsname sind über `Kodimans.LiveRegion.Tests` belegt; PowerShell-UIA erhält in dieser Umgebung keine Ereignisse).

Live-Durchklick der Diagnose am laufenden Fenster (Debug-Build, 07.12.2026, per UI Automation; das Lesen der erkannten echten `kodi.log` war ausdrücklich vom Nutzer freigegeben): Auf „Local Kodi Explorer“ erkannte „Bekannte Orte und Auswahl prüfen“ eine echte Kodi-Benutzerdatenablage (`…\AppData\Roaming\Kodi\userdata`, Version unbekannt, `UserDataOnly`; Live-Status „Prüfung abgeschlossen: 1 Ergebnis(se), 2 Hinweis(e).“). Die anfangs gesperrte Schaltfläche „Kodi-Log diagnostizieren“ wurde dadurch aktiv (`Enabled=False` → `True`). Ein Klick las rein lesend `kodi.log` (66.482 Bytes) in 493 ms: Status „Kodi-Log-Diagnose abgeschlossen; Gesamtzustand je Datei beachten.“, Ausgabe „Kodi-Log 1: vollständig gelesen; Zeilen: 552; erkannte Marker: 547.“ und genau eine Befundzeile „Befund Warnungsmarker (Warnung): 4.“ — ohne Logzeilen, Pfade, Benutzernamen oder Ursachenaussage; der Nullbefund-Fall wurde nicht als Gesundmeldung dargestellt. Die Datei blieb bytegenau unverändert (SHA-256 `1F81DF33…F8BB76A` vor und nach gleich, mtime unverändert; kein Kodi-Prozess aktiv). Ein Live-Abbruch war nicht auslösbar, weil der Lauf unter 0,5 s blieb; das Abbruchverhalten ist durch die `ShellViewModel`-Tests mit blockierendem Dienst rigoros belegt. Button-Verdrahtung, CanExecute-Gate und Live-Statusbind (`LiveRegionTextBlock`↔`ScanStatus`) sind damit am echten Fenster erbracht; ein Screenreader-/Live-Region-Höreindruck wurde nicht geprüft.


## M5 Add-ons — Live-Nachweis Inventar (07.12.2026)

Harness `--live-addons` (`tests/Kodimans.App.Tests/LiveAddons.cs`) liest rein lesend `test-environment/Kodi/addons` und vergleicht ein SHA-256-Aggregat der `addon.xml` vor und nach dem Lauf.

- Ergebnis: 55 Manifeste → Zustand `Complete`, 55 Add-ons, 0 ausgelassen, 0 ohne Versionsangabe, 62 Abhängigkeiten gesamt.
- `addon.xml` bytegenau unverändert (SHA-256-Aggregat vor=nach), `PASS`.
- Beispiele: `audioencoder.kodi.builtin.aac` (1.0.2), `game.controller.default` (1.0.46), `kodi.binary.global.gui` (5.15.0), `kodi.binary.global.filesystem` (1.1.9).
- Messstand: Release-Build 0 Warnungen/0 Fehler; `dotnet format --verify-no-changes` ohne Befund.

Nicht geprüft: Lauf gegen produktive Kodi-Add-ons (nur mit Autorisierung), Verhalten mit echten Repositories sowie Zyklen über das synthetische `AddonDependencyGraph`-Modell hinaus.

## M5 Add-ons — Anzeigename, Versionsregeln, Grenzwerte (07.12.2026)

Drei zuvor dokumentierte Abweichungen behoben:
- Anzeigename aus `addon.xml` (max. 128 Zeichen, Steuerzeichen verworfen) in `KodiAddonInfo.Name`; Oberfläche/Harness zeigen `Name (id)`.
- `AddonMinimumVersion` folgt den Kodi-Regeln (numerische Segmente, `~`-Suffix, `:`-Epoche, `-`-Revision); ungültige/fehlende Angaben → `Unknown`.
- Grenzwerte: Manifest 256 KiB, Graph 2 000 Knoten/10 000 Kanten.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **256 PASS, 0 FAIL** (vorher 254); `dotnet format --verify-no-changes` ohne Befund.
Live (`--live-addons`): 55 Manifeste → `Complete`, 55 Add-ons, 0 ausgelassen, 0 ohne Version, 62 Abhängigkeiten; `addon.xml` SHA-256 vor=nach (`PASS`).

Nicht erneut geprüft: förmliche M5-Abnahme; Lauf gegen produktive Kodi-Add-ons (nur mit Autorisierung).

## M6 Backup & Recovery — vollständiger `userdata`-Writer (07.12.2026)

Neu: `UserDataBackupWriter` (`src/Kodimans.Core/Backup/`) sichert ein Kodi-Benutzerdatenverzeichnis vollständig als ZIP mit Manifest. Umfang fest und rekursiv, ausgeschlossen sind ausschließlich die obersten Verzeichnisse `Cache` und `Thumbnails`; Archivnamen relativ mit Präfix `userdata/`; Manifest `manifest.json` mit Pfad, Größe, SHA-256 und UTC-Zeitstempel je Datei; Grenzen 50 000/2 GiB/20 GiB; Quellen rein lesend mit Vor-/Nachvergleich; Veröffentlichung aus einer temporären Nachbardatei ohne Überschreiben.

Synthetisch (`tests/Kodimans.Backup.Tests`, jetzt 18 Prüfungen, alle `PASS`):

- **Zip-Slip (M6-1):** acht Varianten werden vom Manifestvalidator abgelehnt — `../escape.txt`, `userdata/../../escape.txt`, `/etc/passwd`, `C:/Windows/win.ini`, `//host/share/x`, `userdata\..\escape.txt`, `userdata/a/../../../x`, `\\?\C:\x`; zwei reguläre `userdata`-Pfade bleiben gültig. Die Prüfung läuft vor dem ersten Schreibvorgang.
- **Zeitstempel (M6-3):** `BackupManifestEntry` mit UTC-Wert ist gültig, mit Offset `+02:00` ergibt `InvalidTimestamp`; ohne Zeitstempel bleibt die Serialisierung bytegleich zum bisherigen Add-on-Format (kein zusätzliches Feld).
- **Vollständiger Lauf:** synthetisches `userdata` mit fünf Dateien (`Database/MyVideos.db`, `addon_data/plugin.test/settings.xml`, `addon_data/plugin.test/Cache/keep.dat`, `guisettings.xml`, `keymaps/custom.xml`) sowie `Cache/` und `Thumbnails/` auf oberster Ebene. Geprüft: Manifestreihenfolge ordinal und exakt, `FileCount`/`TotalBytes`/`SkippedEntries`, UTC-Zeitstempel je Datei gleich `File.GetLastWriteTimeUtc`, Größe und SHA-256 je Datei, sechs ZIP-Einträge (fünf Dateien + `manifest.json`) und keine `Cache`/`Thumbnails`-Einträge, Inhalte bytegleich, Manifest deserialisierbar und valide, Quellen-SHA-256 vor=nach unverändert, keine temporären Reste.
- **Grenzen und Abbruch:** `maximumFiles: 4` bei fünf Dateien → „Sicherungsgrenze für die Dateianzahl überschritten.“; `maximumTotalBytes` um ein Byte zu klein → „Sicherungsgrößenlimit überschritten.“; vorab abgebrochenes Token → `OperationCanceledException`. Kein Ziel und kein Teilarchiv bleibt zurück.
- **Eingaben:** fehlende Quelle → `DirectoryNotFoundException`; Ziel ohne `.zip` → `ArgumentException`; Ziel innerhalb des gesicherten Verzeichnisses → `ArgumentException`; vorhandenes Ziel → `IOException` und der Inhalt bleibt „existing“; Umfang nur aus `Cache` → `IOException` („Der Sicherungsumfang ist leer.“).

Nebenbefund: Der ZIP-DOS-Zeitstempel ist zeitzonenlos; `ZipArchiveEntry.LastWriteTime` interpretiert ihn lokal, sodass eine UTC-Zusicherung über den Eintrag falsch wäre (im ersten Lauf mit einer Stunde Abweichung sichtbar). Der Eintrag wird deshalb nicht gesetzt; normativ ist allein `TimestampUtc` im Manifest.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **262 `PASS`/0 `FAIL`** (vorher 257); `dotnet test` → 273 Unit-Tests und 1 UI-Starttest, 0 Fehler; `dotnet format --verify-no-changes` ohne Befund.

Nicht geprüft: Live-Lauf gegen eine echte Kodi-`userdata` (nur mit ausdrücklicher Autorisierung; M6-8 verlangt eine Wegwerfkopie), Kodi-Prozess- und Sperrerkennung (nicht implementiert), Restore, Verhalten auf einem Dateisystem mit Reparse Points als Quelldatei (im Test nicht erzeugbar; Verweise werden übersprungen und gezählt), Ablehnung eines tatsächlich vorhandenen ungültigen Dateinamens (Windows verhindert das Anlegen; die Regel ist über den Validator abgedeckt).

## M6 Backup & Recovery — strenger `userdata`-Verifier (07.12.2026)

Neu: `UserDataBackupVerifier` (`src/Kodimans.Core/Backup/`) liest ein vom `UserDataBackupWriter` erzeugtes Archiv **ohne Extraktion** und prüft es streng gegen dieses Manifestformat (der `AddonManifestBackupVerifier` akzeptiert nur das Add-on-Format). Rückgabe ist nur ein fester Status (`Verified`/`Invalid`/`LimitExceeded`/`Unavailable`) und ein Zähler — keine Namen, Daten oder Meldungen.

Synthetisch (`tests/Kodimans.Backup.Tests`, jetzt 22 Prüfungen, alle `PASS`):

- **Echter Writer-Lauf (M6-3/M6-4):** `UserDataBackupWriter` erzeugt ein Archiv aus fünf Dateien; der Verifier meldet `Verified` mit `FilesVerified == 5`, und die Quellen sind nach dem Lesen SHA-256-gleich.
- **Manipulation und Umfang (M6-4):** manipulierter Inhalt, fehlender Manifesteintrag, überzähliger Archiveintrag, Eintrag außerhalb `userdata/` (`addons/`) und ein Nicht-ZIP ergeben `Invalid`.
- **Strikte Manifestfelder (M6-3):** unbekanntes Wurzel-/Eintragsfeld, doppeltes Wurzelfeld, fehlendes `TimestampUtc`, Offset `+02:00`, falscher Typ und ein Zeitstempel ohne Zonenangabe werden abgelehnt; das korrekte Manifest ergibt `Verified`.
- **Grenzen und Abbruch:** ein Manifest über 16 MiB ergibt `LimitExceeded`; ein vorab abgebrochenes Token löst `OperationCanceledException` aus.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **266 `PASS`/0 `FAIL`** (vorher 262); `dotnet format --verify-no-changes` ohne Befund.

Nicht geprüft: Live-Lauf des Verifiers gegen ein echtes Kodi-`userdata`-Archiv, Anbindung an einen Restore (nicht implementiert), Verhalten bei ZIP64-Archiven über 4 GiB (die Grenzenprüfung und die ZIP64-Freigabe sind implementiert, aber nicht mit einem realen Übergrößenarchiv belegt), Dateisysteme mit Reparse Points als Archiveintrag (symbolische Links werden über die externen Attribute abgelehnt; im Test nicht erzeugbar). M6 bleibt **nicht** abgenommen.


## M6 Backup & Recovery — Vorprüfung, Wiederherstellung und Live-Nachweis (07.12.2026)

Neu: `KodiBackupPreflight`/`UserDataBackupService` verweigern den Start bei laufendem Kodi oder exklusiv belegter Datei; `UserDataRestoreService` prüft das gesamte Archiv **vor dem ersten Schreibvorgang**, bietet einen Trockenlauf und verlangt je Konflikt eine Bestätigung; die Oberfläche hat die Seite „Sicherung & Wiederherstellung“; zehn neue feste Journalcodes.

Synthetisch (`tests/Kodimans.Backup.Tests`, jetzt 27 Prüfungen, alle `PASS`):

- **Vorprüfung (M6-2):** simulierte Prozesserkennung ergibt `RefusedKodiRunning` ohne Zielanlage; eine exklusiv geöffnete Quelldatei ergibt `RefusedSourceBusy`; nach dem Schließen `Completed` mit fünf Dateien; Journal enthält `UserDataBackupRefused` beziehungsweise `UserDataBackupCompleted`.
- **Restore (M6-4/M6-5):** Trockenlauf fünf neu/keine Konflikte; Wiederherstellung schreibt fünf Dateien bytegleich; zweiter Trockenlauf null neu/fünf identisch; ein geänderter Inhalt ergibt genau einen Konflikt (`userdata/guisettings.xml`, Liste nicht gekürzt); ohne Bestätigung, mit falscher Zahl oder ohne Zustimmung wird nichts geschrieben; mit exakter Zahl wird nur die Konfliktdatei überschrieben, die vier identischen Dateien behalten ihre Schreibzeit.
- **Integrität und Abbruch (M6-4/M6-6):** manipuliertes Manifest ergibt `RefusedIntegrity` ohne Datei; ein vorab abgebrochenes Token `OperationCanceledException` ohne Datei; eine exklusiv gehaltene Zieldatei ergibt `RefusedDestination` ohne Schreibaktion (Inhalt unverändert, Journal `UserDataRestoreRefused`).
- **ZIP64 (M6-3):** ein Archiv mit 65 600 Einträgen enthält die ZIP64-Endstruktur (`PK\x06\x06`) und wird gelesen, danach als `LimitExceeded` gemeldet.

Live (`--live-backup` in `tests/Kodimans.App.Tests`, `EXIT=0`): Wegwerfkopie der portablen Testinstallation, 13 Dateien, 2 818 325 Bytes; Sicherung `Completed`, Verifier `Verified`, Trockenlauf `Ready` (13 neu), Wiederherstellung `Completed` (13 geschrieben), zweiter Lauf `Completed` mit 0 geschrieben/13 identisch; SHA-256-Aggregat der wiederhergestellten Dateien gleich der Sicherung, Wegwerfquelle bytegenau unverändert, keine `*.tmp`-Reste; Journal `UserDataBackupStarted, UserDataBackupCompleted, UserDataRestoreStarted, UserDataRestoreCompleted`.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **271 `PASS`/0 `FAIL`** (vorher 266); `dotnet format --verify-no-changes` ohne Befund; die Live-Region-Quelltextprüfung erwartet jetzt sieben Statusfelder.

Nicht geprüft: fehlender Speicherplatz (nicht simuliert), ein reales ZIP64-Archiv über 4 GiB, Reparse Points als Ziel (im Test nicht erzeugbar), interaktive Bedienung der neuen Seite (nur Logik- und Quelltexttests), produktive Kodi-Daten (bewusst unberührt). M6 bleibt **nicht** abgenommen.



## M6 Abnahme-Vorbereitung (07.12.2026)

Die Abnahme von M6 wurde auf Basis der vorhandenen Nachweise vorbereitet; **zum Zeitpunkt dieses Abschnitts war M6 noch nicht abgenommen** (die förmliche Nutzerbestätigung stand aus). **Überholt:** M6 wurde am 07.12.2026 durch `Kodiman_Himself` abgenommen, Status in `docs/meilensteine/M6-ABNAHME.md`. Neue Checkliste `docs/meilensteine/M6-ABNAHME.md` führt je Kriterium M6-1 … M6-8 den konkreten Nachweis (Testname in `tests/Kodimans.Backup.Tests` bzw. Live-Lauf `--live-backup`) auf, im selben Format wie `M4-ABNAHME.md`/`M5-ABNAHME.md`. `docs/meilensteine/README.md` und `M6-Backup-Recovery.md` verweisen auf die Checkliste.

Messstand am 07.12.2026 erneut ausgeführt: Release-Build 0 Warnungen/0 Fehler; `dotnet test` 273 Unit-Tests + 1 UI-Starttest, 0 Fehler; `scripts/test.ps1` → `EXIT=0`, **271 `PASS`/0 `FAIL`** (davon `Kodimans.Backup.Tests` 27 `PASS`); `dotnet format --verify-no-changes` ohne Befund. Live-Nachweis `--live-backup` unverändert: 13 Dateien/2 818 325 Bytes, `EXIT=0`.

Ehrlich benannte, nicht blockierende Lücken (in Checkliste und Kriteriendatei dokumentiert): kein reales ZIP64-Archiv über 4 GiB, fehlender Speicherplatz nicht simuliert, Reparse-Zielprüfung best effort, Seite nicht interaktiv bedient, produktive Kodi-Daten unberührt. Nur Dokumente geändert, kein Code, keine neuen Tests.


## M7 Live Control – Kern (07.12.2026)

Neu: `KodiLiveControl` (Fassade), `KodiVolumeArgument`, `IKodiLiveControlTransport` in `src/Kodimans.Core/RemoteControl/KodiLiveControl.cs`. Einheitliche Steuerung mit fester 13-Kommando-Whitelist, serieller Ausführung (`SemaphoreSlim`, `Busy` statt Warteschlange), Sitzungs-Sperre, geprüftem Volume-Parameter (0–100 oder increment/decrement), festen Zuständen und Anzeigetexten (kein Servertext), ohne Wiederholung. Sieben neue Tests in `tests/Kodimans.RemoteControl.Tests`.

Verifikation: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → `EXIT=0`, **278 `PASS`/0 `FAIL`** (Fernbedienungskern 25 `PASS`, davon 7 neu); `dotnet format --verify-no-changes` ohne Befund.

Ehrlich offen (nicht vorgetäuscht): konkreter HTTP-Transport für die dreizehn Kommandos inkl. Volume-Client, Anbindung an Sitzung und Oberfläche, Live-Nachweis M7-8. M7 bleibt **in Arbeit, nicht abgenommen**.

## M7 Live Control – Transport, Sitzungsbindung und Live-Nachweis (07.12.2026)

Neu: `KodiLiveControlHttpTransport` (Abbildung der dreizehn Kommandos auf `KodiNavigationHttpTransport`, `KodiPlaybackControlClient`, `KodiPlaybackStatusClient`, `KodiVolumeControlClient`; Wiedergabebefehle erst nach Prüfung auf genau einen aktiven Player), `KodiVolumeControlClient` (`Application.SetVolume` mit 0–100 oder Schritt, `Application.GetVolume` mit Methoden- und Berechtigungsprüfung) und die Bindung in `NetworkViewModel` (`LiveCommand`, `ExecuteLiveAsync` mit `SemaphoreSlim.Wait(0)`, `LiveSetVolumeFromInputAsync`, `LiveControlAvailable`, `LiveControlStatus`; Bindung nach Sitzungsaufbau, Lösung bei jedem Sitzungsende, Steueradresse aus dem Sitzungsziel). `MainWindow.xaml` enthält den Steuerblock und ein achtes Live-Feld; `tests/Kodimans.LiveRegion.Tests` erwartet acht Statusfelder.

Verifikation: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → `EXIT=0`, **286 `PASS`/0 `FAIL`/5 `SKIP`** (Fernbedienungskern 32 `PASS`, davon 6 neu; zwei neue App-Diensttests). Live-Nachweis `--live-control` gegen die portable Installation (Kodi 21.3, JSON-RPC 13.5.0): `EXIT=0`, 16 Kommandos — acht Navigationskommandos „Aktion bestätigt.“, `Player.GetActivePlayers` „Antwort erhalten.“, `Player.PlayPause` (Pause/Weiter) und `Player.Stop` an einem über die Testvorbereitung geöffneten Bild-Player, danach kein aktiver Player; `Application.SetVolume` 50, `increment`, `decrement` bestätigt und die Wirkung der 50 über `Application.GetProperties` gegengeprüft; Eingabe 101 ohne Anfrage abgewiesen; nach dem Trennen gesperrt; `guisettings.xml` bytegenau wiederhergestellt, SHA-256 vor und nach dem Lauf gleich.

Grenze und offene Punkte: Kodi 21.3 hat `Application.GetVolume` entfernt (`-32601`, nicht in `JSONRPC.Introspect`), daher meldet die Abfrage „keine Antwort.“ ohne Servertext — ein Lautstärkewert wird nie angezeigt. Die Steuerknöpfe wurden automatisiert über das ViewModel, nicht interaktiv in der laufenden Anwendung geprüft; M7 ist **umgesetzt, aber nicht förmlich abgenommen**.

## M7 Live Control – interaktive Abnahme in der laufenden Anwendung (07.12.2026)

Neu: Harness-Modus `--live-ui` in `tests/Kodimans.App.Tests` (`LiveUiAcceptance.cs`, Anbindung in `Program.cs`, `PlaybackSpeedAsync`/`IdentityAsync` in `LiveKodiRpc.cs`). Der Harness startet `src/Kodimans.App/bin/Release/.../Kodimans.App.exe` selbst, sucht das Hauptfenster über UI Automation, betätigt die dreizehn Steuerknöpfe über das `Invoke`-Muster und belegt jede Rückmeldung über das `LiveRegionChanged`-Ereignis des Statusfelds `NetworkLiveControlStatus` (STA-Thread mit Nachrichtenschleife; ohne Ereignis wird der feste Text nach einer Beruhigungszeit verglichen und im Bericht als Textabgleich ausgewiesen). Wiedergabe- und Lautstärkewirkung werden zusätzlich über JSON-RPC gegengeprüft; vor jedem Wiedergabeschritt öffnet `EnsurePlayer` die Bildquelle neu, damit die Anwendung genau einen aktiven Player sieht. Der Lauf schließt den Wiederaufbau ein: `WebSocket-Sitzung trennen`, `WebSocket-Sitzung verbinden`, Vergleich von HTTP-Adresse und Instanzantwort (`Application.GetProperties`, `JSONRPC.Version`), erneute Steuerung, Sperre nach dem Sitzungsende, reguläres Beenden der Anwendung, bytegenaue Wiederherstellung von `guisettings.xml`.

Verifikation (Kodi 21.3 / JSON-RPC 13.5.0, portabel): `EXIT=0`, Bericht `artifacts/live-ui/acceptance.txt`. Alle dreizehn Knöpfe meldeten ihren festen Text über Ereignis (20 Ereignisbelege, 0 Textabgleiche); `Wiedergabe stoppen` führte dazu, dass die Testinstallation keinen aktiven Player mehr meldet; `Lautstärke auf Zielwert setzen` (37) wurde über `Application.GetProperties` bestätigt, `Lauter` → 38, `Leiser` → 37, Eingabe `101` ohne Anfrage abgewiesen („Lautstärke muss eine ganze Zahl von 0 bis 100 sein.“, Lautstärke unverändert 37). Nach Trennen/Wiederverbinden über die Oberfläche blieb die Adresse `http://127.0.0.1:8080` und die Instanzantwort identisch (`{"name":"Kodi","version":{"major":21,"minor":3,"revision":"20251031-a3a448d26b","tag":"stable"}}`, `{"version":{"major":13,"minor":5,"patch":0}}`); derselbe Knopf „Hoch“ meldete danach erneut „Aktion bestätigt.“; nach dem abschließenden Trennen blieb die Steuerung gesperrt.

Grenzen (im Bericht ausgewiesen): Der Vergleich belegt die Antwort derselben Instanz am selben Endpunkt — eine kryptografische Gerätekennung prüft die Anwendung nicht. Der Bild-Player der Testvorbereitung meldete nach den beiden Klicks auf „Wiedergabe oder Pause“ die Geschwindigkeiten 1 bzw. 0; daraus lässt sich kein Pause-/Weiterlauf-Schluss ziehen, ein pausierbarer Player steht im Testbestand nicht bereit. Belegt sind die festen Anzeigetexte beider Klicks und die Wirkung des Stopps.

Regression: `--live-control` nach den Änderungen erneut ausgeführt — 16 Kommandos, dieselben festen Ergebnisse, `guisettings.xml` bytegenau wiederhergestellt, keine `kodi.exe` aktiv.

Offen bleibt die förmliche M7-Abnahme und der Nachweis einer Geräteidentität jenseits der Instanzantwort; M7 ist **umgesetzt, aber nicht abgenommen**.

## M7 Live Control – unabhängige Reproduktion (07.12.2026)

Der Stand von Commit `4fb6460` wurde ohne Codeänderung erneut geprüft. `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.sln -c Release` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` → Exit 0, alle `PASS`, 5 `SKIP` (Reparse-Links), 0 `FAIL`; `dotnet format --verify-no-changes` → Exit 0.

Live-Nachweis `--live-control` gegen die portable Installation (Kodi 21.3) erneut ausgeführt: `EXIT=0`, 16 Kommandos, exakt dieselben festen Anzeigetexte wie im vorigen Lauf (acht Navigationen „Aktion bestätigt.“, `GetActivePlayers` „Antwort erhalten.“, Play/Pause/Stop bestätigt mit keinem aktiven Player danach, `SetVolume` 50/`increment`/`decrement` bestätigt und Wirkung gegengeprüft, Eingabe 101 ohne Anfrage abgewiesen, nach Trennen gesperrt), `guisettings.xml` bytegenau wiederhergestellt. Kein `kodi.exe` blieb aktiv, Ports 8080/9090 frei. Die Reproduzierbarkeit des Arbeitspakets ist damit belegt; offen bleiben die interaktive Knopf-Abnahme in der laufenden Anwendung, die Geräteidentität nach einem Wiederaufbau und die förmliche M7-Abnahme.

## M7-Abnahme und M8-Start (07.12.2026)

**M7 förmlich abgenommen:** `docs/meilensteine/M7-ABNAHME.md` – alle Kriterien M7-1 … M7-8 sind auf „belegt / ja (mit benannten Grenzen)“ gesetzt und mit Sign-off vom 07.12.2026 durch `Kodiman_Himself` bestätigt. Damit ist die zuvor unter Vorbehalt genannte „förmliche M7-Abnahme“ erledigt; die oben dokumentierten Grenzen (Geräteidentität nur als Instanzantwort, Kodi 21.3 ohne `Application.GetVolume`, Pause-/Weiterlauf nicht bewiesen) bleiben als Einschränkungen bestehen.

**M8 begonnen, nicht abnehmbar:** `docs/meilensteine/M8-ABNAHME.md` führt M8-1 … M8-9 mit Nachweis, Status und Datum. M8-1 verlangt die förmliche Abnahme von M1–M7; abgenommen sind nur M5 und M7, M1–M4 und M6 sind vorbereitet, aber offen. Ausgewiesene Lücken: `tests/Kodimans.SecurityTests` ohne Testquelldateien, kein Test „keine ausgehende Verbindung ohne Benutzeraktion“, Auslieferungsentscheidung (Signatur/Installer/Update, Rollback) und README-Abschnitt Systemvoraussetzungen/Deinstallation offen.

**Platzhalter-Prüfung:** `scripts/checks/check-placeholders.ps1` (PowerShell 7, optionaler `-Root`) prüft `src/**/*.cs,*.xaml` ohne `obj/bin` auf `TODO|FIXME|HACK|NotImplementedException|Platzhalter|stub`; Exit 1 bei Treffern, 2 bei fehlendem `src`, 0 sauber. Lauf im Arbeitsbaum: OK, 72 Dateien, 0 Treffer.

**Qualitäts-Gate (07.12.2026):** `dotnet build KodimansAllInOne.sln -c Release -m:1` → 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.slnx -c Release` → 273 Unit-Tests + 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` → Exit 0, 286 `PASS`/0 `FAIL`/5 `SKIP`; `dotnet format --verify-no-changes` → ohne Befund. Kein Produktionscode geändert.



## M8-Abnahme und Sicherheitstests (07.12.2026)

**Sicherheitstests sind jetzt echt:** `tests/Kodimans.SecurityTests` ist kein leeres Gerüst mehr. Das Projekt zielt auf `net10.0-windows` und referenziert `Kodimans.Core`, `Kodimans.Infrastructure` und `Kodimans.LocalAccess`; alle Tests laufen gegen die echten Produktionstypen (keine Mocks). 29 Tests in sechs Dateien:

- `ManifestPathSecurityTests` – `BackupManifestValidator`: Zip-Slip, absolute Pfade, Laufwerksangaben, Rückwärts-Schrägstriche, Windows-Gerätenamen und Konfliktpfade werden vor dem ersten Schreibvorgang abgewiesen.
- `ZipSlipArchiveTests` – `UserDataBackupVerifier.VerifyAsync`: ein Archiv mit ausbrechenden Pfaden wird ohne jede Extraktion abgewiesen; belegt mit echten In-Memory-Archiven und echtem Manifest.
- `XmlDtdProhibitionTests` – `KodiAddonInventoryAnalyzer`: DTD und externe Entities werden verworfen; ein gültiges Manifest wird weiterhin gelesen.
- `SecretNonLeakTests` – kein Klartextgeheimnis in `devices.json`; `DpapiCredentialStore`-Chiffrat; unbekanntes Geheimfeld wird abgewiesen; Schlüsselpfad-Segmente werden abgewiesen.
- `WriteGuardTests` – Verzeichnisziel, doppelter Endpunkt und ungültiger Host werden **vor** dem Schreiben abgewiesen; keine temporären Dateien bleiben zurück.
- `NoOutgoingConnectionTests` – kein UDP-Paket vor dem ausdrücklichen `DiscoverAsync`, danach genau eines, ohne Fund kein Wiederholungspaket; Ergebnis `Completed`/leer.

**Qualitäts-Gate (07.12.2026, erneut ausgeführt):** Release-Build 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.slnx -c Release` → **303 Tests** (273 Unit + 29 Sicherheit + 1 UI-Starttest) bestanden, 0 Fehler; `scripts/test.ps1` → Exit 0, 286 `PASS`/0 `FAIL`/5 `SKIP`; `dotnet format --verify-no-changes` ohne Befund; Platzhalter-Prüfung OK (72 Dateien, 0 Treffer). `Kodimans.IntegrationTests` hat weiterhin keine Testquelldateien; Integrationsnachweise laufen über die Live-Harnesse.

**Förmliche Abnahmen am 07.12.2026:** M1 (`M1-ABNAHME.md`), M2 (`M2-ABNAHME.md`), M3 (`M3-ABNAHME.md`), M4 (`M4-ABNAHME.md`), M6 (`M6-ABNAHME.md`) und M8 (`M8-ABNAHME.md`) wurden durch `Kodiman_Himself` abgenommen; M5 und M7 waren bereits abgenommen. Damit ist M8-1 erfüllt und das Release-Paket M8 abgenommen (M8-1 … M8-9 alle „erfüllt“).

**Release-Einschränkungen (benannt):** unsignierter MSI-Installer, **keine Codesignatur und kein Auto-Update** (Entscheidung und Rollback in `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 4, und im README); kein Screenreader-Hörtest (README, Barrierefreiheit); nur Windows 11 x64; keine bewiesene authentifizierte WebSocket-Sitzung; keine umfassende RPC-Fähigkeitsprüfung.

## UX-Fix: Analyse-Ergebnis im Local Explorer zuerst sichtbar (07.12.2026)

**Befund:** Meldung „egal was ich drücke, es wird immer dasselbe angezeigt“. Ursache war die Anzeigereihenfolge: Jeder Analysebefehl stellte `_scanBaseResults` (Erkennung + Fähigkeiten, je Lauf identisch) **vor** das Ergebnis. Das Feld ist auf `MaxHeight="320"` begrenzt; der identische Erkennungskopf füllte den sichtbaren Bereich, der neue Befund lag darunter. Kein Funktionsfehler der Befehle.

**Fix:** `ShellViewModel.ComposeWithBase` stellt das Ergebnis **vor** die unveränderte Prüfbasis (Trennzeile „— Prüfbasis (Erkennung und Fähigkeiten, unverändert) —“); alle sieben Analysebefehle nutzen ihn. `MainWindow.xaml` benennt die Box `ScanResultsBox` und hakt `TextChanged="OnScanResultsChanged"` ein; der Handler scrollt per `ScrollToHome()` an den Anfang. Erklärzeile über dem Feld. Berechnungen, `CanExecute` und Abbruch-/Fehlerpfade unverändert.

**Prüfung:** Neuer App-Test „Analyse-Ergebnis steht sichtbar vor der unveränderten Prüfbasis“ (Befund-Index < Basis-Index, Basis bleibt erhalten). Messstand nach diesem Schritt: `dotnet test` 303 bestanden/0 Fehler; `scripts/test.ps1` 291 `PASS`/0 `FAIL`/5 `SKIP`.

## Entscheidungen geschlossen und Reparse-Tests aktiviert (07.12.2026)

**Entscheidungen:** Die vier Punkte in `OFFENE-ENTSCHEIDUNGEN.md` sind entschieden — Plattform bleibt Windows 11 x64; eine Sitzung je Fenster als Design-Grenze; technischer Live-Region-Nachweis gilt, akustischer Hörtest bleibt benannte Einschränkung; Auslieferung unverändert (unsignierter MSI). README und ARCHITECTURE führen die Grenzen konsistent; Details im Dokument.

**Reparse-Tests:** `TryCreateDirectoryReparseLink` in `tests/Kodimans.LocalAccess.Tests` versucht zuerst einen symbolischen Link und fällt sonst auf eine Junction (`mklink /J`) zurück (ebenfalls `FileAttributes.ReparsePoint`, ohne Privileg). Vier der fünf früheren `SKIP`-Fälle laufen jetzt real; nur der **Datei-Symlink**-Fall (`Profil- und XML-Prüfung verweigern Reparse-Dateien`) bleibt `SKIP` (für Dateien gibt es keinen Junction-Ersatz). Produktionscode unverändert; Junction-Aufräumen lässt das Ziel unberührt (geprüft).

**Qualitäts-Gate (07.12.2026, nach diesen Änderungen):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 bestanden/0 Fehler; `scripts/test.ps1` **295 `PASS`/0 `FAIL`/1 `SKIP`**; LocalAccess-Harness 70 `PASS`/1 `SKIP`; `dotnet format --verify-no-changes` ohne Befund.

**Weiterhin nur durch Mensch/Umgebung abschließbar (nicht als erledigt dargestellt):** akustischer Screenreader-Hörtest; Linux-/macOS-Live-Lauf; reales Backup über 4 GiB bzw. volles Laufwerk; interaktive `OpenFolderDialog`-Abnahme unter UI-Automation; unbehandelter UI-Ausnahmefall im laufenden Prozess; RPC-gestützter Fähigkeitsnachweis.

## M9 Fire TV / ADB (08.12.2026)

**Umfang:** Werkzeugsuche für eine vorhandene `adb.exe` (keine Bündelung, kein Download), Versionsprüfung gegen Mindestversion 1.0.39, Geräteliste und Geräteklassifizierung (Fire OS, Android, **nicht unterstützt** ohne SDK-Level – Vega OS), APK-Prüfung (ZIP-Zentralverzeichnis, ABIs, SHA-256, 512 MiB), Auswertung von `adb install`, Sicherung der Kodi-`userdata` in ein prüfbares ZIP und Wiederherstellung mit Archivprüfung, Bestätigung der Dateizahl, erneuter Geräte-/Pfadprüfung, **Sicherung vor dem Schreiben** und Entpacken unter Pfadgrenze. Oberfläche: Seite „Fire TV (ADB)“ mit 8 Live-Region-Statusfeldern.

**Automatisierte Nachweise:** `tests/Kodimans.FireTv.Tests` **12/12 `PASS`** (Werkzeugsuche inkl. relativer Pfade und Batchdateien, Versionsparser, Geräteliste und Anzeige ohne vollständige Seriennummer, Klassifizierung inkl. Vega-Fall, Befehlslisten ohne Shell, APK-Inspektor, Installationsauswertung, Sitzungsaufrufe über deterministischen Ersatz, Sicherung mit verifizierbarem Archiv und aufgeräumtem temporären Ordner, Wiederherstellung mit Bestätigungsbindung, Sicherung vor Push und gemeldetem Push-Fehler, Prozessläufer mit Zeitlimit und Ausgabegrenze). `Kodimans.App.Tests`: Seite ohne Werkzeug gesperrt, ungültiger Pfad führt zu fester Meldung ohne Journal-Eintrag, keine vollständigen Seriennummern in der Anzeige. `Kodimans.LiveRegion.Tests`: 16 Statusfelder inklusive Fire-TV-Status geprüft.

**Live-Nachweis (nur Werkzeug):** `dotnet run --project tests\Kodimans.FireTv.Tests -- --live` fand `adb.exe` der Android SDK Platform-Tools, las Version **1.0.41** und meldete **0 Geräte**.

**Qualitäts-Gate (08.12.2026):** Release-Build 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.slnx` **303 bestanden/0 Fehler**; `scripts/test.ps1` **Exit 0** inklusive der 12 Fire-Tv-Tests; `dotnet format --verify-no-changes` ohne Befund; Platzhalter-Check OK (89 Dateien, 0 Treffer).

**Offen und ausdrücklich nicht als Erfolg dargestellt:** Es war **kein Fire-TV-Gerät angeschlossen**; Paarung, Installation, Pull und Push sind ausschließlich gegen den deterministischen Testrunner belegt. Nicht geprüft: echte Hardware, Scoped-Storage-Verweigerungen neuerer Fire-OS-Versionen, kabelloses ADB-Pairing im Netz, Verhalten bei laufendem Kodi während der Sicherung. Vega-OS-Geräte bleiben dauerhaft unsupported.

## M9-Härtung und M10 kabelloses Fire TV (08.12.2026)

**Umfang:** feste Fehlerursachen für alle ADB-Aufrufe (`AdbFailureClassifier`, `AdbFailureReason`), Ursache in `AdbKodiBackupResult`/`AdbKodiRestoreResult`/`AdbUserDataResult`, härtere Geräteklassifizierung (Amazon-Modellcode `AFT…`, Vega-Vorrang) und kabelloses ADB in drei ausdrücklichen Stufen (`tcpip`, `pair`, `connect`/`disconnect`) samt Oberfläche.

**Messstand (mit sichtbarer Ausgabe erhoben):**

| Prüfung | Befehl | Ergebnis |
| --- | --- | --- |
| Release-Build | `dotnet build KodimansAllInOne.slnx -c Release` | 0 Warnungen, 0 Fehler, Exit 0 |
| Testprojekte (xUnit) | `dotnet test KodimansAllInOne.slnx -c Release --no-build` | 303 bestanden (273 Unit, 29 Sicherheit, 1 UI), 0 Fehler |
| Gesamtharness | `pwsh -File scripts\test.ps1` | Exit 0, **312 `PASS`/0 `FAIL`/1 `SKIP`** |
| Fire-TV-Harness | `dotnet run --project tests\Kodimans.FireTv.Tests -c Release` | 16/16 `PASS` (vorher 12) |
| Formatierung | `dotnet format KodimansAllInOne.slnx --verify-no-changes --no-restore` | Exit 0 |
| Platzhalter | `scripts\checks\check-placeholders.ps1` | OK, 90 Dateien, 0 Treffer |

**Neue Tests im Fire-TV-Harness:** „Fire OS wird über den Amazon-Modellcode erkannt, Vega bleibt abgelehnt“, „Fehlerursachen werden aus der adb-Antwort fest zugeordnet“ (neun Marker, feste Beschreibungen, keine Gerätepfade in Texten), „Kabelloses ADB wird über feste Befehle mit festen Zuständen abgewickelt“ (Erfolgs- und Fehlerpfad, Code als eigenes Argument, Port 0 und ungültige Seriennummer abgelehnt), „Verweigerter Zugriff wird bei Sicherung und Wiederherstellung als Ursache gemeldet“. `Kodimans.App.Tests` prüft zusätzlich die Sperre der kabellosen Befehle ohne Werkzeug und ohne vollständige Eingabe; `Kodimans.LiveRegion.Tests` erwartet jetzt 17 Statusfelder.

**Ausdrücklich nicht geprüft:** jede Handlung gegen echte Hardware — `adb tcpip`, Kopplung mit Code, Verbinden über WLAN, Installation, Pull und Push. Es ist kein Fire-TV angeschlossen. Die festen Fehlerursachen sind gegen den Testrunner belegt, nicht gegen Geräteantworten in allen Fire-OS-Versionen.

## Startübersicht und Version 0.2.0 (08.12.2026)

**Umfang:** Startseite als Übersicht der sechs Module (Status, Hinweis, „Öffnen“), `RefreshDashboardCommand`, Korrektur der fehlenden `IsFireTv`-Benachrichtigung beim Seitenwechsel, Versionsanzeige aus der Assembly, Versionssprung auf 0.2.0, MSI-Build.

| Prüfung | Befehl | Ergebnis |
| --- | --- | --- |
| Release-Build | `dotnet build KodimansAllInOne.slnx -c Release` | 0 Warnungen, 0 Fehler |
| Testprojekte (xUnit) | `dotnet test KodimansAllInOne.slnx -c Release --no-build` | 303 bestanden (273/29/1), 0 Fehler |
| App-Diensttests | `dotnet run --project tests\Kodimans.App.Tests -c Release` | alle `PASS`, darunter „Startseite zeigt den Stand aller Module ohne eigene Aktion“ |
| Gesamtharness | `pwsh -File scripts\test.ps1` | Exit 0, 313 `PASS`/0 `FAIL`/1 `SKIP` |
| Formatierung | `dotnet format KodimansAllInOne.slnx --verify-no-changes --no-restore` | Exit 0 |
| Platzhalter | `scripts\checks\check-placeholders.ps1` | OK, 91 Dateien |
| Installer | `pwsh -File scripts\build-installer.ps1` + `wix msi validate` | `Kodimans.Kodi.Tool-0.2.0-x64.msi` (49,2 MB), Exit 0 (nur ICE61/ICE91) |

**Der Dashboard-Test prüft:** sechs vollständige Einträge mit ausführbarem Befehl, den Fire-TV-Status „Noch nicht gesucht“, die Versionszeile aus der Assembly, **kein** Journalereignis durch das Anzeigen oder Aktualisieren, das Öffnen der Fire-TV-Seite über den Eintrag und die Meldung von `IsFireTv`/`IsDashboard` beim Zurückwechseln.

**Nicht geprüft:** die Startseite mit angeschlossener Hardware oder gefüllten Modulen (Sitzung, Geräteliste, Sicherung); die Übersicht zeigt dann längere Statustexte, was nur durch die Übernahme der vorhandenen Felder belegt ist. Der MSI wurde gebaut und validiert, aber in dieser Sitzung nicht installiert.

## Messstand 08.12.2026 (vierter Teil): M11 Fire-TV-Fernbedienung

Erhoben mit sichtbarer Ausgabe:

| Prüfung | Befehl | Ergebnis |
| --- | --- | --- |
| Release-Build | `dotnet build KodimansAllInOne.slnx -c Release` | 0 Warnungen, 0 Fehler |
| Testprojekte (xUnit) | `dotnet test KodimansAllInOne.slnx -c Release --no-build` | 303 bestanden (273/29/1), 0 Fehler |
| Fire-TV-Harness | `dotnet run --project tests\Kodimans.FireTv.Tests -c Release` | **18/18** bestanden, darunter „Fernbedienung sendet nur feste Tasten mit festen Keycodes“ und „Texteingabe ist begrenzt, kodiert Leerzeichen und gibt den Text nie zurück“ |
| Live-Region | `dotnet run --project tests\Kodimans.LiveRegion.Tests -c Release` | alle bestanden, **18** Statusfelder (neu: `FireTv.RemoteStatus`) |
| App-Diensttests | `dotnet run --project tests\Kodimans.App.Tests -c Release` | alle `PASS`, darunter die erweiterte Sperre der Fernbedienung |
| Gesamtharness | `pwsh -File scripts\test.ps1` | Exit 0, **315** `PASS`/0 `FAIL`/1 `SKIP` (vorher 313; die zwei neuen Fire-TV-Tests) |
| Formatierung | `dotnet format KodimansAllInOne.slnx --verify-no-changes --no-restore` | Exit 0 |
| Platzhalter | `scripts\checks\check-placeholders.ps1` | OK, **95** Dateien (vorher 91) |

**Beobachtung, nicht behoben:** Ein Lauf von `scripts\test.ps1` zwischen den Messungen endete mit Exit 1 und einer `FAIL`-Zeile, die nicht gesichert wurde; zwei unmittelbar folgende Läufe waren vollständig grün (315 `PASS`, Exit 0). Die betroffene Prüfung ließ sich daher **nicht** bestimmen. Der Befund wird nicht als „grün“ verbucht: Sollte er erneut auftreten, ist die Ausgabe vollständig zu sichern, bevor ein Meilenstein abgenommen wird.

**Nicht geprüft:** jede Wirkung an echter Hardware — Tastendrücke gegen Launcher oder Kodi, Texteingabe in einem Suchfeld (M11-10). Die Aussage reicht nur so weit, wie der deterministische `adb`-Ersatz im Testrunner reicht: gebildete Argumentlisten, feste Zustände, abgelehnte Eingaben. Ob ein Fire TV einen Befehl annimmt und ob eine Anwendung reagiert, ist unbelegt.

## Messstand 08.12.2026 (fünfter Teil): Version 0.3.0 und Installer

| Prüfung | Befehl | Ergebnis |
| --- | --- | --- |
| Versionsquelle | `Directory.Build.props` | **0.3.0** (`AssemblyVersion`/`FileVersion` 0.3.0.0) |
| Release-Build | `dotnet build KodimansAllInOne.slnx -c Release` | 0 Warnungen, 0 Fehler |
| Testprojekte (xUnit) | `dotnet test KodimansAllInOne.slnx -c Release --no-build` | 303 bestanden (273/29/1), 0 Fehler |
| Gesamtharness | `pwsh -File scripts\test.ps1` | Exit 0, **315** `PASS`/0 `FAIL`/1 `SKIP` |
| Publish-Version | `(Get-Item …\publish\Kodimans.App.exe).VersionInfo` | `FileVersion 0.3.0.0`, `ProductVersion 0.3.0+0e68902` |
| Installer-Bau | `pwsh -File scripts\build-installer.ps1` | Exit 0, `Kodimans.Kodi.Tool-0.3.0-x64.msi`, **49,17 MB** |
| Installer-Prüfung | `wix msi validate …0.3.0-x64.msi` | Exit 0, nur `ICE61` und `ICE91` |
| Paketinhalt | `msiexec /a …0.3.0-x64.msi TARGETDIR=…\verify030 /qn` | Exit 0, **259** Dateien; `Kodimans.App.dll` SHA-256 `E557…9795` **gleich** dem Publish; Bezeichner `FireTvRemoteKey`/`RemoteKeys`/`RemoteText`/`SendRemoteTextCommand` enthalten |
| Fenster-Live-Prüfung (UI Automation) | gestartete Release-App, Übersicht → Fire TV | Titel `Kodimans Kodi Tool – Development`, Anzeige „DEVELOPMENT · 0.3.0“ und „Version 0.3.0“; **14** Tastenschaltflächen mit eigenem Namen, alle `IsEnabled = false` ohne Gerät, „Text senden“ ebenso; Eintrags-Namen nach der Härtung „Zurück“ … „Stumm“ statt des technischen Datensatzes |

## Messstand 08.12.2026 (sechster Teil): MSI installiert, Upgrade und Deinstallation

| Prüfung | Befehl / Vorgehen | Ergebnis |
| --- | --- | --- |
| Ausgangslage | Registry `…\CurrentVersion\Uninstall` | installiert war **0.1.0** (`{517C3888-B7BD-40DA-95C4-684E32116F3C}`), keine 0.2.0 |
| Upgrade-Voraussetzung | `UpgradeCode` aus 0.1.0- und 0.3.0-MSI gelesen | beide `{8A3F1C2D-6B4E-4F7A-9D10-5C2E8B7A1F63}` → `MajorUpgrade` greift |
| Installation (Upgrade) | `msiexec /i …0.3.0-x64.msi /qn /norestart /l*v` (UAC) | Exit 0; Log zeigt Entfernung des Produkts 0.1.0; danach **nur** 0.3.0 registriert |
| Ersetzte Dateien | Vergleich Programmordner ↔ Paketinhalt (`verify030`) | **258 = 258** Dateien, keine Differenz in beide Richtungen; `FileVersion 0.3.0.0` |
| **Befund 1 (behoben)** | Startmenü nach frischer Installation | Verknüpfung fehlte: per-user-Komponente (`HKCU`) wird im erhöhten per-machine-Lauf nicht angelegt (`ICE91`) |
| **Befund 2 (behoben)** | `msiexec /x … /qn` (Deinstallation der alten Paketfassung) | Exit 0, aber **tote** `.lnk` blieb im Profil zurück |
| Umbau | `installer/Kodimans.Kodi.Tool.wxs` | Shortcut in `ProgramMenuFolder` an der Datei-Komponente (`KeyPath = Kodimans.App.exe`), `RemoveFolder` für den Ordner |
| Installer-Prüfung (neu) | `wix msi validate … -sice ICE43 -sice ICE57` | Exit 0, nur Hinweis `ICE61` (bewusst `AllowSameVersionUpgrades`) |
| Installation (neue Fassung) | `msiexec /i …0.3.0-x64.msi /qn` (UAC) | Exit 0; Verknüpfung `C:\ProgramData\…\Start Menu\Programs\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk`, Ziel vorhanden, Zeitstempel des Laufs |
| Start über Verknüpfung | `.lnk` gestartet, UI Automation | Fenster „DEVELOPMENT · 0.3.0“ / „Version 0.3.0“, Prozess aus `C:\Program Files\Kodimans Kodi Tool` |
| Deinstallation | `msiexec /x {BA678507…} /qn` (UAC) | Exit 0; Programmordner **weg**, Startmenü-Ordner samt `.lnk` **weg**, Registry-Eintrag **weg**, `%LOCALAPPDATA%\Kodimans Kodi Tool` bleibt (gewollt) |
| Endzustand | Neuinstallation `msiexec /i …` (UAC) | Exit 0; **258** Dateien, Verknüpfung vorhanden, Registry 0.3.0 (`{BA678507-7727-45B7-8E24-88272EE91B7F}`) |

**Hinweis:** `msiexec /x <alter ProductCode>` nach einem Neubau endet mit `1605` („Produkt nicht installiert"), weil WiX v4 je Bau einen neuen `ProductCode` erzeugt. Für die Deinstallation immer über *Einstellungen → Apps* oder den aktuell registrierten Code gehen.

**Nicht geprüft:** Die MSI wurde **nicht installiert**; es gab keinen Installations-, Start-, Update- oder Deinstallationslauf aus dem Paket. Belegt sind nur Bau, Validierung, Extraktion und Byte-Gleichheit der Anwendungs-DLL. Weiterhin kein Live-Nachweis gegen Fire-TV-Hardware (M9, M10-7, M11-10).


## Messstand 08.12.2026 (siebter Teil): Kodi-Verbindung zum MacBook – 401 durch fehlenden Haken

**Befund (Nutzermeldung „Verbindung zum MacBook (Kodi) geht nicht"):** Im Formular „Kodi-Verbindung" waren Benutzername `kodi` und ein Passwort eingetragen, das Kästchen **„HTTP-Basic-Anmeldung verwenden"** war jedoch **nicht angehakt**. Die mDNS-Liste meldete für denselben Host beide Dienste (`192.0.2.121:9090` TCP-/WebSocket-JSON-RPC und `:8080` HTTP-Webserver).

| Prüfung | Mittel | Ergebnis |
|---|---|---|
| TCP-Erreichbarkeit | `Test-NetConnection 192.0.2.121 -Port 8080` | **offen** (Port 80 geschlossen) |
| TCP-Erreichbarkeit | `Test-NetConnection 192.0.2.121 -Port 9090` | **offen** |
| HTTP-POST `JSONRPC.Ping` ohne Anmeldung | `Invoke-WebRequest -Method Post http://192.0.2.121:8080/jsonrpc` | **401 Unauthorized** → Webserver läuft, verlangt Anmeldung |
| Rohes JSON-RPC auf 9090 ohne Anmeldung | TCP-Socket, `{"jsonrpc":"2.0","id":1,"method":"JSONRPC.Ping"}` | `{"id":1,"jsonrpc":"2.0","result":"pong"}` → Port 9090 prüft die Anmeldung nicht (deckt sich mit `--live-auth`) |

**Ursache im Code:** `NetworkViewModel.TryRequest` gibt ohne angehaktes Kästchen `true` mit `credentials = null` zurück (`if (!UseAuthentication) return true;`); die eingetragenen Zugangsdaten werden also gar nicht gesendet. Der Server antwortete mit 401, die Oberfläche zeigte nur „Authentifizierung erforderlich oder Zugriff verweigert." — ohne Hinweis auf das Kästchen und ohne Hinweis auf das nach jeder Aktion geleerte Passwortfeld.

**Fix (reine Meldungskorrektur):** Die drei Statusstellen unterscheiden jetzt nach dem Zustand des Kästchens: nicht angehakt → das fehlende Kästchen wird als Ursache benannt, mit Aufforderung es zu aktivieren; angehakt → Benutzername und Passwort prüfen, dazu der Hinweis auf das geleerte Passwortfeld. Betroffen: Verbindungstest (`TestAsync`), Wiedergabeabfrage (`ReadPlaybackAsync`), Sitzungsaufbau (`ConnectSessionAsync`). Übertragung der Zugangsdaten, `CanExecute`-Logik, Abbruch- und Fehlerpfade unverändert.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; neuer App-Diensttest „Verbindungstest nennt fehlendes Anmeldekästchen statt nur Zugriff verweigert" (ohne Kästchen keine Zugangsdaten + Hinweis im Status, mit Kästchen gesetzte Zugangsdaten und anderer Text); `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **316 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 315), Exit 0; App-Diensttests 94 `PASS`.

**Nicht geprüft:** ein erfolgreicher Verbindungstest gegen das MacBook selbst — dafür wäre das Kodi-Passwort nötig. Belegt sind nur Erreichbarkeit (8080/9090 offen) und die 401-Antwort ohne Anmeldung.


## Messstand 08.12.2026 (achter Teil): Version 0.3.1 gebaut und installiert

**Anlass:** Der Meldungs-Fix aus dem siebten Teil (fehlendes Anmeldekästchen als 401-Ursache) sollte installierbar werden.

| Schritt | Mittel | Ergebnis |
|---|---|---|
| Version | `Directory.Build.props` | **0.3.1** (`AssemblyVersion`/`FileVersion` 0.3.1.0), Release-Notes `docs/releases/0.3.1.md` |
| MSI bauen | `scripts/build-installer.ps1` | **Exit 0** → `artifacts/installer/Kodimans.Kodi.Tool-0.3.1-x64.msi` |
| Paketprüfung | `wix msi validate … --acceptEula wix7` | Exit 0, nur `ICE61` (`AllowSameVersionUpgrades`, bekannter Hinweis) |
| Installation | `msiexec /i …0.3.1-x64.msi /qn /norestart /l*v` (UAC) | **Exit 0**; Protokoll `artifacts/installer/install-0.3.1.log` |
| Upgrade | Registry `…\Uninstall\*` | **nur** „Kodimans Kodi Tool 0.3.1" (`{9F7B86E8-7800-499D-A302-F1D6F60C0B1F}`); 0.3.0 entfernt |
| Dateien | `C:\Program Files\Kodimans Kodi Tool` | `Kodimans.App.exe` mit `FileVersion 0.3.1.0`, `ProductVersion 0.3.1+589e70d`; **258** Dateien |
| Startmenü | `C:\ProgramData\…\Start Menu\Programs\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk` | vorhanden |
| Fix im Paket | `Kodimans.App.dll` (UTF-16-Textsuche) | enthält `ist nicht angehakt` und `das Passwortfeld leert sich nach jeder Aktion` |
| Fenster | UI Automation | „Kodimans Kodi Tool – Development", Anzeige „DEVELOPMENT · 0.3.1" und „Version 0.3.1" |
| Verbindung (Nutzer-Screenshot) | Formular mit Haken, Benutzer `kodi`, Passwort | „JSON-RPC-Antwort entspricht Ping. Identität und Echtheit des Geräts sind nicht nachgewiesen." |

**Nicht geprüft:** Folgeaktionen (Wiedergabe abfragen, Navigationsfähigkeiten, Befehle) gegen das MacBook — dafür müsste das Kodi-Passwort bei jeder Aktion erneut eingegeben werden; ein automatisierter Nachweis ist ohne dieses Geheimnis nicht möglich. Fire-TV-Hardware (M9, M10-7, M11-10) weiterhin offen.


## Messstand 08.12.2026 (neunter Teil) — Live-Steuerung mit Anmeldung

**Live-Befund am MacBook (Kodi 21.3, `http://192.0.2.121`, ausschließlich lesend außer einem `Input.Up`):**

| Prüfung | Ergebnis |
| --- | --- |
| Port 8080 ohne Anmeldung | `401`, `WWW-Authenticate: Basic realm="Kodi"` |
| Port 9090 ohne Anmeldung (`JSONRPC.Ping`) | `{"result":"pong"}` |
| Port 9090 `Settings.GetSettingValue` | `services.webserverauthentication = true`, `services.webserverusername = kodi` |
| Port 8080 mit richtiger Anmeldung | `JSONRPC.Ping` **200 `pong`**; `JSONRPC.Permission` `"Navigate": true`; `JSONRPC.Introspect` (`Input.Up`) `type: method`, `permission: Navigate`; `Input.Up` **200 `OK`** |
| Port 8080 mit abweichendem Passwort | `401` (Ursache der Meldung „Authentifizierung erforderlich oder Zugriff verweigert“) |
| Adresse ohne Port (Port 80) | kein Dienst; der Verbindungstest scheitert sofort, der Fortschrittsbalken ist nur während der Aktion sichtbar |

**Gefundener Programmfehler:** `KodiLiveControlHttpTransport` übergab bei allen dreizehn Live-Kommandos `credentials = null`; bei aktivierter Anmeldung beantwortete Kodi jeden Klick mit 401. **Fix:** optionale `KodiBasicCredentials` im Transport, Weitergabe an `KodiNavigationHttpTransport`, `KodiPlaybackStatusClient`, `KodiPlaybackControlClient` und `KodiVolumeControlClient`; `NetworkViewModel.ExecuteLiveAsync` übernimmt die Zugangsdaten je Aktion, baut dafür einen eigenen Transport und verwirft ihn nach dem Aufruf.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet format --verify-no-changes` ohne Befund; `dotnet test` 303 bestanden (273 Unit, 29 Security, 1 UI); `scripts/test.ps1` ohne `FAIL`, neuer App-Diensttest „Live-Steuerung überträgt bei aktivierter Anmeldung je Aktion eigene Zugangsdaten“ (ungültiger Benutzername wird abgewiesen, jede Aktion erhält einen eigenen Transport, kein Passwort in einem Status, Feld bleibt gefüllt, Transport ohne Anmeldung bleibt ungenutzt).

**Paket 0.3.2:** MSI `artifacts/installer/Kodimans.Kodi.Tool-0.3.2-x64.msi` (49,19 MB), `msiexec /i … /qn /norestart /l*v` **Exit 0** (`install-0.3.2.log`), 0.3.1 per `MajorUpgrade` entfernt, nur „Kodimans Kodi Tool 0.3.2“ (`{17F997E9-6C54-4946-9626-4B3FAEC18DDF}`), **258** Dateien, `FileVersion 0.3.2.0`, `ProductVersion 0.3.2+f7052f9`; die installierte `Kodimans.App.dll` enthält `Benutzername fehlt` (UTF-16) und `Klick erneut mitgesendet` (UTF-8/BAML), die alte Formulierung fehlt.

**Nicht geprüft:** Bedienung des Live-Blocks im installierten Fenster mit echten Zugangsdaten (interaktive Passworteingabe, bleibt Nutzerabnahme); Fire-TV-Hardware (M9, M10-7, M11-10).

## Messstand 08.12.2026 (zehnter Teil) – Versionen 0.3.3 bis 0.3.6

Vier Fehlerbehebungen aus dem Betrieb, jeweils in der installierten Vorversion nachgestellt (UI Automation, Kodi 21.3 unter `http://192.0.2.121:8080`):

| Version | Befund | Änderung | Nachweis |
| --- | --- | --- | --- |
| 0.3.3 | Passwortfeld wurde nach jeder Aktion geleert, danach `401`; die Live-Steuerung war an eine WebSocket-Sitzung gebunden, obwohl jeder Befehl eine eigene HTTP-Anfrage ist | Kästchen „Passwort im Profil speichern (verschlüsselt, nur dieser Windows-Benutzer)“ mit DPAPI-Ablage; Live-Steuerung an den geprüften HTTP-Endpunkt gebunden; eigener Text, wenn das Passwortfeld leer ist | Live: Live-Knopf **ohne** Sitzung meldet „Aktion bestätigt.“ |
| 0.3.4 | „Profil laden“ meldete „Geräteprofile geladen: 1.“, wählte aber nichts aus — „Profil übernehmen“ blieb gesperrt (`enabled=False`) | `ReplaceProfiles` wählt das erste Profil aus; nach „Profil speichern“ bleibt das gespeicherte Profil gewählt | Live: „Profil übernehmen“ `enabled=True`; App-Diensttest hält die Auswahl fest |
| 0.3.5 | Der Listeneintrag trug den technischen Datensatz `KodiDeviceProfile { Id = … }` als zugänglichen Namen (WPF bildet ihn aus `ToString()`) | `KodiDeviceProfile.ToString()` liefert nur den Profilnamen | Live: `Auswahl nach Laden: 1 -> Kodi (kodi-beispiel.invalid)`; `Kodimans.DeviceProfiles.Tests` 5/5 |
| 0.3.6 | „Lautstärke abfragen“ fragte `Application.GetVolume` ab; die Methode gibt es in Kodi 21 nicht mehr (Antwort `-32601`) | Abfrage über `Application.GetProperties` mit dem Feld `volume` (ganze Zahl 0–100); angezeigt wird weiterhin nur „Antwort erhalten.“ | Live: alle 15 Befehle in einem Lauf; Setzen gegengeprüft (`{"volume":40}`), Ausgangswert 99 wiederhergestellt |

**Wiedergabe/Pause gegen einen wirklich laufenden Player (Nachtrag zu 0.3.6):** `Player.Open` startete eine Datei der Videoquelle (Lautstärke vorher auf 20 gesenkt). Der Gerätezustand wurde unabhängig vom angezeigten Text über `Player.GetProperties` gelesen → `speed`: Ausgangslage `1`, nach dem ersten Klick „Wiedergabe oder Pause“ `0` (Pause), nach dem zweiten `1` (läuft weiter), nach „Wiedergabe stoppen“ kein aktiver Player. Die App meldete jedes Mal „Aktion bestätigt.“; ohne laufenden Player bleibt es beim festen Text „Kein aktiver Player.“ (kein Fehler). Lautstärke danach wieder 99.

**Zugangsdaten rotiert (Nachtrag zu 0.3.6):** `services.webserverpassword` wurde über `Settings.SetSettingValue` ersetzt (`result=True`); anonym weiterhin `HTTP 401`, mit dem neuen Passwort `HTTP 200`, ein Kodi-Neustart war nicht nötig. Die Anwendung speicherte das neue Passwort erneut im DPAPI-Speicher; nach einem Neustart der Anwendung war der Verbindungstest grün („JSON-RPC-Antwort entspricht Ping.“), „Lautstärke abfragen“ meldete „Antwort erhalten.“, die Profilliste enthielt genau ein Profil. Gegenprobe: Weder die Dateien unter `%LOCALAPPDATA%\Kodimans Kodi Tool` (`devices.json`, `settings.json`, `cred-….cred`, `diagnostics.log`) noch eine versionierte Datei enthalten das Passwort im Klartext.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit, 29 Sicherheit, 1 UI) bestanden; `dotnet format --verify-no-changes` ohne Befund; MSI 0.3.5 mit Erhöhung installiert (`FileVersion 0.3.5.0`). Details je Version: `docs/releases/0.3.3.md` bis `docs/releases/0.3.6.md`.

**Nicht geprüft:** Fire-TV-Hardware (M9, M10-7, M11-10; `adb devices` meldet kein Gerät), akustischer Screenreader-Hörtest (kein Screenreader installiert), Live-Nachweis unter Linux/macOS (ausgeschlossen), Codesignatur und Auto-Update (entschieden: nicht vorhanden). Die Prüfwerkzeuge dieses Abschnitts liegen **versioniert** unter `scripts/live/` (Aufruf und Sicherheitsregeln in `scripts/live/README.md`); die zugehörigen Rohlauf-Protokolle bleiben unter `artifacts/live-check/` und sind nicht versioniert, weil `artifacts/` per `.gitignore` ausgeschlossen ist. Die Nachweise sind damit nachvollziehbar, ohne dass Geräteadressen oder Zugangsdaten im Repository liegen.


## Messstand 09.12.2026 (siebzehnter Teil) – Version 0.3.8: Installer repariert, Oberfläche am Paket abgenommen

**Anlass.** Die mit 0.3.7 veröffentlichte MSI ließ sich auf dem Prüfrechner (Windows 11, Build 26300) nicht installieren: `msiexec /i Kodimans.Kodi.Tool-0.3.7-x64.msi /qn /norestart /l*v …` endete mit **1603**, im Protokoll `artifacts/installer/install-0.3.7.log` steht „Kodimans Kodi Tool benoetigt Windows 10 ab Version 1607 (Build 14393) oder Windows 11, 64 Bit.“ mit `LaunchConditions` Rückgabewert 3. Kein Rechteproblem: Dasselbe Protokoll bestätigt „Running product … with elevated privileges“.

**Ursache (gemessen, nicht vermutet).** Windows Installer meldete auf diesem Rechner `VersionNT = 603` und `WindowsBuild = 9600` — die Werte von Windows 8.1 — obwohl die Registry `CurrentMajorVersionNumber = 10` und `CurrentBuildNumber = 26300` führt. Gegenprobe mit einer **fremden** MSI (`Bonjour64.msi`, administrativer Auszug): ebenfalls 603/9600 bei Exit 0. Dieselben Werte stehen in allen älteren Protokollen (0.3.4 bis 0.3.6). Damit war die Bedingung `VersionNT64 >= 603 AND WindowsBuild >= 14393` bei einer Erstinstallation nie erfüllbar.

**Behebung.** `installer/Kodimans.Kodi.Tool.wxs` liest den Build über `RegistrySearch` (Wert `CurrentBuildNumber`, `Type="raw"`, Eigenschaft `OSBUILDNUMBER`) und vergleicht numerisch: `Installed OR (VersionNT64 >= 603 AND OSBUILDNUMBER >= 14393)`. Zwei verworfene Zwischenstände sind mitbelegt: `Type="integer"` existiert in WiX 7 nicht (Fehler `WIX0021`, erlaubt sind `directory`, `file`, `raw`), und `CurrentMajorVersionNumber` landet als `#10` in der Eigenschaft (`WINMAJORVERSION = #10` im Protokoll), was kein Zahlenvergleich ist.

**Installation (neu, 09.12.2026).** `msiexec` Exit **0**; `Property(S): OSBUILDNUMBER = 26300`; „Die Installation wurde erfolgreich abgeschlossen.“ Erhöhung von 0.3.6: `FindRelatedProducts` Rückgabewert 1, `RemoveExistingProducts` nennt `Kodimans.Kodi.Tool-0.3.6-x64.msi`; Deinstallations-Eintrag **0.3.8** (`{43D9A608-47BB-44B7-B241-CE6B092BA0F8}`), der alte 0.3.6-Eintrag `{91A47738-374C-43C9-B085-BCD1DAA28894}` ist fort. `C:\Program Files\Kodimans Kodi Tool`: **258 Dateien**; `Kodimans.App.exe` `FileVersion 0.3.8.0`, `ProductVersion 0.3.8+c43a0f1792b5` (der Zusatz ist der Stand des Quellbaums beim Bau, nicht der Fehlerbehebungs-Commit); Startmenü-Verknüpfung `Kodimans Kodi Tool.lnk` vorhanden. Administrativer Auszug der MSI (`msiexec /a`): **259 Dateien**, davon eine die MSI selbst — die installierte Dateimenge ist damit vollständig.

**Oberflächenabnahme am installierten Paket** — neuer Schritt `scripts/live/uia-check.ps1 -Step vega` (ohne Gerät; Adresse `192.0.2.10` aus dem reservierten TEST-NET-1-Bereich, Port 5555):

- Fenstertitel **„Kodimans Kodi Tool – Alpha“**, zeichengenau geprüft (Gedankenstrich U+2013, Codepoints 8211).
- Seitenleiste **„ALPHA · 0.3.8“** (ohne feste Version im Skript gelesen).
- Seite „Vega OS (Diagnose)“ erreichbar; fünf Fähigkeitszeilen: „Diagnose einer Adresse · verfügbar“, „VDA-Verbindung · gesperrt“, „VPKG-Installation · gesperrt“, „Debug-Protokolle · gesperrt“, „Kodi auf Vega OS · gesperrt“ — **jede Sperre mit genanntem Grund**.
- Live-Region-Feld `VegaDiagnosisStatus` vorhanden („Noch nicht geprüft.“); nach einer Prüfung von `192.0.2.10:5555`: „Keine Antwort innerhalb des Zeitlimits: Adresse falsch, Gerät aus oder Port blockiert. Es wurde genau ein Versuch unternommen.“

**Messstand.** Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **332 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format whitespace --verify-no-changes` ohne Befund; MSI 49,18 MB, ZIP 59,41 MB, `wix msi validate` Exit 0 mit bekanntem `ICE61`.

**Nicht geprüft.** Fire-TV-Hardware (M9, M10-7, M11-10), Vega-Hardware und SDK-Host (M12-8), akustischer Screenreader-Hörtest, Installation auf einem echten Windows 10 oder Windows 8.1 (das Gatter soll Windows 8.1 weiterhin abweisen — auf diesem Rechner nicht reproduzierbar, weil der Installer dort falsche Werte liefert), Codesignatur und Auto-Update. Details: `docs/releases/0.3.8.md`.

## Messstand 09.12.2026 (achtzehnter Teil) – Release-Prüfsummen: Skript gegen die 0.3.8-Pakete geprüft

Anlass: `scripts/build-release.ps1` ist neu (Prüfsummendatei statt Handarbeit). Geprüft wurde gegen die **vorhandenen, veröffentlichten** 0.3.8-Pakete; kein Paket wurde neu gebaut, damit die Datei mit den Serverwerten vergleichbar bleibt.

| Prüfung | Aufruf | Ergebnis |
|---|---|---|
| Vergleich Pakete ↔ Prüfsummendatei | `build-release.ps1 -SkipBuild -Verify` | Exit **0**, zwei `OK` (`…-x64.msi`, `…-x64-portable.zip`) |
| Datei neu erzeugen | `build-release.ps1 -SkipBuild` | Exit **0**, Ergebnis **bytegleich** zur veröffentlichten Datei (209 Bytes; `F537B4FF…` MSI, `2EF1A328…` ZIP) |
| Verfälschte Prüfsumme | Eintrag auf `0000…` gesetzt, dann `-Verify` | Exit **1**, Meldung mit Datei- und Protokollwert |
| Fehlendes Paket | ZIP vorübergehend umbenannt, dann `-Verify` | Exit **1**, „FEHLER: Paket fehlt: …“ |
| Syntaxprüfung | `[Parser]::ParseFile` | **0** Fehler |

**Messstand.** `scripts/test.ps1` Exit **0** mit **332 `PASS`/0 `FAIL`/1 `SKIP`** (unverändert; kein C#-Code geändert). CI-Lauf `48275443562` für den Branch `alpha`: grün (Build Debug und Release, `dotnet format whitespace --verify-no-changes`). `PSScriptAnalyzer` ist auf diesem Rechner nicht installiert — **kein** Lint-Lauf, das bleibt offen.

**Nicht geprüft.** Alles Hardwaregebundene bleibt unverändert offen (Fire-TV, Vega/SDK-Host, Screenreader-Hörtest, Windows 10/8.1-Installation, Codesignatur, Auto-Update). Ein Bauweg ohne `-SkipBuild` wurde in diesem Schritt **nicht** ausgeführt (er hätte die Pakete und damit die Prüfsummen verändert).

## Messstand 09.12.2026 (neunzehnter Teil) – Produktentscheidungen ohne Codeänderung: kein Screenreader, keine Backup-Verschlüsselung

Anlass: `Kodiman_Himself` hat entschieden, dass dieses Werkzeug **keinen Screenreader** braucht und die Backup-Archive **nicht verschlüsselt** werden. Beides waren bisher als offene Punkte geführt; es handelt sich um **aufgehobene Anforderungen**, nicht um bestandene Prüfungen. Es wurde kein Programmcode geändert.

| Prüfung | Ergebnis |
|---|---|
| Suche nach vorhandener Verschlüsselungslogik für Archive (Muster `Verschl`, `Encrypt`, `Protect` in `src/`) | nur DPAPI-Zugangsdaten und `protected override` — **kein** Schalter, **kein** Platzhalter, **kein** UI-Text zur Archivverschlüsselung |
| `scripts/test.ps1` | Exit **0**, **332 `PASS`/0 `FAIL`/1 `SKIP`** (unverändert) |
| Dokumentationsabgleich (Screenreader, Backup-Verschlüsselung) | `README.md`, `ROADMAP.md`, `docs/meilensteine/README.md`, `OFFENE-ENTSCHEIDUNGEN.md` (Abschnitt 3 mit Nachtrag, neuer Abschnitt 5), `M6-ABNAHME.md`, `M6-Backup-Recovery.md`, `M8-ABNAHME.md`, `CHANGELOG.md`, `FORTSETZUNG.md` aktualisiert |

**Nebenbefunde (korrigiert):** `FORTSETZUNG.md` führte zwei Abschnitte mit der Nummer „achtzehnter Teil“ (09.12. und 08.12.) — der Abschnitt zum Release-Skript heißt jetzt **zweiundzwanzigster Teil**, der neue **dreiundzwanzigster** (höchste vorhandene Nummer war 21). `ROADMAP.md` behauptete noch, die Live-Prüfwerkzeuge unter `artifacts/live-check/` seien nicht versioniert; sie liegen versioniert unter `scripts/live/`.

**Nicht geprüft (unverändert offen).** Fire-TV-Hardware, Vega-Hardware samt SDK-Host, Windows 10/8.1-Installation, Codesignatur und Auto-Update (bewusst nicht), `PSScriptAnalyzer`-Lint (nicht installiert). Der Screenreader-Hörtest und die Archivverschlüsselung sind **keine** offenen Punkte mehr, weil die Anforderung entfallen ist — sie sind damit auch **nicht** belegt.

---

## Messstand 10.12.2026 (zwanzigster Teil) – Version 0.4.1: eigenes Anwendungssymbol

Anlass: Die Anwendung hatte kein eigenes Symbol. Neu sind `scripts/make-icon.ps1` (zeichnet das ICO
mit GDI+), `assets/Icons/Kodimans.Kodi.Tool.ico`, `<ApplicationIcon>` in der Projektdatei,
`<Icon>`/`ARPPRODUCTICON`/Verknüpfungssymbole in der `.wxs` und der Schalter `-d IconPath=…` aus
`scripts/build-installer.ps1` samt Abbruch, wenn die Datei fehlt.

| Prüfung | Ergebnis |
|---|---|
| `dotnet build -c Release` | 0 Warnungen, 0 Fehler |
| `dotnet format KodimansAllInOne.sln whitespace --verify-no-changes` | Exit 0 (Lösungsdatei nötig: `.sln` und `.slnx` liegen beide im Wurzelverzeichnis) |
| ICO reproduzierbar | zweiter Lauf nach `%TEMP%` ergab denselben SHA-256 `D464002E…54DB18` |
| `scripts/test.ps1` | Exit **0**, **341 `PASS`/0 `FAIL`/1 `SKIP`** |
| ICO in der MSI | gesamter Block (89 980 Byte) bei Offset 20 480 **bytegleich** |
| PNG 256 px in `Kodimans.App.exe` | **bytegleich** gefunden |
| Tabellen der MSI (`Icon`, `Shortcut`, `Property`) | `AppIcon` vorhanden; beide Verknüpfungen `Icon_ = AppIcon`, `Target = [#KodimansAppExe]`; `ARPPRODUCTICON = AppIcon` |
| `wix msi validate` | Exit 0, nur ICE61 (bekannt: `AllowSameVersionUpgrades`) |
| Pakete | MSI 49,29 MB, portables ZIP 59,45 MB, `SHA256SUMS.txt` neu geschrieben |

**Nebenbefund (im Test korrigiert, nicht im Produkt):** Ein Wiederholungslauf meldete „Genau eine
Sitzung je Fenster: weiterer Aufbau ist währenddessen gesperrt: Erste Sitzung wurde nicht
geschlossen.“ `NetworkViewModel.RunSessionLoopAsync` setzt `IsSessionActive` vor
`DisposeSessionAsync`; die Prüfung fragte `Closed` sofort nach dem Flag ab. Sie wartet jetzt auf das
Schließen (5-Sekunden-Grenze). Drei zusätzliche App-Harness-Läufe und der Gesamtlauf waren grün.

**Nicht geprüft.** Darstellung des Symbols nach echter Installation (Paket für dieses Release nicht
erneut installiert), Symbol auf Windows 10/8.1, Codesignatur. Unverändert offen: Fire-TV- und
Vega-Hardware, M12-8, E3 (Kodi-VPKG).

---

## Messstand 10.12.2026 (einundzwanzigster Teil) – Version 0.4.1, Vega-Befund

**Anlass.** `Kodiman_Himself` führte die ausgelieferte 0.4.1 gegen sein Netz aus: Im Bereich „Fire TV
(ADB)“ stand ein autorisiertes Gerät ohne Modell, danach nur „Die Geräteeigenschaften konnten nicht
gelesen werden. Ohne sie wird nichts installiert oder übertragen.“ – ohne Grund.

**Live-Messung (nur lesende Befehle, Gerät `192.168.178.124`, SSDP-Kandidat `AFTCR001`):**

| Prüfung | Ergebnis |
|---|---|
| `adb devices -l` | `192.168.178.124:5555   device   transport_id:5` |
| `adb shell echo ok` | `ok` |
| `adb shell getprop` | `/bin/sh: getprop: command not found` |
| `command -v getprop / pm / input / am / dumpsys / logcat` | jeweils nicht vorhanden |
| `ls /system/bin` | `No such file or directory` |
| `uname -a` | `Linux firestick-… 6.1.25-mainline+ … armv7l GNU/Linux` |

**Befund.** Vega OS hat einen ADB-Dienst (`device`, Shell antwortet), aber kein Android. Die Sätze
„ADB gibt es dort nicht“ (Gerätesuche, M9–M11, „Über das Programm“) und „eine ADB-Kennung belegt
Fire OS oder Android“ (Vega-Diagnose) waren damit falsch; die Ablehnung von APK-Installation,
Fernbedienung und Kodi-Steuerung bleibt richtig, weil `pm`, `input` und `am` fehlen.

**Änderungen.** `AdbFailureReason.ShellCommandMissing` (Marker `: command not found` und
`inaccessible or not found`, geprüft vor den „not found“-Markern), `AdbPropertiesResult.Failure`,
`FireTvViewModel` hängt die Ursache per `DescribeWithFallback` an; Texte in Gerätesuche,
„Über das Programm“, Vega-Diagnose und Vega-Beschreibung berichtigt; `M9`, `M10`, `M11`, `M12`, `M13`
und `CHANGELOG` nachgezogen.

**Ergebnis.**

| Prüfung | Ergebnis |
|---|---|
| `dotnet build KodimansAllInOne.sln` (Debug) | 0 Warnungen, 0 Fehler |
| `scripts/test.ps1` (Release, 14 Projekte) | Exit 0, **341 PASS / 0 FAIL / 1 SKIP** |
| `Kodimans.FireTv.Tests` | 18/18; sechs zusätzliche Prüfungen in bestehenden Blöcken |
| `Kodimans.Vega.Tests` | 12/12; drei zusätzliche Prüfungen |
| Fensterprüfung per UI Automation (Debug-Build) | Fehlertext „Geräteeigenschaften“ mit Ursache, „Über das Programm“, Vega-Beschreibung und Vega-Diagnoseantwort erschienen wie erwartet |

**Fensterprüfung im Wortlaut (gekürzt).** „Die Geräteeigenschaften konnten nicht gelesen werden. Ohne
sie wird nichts installiert oder übertragen. Ursache: Die Shell des Geräts läuft, kennt den Befehl
aber nicht. Auf Vega OS fehlen die Android-Werkzeuge wie getprop …“ und in der Vega-Diagnose „Der
Port antwortet, sendet aber nichts: keine Aussage möglich. … so verhielt sich am 10.12.2026 ein
Vega-OS-Gerät. Auch das ist kein Beweis.“

**Nicht geprüft.** Ob Vega-Geräte ADB ab Werk anbieten oder Developer-Optionen brauchen (die
Verbindung war bereits autorisiert); weitere Vega-Bauformen; ob die Kopplung über einen Pairing-Code
läuft; Darstellung auf Windows 10/8.1; Codesignatur. Fehlende Android-Werkzeuge belegen „kein
Android“, nicht „Vega OS“.


## Messstand 10.12.2026 (zweiundzwanzigster Teil) – macOS-Fassung, Phase 1 (Avalonia)

**Auftrag.** Portierung der Oberfläche auf macOS bei unveränderter Windows-Fassung (`M14`).

| Prüfung | Befehl / Weg | Ergebnis |
|---|---|---|
| Build der neuen Oberfläche | `dotnet build src\Kodimans.App.Cross -c Release` | 0 Warnungen, 0 Fehler |
| Build der ganzen Solution | `scripts/test.ps1` (baut `KodimansAllInOne.sln` Release in `artifacts\test-run`) | Exit 0, `Kodimans.App.Cross.dll` im Artefakt vorhanden |
| Start unter Windows | Prozess gestartet, UI Automation | Fenster „Kodimans Kodi Tool – plattformübergreifende Fassung", 22 Textknoten |
| Diagnose, geschlossener Port | Eingabe `127.0.0.1`, Port `9`, Knopf „Adresse prüfen" | „Verbindung abgelehnt: Unter dieser Adresse und diesem Port nimmt kein Dienst Verbindungen an. …" |
| Diagnose, echtes Vega-Gerät | Eingabe `192.168.178.124`, Port `5555` | „Der Port antwortet, sendet aber nichts: keine Aussage möglich. … Auch das ist kein Beweis." |
| Fähigkeitsliste | UI Automation | „Diagnose einer Adresse · verfügbar", alle übrigen „gesperrt" mit benanntem Grund |
| Neuer Harness | `dotnet run --project tests\Kodimans.Cross.Tests -c Release` | 7 `PASS`, 0 `FAIL` |
| Gesamtlauf | `scripts/test.ps1` | Exit 0, **348 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 341; +7) |
| Formatierung | `dotnet format KodimansAllInOne.sln whitespace --verify-no-changes` | Exit 0 |
| macOS-Bibliotheken in der Ausgabe | Mach-O-Kopf der drei `runtimes/osx/native`-Dateien | `CAFEBABE` → Universal-Binaries (x64 + arm64) |

**Inhalt der sieben neuen Prüfungen.** Kerndiagnose-Text unverändert übernommen; Adresse und Port
stehen nie im Statustext; Knopf während der Prüfung gesperrt und danach wieder frei; Abbruch endet mit
festem Text; Ausnahme endet mit festem Text ohne Rohmeldung; ungültige Adresse löst **keine**
Verbindung aus; Fähigkeitsliste und Plattformangabe stimmen mit der Kernbibliothek überein; Hinweis-
und Über-Text nennen `getprop`, macOS/Ubuntu und die Abgrenzung „WPF".

**Nicht geprüft.** Lauf auf macOS (kein macOS in dieser Umgebung); `osx-arm64`-Publish (Paketcache
enthält nur `win-x64`, deshalb RID-loser Build); `.app`-Bundle, Codesignierung, Notarisierung;
Barrierefreiheit nach macOS-Regeln; Verhalten mit installierter .NET-10-Runtime auf dem MacBook.

## Ergänzung 10.12.2026: ADB in der plattformübergreifenden Fassung (M14, Phasen 2 und 3)

**Umfang.** `AdbToolLocator` ist plattformfähig (`AdbHostPlatform`, `adb.exe` beziehungsweise `adb`,
Suchorte für macOS und Linux), der Windows-Zweig bleibt zeichengleich. Die Avalonia-Fassung hat eine
ADB-Seite (`AdbViewModel`): Werkzeugsuche, Versionsprüfung, Geräteliste, Geräteeigenschaften samt
`ShellCommandMissing`-Ursache.

**Geprüft.**

- `Kodimans.FireTv.Tests`: neuer Test für beide Zweige (Dateiname, Suchorte, Reihenfolge,
  PATH-Trenner `;`/`:`, Ablehnung von `adb.exe` auf macOS und von Unix-Pfaden unter Windows); der
  bestehende Windows-Test läuft unverändert grün.
- `Kodimans.Cross.Tests`: **7 → 14** Prüfungen (Version, zu altes Werkzeug, gekürzte Seriennummern,
  Fire-OS-Eigenschaften, `ShellCommandMissing`, gesperrte Eigenschaften ohne Gerät, Abbruch) — alle
  ohne Gerät und ohne Netz.
- `scripts/test.ps1`: Exit 0, **356 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 348).
- Release-Build der Lösung: **0 Warnungen/0 Fehler**; `dotnet format whitespace --verify-no-changes`
  Exit 0.
- Live unter Windows über UI Automation (nur lesend): 27 Textknoten; „Werkzeug suchen" →
  „Werkzeug gefunden und verwendbar (Version 1.0.41)"; „Geräteliste lesen" → „Kein Gerät gemeldet …";
  „Geräteeigenschaften lesen" korrekt **gesperrt**.

**Nicht geprüft.** Lauf auf macOS (weiterhin kein macOS vorhanden); Gerätezugriff (kein Gerät
angeschlossen, deshalb Eigenschaften und Ursachen nur gegen den Stub); Sicherung, Installation,
Kodi-Steuerung, `.app`-Bundle.

## Messstand 11.12.2026 (dreiunddreißigster Teil) – Version 0.4.3: Links auf der Startseite

Nach der Installation von 0.4.2 zeigte das Bildschirmfoto von `Kodiman_Himself` die Startseite mit
korrektem Gecko-Symbol, **KODIMANS** und **ALPHA · 0.4.2**, aber ohne die vier Support-Links; die
lagen nur auf „Über das Programm“. 0.4.3 legt dieselben vier Knöpfe zusätzlich auf die Startseite.

- **Oberfläche:** Karte „Unterstützen und Links“ über der Übersicht mit *Über Ko-fi unterstützen*,
  *Webseite öffnen*, *GitHub öffnen*, *Telegram öffnen*; dieselben Befehle und derselbe sichere
  `TryOpen`-Pfad wie auf der Über-Seite, kein Öffnen beim Laden. Eigene Automationsnamen
  („Startseite: …“) und `AutomationId`s (`DashboardSupportButton`, `DashboardWebsiteButton`,
  `DashboardGitHubButton`, `DashboardTelegramButton`); der Linkstatus ist ein zweites Live-Feld
  (`DashboardLinkStatus`).
- **Automatisierte Prüfungen:** Live-Region-Tests **22 → 23** Statusfelder, ausdrücklich **zwei**
  `LinkStatus`-Einbindungen und die Startseiten-`AutomationId`; neuer FlaUI-Test
  `Startseite_Zeigt_Die_Vier_Linkknoepfe` prüft die vier Knöpfe und das Statusfeld im laufenden
  Fenster (UITests **2/2** bestanden). `scripts/test.ps1`: **Exit 0**, **379 `PASS`/0 `FAIL`/1
  `SKIP`** (unverändert; der `SKIP` ist der bekannte Reparse-Test ohne Symbol-Link-Recht). Release-
  Build der Lösung: **0 Warnungen, 0 Fehler**.
- **Sichtprüfung des Publish-Builds:** Über UI Automation gelesen und als
  `artifacts/dashboard-links.png` (nicht versioniert) festgehalten: Startseite mit **ALPHA · 0.4.3**,
  Karte „Unterstützen und Links“, vier bedienbare Knöpfe, leeres Live-Statusfeld.
- **Pakete:** MSI `Kodimans.Kodi.Tool-0.4.3-x64.msi` **52 068 352 Byte** (SHA-256
  `888682F3E4EAEE3356B4CFBBDD0A33EAEEEC168C155BD0C4F9A5AC1F458B4515`), portables ZIP
  **62 765 413 Byte** (SHA-256
  `0CC260E13E6B24AD683E7456AF82C9FBC1A10CBD21220C8BEEAABCD398476D60`); `wix msi validate` Exit 0,
  ICE61-Warnung (Maximalversion 0.4.3 nicht kleiner als aktuelles Produkt) bei gleicher Version
  dokumentiert; Publish-EXE **0.4.3.0** mit 32 × 32-Symbol.

**Nicht geprüft.** Die 0.4.3-MSI war zum Messzeitpunkt **nicht installiert** (keine Adminrechte in
dieser Sitzung); kein Link wurde angeklickt (kein Browserstart, keine Netzverbindung); Darstellung bei
150 % Skalierung nicht gesichtet. Die UITests brauchen eine angemeldete Desktop-Sitzung und sind
nicht Teil von `scripts/test.ps1`.


## Messstand 11.12.2026 (zweiunddreißigster Teil) – Version 0.4.2: Markenbild, Name, Links

**Anlass.** `Kodiman_Himself` lieferte das Gecko-Logo und wünschte es als echtes Anwendungssymbol,
außerdem den Namen „Kodimans Kodi Tool“ überall und vier Support-Links auf der Über-Seite.

**Änderungen.** `scripts/make-icon.ps1` neu (Rand-Flood-Fill nur für zusammenhängendes Fast-Weiß,
Zuschnitt auf den sichtbaren Rand, zehn Größen 16–256 px, DIB bis 96 px, PNG für 128/256, Selbstprüfung);
`assets/Icons/Kodimans.Kodi.Tool.ico` **196 823 Byte**; Einbau als `ApplicationIcon`, WPF-Ressource,
`Window.Icon` und MSI-`AppIcon`/`ARPPRODUCTICON`. Seitenleiste **KODIMANS**, Warndialog über
`AppPaths.ProductName`. Neu `ProductLinks` mit vier festen https-Adressen und `TryOpen` (nur https,
Standardbrowser, Fehlertext nur mit Host); vier Befehle im `ShellViewModel`, vier Knöpfe und ein
Live-Feld auf der Über-Seite, kein automatisches Öffnen. Version **0.4.2** in
`Directory.Build.props`.

**Belegt.**

- Release-Build: **0 Warnungen/0 Fehler**. `scripts/test.ps1`: Exit 0, **379 `PASS`/0 `FAIL`/1
  `SKIP`** (vorher 378); neuer Test „Über-Seite: vier feste Links, nur auf Klick“ bestanden,
  Live-Region-Prüfung auf 22 Statusfelder erweitert.
- Symbol: ICO mit zehn Bildern und 196 823 Byte (Selbstprüfung im Skript); Publish-EXE meldet
  0.4.2.0 und liefert über `Icon.ExtractAssociatedIcon` ein 32 × 32-Symbol; der Symbol-Stream
  `Icon.AppIcon` ist in der MSI vorhanden.
- Installer 0.4.2: MSI **52 076 544 Byte** (SHA-256
  `83640107B63B07CC31E94F739403978B600D252C34AB343BEAFB8E2DDCA0ABA0`), portables ZIP
  **62 764 774 Byte** (SHA-256
  `BA8A37010469635D1B7221C16DBA79A15346F6DBA8F8309C9CE22DF2E13FD921`); beide aus demselben
  self-contained Publish; `wix msi validate` Exit 0 (ICE43/ICE57 wie dokumentiert unterdrückt).
- Programmstart: Fenstertitel „Kodimans Kodi Tool – Alpha“, Fenster blieb offen (manuell beendet).

**Nachinstallation (11.12.2026).** `Kodiman_Himself` installierte die MSI per-machine (Protokoll
`install-0.4.2.log`, Status 0). `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe` meldet
0.4.2.0 und ist bytegleich mit dem Publish; Startmenü- und Desktop-Verknüpfung beziehen ihr Symbol aus
`C:\Windows\Installer\{06927E9B-…}\AppIcon`, das bytegleich mit `assets/Icons/Kodimans.Kodi.Tool.ico`
ist. Die installierte Anwendung wurde gestartet und per UI Automation gelesen: **KODIMANS**,
**ALPHA · 0.4.2**, Über-Seite mit vier Link-Knöpfen; Bildschirmfoto `artifacts/installed-about.png`
(nicht versioniert). Symbolzwischenspeicher mit `ie4uinit.exe -show` erneuert.

**Nicht geprüft.** Kein Link wurde angeklickt (kein Browserstart, keine Netzverbindung), damit ist
der Browseraufruf unbelegt; die Adressen selbst wurden am 11.12.2026 abgerufen (Webseite, Portfolio
und Telegram-Kanal erreichbar; Ko-fi blockt automatisierte Abrufe mit 403, ist aber auf der eigenen
Webseite verlinkt). Darstellung bei 150 % Skalierung und Deinstallation nicht gesichtet;
Avalonia-/macOS-Fassung ohne eigenes Symbol.

## Messstand 11.12.2026 (vierunddreißigster Teil) – 0.4.3 installiert, Linkklicks belegt

**Anlass.** `Kodiman_Himself` installierte `Kodimans.Kodi.Tool-0.4.3-x64.msi` als Administrator und
bestätigte per Bildschirmfoto die Startseite mit **ALPHA · 0.4.3** und der Karte „Unterstützen und
Links“.

**Belegt.**

- **Installation:** Die Windows-Deinstallationsliste enthält genau einen Eintrag „Kodimans Kodi
  Tool“ **0.4.3**; 0.4.2 ist entfernt. `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe`
  meldet Dateiversion **0.4.3.0** (Produktversion `0.4.3+fbcd169…`), **359 936 Byte**, SHA-256
  `5B3FC09845305ABBD78AAE6882BD9B975032908162718B3A0F0FCB8FE7B985B5` – identisch mit dem
  Publish-Build.
- **Sichtprüfung (installiertes Paket):** UI Automation las Fenster „Kodimans Kodi Tool – Alpha“,
  **ALPHA · 0.4.3**, die vier Knöpfe `DashboardSupportButton`, `DashboardWebsiteButton`,
  `DashboardGitHubButton`, `DashboardTelegramButton` und das Live-Feld `DashboardLinkStatus`;
  Bildschirmfoto `artifacts/installed-dashboard-0.4.3.png` (nicht versioniert).
- **Linkklicks:** Alle vier Knöpfe wurden im installierten Programm per UI Automation ausgelöst.
  Jeder Status meldete „Im Standardbrowser geöffnet: …“ mit dem erwarteten Host
  (`website.kodiman.uk`, `kodiman1402.github.io`, `ko-fi.com`, `t.me`). Chrome als
  Standardbrowser öffnete jeweils einen neuen Tab; die Titel lauteten „KODIMAN - Home“,
  „Kodiman_Himself – Official Portfolio“, „Unbenannt“ (Ko-fi) und „Telegram: Contact @Kodiman“.
  Jeder Prüftab wurde über die Tab-Schließen-Schaltfläche geschlossen; die Tab-Anzahl kehrte
  jeweils auf 6 zurück. Protokoll `artifacts/link-click-results.txt`, Bild
  `artifacts/installed-link-click.png` (beide nicht versioniert).
- **Veröffentlichung:** GitHub Release **v0.4.3** (Pre-release) mit MSI, portables ZIP und
  `SHA256SUMS.txt`: <https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.3>.

**Nicht geprüft.** 150 % Skalierung: Das Prüfsystem nutzt 100 % (DPI 96, primär 2560 × 1440;
weitere Bildschirme 2194 × 1234 und 864 × 1536). Deinstallation und erneute Installation wurden
nicht ausgeführt (keine Adminrechte in der Prüfsitzung). Der Ko-fi-Tab blieb beim Titel „Unbenannt“;
das Öffnen ist belegt, der Seitenaufbau dort nicht bewertet. Avalonia-/macOS-Fassung weiterhin ohne
eigenes Symbol, keine Codesignatur. `scripts/test.ps1` wurde nach der Dokumentationsänderung
erneut ausgeführt: **Exit 0**, **379 `PASS`/0 `FAIL`/1 `SKIP`**; der Release-Build blieb bei
0 Warnungen/0 Fehlern.



## Messstand 11.12.2026 (fünfunddreißigster Teil) – 0.4.4: Markenzeichen im Fensterinhalt

**Anlass.** `Kodiman_Himself` fragte, wo das Gecko-Markenzeichen sichtbar sei. Bis 0.4.3 lag es
nur in Titelleiste, Taskleiste, EXE/MSI, Deinstallationsliste und Verknüpfungen; der Fensterinhalt
zeigte in der Seitenleiste ausschließlich **KODIMANS** / **Kodi Tool**. Gewünscht war der Einbau
im Fenster selbst.

**Änderung.** Über **KODIMANS** steht nun das Gecko-Logo (64 × 64 px, transparent) auf jeder
Seite. Die neue Datei `assets/Icons/Kodimans.Kodi.Tool-256.png` (256 × 256 px, 89 695 Byte,
SHA-256 `BEA38004…5ED8A`) wurde mit `scripts/make-icon.ps1` (Standardziel der 256er-PNG) aus
derselben Quelle wie
das ICO erzeugt; das ICO blieb bytegleich (`0F4F246E…52D87`). `Kodimans.App.csproj` bettet die
PNG als WPF-`Resource` ein (`Assets/Kodimans.Kodi.Tool-256.png`), sodass Publish und MSI keine
separate Bilddatei benötigen. Das Bild sitzt in einem `Label` mit
`AutomationId="AppBrandMark"` und dem Automationsnamen „Kodimans Kodi Tool – Markenzeichen“; das
Label gewährleistet die UI-Automation-Auffindbarkeit.

**Belegt.**

- Release-Build der Lösung: **0 Warnungen, 0 Fehler**.
- `scripts/test.ps1`: **Exit 0**, **379 `PASS`/0 `FAIL`/1 `SKIP`**; der `SKIP` ist der bekannte
  Reparse-Test ohne `SeCreateSymbolicLinkPrivilege`.
- FlaUI-UI-Tests: neuer Test `Startseite_Zeigt_Das_Markenzeichen` prüft `AppBrandMark` im
  laufenden Fenster, `IsOffscreen = false` und mindestens 48 px Breite; **3/3** bestanden.
- UI Automation des Release-Builds las `Text 'Kodimans Kodi Tool - Markenzeichen'
  [AppBrandMark]`, **KODIMANS**, **Kodi Tool** und **ALPHA · 0.4.4**; Bildschirmfoto
  `artifacts/dashboard-brand-0.4.4.png` (nicht versioniert).
- Sichtprüfung des Publish-Builds `artifacts/installer/publish/Kodimans.App.exe`: gleiches Bild,
  **ALPHA · 0.4.4**; Bild `artifacts/installer/publish-dashboard-0.4.4.png` (nicht versioniert).
- Pakete: `Kodimans.Kodi.Tool-0.4.4-x64.msi` **52 088 832 Byte** (SHA-256
  `5CDE250913CFA32D2B905564FD475AA1EC1E7E9A2D11CCA65BAFF7E7E6A646B2`), portables ZIP
  **62 856 190 Byte** (SHA-256
  `B4D6BF6F5F54F4F51A0AAD0429EA411C8316EEA002A15A796FCFD8243F25B003`); `wix msi validate`
  Exit 0, ICE61-Warnung (0.4.4/0.4.4) wie bei den Vorversionen dokumentiert. Publish-EXE
  **0.4.4.0**, **359 936 Byte**, SHA-256
  `4F25211766BD2366BDB44081D8E715D93C81464C10EF7D7AC5FB422243D37288`.
- **Veröffentlichung:** GitHub Release **v0.4.4** (Pre-release) mit MSI, portables ZIP und
  `SHA256SUMS.txt`: <https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.4>.


**Nicht geprüft.** Die 0.4.4-MSI ist **nicht installiert** (keine Administratorrechte in der
Prüfsitzung); installiert bleibt 0.4.3. Damit sind der Eintrag in der Deinstallationsliste und
die Sichtprüfung des installierten Fensters noch nachzuziehen. Die Darstellung bei **150 %**
Skalierung ist weiterhin nicht gesichtet (Prüfsystem 100 %, DPI 96); keine Codesignatur; die
Avalonia-/macOS-Fassung hat weiterhin kein eigenes Symbol.

