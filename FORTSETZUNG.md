# Fortsetzung

## Repository- und Buildzustand nach Commit `afd5f20`

**Messstand:** 2026-12-06, im Arbeitsbaum nach Commit `afd5f20`. Alle Zahlen sind an diesem Stand erhoben und nicht fortgeschrieben; die jeweils zugrunde liegende Erhebung ist genannt.

### Commit

- `afd5f209fba8181c0141e1d43aefd751a948a003` (Kurzform `afd5f20`) – Betreff: `Arbeitsstand mit echten Quellen versionieren und Build-Test-Gruen sichern`
- Commit-Zeitpunkt: 2026-12-06 14:24:23 +0100
- Eltern-Commit: `811a53d5c1e14ddfce630f2c8112cd5fb50ecfb3` – Betreff: `Geräteprofile und Wiedergabestatus ergänzen`, 2026-12-06 10:15:03
- Diffstat: `31 files changed, 1160 insertions(+), 11 deletions(-)`
- `git status --porcelain` im Messstand: **1 Zeile** – ` M FORTSETZUNG.md`, weil diese Überarbeitung zu diesem Zeitpunkt noch nicht committet war. Über den Zustand unmittelbar nach Commit `afd5f20` sagt das nichts aus; ein damals sauberer Arbeitsbaum ist nicht belegt und wird hier nicht behauptet.

### Versionierter Bestand

- Getrackte Dateien gesamt: 102 – davon 16 im Wurzelverzeichnis und 86 in Unterverzeichnissen (16 + 86 = 102; Ermittlung: `git ls-tree -r --name-only HEAD`)
- C#-Quellen: 48 getrackte `.cs`-Dateien, davon **11** unter `tests/` – zehn `Program.cs` der Testprogramme und `Kodimans.UITests/AppLaunchTests.cs`
- Unter `tests/` sind 28 getrackte Einträge versioniert (Ermittlung: `git ls-tree -r --name-only HEAD`)
- Zwei Projektmappendateien sind versioniert, beide mit LF im Blob und CRLF im Arbeitsbaum:
  - `KodimansAllInOne.slnx` – 121 Byte (Blob) / 126 Byte (Arbeitsbaum), 5 Zeilen; enthält ausschließlich `src/Kodimans.Core/Kodimans.Core.csproj`
  - `KodimansAllInOne.sln` – 16 818 Byte (Blob) / 17 039 Byte (Arbeitsbaum), 221 Zeilen; enthält 13 Projekte (3 unter `src/`, 10 unter `tests/`) in zwei Ordnern

### Arbeitsverzeichnis (nicht versioniert)

- Wurzel: 79 Dateien, 14 Verzeichnisse (inklusive `.git`; ohne das versteckte `.git` sind es 13)
- Verzeichnisse im Wurzelverzeichnis: `.dotnet-local`, `.git`, `.inventory`, `.vscode`, `artifacts`, `assets`, `builds`, `docs`, `scripts`, `src`, `test-environment`, `testdata`, `tests`, `tool`
- `artifacts/`: 2 Einträge auf oberster Ebene, 374 Dateien insgesamt
- Nicht vorhanden im Wurzelverzeichnis: `build/`, `dist/`, `bin/`, `obj/`. Ein Verzeichnis `builds/` existiert und ist davon zu unterscheiden.
- `git status --ignored --porcelain`: 109 ignorierte Einträge im Messstand (frühere Erhebung derselben Sitzung: 107). Die Zahl ist flüchtig, weil jeder Build `bin/`- und `obj/`-Verzeichnisse erzeugt; inhaltlich überwiegen Reste früherer Sitzungen (`_*.txt`, `state*.txt`, `*.log`) sowie Build-Ausgaben (`src/**/obj/`, `src/**/bin/`, `tests/**/obj/`, `tests/**/bin/`)
- `.gitignore`: 47 Zeilen, davon 44 aktive Muster (drei Leer- oder Kommentarzeilen)

### Dokumentationsdatei `FORTSETZUNG.md`

- Fassung von Commit `afd5f20` (`git show afd5f20:FORTSETZUNG.md`): 25 516 Byte, 133 Zeilen, 1 H1, 16 H2, 0 H3, 43 Treffer auf `Kodi`
- Arbeitsbaum nach dieser Überarbeitung: reine LF-Zeilenenden, kein BOM, genau 1 H1. Größen- und Abschnittszahlen des Arbeitsbaums werden hier bewusst nicht genannt, weil sie sich mit jeder weiteren Textänderung verschieben; die oben genannten Zahlen der Fassung von `afd5f20` sind über den genannten `git show`-Aufruf reproduzierbar.
- Das Wort `Commit` kam in der versionierten Fassung nicht vor (0 Treffer); dieser Abschnitt führt es – zusammen mit dem Kurz-Hash `afd5f20` – erstmals ein

### Build- und Prüfnachweis

- `dotnet build KodimansAllInOne.sln -c Release` (SDK 10.0.404): Exit 0, 0 Warnungen, 0 Fehler über alle 13 Projekte.
- `dotnet test` über `KodimansAllInOne.sln` oder `KodimansAllInOne.slnx` führt **keine** Tests aus: Die zehn unter `tests/` eingetragenen Projekte sind Konsolenprogramme (`OutputType=Exe`, ohne `Microsoft.NET.Test.Sdk`) mit je einer `Program.cs`. `dotnet test` baut sie nur und endet mit Exit 0, ohne ein Testergebnis zu melden – Exit 0 ist hier **kein** Testnachweis.
- Echte Testausführung: `dotnet test tests/Kodimans.UITests` (xunit) meldet `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1`. Die xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests` und `Kodimans.SecurityTests` enthalten keine Testquelldateien; dort findet `dotnet test` keinen Test. Keines der vier xunit-Projekte ist in einer der beiden Projektmappendateien eingetragen.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes`: Exit 2 mit 45 WHITESPACE-Befunden in vier Dateien – `src/Kodimans.Core/Networking/KodiJsonRpcProbe.cs`, `src/Kodimans.Core/RemoteControl/KodiNavigationHttpTransport.cs`, `src/Kodimans.Core/RemoteControl/KodiPlaybackControlClient.cs`, `src/Kodimans.Core/RemoteControl/KodiPlaybackStatusClient.cs`. Die Formatierung ist damit nicht konform.

### Grenzen dieser Messung

- Erhoben wurden Bestands-, Git-, Build-, Test- und Formatdaten. Ein Release wurde nicht erzeugt; eine Release-Abnahme fand nicht statt.
- Im Arbeitsablauf traten zwei Auffälligkeiten auf: eine Löschung vor der Bestandsaufnahme und eine `--stdin`-Anomalie. Beide sind hier als Abweichung dokumentiert und **nicht** behoben.
- Mit diesem Abschnitt ist keine Aussage über Release-Reife verbunden.

## Ergänzung: Geräteprofile, Wiedergabestatus und Restore-Vorschau (06.12.2026)

Die Netzwerkseite kann Geräteprofile ausdrücklich speichern, laden, übernehmen und entfernen. Gespeichert werden ID, Name und validierte HTTP(S)-Adresse, keine gesonderten Zugangsdaten. Ein Profilwechsel leert das Passwortfeld und verwirft Verbindungs- und Fähigkeitsnachweise; es erfolgt keine automatische Verbindung. Der Speicher ist begrenzt und verwendet eine temporäre Datei; Reparse-Prüfungen sind nicht atomar, mehrere parallel schreibende Instanzen nicht koordiniert.

Die Wiedergabeabfrage ist explizit und lesend; sie unterscheidet keine aktiven Player von Fehlern und zeigt nur begrenzte Typ-, Zeit- und Fortschrittswerte, keine Titel oder Pfade. Kein Polling oder Playback-Steuerung. Ein echter Kodi-21.3-Test bestätigte den Zustand ohne aktiven Player; ein aktiver Player und die UI Ende zu Ende mit Kodi wurden noch nicht geprüft. Kodi beendet, ursprüngliche Testeinstellungen wiederhergestellt und Webserver deaktiviert.

Die Restore-Vorschau aggregiert ausschließlich übergebene Metadaten ohne Dateizugriff. Sie ist nicht an Archiv-Snapshot oder Ziel gebunden, prüft keine Authentizität und autorisiert keine Wiederherstellung. Für Restore fehlen insbesondere gegen Verzeichnisaustausch abgesicherte handlegebundene Zugriffe, sichere Snapshot-Bindung, Konsistenzprüfung laufender Datenbanken, Staging, Rollback/Crash-Recovery und Sicherheitsabnahme.

Der erste vollständige Build scheiterte an einem Compilerfehler in einem neuen Geräteprofiltest; nach Korrektur bestanden isolierter Release-Build und zehn Testprogramme mit 0 Warnungen/Fehlern. Fünf symbolische Linktests wurden übersprungen. Die Geräte- und Statusseite wurde im Ausgangszustand visuell geprüft; Speicherung und Statusablauf wurden automatisiert mit Testdoubles, nicht interaktiv gegen Kodi geprüft. Alle M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: Archivprüfung und Navigation (06.12.2026)

Der eingeschränkte Add-on-Backup-Prüfer liest explizit geöffnete Archive ohne Extraktion, begrenzt Eingabe und Erweiterung und prüft Manifest, Dateinamen, Duplikate, zusätzliche Einträge, Größen und SHA-256 der Inhalte. Er belegt weder Authentizität noch eine sichere Wiederherstellung; der Aufrufer muss einen sicher geöffneten, stabilen Stream bereitstellen. Vollständiges Backup/Restore fehlt.

M7 enthält einen HTTP-Transport und eine Oberfläche für acht feste Navigationsmethoden. Nach explizitem Ping und gesonderter Fähigkeitenprüfung werden Aktionen einzeln freigegeben. Vor jedem Befehl werden Berechtigung und Methodenbeschreibung erneut geprüft; nach einem verlorenen Ergebnis bleibt der Ausgang ungewiss, es gibt keine automatische Wiederholung. Bei aktivierter Anmeldung muss das Passwort für jede Aktion neu eingegeben werden. Fähigkeitsprüfung und Aktion sind nicht atomar. Playback, Geräteverwaltung und vollständige Fernbedienung fehlen.

Ein echter Test gegen die portable Kodi-21.3-Testinstallation zeigte zuerst, dass Kodi `Navigate` statt `navigate` liefert; vor Korrektur wurde kein Navigationsbefehl gesendet. Der Parser akzeptiert jetzt beide Formen und lehnt widersprüchliche Werte ab. Beim erneuten Test wurden Berechtigung und Methode nachgewiesen und `Input.Up` mit `OK` beantwortet. Kodi wurde beendet und die ursprüngliche Konfiguration wiederhergestellt; Webserver anschließend deaktiviert. Die Bestätigung belegt eine RPC-Antwort, nicht visuelle Prüfung der Bedienwirkung.

Der Dateisystem-Provider wird auch von Profil- und XML-Prüfung verwendet; der Detector und andere Analysen nutzen weiterhin direkt System.IO. Shell und Detector geben keine rohen Ausnahmeinhalte mehr aus; angezeigte Pfade können trotzdem sensible Informationen enthalten. Isolierter Release-Build und neun Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Die Navigationsoberfläche wurde im Ausgangszustand mit deaktivierten Aktionen visuell geprüft; der geringe Kontrast der Anmeldebeschriftung wurde korrigiert, erneut gebaut und visuell geprüft. Die Oberfläche selbst wurde nicht Ende zu Ende mit laufendem Kodi getestet. M1/M2 sowie vollständige Diagnose, Backup/Restore, Fernsteuerung und Release bleiben offen.

## Ergänzung: Authentifizierung, Kodi-Livetest und Sicherheitsprüfung (06.12.2026)

Die manuelle Verbindung unterstützt optional HTTP Basic für eine einzelne Ping-Anfrage. Zugangsdaten werden nicht dauerhaft gespeichert, das Passwortfeld beim Testaufruf geleert; während der Anfrage liegen verwaltete Strings und Header temporär im Prozessspeicher. Die Oberfläche warnt, dass HTTP Zugangsdaten unverschlüsselt überträgt. Keine Discovery, dauerhaften Geräteprofile oder WebSocket-Integration.

Echter lokaler Integrationstest mit der ausdrücklich freigegebenen portablen Kodi-21.3-Testinstallation: kurzzeitig Webserver mit zufälligen Testzugangsdaten auf 127.0.0.1 angesprochen; ohne Anmeldung und mit falschem Passwort Zugriff verweigert, mit Testdaten JSON-RPC-Pong erhalten. Kodi beendet, ursprüngliche guisettings.xml wiederhergestellt und deaktivierter Webserver überprüft. Andere Testdaten können durch den Kodi-Start geändert worden sein; produktive Kodi-Daten wurden nicht verändert.

M5 vergleicht numerische Punkt-Mindestversionen bei eindeutigen IDs konservativ; andere Kodi-Versionsvarianten bleiben unbekannt. M6 enthält zusätzlich einen nicht in die Oberfläche integrierten Writer für ausdrücklich gewählte addon.xml-Dateien außerhalb userdata. Er sichert keine vollständige Installation, prüft Inhalte nicht auf Geheimnisse und garantiert keine atomare Reparse-Grenze. Backup/Restore bleiben für die Abnahme unvollständig.

Serieller isolierter Release-Build und acht Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Eine begrenzte Security-Quellprüfung untersuchte insbesondere Netzwerk/Anmeldung und Backup, fand dort keinen aktuell erreichbaren bestätigten Befund; die nicht atomare Backup-Pfadprüfung bleibt vor Einbindung offen. Der Scan umfasst nicht vollständig alle Module und ist keine Sicherheits- oder Releaseabnahme. Scan-ID 652a3933-d710-4281-98ef-f82709f0e944. M1/M2 sowie vollständige Diagnose, Add-on-Prüfung, Backup/Restore, Fernsteuerung und Release bleiben offen.

## Ergänzung: Dateisystem, Diagnose, Add-ons und Manifest (06.12.2026)

M2: Ein austauschbarer lesender Dateisystem-Provider wird zunächst in der Quellenanalyse verwendet; andere Analysatoren verwenden weiter System.IO. Testdoubles simulieren fehlende Dateien, verweigerten Zugriff und Reparse-Vorfahren. Das Add-on-Inventar prüft Vorfahren nun ebenfalls von der Wurzel abwärts. Reparse-Prüfungen bleiben nicht atomar.

M4: Die Logübersicht ordnet erkannte Warnungs-, Fehler- und Fatalmarker mit den typisierten Regeln ein. Ein Nullbefund ist kein Gesundheitsurteil; ungelesene Formate und Dateiteile bleiben Einschränkungen.

M5: Ein begrenzter Abhängigkeitsgraph ist in das lokale Inventar eingebunden. Er unterscheidet optionale und erforderliche sowie nicht im Benutzerinventar zugeordnete und mehrdeutige Kanten und zeigt zyklische Gruppen. Das Benutzerinventar enthält nicht alle Kodi-System-Add-ons; Aktivierung, Versionen und vollständige Abhängigkeiten sind nicht geprüft. Keine Installationen oder Reparaturen.

M6: Eine reine Manifestvalidierung prüft Versionsnummer, Begrenzungen, SHA-256-Format und restriktive Windows-Archivpfade einschließlich Traversal, ADS, Reservenamen, Duplikaten und Datei-/Verzeichniskollisionen. Leere Dateien sind erlaubt. Sie liest keine Archive und verifiziert weder Dateiinhalte, Prüfsummen, Authentizität noch Extraktionspfade; Backup und Restore bleiben nicht implementiert.

Serieller isolierter Release-Build und acht Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Die neuen UI-Ergebnisse wurden automatisiert mit Testdoubles geprüft, nicht interaktiv gegen Kodi. Keine Kodi-Daten verändert. Alle M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: M1-, M3- und M4-Grundlagen (06.12.2026)

M1: Ein begrenzter Ereignispuffer protokolliert App-Start und den Ablauf lokaler Scans mit festen Codes, Schweregrad und Zeitstempel im Speicher. Er enthält keine Pfade, Freitexte, Ausnahmeinhalte oder Zugangsdaten und wird nicht gespeichert oder übertragen. Ein umfassender Fehlerpfad, persistentes redigiertes Logging und die vollständige M1-Abnahme fehlen.

M3: Die neue Seite „Kodi-Verbindung“ bietet einen ausdrücklich gestarteten, abbrechbaren JSON-RPC-Ping an einen manuell angegebenen HTTP(S)-Endpunkt. Kein automatischer Scan, keine Zugangsdaten, keine Weiterleitungen, Cookies oder Proxy; die Antwort ist auf 64 KiB und fünf Sekunden begrenzt und muss JSON-RPC-Version, Request-ID und pong enthalten. Eine passende Antwort belegt weder Identität noch weitere Fähigkeiten. Authentifizierung, Geräteprofile, Discovery und WebSocket fehlen. Tests verwenden HTTP-Doubles; eine echte Kodi-Verbindung ist nicht nachgewiesen. Die UI wurde interaktiv geöffnet und die Ablehnung einer leeren Adresse überprüft; kein Netzwerkzugriff wurde ausgelöst.

M4: Eine reine Kernregel ordnet explizit übergebene Logzähler als begrenzte Beobachtungen ein. Keine Datei-/Netzwerkzugriffe, Ursachenbehauptungen, Gesundmeldung, Punktzahl oder Reparatur; die Regel ist noch nicht mit der Oberfläche verbunden. Eine vollständige Diagnoseengine fehlt.

Erster serieller Build scheiterte an gesperrten DLLs im regulären Ausgabeordner. `scripts/test.ps1` nutzt jetzt einen isolierten, Git-ignorierten Artefaktordner; der anschließende Release-Build und alle sechs Testprogramme bestanden mit 0 Warnungen/Fehlern. Fünf bisherige Reparse-Linktests wurden übersprungen, weil die Umgebung keine symbolischen Links erstellen konnte. Keine produktiven Kodi-Daten verändert. Alle Meilensteine M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: Logübersicht (06.12.2026)

Der Explorer bietet eine explizit gestartete, abbrechbare, lesende Übersicht für `kodi.log` und `kodi.old.log` im erkannten Kodi-Datenstamm. Sie zählt ausschließlich erkannte Schweregradpräfixe im Kodi-21-Format, gibt keine Logzeilen aus und stellt keine Diagnose. Pro Datei werden höchstens die ersten 1 MiB und 10.000 Zeilen gelesen; bei Überschreitung oder erkennbarer Dateiänderung wird der Status als teilweise gelesen angezeigt. Andere Logformate werden nicht erfasst. Eine gleichzeitige Rotation oder Änderung ist nicht in allen Fällen erkennbar. Unterprofile ohne nachgewiesenen Datenstamm bleiben unzugeordnet. Die Best-Effort-Reparse-Prüfung ist nicht atomar. Ein Beispiel für das unterstützte Format: https://github.com/xbmc/xbmc/issues/26791 (abgerufen 06.12.2026).

Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen, weil die Umgebung keine Links erstellen konnte. Synthetische Tests prüfen beide Dateien, Präfixe, sensible Inhalte, Grenzwerte, fehlende Dateien, Abbruch, Deduplizierung und Dienstfehler. Interaktiver Test am portablen Kodi-Testprofil: kodi.log ausgewertet und fehlende kodi.old.log gemeldet, ohne Logzeilen anzuzeigen. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; kein Release.

## Ergänzung: Quellenstruktur (06.12.2026)

Der Explorer bietet eine explizite, abbrechbare, lesende Übersicht für `sources.xml`: direkte `source`-Elemente der bekannten Kategorien video, music, pictures, programs und files werden gezählt. Namen, Adressen und Zugangsdaten werden nicht ausgegeben. Unbekannte oder doppelte Kategorien und abweichende Strukturen kennzeichnet die Analyse als möglicherweise unvollständig; sie prüft weder Quelleninhalt noch Erreichbarkeit. Eingabe auf 4 MiB begrenzt, DTDs verboten, Reparse-Prüfung best effort und nicht atomar. Kodi-Dokumentation zum Format und möglichen Zugangsdaten: https://kodi.wiki/view/Sources.xml (abgerufen 06.12.2026).

Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen, weil die Umgebung keine Links erstellen konnte. Synthetische Tests prüfen Zählung, abweichende Strukturen, Geheimnisschutz, Fehler, Größenlimit und Abbruch. In der Oberfläche wurde die Quellenaktion am portablen Testprofil geprüft; dort ist `sources.xml` nicht vorhanden und dieser Status wurde angezeigt. Die Anzeige vorhandener echter Quellen wurde nicht interaktiv geprüft. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; kein Release.

## Ergänzung: Ordnerauswahl und Pfadprüfung (06.12.2026)

Der Explorer sammelt mehrere ausdrücklich ausgewählte Ordner und prüft sie gemeinsam mit bekannten Standardorten. Einzelne Ordner oder die gesamte Auswahl lassen sich entfernen; Änderungen verwerfen frühere Ergebnisse. Während einer Prüfung ist die Auswahl gesperrt. Es findet keine automatische Laufwerks- oder Netzwerksuche statt. Die Auswahl wird nicht dauerhaft gespeichert.

Profil-, XML- und Größenanalyse prüfen Pfadkomponenten nun von der Wurzel zum Ziel auf bekannte Reparse Points. Dies bleibt eine nicht atomare Best-Effort-Prüfung; gleichzeitig ausgetauschte Pfade können nicht sicher ausgeschlossen werden.

Serieller Solution-Release-Build und alle drei Test-Harnesses bestanden, 0 Build-Warnungen und -Fehler. Neue Tests decken unter anderem mehrere Pfade, Duplikate, fehlende Pfade, Abbruch, Auswahländerungen und Ergebnisinvalidierung ab. Fünf Reparse-Tests wurden übersprungen, weil sich in der Umgebung keine symbolischen Links erstellen ließen. Am 06.12.2026 wurden in der Oberfläche zwei Ordner derselben portablen Testinstallation hinzugefügt, gemeinsam lesend geprüft und ein Eintrag entfernt; die Installation wurde einmal erkannt und alte Ergebnisse wurden gelöscht. Zwei tatsächlich getrennte Installationen wurden in der Oberfläche nicht geprüft. M1/M2 sowie M3–M8 bleiben offen; kein Release.

Stand 05.12.2026: frühe Entwicklungsfassung, kein Release. M0, M1 und M2 sind noch nicht vollständig abgenommen. Die vom Benutzer eingerichtete portable Kodi-21.3-Testinstallation liegt unter `test-environment/Kodi` und ist von Git ausgeschlossen. Sie wurde nur lesend geprüft.

## Implementiert

WPF-Shell mit Dashboard, Info, Local Explorer, Hell-/Dunkelmodus und lokaler Theme-Einstellung. Die Dienste für Erkennung, Größen- und Profilanalyse sowie Einstellungen werden beim Start über Schnittstellen manuell injiziert; Microsoft.Extensions.DependencyInjection ist nicht eingebunden. Der Explorer erkennt Standard-, portable und bekannte Store-Datenpfade anhand von Indizien, zeigt Metadaten und Prozessstatus mit Einschränkungen und erlaubt explizit gestartete, abbrechbare Größen- und Profilanalysen. Die Profilanalyse liest nur Profil-ID und Name aus `profiles.xml`; DTDs sind verboten, Eingabe und Ausgabe begrenzt. Keine Sperrcodes oder Profilpfade werden daraus ausgegeben. Quelle zum Dateiformat: https://kodi.wiki/view/Profiles .

Das Capability-Modell ist noch nicht mit Geräten oder UI integriert. Dateimerkmale belegen Identität und Integrität nicht. Die Store-App selbst und ihre Version werden nicht nachgewiesen. Reparse-Prüfungen sind nicht atomar und können bei gleichzeitigem Austausch nicht als starke Pfadgrenze gelten.

## Prüfungen und offene Aufgaben

Serieller Solution-Release-Build und beide Test-Harnesses bestanden: 33 Prüfungen, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Abschließender App-Build nach deutscher Statusanzeige bestanden. UI-End-to-End: portable Installation ausgewählt, Kodi 21.3 und Größen angezeigt; zusätzlich Profilübersicht des echten Testprofils erfolgreich angezeigt. Deutsche Statusbezeichnung nachträglich gebaut, noch nicht erneut interaktiv geprüft. UI-Abbruch, DPI und Kontrast, echte Store-Erkennung und Test von Reparse Points in einer geeigneten Umgebung bleiben offen. Echte LAN-Verbindung, JSON-RPC, Backup und Fernsteuerung nicht implementiert/getestet.

Nächste Schritte: M1 vervollständigen und injizierte Dienste gezielt automatisiert testen; M2 um weitere Akzeptanzkriterien und Fehlerfälle erweitern. Anschließend M3 bis M8 nach Master-Prompt umsetzen, Sicherheits- und Releasekriterien berücksichtigen. Keine produktiven Kodi-Daten verändern. Der vollständige Verlauf steht in CHANGELOG.md und docs/reports/TEST-REPORT.md.

## Ergänzung: XML-Prüfung und App-Diensttests

05.12.2026: Der Explorer bietet eine explizite, abbrechbare XML-Syntaxprüfung für sechs bekannte Konfigurationsdateien. Sie ist lesend, beschränkt Dateigröße, verbietet DTD und externe Entitäten und gibt weder XML-Inhalte noch Parserausnahmen aus. Eine gültige Syntax belegt keine korrekte Kodi-Konfiguration. Bekannte Reparse-Points im Dateipfad werden best effort ausgeschlossen; die Prüfung ist nicht atomar.

Ein Review fand, dass verschachtelte XML-Elemente im Profilnamen Sperrdaten hätten einschleusen können. Profilnamen und -IDs mit verschachtelten Elementen werden nun verworfen; Vorfahren werden auf Reparse-Points geprüft. Die isolierte Regression und XML-Sicherheitsprüfungen bestehen.

Serieller Solution-Build: bestanden, 0 Warnungen/Fehler. 43 automatisierte Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Neuer App-Dienst-Harness prüft Scan, Größenwiederholung, Fehlerzustand, laufenden Abbruch und Profilanzeige mit Testdoubles. Die XML-Syntaxprüfung wurde über die Oberfläche an der portablen Kodi-21.3-Testinstallation lesend ausgeführt; guisettings.xml und profiles.xml wurden als syntaktisch gültig erkannt, vier weitere Dateien waren nicht vorhanden. Keine Kodi-Daten verändert.

Weiter offen: M1/M2 vollständig abnehmen, u. a. interaktiven Abbruch, Theme-/DPI-/Kontrast- und echte Store-Tests sowie Reparse-Tests in geeigneter Umgebung. Danach M3–M8 implementieren; Netzwerk, Diagnoseengine, Backup, Restore und Fernsteuerung sind nicht fertig.

## Ergänzung: Add-on-Inventar und Bedienbarkeit

05.12.2026: Ein explizit gestartetes lesendes Inventar erfasst aus dem nachgewiesenen lokalen Benutzer-Add-on-Verzeichnis IDs, Versionen und Importmetadaten. Die Oberfläche zeigt maximal 200 Einträge und nur die Anzahl der Abhängigkeiten. Ein vollständiger Dependency Doctor, Kodi-System-Add-ons, Aktivierungszustand und Kodi-API-Abgleich fehlen; die Anzeige stellt die Daten nicht als vollständigen Kodi-Bestand dar. DTDs sind verboten, Manifestgröße und Eintragszahlen begrenzt, Add-ons werden nicht ausgeführt. Bekannte Reparse-Points werden best effort ausgeschlossen, ohne atomare Garantie.

Die Oberfläche hat eine scrollbarere Navigation und sichtbare Fokus-/deaktivierte Zustände. Heller und dunkler Modus wurden interaktiv umgeschaltet; nach visueller Prüfung wurde die abgeschnittene Theme-Beschriftung gekürzt und gebaut, aber nicht erneut visuell geprüft. DPI-Skalierung und kleines Fenster sind nicht nachgewiesen. Auf langsamen Netzwerkpfaden laufen Profil- und XML-Prüfungen nun außerhalb des UI-Threads; ein bereits blockierter Betriebssystemzugriff ist dennoch nicht garantiert unmittelbar abbrechbar.

Solution-Release-Build und Tests: 51 bestanden, zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen; 0 Build-Warnungen/-Fehler. Abschließender App-Build nach Textkürzung bestanden. UI-Test mit portabler Kodi-21.3-Installation: acht lokale Add-ons gelesen, keine Kodi-Daten verändert. Weiterhin offen: M1/M2 vollständig abnehmen, zugriffsgeschützte/Store-/Reparse-/DPI-/interaktive Abbruchfälle, unbekannte Installation getrennt darstellen und volle M3–M8 implementieren.

## Ergänzung: Programm ohne Profil und Fehlerfälle

05.12.2026: Die Erkennung kann ein ausdrücklich gewähltes Programmverzeichnis beziehungsweise API-seitig kodi.exe als InstallationOnly ausweisen, wenn kein Benutzerprofil zugeordnet werden kann. UserDataDirectory ist dann null; ein separat gefundenes Profil bleibt getrennt. Datenabhängige UI-Aktionen sind ohne nachgewiesenen Pfad deaktiviert. Die Ordnerauswahl der UI wählt weiterhin Verzeichnisse, nicht einzelne EXE-Dateien. Dateiname und Metadaten verifizieren keine Identität.

Die Add-on-Inventarisierung markiert nicht eingeordnete Verzeichnisse ohne addon.xml und fehlende Versionsangaben; Anzeige benennt ausdrücklich, dass System-Add-ons, Aktivierung und Kompatibilität ungeprüft sind. Kodi-Versionsregeln sind nicht implementiert; die eigene Validierung kann Varianten auslassen. Quellen: https://kodi.wiki/view/Addon.xml und https://github.com/xbmc/addon-check/blob/master/kodi_addon_checker/check_dependencies.py .

Serieller Solution-Build bestanden, 0 Warnungen/Fehler. 58 automatisierte Prüfungen bestanden; zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen. Zusätzliche Testdoubles prüfen laufenden Abbruch und Fehler von XML-/Add-on-Diensten. Die neue InstallationOnly-UI wurde nur mit Testdoubles geprüft, nicht interaktiv gegen echte getrennte Profile. Weiterhin bleiben M1/M2 und M3–M8 offen; Release blockiert.

## Ergänzung: Fähigkeiten und Mehrfachinstallationen

05.12.2026: Die lokale Scanansicht zeigt pro Eintrag eine vorsichtige Fähigkeits-Momentaufnahme: gelesene Versionsmetadaten, ungeprüften Profil-/Netzwerkzugriff und in der App nicht implementiertes Backup/Restore. Dies belegt weder Kodi-Identität noch Gerätefähigkeiten; eine dynamische RPC-Fähigkeitsermittlung fehlt. Bei Mehrfachauswahl werden reine Datenverzeichnisse dedupliziert, wenn derselbe Datenpfad schon einer Programm- oder Store-Erkennung zugeordnet ist. Unterschiedliche Programme bleiben getrennt. Teilen mehrere Standardprogramme ein vermutetes Profil, wird die ungeklärte Zuordnung gesondert gemeldet. Gleiche Folgeprüfungen laufen pro Datenpfad nur einmal; Größenpfade berücksichtigen Userdata, Add-ons und Thumbnails.

Serieller Solution-Build und drei Test-Harnesses bestanden: 66 Prüfungen bestanden, zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen; 0 Build-Warnungen/-Fehler. Tests decken mehrere portable Installationen, Reihenfolge gemischter Auswahl, mehrdeutige Standardprofile und deduplizierte Folgeaktionen ab. Die neue Fähigkeitsansicht wurde über die Oberfläche an der portablen Kodi-21.3-Testinstallation geprüft. Kodi-Dateien wurden nicht geändert. Direkt ausgewählte Unterprofile, echte Store-/Reparse-/DPI-/interaktive Abbruchfälle und vollständige M1/M2 sowie M3–M8 bleiben offen.

## Ergänzung: Unterprofile und Pfadnormalisierung

05.12.2026: Ausdrücklich gewählte Verzeichnisse in der Struktur `userdata/profiles/<Name>` können anhand eines vorhandenen profiles.xml im Hauptprofil und eines lokalen guisettings.xml- oder sources.xml-Merkmals als Unterprofil erkannt werden. Registrierung, aktives Profil und Programmzuordnung bleiben ausdrücklich ungeprüft; abweichend angelegte Profile oder Profile ohne diese Merkmale bleiben unerkannt. Das Unterprofil wird lesend behandelt, ohne gemeinsame Add-on- oder Datenbankpfade abzuleiten. Eine Hauptprofilübersicht wird für allein erkannte Unterprofile nicht angeboten. Reparse-Prüfung ist nicht atomar.

Lexikalisch gleiche Pfade mit/ohne abschließenden Separator werden für Installationserkennung und Folgeaktionen gleich behandelt. Junctions/Hardlinks oder andere physische Alias-Pfade werden nicht auf Identität geprüft. Die Fähigkeitsanzeige bleibt eine Scan-Momentaufnahme und wird durch Folgeprüfungen nicht automatisch aktualisiert.

Serieller Solution-Build bestanden, 0 Warnungen/Fehler. Erster Testlauf: zwei synthetische Unterprofil-Tests scheiterten wegen gemischter Pfadtrenner in Fixtures; nach Normalisierung der Fixture-Pfade wurden alle drei Harnesses erneut erfolgreich ausgeführt: 73 Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Berechtigung übersprungen. Neue Tests decken gültige/ungültige Unterprofilstruktur, Abbruch, Separatorvarianten, getrennte Fähigkeiten und Mehrfach-Folgeanalysen ab. Keine echte Unterprofilinstallation oder UI für diese Änderung getestet. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: Pfadverweise und UI-Status

05.12.2026: Die Installationserkennung kontrolliert ausgewählte Programm-, Daten- und Store-Pfade sowie deren Komponenten und Marker best effort auf Reparse Points und meldet ausgelassene Pfade. Dies ist wegen möglicher Änderungen zwischen Prüfung und Nutzung keine atomare Sicherheitsgrenze. Drei neue isolierte Reparse-Tests wurden ergänzt, konnten aber mangels Link-Erstellungsrecht nicht ausgeführt werden. Der Accessibility-Name des Prüfstatus ist nun an den aktuellen Status gebunden; der Ausgangsstatus war im UI-Automation-Baum sichtbar, ein Screenreader-Test fehlt.

Serieller Solution-Build bestanden, 0 Warnungen/Fehler; 73 automatisierte Prüfungen bestanden, fünf Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen. Ein Versuch, das App-Fenster interaktiv zu verkleinern, hat die Größe nicht nachweislich verändert; kleines Fenster/DPI bleiben ungeprüft. Statisches UI-Review nennt fehlende Windows-Hochkontrast-Unterstützung, feste Mindestbreite und mögliche abgeschnittene Sidebar-Texte bei hoher Skalierung als offene Punkte. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: Berichteter CS0246 ist kein Codedefekt

06.12.2026: Ein berichteter Compilerfehler CS0246 („Der Typ- oder Namespacename 'KodiVersion' wurde nicht gefunden", gemeldet für `src/Kodimans.Core/Infrastructure/KodiDevice.cs:48`) wurde untersucht und als Umgebungsbefund, nicht als Quelltextfehler eingestuft. `KodiDevice.cs` liegt im Namespace `Kodimans.Core.Domain`; der Typ `KodiVersion` wird in `src/Kodimans.Core/Domain/KodiVersion.cs` im selben Namespace deklariert, daher ist weder ein `using` noch eine Projektverweisänderung erforderlich. In `HEAD` (`1b34c11`) ist `KodiVersion.cs` nachweislich versioniert (`git ls-files` / `git grep`); der Arbeitsbaum ist unverändert (`git status` clean).

Die Fehlerursache liegt in den mitgelieferten Statusaufzeichnungen `.r10.txt` und `.r22.txt`: Beide enthalten übereinstimmend die Zeile `?? src/Kodimans.Core/Domain/KodiVersion.cs`, sind also ältere `git status`-Ausgaben aus der Zeit vor Commit `afd5f20`, in dem die Datei erstmals erfasst wurde. Ein Arbeitsstand, der vor diesem Commit ausgecheckt wurde, enthält die Datei nicht und erzeugt CS0246 reproduzierbar. Abhilfe ist ausschließlich das Aktualisieren des Arbeitsstands (`git pull` beziehungsweise Sicherstellen, dass `src/Kodimans.Core/Domain/KodiVersion.cs` vorhanden und getrackt ist); eine Codeänderung ist nicht angezeigt und wurde nicht vorgenommen.

Verifikation am aktuellen Stand: `Kodimans.Core` und alle 13 Projekte der Solution bauen in Release, ebenso die 11 Projekte außerhalb der Solution; ein erzwungener Rebuild (`-t:Rebuild`) über alle 24 `.csproj` endet mit 0 Fehlern und 0 Warnungen. Damit ist belegt, dass der gemeldete Fehler nicht aus dem versionierten Quelltext stammt. Es wurden keine Quelltextdateien und `START.md` nicht verändert; die Snapshots `.r10.txt`/`.r22.txt` bleiben als historische Aufzeichnung erhalten. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: CS0246 nicht reproduzierbar, echter Testfehler behoben (06.12.2026)

06.12.2026: Der als Arbeitsauftrag gemeldete Compilerfehler CS0246 („Der Typ- oder Namespacename 'KodiVersion' wurde nicht gefunden") in `src/Kodimans.Core/Domain/KodiDevice.cs` tritt am Stand `1b34c11` nicht auf. `KodiDevice.cs` deklariert den Namespace `Kodimans.Core.Domain` und nutzt `KodiVersion` ausschließlich in Zeile 48 (`public KodiVersion Version { get; init; } = KodiVersion.Zero;`); der Typ wird in `src/Kodimans.Core/Domain/KodiVersion.cs` im selben Namespace deklariert. `git grep -n KodiVersion` liefert genau diese beiden Dateien, `Kodimans.Core.csproj` enthält keine Compile-Filter. Ein erzwungener Rebuild von `Kodimans.Core` in Release endet mit 0 Warnungen und 0 Fehlern. Ein zusätzliches `using` oder eine sonstige Codeänderung in `KodiDevice.cs` wäre wirkungslos und wurde deshalb nicht vorgenommen; der frühere Befund aus dem Abschnitt „Berichteter CS0246 ist kein Codedefekt" bleibt damit bestätigt.

Der tatsächlich rote Punkt war `dotnet test`: `tests/Kodimans.UITests/AppLaunchTests.cs` suchte `Kodimans.App.exe` fest im Verzeichnis `src/Kodimans.App/bin/Debug`. In einem Release- oder `--artifacts-path`-Build existiert dieses Verzeichnis nicht; der Testlauf brach mit `System.IO.FileNotFoundException` ab (Fehler: 1, erfolgreich: 0). Das war ein Fehler der Testinfrastruktur, nicht der Anwendung.

Behoben: `FindAppExecutable` ermittelt das Projektverzeichnis durch Aufwärtssuche ab `AppContext.BaseDirectory` nach `KodimansAllInOne.sln` und durchsucht danach in fester Reihenfolge `src/Kodimans.App/bin/Debug`, `src/Kodimans.App/bin/Release` und `artifacts/test-run/bin/Kodimans.App` rekursiv nach der EXE. Fehlt jede Build-Ausgabe, nennt die Ausnahme alle gesuchten Pfade, statt stillschweigend zu überspringen. Der Test selbst prüft weiterhin nur, dass die Anwendung startet, ein Hauptfenster mit nicht leerem Titel zeigt, und dass sie wieder beendet wird; er wurde während des Laufs tatsächlich ausgeführt.

Nachweis nach der Änderung: `dotnet build KodimansAllInOne.sln -c Release --artifacts-path artifacts/test-run -m:1` endet mit 0 Warnungen und 0 Fehlern; `dotnet test tests/Kodimans.UITests/Kodimans.UITests.csproj -c Release` und dieselbe Prüfung zusätzlich mit `--artifacts-path artifacts/test-run` melden jeweils `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1` bei Exit 0; `scripts/test.ps1` über die zehn Konsolen-Testprogramme endet mit Exit 0, 184 `PASS`-Zeilen und 0 `FAIL`, wobei der Harness `Kodimans.LocalAccess.Tests` weiterhin 5 Reparse-Linktests überspringt, weil sich in dieser Umgebung keine symbolischen Links erstellen lassen. `dotnet test KodimansAllInOne.sln` endet mit Exit 0, führt aber weiterhin keine Tests aus (die eingetragenen Projekte sind Konsolenprogramme). `dotnet format KodimansAllInOne.slnx --verify-no-changes` bleibt mit Exit 2 und 45 WHITESPACE-Befunden in vier Dateien unverändert offen; das Projekt `Kodimans.UITests` ist formatkonform (Exit 0).

Es wurden keine Kodi-Installationen, Kodi-Konfigurationen oder produktiven Kodi-Daten verändert; nach dem Testlauf war kein `Kodimans.App`-Prozess mehr aktiv. Alle Meilensteine M1–M8 bleiben unvollständig; ein Release wurde nicht erzeugt und bleibt blockiert.



## Ergänzung: Solution-Vollständigkeit und Formatkonformität (06.12.2026)

06.12.2026: Beide Projektmappendateien enthielten nur einen Teil des Bestands. `KodimansAllInOne.sln` führte 13 von 24 `.csproj`; die sieben `src`-Projekte `Kodimans.AddonManager`, `Kodimans.Backup`, `Kodimans.Diagnostics`, `Kodimans.Infrastructure`, `Kodimans.KodiClient`, `Kodimans.Network` und `Kodimans.RemoteControl` sowie die vier xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests`, `Kodimans.SecurityTests` und `Kodimans.UITests` wurden von `dotnet build` über die Solution nicht erfasst. `KodimansAllInOne.slnx` enthielt ausschließlich `Kodimans.Core`, weshalb `dotnet format` nur dort prüfte.

Beide Dateien sind nun vollständig: je 24 Projektverweise (10 unter `src`, 14 unter `tests`), keine Duplikate, Ordnerzuordnung `src`/`tests` erhalten. Die `.sln` wurde per `dotnet sln add` geändert und blieb byte-strukturell unverändert (CRLF, eine BOM, 165 eingefügte Zeilen, 0 gelöschte). Die `.slnx` wuchs um 25 Zeilen. Ein `dotnet sln add` auf `tests` scheiterte zuerst an `tests/Fixtures`, das kein Projekt ist; die 14 Testprojekte wurden danach einzeln aufgenommen.

Formatierung: `dotnet format KodimansAllInOne.slnx --verify-no-changes` meldete nach der Erweiterung 365 WHITESPACE-Befunde (vorher 45, weil nur Core geprüft wurde) in 15 Dateien, Schwerpunkt `tests/Kodimans.App.Tests/Program.cs` mit 155 und `tests/Kodimans.LocalAccess.Tests/Program.cs` mit 87. Alle Befunde wurden mit `dotnet format whitespace` behoben (im Wesentlichen umgebrochene Lambda-Klammern und Einrückungen). Zeichengenauer Nachweis, dass nur Whitespace verändert wurde: Nach Entfernen aller Whitespace-Zeichen aus `git show HEAD:<datei>` und der Arbeitsdatei sind alle 15 Dateien identisch. `dotnet format KodimansAllInOne.slnx --verify-no-changes` endet jetzt mit Exit 0.

Messstand nach den Änderungen: `dotnet build KodimansAllInOne.sln -c Release -t:Rebuild --artifacts-path artifacts/test-run -m:1` baut 24 Projekte mit 0 Warnungen und 0 Fehlern (Exit 0). `dotnet test KodimansAllInOne.sln` führt erstmals einen echten Test aus: `Kodimans.UITests` meldet `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1`, Exit 0; die drei xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests` und `Kodimans.SecurityTests` enthalten weiterhin keine Testquelldateien. `scripts/test.ps1` endet mit Exit 0, 184 `PASS`-Zeilen und 0 `FAIL`; `Kodimans.LocalAccess.Tests` überspringt weiterhin 5 Reparse-Linktests, weil sich in dieser Umgebung keine symbolischen Links erstellen lassen.

Mit diesem Abschnitt sind die Angaben des vorherigen Abschnitts überholt, wonach `dotnet test KodimansAllInOne.sln` keine Tests ausführt und 45 Formulbefunde offen bleiben. Damit ist nur die Projekt- und Formatstruktur belegt, nicht die Release-Reife: Die Formatprüfung deckt ausschließlich Whitespace ab (Style- und Analyzer-Regeln sind nicht konfiguriert, es gibt keine `.editorconfig`), es wurde kein Release erzeugt, und produktive oder Test-Kodi-Daten wurden nicht verändert. Alle Meilensteine M1–M8 bleiben unvollständig; Release bleibt blockiert.


## Arbeitspaket A1: M3-Grundlage Geräteverwaltung und Zugangsdaten (06.12.2026)

06.12.2026: Die M3-Modelle `KodiDevice`, `KodiVersion` und `CapabilityProfile` waren bisher ungenutzt, `ICredentialStore` existierte nur als Kommentarverweis, und `Kodimans.Infrastructure` enthielt ausschließlich eine leere Projektdatei. Neu ist eine zusammenhängende Grundlage ohne Anbindung an Oberfläche oder Verbindungsaufbau.

In `Kodimans.Core` neu: `Security/CredentialKey.cs` (Schlüsselnamen nur mit A–Z, a–z, 0–9, `-`, `_`, höchstens 64 Zeichen; damit sind Pfadtrenner, Punktfolgen und Steuerzeichen vor jeder Dateinamenbildung ausgeschlossen) und `Security/ICredentialStore.cs` (Vertrag: kein Geheimnis in Logs oder Ausnahmen, fehlender Eintrag ist kein Fehler, unlesbarer Eintrag ist `InvalidDataException`, Schreiben atomar). Ebenfalls neu: `Networking/DeviceStore.cs`, das Geräte als JSON mit Schema-Version 1 speichert. Persistiert werden ausschließlich `id`, `name`, `host`, `port`, `transport`, `source` sowie optional `userName` und `credentialKey`; Version, Fähigkeiten und `LastSeenUtc` sind Laufzeitergebnisse und werden bewusst nicht gespeichert. Der Store begrenzt auf 128 Geräte und 256 KiB, kanonisiert Name (Trim), Host (klein) und Benutzername, lehnt unbekannte und doppelte JSON-Felder, unbekannte Transport-/Herkunftswerte, leere IDs, doppelte IDs, doppelte Endpunkte, ungültige Ports, Hosts mit Trenner- oder Leerzeichen sowie ungültige Zugangsdatenverweise ab und schreibt über eine temporäre Datei mit Reparse-Prüfung der Elternkette.

In `Kodimans.Infrastructure` (bisher ohne Quelltext, von keinem Projekt referenziert) neu: `Security/DpapiCredentialStore.cs`. Das Projekt zielt jetzt auf `net10.0-windows` und referenziert `System.Security.Cryptography.ProtectedData` 10.0.0 (Version liegt im lokalen NuGet-Cache, Einbindung daher offline möglich) sowie `Kodimans.Core`. Ein Geheimnis wird je Schlüssel als DPAPI-Blob (`DataProtectionScope.CurrentUser`, zusätzliche statische Entropie) in `<schlüssel>.cred` abgelegt, über temporäre Datei und `File.Move` ersetzt und nach Gebrauch per `CryptographicOperations.ZeroMemory` überschrieben. `RetrieveAsync` liefert `null` nur bei fehlender Datei; beschädigte, leere oder zu große Einträge ergeben `InvalidDataException`. `ListKeysAsync` liest nur Dateinamen, die der Schlüsselregel entsprechen, und ignoriert fremde Dateien.

Testbasis: `tests/Kodimans.UnitTests` war ein xUnit-Projekt ohne Testdatei und ohne Projektverweis. Es zielt jetzt ebenfalls auf `net10.0-windows`, referenziert `Kodimans.Core` und `Kodimans.Infrastructure` und enthält 75 xUnit-Tests in sechs Dateien: `CredentialKeyTests`, `KodiDeviceTests` (Endpunkt-, Anzeige- und Warnregeln, Reflexionsprüfung auf fehlende Geheimnis-Eigenschaften), `CapabilityProfileTests`, `DeviceStoreTests` (Roundtrip, Nichtpersistenz von Laufzeitwerten, Limits, Duplikate, Kanonisierung, neun abgelehnte Dateiformate, Klartextfreiheit), `DpapiCredentialStoreTests` (Roundtrip, kein Klartext in der Datei, Überschreiben, Entfernen, Sortierung, beschädigte und leere Einträge) und `TemporaryDirectory`.

Messstand: `dotnet test tests/Kodimans.UnitTests` → `Bestanden! Fehler: 0, erfolgreich: 75, übersprungen: 0, gesamt: 75` (der DPAPI-Roundtrip lief real, nicht simuliert). `dotnet test KodimansAllInOne.sln -c Release --artifacts-path artifacts/test-run` → 75 + 1 (UITest) erfolgreich, Exit 0. `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler über 24 Projekte. `dotnet format KodimansAllInOne.slnx --verify-no-changes` → Exit 0. `scripts/test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL` (unverändert, da die Konsolen-Harnesses unberührt blieben).

Grenzen: Es gibt keine mDNS-Discovery, keine WebSocket-Notifications, keine RPC-basierte Fähigkeitsprüfung, keinen Verbindungsaufbau und keine UI-Anbindung; `DeviceStore` und `DpapiCredentialStore` werden von der Anwendung noch nicht verwendet. DPAPI schützt gegen kopierte Dateien und andere Benutzerkonten, nicht gegen Schadcode im angemeldeten Benutzerkontext. Reparse-Prüfungen beider Stores sind best effort und nicht atomar, parallele Schreiber werden nicht koordiniert. Es wurden keine echten Kodi-Geräte kontaktiert und keine produktiven Kodi-Daten verändert. M3 bleibt damit offen und nicht abgenommen; `ARCHITECTURE.md` und `CHANGELOG.md` wurden entsprechend korrigiert, einschließlich der dort bisher falschen Aussage, xUnit sei im NuGet-Cache nicht vorhanden.


## Arbeitspaket A4/A5: M1-Fehlerpfad, Diagnosejournal und DI-Entscheidung (06.12.2026)

Umgesetzt (A4): `ApplicationErrorClassifier` in `Kodimans.Core.Diagnostics` bildet die drei Ausnahmequellen auf `UnhandledUiException`, `UnhandledTaskException` und `UnhandledBackgroundException` ab und liefert Weiterarbeitsentscheidung sowie feste Benutzermeldung; keine Ausnahmetexte, Pfade oder Eingaben. `DiagnosticEventLog` kennt jetzt ein optionales `IDiagnosticJournal`, meldet Journalausfälle einmalig als `DiagnosticJournalFailed` (nur im Speicherpuffer) und protokolliert weiter. Neu: `Kodimans.Infrastructure.Diagnostics.RollingFileDiagnosticJournal` schreibt `UTC-Zeitstempel, Schweregrad, Code` nach `%LOCALAPPDATA%\Kodimans All In One Tool\logs`, rotiert bei 256 KiB auf maximal drei Dateien und prüft das Verzeichnis best effort auf Reparse Points. Die App registriert Dispatcher-, Task- und AppDomain-Fehlerpfad, begrenzt abgefangene Oberflächenfehler auf fünf je Sitzung, zeigt höchstens eine feste Meldung und protokolliert Start und Ende. `Kodimans.App` referenziert dafür `Kodimans.Infrastructure`.

Umgesetzt (A5): Entscheidung in ARCHITECTURE.md dokumentiert – keine DI-Container-Bibliothek und kein CommunityToolkit; der manuelle Kompositionspunkt in `App.OnStartup` mit Konstruktorinjektion bleibt. Begründung: sieben feste Abhängigkeiten, keine Laufzeitauflösung, keine zusätzliche Paket- und Lizenzfläche, ViewModels vollständig über Schnittstellen testbar. Grenzen: kein Lebenszeit-/Scope-Management; Neubewertung, sobald verbindungsbezogene Dienste mit eigener Lebenszeit hinzukommen.

Gemessene Befehle (06.12.2026): `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler; `dotnet test tests\Kodimans.UnitTests -c Release` → 100 von 100 erfolgreich; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet format --verify-no-changes` → ohne Befund.

Live-Nachweis: Die gestartete Release-App schrieb `ApplicationStarted`; ein per UI-Automation ausgelöster Scan schrieb `LocalScanStarted` und `LocalScanCompleted`; sauberes Schließen schrieb `ApplicationStopped`. Details stehen im Testbericht.

Offen/Befund: Der modale `OpenFolderDialog` blockierte in der Automationssitzung den Oberflächenthread; das Fenster war nicht mehr über `CloseMainWindow` schließbar, es entstand kein `ApplicationStopped`, und es musste `Stop-Process -Force` verwendet werden. Der Owner-Fix (Hauptfenster als Besitzer) ist eingebaut, das Blockieren blieb in dieser Sitzung jedoch reproduzierbar. Eine echte unbehandelte UI-Ausnahme im laufenden Prozess wurde nicht ausgelöst. M1 ist damit nicht abgenommen; die Kodi-Testumgebung wurde nicht geöffnet, es wurden keine Kodi-Daten berührt.

Nächste Schritte: interaktive Prüfung der Ordnerauswahl und des UI-Fehlerpfads; danach A2 (mDNS-Discovery). Die Netzwerkebene von M3 ist live gegen Kodi 21.3 belegt (siehe unten), die Anbindung an Oberfläche und `DeviceStore` bleibt offen. Zuletzt A6 (Provider-Rollout) und A9 (M6-Restore).

## Arbeitspaket A3: M3-WebSocket-Grundlage für Notifications (06.12.2026)

Umgesetzt: `Kodimans.Core.Networking.KodiWebSocketNotificationClient` liest JSON-RPC-Notifications über eine ausdrücklich aufgebaute Sitzung mit `System.Net.WebSockets.ClientWebSocket` (BCL, keine neue Paketfläche). Feste Zustände statt Ausnahmetexten: Verbindungsaufbau endet als `Connected`, `AuthenticationRequired` (HTTP 401/403, ermittelt über `CollectHttpResponseDetails`), `RejectedByServer`, `Unreachable` oder `Timeout`; ein Lesevorgang endet als `Notification`, `ClosedByServer`, `InvalidMessage`, `MessageTooLarge` oder `TransportError`. Zeitlimit standardmäßig 10 s (zulässig bis 1 min) für Aufbau und Schließen, höchstens 64 KiB je Nachricht, genau eine Sitzung je Instanz; Transportfehler, Binärframes und Übergröße beenden die Sitzung, formal unpassende Textnachrichten werden verworfen, ein Wiederaufbau ist nicht implementiert. Optional übergebene Basic-Zugangsdaten gelten nur für den Aufbau, das Passwort liegt dabei als Base64-Kopfzeile temporär im Arbeitsspeicher.

Nachrichtenprüfung: `KodiNotificationParser` akzeptiert ausschließlich JSON-Objekte mit genau `jsonrpc` = `"2.0"`, `method` und optional `params` (Objekt oder Array), Tiefe ≤ 8. Abgelehnt werden Antworten mit `id`, unbekannte und doppelte Felder, `params` mit falschem Typ, Methodennamen ohne Punkt, außerhalb ASCII-alphanumerischer Punktsegmente (Abschnitt ≤ 32, gesamt ≤ 64), verschachtelte Tiefe über dem Limit und ungültige UTF-8-Folgen. Übernommen wird nur der Methodenname; `KodiNotification` hat genau eine Eigenschaft, und `ToString()` liefert einen festen Text, sodass Titel, Pfade und IDs nicht in Anzeige oder Protokoll gelangen. `KodiWebSocketEndpoint` akzeptiert nur `ws`/`wss` mit Ursprung oder `/jsonrpc` und verbietet eingebettete Zugangsdaten, Abfrage, Fragment und fremde Pfade; `FromHost` prüft Host und Port.

Befund aus dem Testlauf: `System.Text.Json` wirft bei ungültigem UTF-8 in Feldnamen `InvalidOperationException` (inner `DecoderFallbackException`) statt `JsonException`. Der Parser behandelt beide Fälle als Ablehnung; ohne diesen Zusatz wäre eine fremde Nachricht als Laufzeitfehler aus der Prüfmethode entwichen.

Testbasis: 72 neue xUnit-Tests in `tests/Kodimans.UnitTests` (`KodiNotificationParserTests` mit 37 Fällen, `KodiWebSocketNotificationClientTests` mit 35 Fällen) sowie der Helfer `LoopbackWebSocketServer`: `TcpListener` auf `127.0.0.1` mit echtem HTTP-Upgrade-Handshake (eigene `Sec-WebSocket-Accept`-Berechnung) und serverseitigem `WebSocket.CreateFromStream`; damit laufen echte TCP- und WebSocket-Sitzungen ohne Netzwerkzugriff nach außen und ohne Administratorrechte. Abgedeckt sind unter anderem Fragmentierung, zwei Nachrichten nacheinander, Überspringen von Antworten mit `id` und freien Methodennamen, Ablehnung von Binärframes, Abbruch bei Überschreitung des Größenlimits, Schließen durch den Server, korrekte Base64-Basic-Kopfzeile, fehlende Kopfzeile ohne Zugangsdaten, 401-Handshake, nicht erreichbarer Port, Zeitlimit bei stummem Server, doppelte Verbindung sowie Endpunktvalidierung.

Messstand (06.12.2026): `dotnet test tests\Kodimans.UnitTests -c Release` → 172 von 172 erfolgreich (vorher 100). `dotnet test KodimansAllInOne.slnx -c Release` → 172 Unit- und 1 UI-Test erfolgreich. `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler. `dotnet format KodimansAllInOne.slnx --verify-no-changes` → ohne Befund. `scripts\test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL` (die Konsolen-Harnesses blieben unverändert, der Live-Block läuft nur mit `--live`).

Grenzen: Der Nachweis bestand zunächst nur aus Loopback-Sitzungen; ergänzend wurde die Grundlage am 06.12.2026 gegen die portable Kodi-Testinstallation (21.3) verifiziert (Abschnitt „Live-Verifikation gegen Kodi 21.3“). Nicht implementiert sind mDNS-Discovery, eine RPC-basierte Fähigkeitsprüfung, das Senden von Anfragen über die Sitzung, Wiederaufbau nach Abbruch, mehrere gleichzeitige Sitzungen und jede Anbindung an Oberfläche oder `DeviceStore`. Der Parser ist bewusst eng und verwirft Notifications mit `params: null`, zusätzlichen Feldern oder Nicht-ASCII-Methodennamen; sie beenden die Sitzung nicht mehr, sind aber auch nicht gegen reale Kodi-Add-ons geprüft. M3 bleibt offen und nicht abgenommen; es wurden keine produktiven Kodi-Daten verändert.

## Live-Verifikation gegen Kodi 21.3 (06.12.2026)

Vorgehen: Kodi 21.3 aus `test-environment/Kodi` mit `kodi.exe -p` gestartet, `guisettings.xml` vorher bytegenau gesichert, nach dem Lauf aus der Sicherung zurückgeschrieben (SHA-256 vorher/nachher `4A8993D6…13E0D6`), Mute auf den Ausgangswert zurückgesetzt, Kodi über `Application.Quit` beendet. Der Live-Lauf nutzt den manuellen Harness `tests\Kodimans.Network.Tests` mit `--live ws://127.0.0.1:9090 --raw` (nicht Teil von `scripts/test.ps1`).

Ergebnis: Verbindung `Connected`; `JSONRPC.NotifyAll` mit `message: live` erschien als `Other.live` und wurde als gültige Notification übernommen; `Application.SetMute` erzeugte zweimal `Application.OnVolumeChanged` (`muted: true`, dann `false`); `Application.Quit` lieferte `System.OnQuit` und beendete anschließend die Sitzung (`TransportError`). Alle Live-Prüfungen bestanden.

Befunde: Kodi ignoriert `portable_data` ohne `-p` und arbeitet dann unter `%APPDATA%\Kodi` (in dieser Sitzung versehentlich angelegt, ungenutzt belassen). In `guisettings.xml` hat `default="true"` die Bedeutung „Wert gleich Standard“, der Elementinhalt wird ignoriert. Der HTTP-Webserver (8080) blieb aus, weil das Aktivieren über `Settings.SetSettingValue` einen modalen Bestätigungsdialog erzeugt, der in der Automationssitzung nicht bedienbar war; Port 9090 bedient dagegen rohes JSON-RPC (JSON-Zeile mit `\n`, Antworten **ohne** Trennzeichen) und echtes WebSocket-Upgrade. Drei Fehler wurden dabei behoben: zeilenweises Lesen im Harness (Kodi sendet ohne Zeilenumbruch), Sitzungsabbruch bei freien Methodennamen wie `Other.a3-live` (wird nun verworfen) und ein zu strenger Live-Test für das Herunterfahren (`System.OnQuit` vor dem Sitzungsende).

Gemessen: `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test tests\Kodimans.UnitTests -c Release` → 172 von 172; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund.

Offen: WebSocket samt Basic-Authentifizierung gegen den HTTP-Webserver (`ws://…:8080/jsonrpc`) ist nicht geprüft, weil der Webserver sich nicht aktivieren ließ; ebenso ungeprüft bleiben Add-on-Notifications mit `params: null`, Zusatzfeldern oder Nicht-ASCII-Namen, Wiederaufbau, parallele Sitzungen und die UI-Anbindung.


## Arbeitspaket A2: mDNS-Grundlage für die Geräteerkennung (06.12.2026)

Umgesetzt: `Kodimans.Core.Networking` enthält einen rein lesenden mDNS/DNS-SD-Pfad ohne neue Paketabhängigkeit. `KodiDiscoveryServiceType` kennt genau drei Diensttypen — `_xbmc-jsonrpc-h._tcp.local` (mit Anmeldung), `_xbmc-jsonrpc._tcp.local` (ohne) und `_xbmc-events._tcp.local` — und leitet den Anmeldehinweis ausschließlich aus dem Diensttyp ab. `MdnsQueryBuilder` erzeugt eine einzelne PTR-Anfrage für 1 bis 8 Diensttypen und akzeptiert nur die Form `_dienst._tcp.local` (Abschnitt 2 bis 32 Zeichen, ASCII-alphanumerisch mit Bindestrich, `_tcp`/`_udp`, `local`). `MdnsMessageReader` liest Antworten nach DNS-Nachrichtenformat (RFC 1035/6762) und übernimmt PTR-, SRV-, A- und AAAA-Daten; TXT-Datensätze werden nur gezählt, unbekannte Typen übersprungen.

Grenzen der Prüfung im Leser: Paket höchstens 9000 Bytes und höchstens 256 Datensätze, Fragen 0 bis 256; nur Antworten (QR = 1) mit Standard-Opcode, ohne Kürzung (TC) und ohne Fehlercode (RCODE 0); ausschließlich Klasse IN, wobei das Cache-Flush-Bit zulässig ist. Namen werden über höchstens 255 Zeichen, Labels über höchstens 63 Zeichen und Kompression über höchstens acht Sprünge begrenzt; Zeiger dürfen nur auf frühere Bytes zeigen, Vorwärts- und Selbstverweise werden abgelehnt. Labeltexte werden strikt als UTF-8 gelesen, ungültige Folgen und Steuerzeichen führen zur Ablehnung des gesamten Pakets. PTR- und SRV-RDLängen müssen exakt zum gelesenen Namen passen; A hat 4, AAAA 16 Bytes, TXT höchstens 64 Einträge. Damit kann ein fehlerhaftes oder bösartiges Paket weder Rekursion noch Speicherüberlauf erzwingen.

Ablauf: `KodiMdnsDiscovery.DiscoverAsync` sendet genau eine Anfrage — standardmäßig an `224.0.0.251:5353` mit Multicast-TTL 255, ein abweichendes Ziel ist für Prüfungen zulässig — und sammelt für ein festes Zeitfenster (Standard 3 s, höchstens 30 s). PTR-, SRV- und Adressdatensätze werden über mehrere Antworten hinweg zusammengeführt, doppelte Ankündigungen über den vollen Instanznamen erkannt und höchstens 32 Dienste übernommen; Ankündigungen ohne Dienstbeschreibung, SRV mit Port 0 oder fremde Absender werden verworfen. Als Ergebnis entsteht je Dienst `KodiDiscoveredService` mit Diensttyp, Instanzname, Host, Port und bis zu acht Adressen. Zustände: `Completed`, `Cancelled`, `Unreachable` (Anfrage konnte nicht gesendet werden). Es wird keine Verbindung zu gefundenen Diensten aufgebaut, nichts gespeichert, nichts protokolliert und keine Anmeldung versucht; `ToString()` liefert feste Texte.

Befund vor der Umsetzung: Die portable Testinstallation (Kodi 21.3, Windows) bietet kein mDNS an. Diagnose am 06.12.2026: Kodi lauscht nach dem Start nur auf UDP `0.0.0.0:56764` und `127.0.0.1:9777`; Anfragen an `224.0.0.251:5353` und an `127.0.0.1:5353` blieben unbeantwortet, ebenso eine Kontrollanfrage an `127.0.0.1:9090`. Eine Live-Erkennung von Kodi über mDNS ist auf dieser Plattform daher nicht möglich; Kodi-Installationen mit Avahi oder Bonjour (Linux/macOS) sind ungeprüft.

Live-Kontrolllauf (06.12.2026, echtes Netz, nur lesend): `KodiMdnsDiscovery` lief einmal mit 4 s Zeitfenster gegen die Gruppenadresse und endete als `Completed` mit 0 Diensten. Eine zusätzliche Anfrage nach der DNS-SD-Dienstliste erhielt 23 Datagramme mit 48 Dienstnamen (unter anderem `_matter._tcp`, `_smb._tcp`, `_googlecast._tcp`, `_spotify-connect._tcp`), aber keinen `_xbmc*`-Dienst. Damit sind Sendepfad, Empfangspfad und Parser gegen echte Geräteantworten belegt — nur meldet kein Gerät im Netz Kodi-Dienste. Die Rohausgabe des Kontrolllaufs liegt in `artifacts/live-a3` (nicht versioniert); der Harness `artifacts/live-a3/mdns-live` ist ein Wegwerfwerkzeug.

Testbasis: 51 neue xUnit-Testfälle in `tests/Kodimans.UnitTests` (`MdnsMessageReaderTests` mit 24, `MdnsQueryBuilderTests` mit 15, `KodiMdnsDiscoveryTests` mit 12 Fällen) sowie die Helfer `MdnsPacket` (Paketbau) und `LoopbackUdpResponder` (UDP-Antwortgeber auf `127.0.0.1`). Abgedeckt sind unter anderem Namenskompression, Sprunglimit mit genau acht und neun Sprüngen, Selbst- und Vorwärtsverweis, abgeschnittene und übergroße Pakete, ungültige Klasse, Kürzung, Fehlercode, ungültiges UTF-8, Steuerzeichen, TXT-Zählung, unbekannte Typen, Anfrageform, Diensttypenprüfung, Zusammenführung mehrerer Antworten, doppelte Antworten, fehlende SRV-Daten, unbekannte Diensttypen, leere Ergebnisse, Abbruch und ungültige Parameter. Alle Sitzungen laufen über Loopback ohne Multicast und ohne externe Netzwerkziele.

Messstand (06.12.2026): siehe Abschnitt „Messungen nach A2“ am Dateiende.

Grenzen: Es gibt keine Anbindung an Oberfläche oder `DeviceStore`, keine Übernahme gefundener Dienste als Geräteprofil, keine TXT-Auswertung (etwa Pfad oder Version), keine Anmeldung, keine Wiederholungs- oder Cache-/TTL-Logik, kein IPv6-Multicast und keinen Abbruch per UI. Ein gültiges Paket belegt weder, dass der Absender Kodi ist, noch dass der Dienst erreichbar oder authentifiziert ist. M3 bleibt offen.

## Messungen nach A2 (06.12.2026)

`dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler. `dotnet test KodimansAllInOne.sln -c Release` → 223 Unit-Tests und 1 UI-Test erfolgreich (vorher 172 und 1). `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund. `scripts\test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL`. Zusätzlich live gemessen: `KodiMdnsDiscovery` gegen die mDNS-Gruppenadresse endete als `Completed` ohne Fund; eine Kontrollanfrage nach der DNS-SD-Dienstliste erhielt 23 Datagramme mit 48 Dienstnamen und keinen `_xbmc*`-Dienst. Ein versehentlicher Eintrag des Wegwerfprojekts `artifacts/live-a3/mdns-live` in `KodimansAllInOne.slnx` wurde vor dem Commit zurückgesetzt.

Nächste Schritte: interaktive Abnahme der Ordnerauswahl und des UI-Fehlerpfads; danach Anbindung von `DeviceStore` und der mDNS-Ergebnisse an die Oberfläche sowie verbleibende M3-Punkte (Wiederaufbau, parallele Sitzungen, Anfragen über die Sitzung). Discovery bleibt ohne Live-Partner, solange kein Kodi mit mDNS-Responder im Netz steht; Kodi unter Linux/macOS mit Avahi/Bonjour ist ungeprüft.


