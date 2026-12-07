# M7 Live Control – Abnahmekriterien

Ziel: Eine verbundene Sitzung für eine begrenzte, ausdrücklich ausgelöste Steuerung nutzen — jede Aktion einzeln, ohne Autorepeat, mit fester Rückmeldung und ohne Zugriff auf Dateisystem oder Einstellungen.

Ausgangslage im Code: `KodiNavigationController`, `KodiNavigationHttpTransport`, `KodiPlaybackControlClient`, `KodiPlaybackStatusClient` in `Kodimans.Core.RemoteControl`; seit A14/A15 Sitzung mit Ping und begrenztem Wiederaufbau. Laut `ARCHITECTURE.md` ist keine Steuerung an die Sitzung angeschlossen.

## Umsetzungsstand (07.12.2026)

Der **Live-Control-Kern** liegt vor: `KodiLiveControl` (Fassade), `KodiVolumeArgument` und `IKodiLiveControlTransport` in `Kodimans.Core.RemoteControl`, mit sieben Tests in `tests/Kodimans.RemoteControl.Tests` („M7-1 …“ bis „M7 …“). Unit-getestet und damit belegt:

- **M7-1** – feste `KodiLiveControlCommand`-Auswahl (13 Kommandos); ein beliebiger Zahlenwert wird mit `ArgumentOutOfRangeException` abgelehnt, ein Volume-Objekt bei Nicht-Volume-Kommandos mit `InvalidParameter`, kein Freitextname erreicht den Transport.
- **M7-2** – `KodiVolumeArgument` nur 0–100 (ganzzahlig) oder `Increment`/`Decrement`; ungültige Werte werfen, der Transport erhält ausschließlich geprüfte Angaben.
- **M7-3** – `SemaphoreSlim` mit `Wait(0)`: eine Aktion zur Zeit, ein zweiter Aufruf während einer offenen Anfrage meldet `Busy` statt zu warten, zu wiederholen oder zu puffern.
- **M7-4/M7-6** – feste Zustände und feste Anzeigetexte; Abfragen (`ApplicationGetVolume`, `PlayerGetActivePlayers`) melden nur „Antwort erhalten.“ oder „keine Antwort.“, nie Servertext.
- **M7-5** – Sitzungs-Sperre über injizierte `Func<bool>`; ohne aktive Sitzung `SessionInactive` ohne Transportaufruf, keine automatische Nachholung.
- **M7-7** – der Transport erhält keine Zugangsdaten und liefert nur feste Zustände; Datei-/Einstellungsbefehle sind strukturell nicht baubar (Befehlsliste).

**Ehrlich offen (nicht vorgetäuscht):** Die Anbindung an die Oberfläche und der Live-Nachweis sind seit dem 07.12.2026 nachgeholt (siehe unten); offen bleiben eine interaktive Abnahme der Steuerknöpfe in der laufenden Anwendung gegen Kodi sowie der Nachweis einer Geräteidentität nach einem Wiederaufbau. M7 ist damit **umgesetzt, aber nicht förmlich abgenommen**.

## Umsetzungsstand, zweiter Teil (07.12.2026)

**Transport und Anbindung.** `KodiLiveControlHttpTransport` in `Kodimans.Core.RemoteControl` bildet jedes der dreizehn Kommandos auf genau einen vorhandenen Client ab (`KodiNavigationHttpTransport` für `Input.*`, `KodiPlaybackControlClient` für `Player.PlayPause`/`Player.Stop`, `KodiPlaybackStatusClient` für `Player.GetActivePlayers`, `KodiVolumeControlClient` für `Application.GetVolume`/`Application.SetVolume`); der Transport kennt nur diese Abbildung, nimmt keine Zugangsdaten und wiederholt nichts. `NetworkViewModel` bindet ihn nach `NetworkSessionConnected` und `NetworkSessionReconnectSucceeded` und löst die Bindung bei jedem Sitzungsende; die Steueradresse wird aus dem Sitzungsziel abgeleitet (Port 8080, `wss` wird zu `https`), eine eingegebene HTTP-Adresse gilt nur bei übereinstimmendem Host. `MainWindow.xaml` hat einen eigenen Steuerungsblock (acht Navigationsknöpfe, Play/Pause, Stopp, aktive Player, Lautstärke abfragen, lauter/leiser, Feld 0–100 mit Setzen) und einen Live-Bereich für den festen Ergebnistext; während einer laufenden Aktion sind alle Steuerknöpfe gesperrt.

**Live-Nachweis `--live-control` (07.12.2026, Kodi 21.3 / JSON-RPC 13.5.0, portabel).** Ein Lauf baut genau eine Sitzung auf, bindet die Steuerung und löst 16 Kommandos aus: acht Navigationskommandos und `Player.GetActivePlayers` endeten mit „Aktion bestätigt.“ beziehungsweise „Antwort erhalten.“; `Player.PlayPause` (Pause und Weiter) und `Player.Stop` wurden an einem zuvor über die Testvorbereitung geöffneten Bild-Player ausgeführt und ebenfalls bestätigt, nach dem Stopp meldete die Installation keinen aktiven Player mehr; `Application.SetVolume` (Wert 50, `increment`, `decrement`) wurde bestätigt und die Wirkung des Wertes 50 über `Application.GetProperties` gegengeprüft; eine Eingabe von 101 wurde ohne Anfrage mit „Lautstärke muss eine ganze Zahl von 0 bis 100 sein.“ abgewiesen; nach dem Trennen der Sitzung meldete die Steuerung „Sitzung beendet. Live-Steuerung gesperrt.“ und kein Knopf war freigegeben. `guisettings.xml` wurde bytegenau wiederhergestellt.

**Beobachtete Grenze der Lautstärkeabfrage.** Kodi 21.3 kennt `Application.GetVolume` nicht mehr: Ein Aufruf antwortet mit `-32601 Method not found`, und `JSONRPC.Introspect` führt die Methode nicht. Die Prüfung vor der Anfrage erkennt das und die Oberfläche meldet „keine Antwort.“ ohne Servertext — M7-6 wird damit eingehalten, ein Lautstärkewert wird nie angezeigt. `Application.SetVolume` und `Application.GetProperties` sind vorhanden und wurden für die Gegenprobe genutzt. Die Wiedergabequelle wurde über `Player.Open` der Testvorbereitung bereitgestellt; dieser Aufruf gehört nicht zur Fassade der Anwendung.

**Weiterhin offen.** Die Steuerknöpfe wurden automatisiert über das ViewModel, nicht interaktiv in der laufenden Anwendung geprüft. Ein Wiederaufbau belegt weiterhin keine Geräteidentität.

**Unabhängige Reproduktion (07.12.2026).** Der Stand von Commit `4fb6460` wurde ohne Codeänderung erneut geprüft: Release-Build 0 Warnungen/0 Fehler, `dotnet test` 273 Unit-Tests und 1 UI-Starttest grün, `scripts/test.ps1` Exit 0 (5 `SKIP` Reparse-Links, 0 `FAIL`), `dotnet format` ohne Befund. Der Live-Nachweis `--live-control` lief erneut mit `EXIT=0` und denselben 16 festen Ergebnissen; `guisettings.xml` wurde bytegenau wiederhergestellt. Die Umsetzung trägt damit reproduzierbar; unverändert offen sind die interaktive Knopf-Abnahme, die Geräteidentität nach Wiederaufbau und die förmliche Abnahme.

## Kriterien

**M7-1 Freigegebene Methoden.** Ausschließlich diese Methoden sind erreichbar: `Input.Left`, `Input.Right`, `Input.Up`, `Input.Down`, `Input.Select`, `Input.Back`, `Input.Home`, `Input.ContextMenu`, `Player.PlayPause`, `Player.Stop`, `Application.SetVolume`, `Application.GetVolume`, `Player.GetActivePlayers`. Jede andere Anfrage ist nicht baubar; ein Test prüft, dass kein frei wählbarer Methodenname und kein Parameterobjekt aus der Oberfläche in eine Anfrage gelangt.

**M7-2 Parameter.** `Application.SetVolume` akzeptiert nur ganzzahlige Werte 0–100 oder die festen Kürzel `increment`/`decrement`; alles andere wird abgelehnt. Es werden nur parameterlose Anfragen und die genannten Ausnahmen gesendet.

**M7-3 Eine Aktion je Auslösung.** Ein Klick sendet genau eine Anfrage. Es gibt keinen Autorepeat, keine Schleife und keine Wiederholung. Mehrere Klicks werden seriell abgearbeitet (eine offene Anfrage je Sitzung); während einer laufenden Anfrage ist die Aktion gesperrt.

**M7-4 Antworten und Fehler.** Antworten werden mit dem Parser aus A13 gelesen; angezeigt werden nur feste Texte aus Ausgang und Fehlercode. Servertexte, Nutzdaten und Methodenantworten mit Freitext bleiben unzugänglich und werden nicht journalisiert.

**M7-5 Zustand.** Steuerungsbefehle sind nur bei aktiver Sitzung freigegeben. Ein Sitzungsende, ein Wiederaufbau oder ein Zeitlimit beendet die Steuerung mit festem Hinweis; nach einem Wiederaufbau ist keine Aktion automatisch nachgeholt.

**M7-6 Grenzen der Aussage.** Die Oberfläche behauptet keine Wiedergabe-, Navigations- oder Gerätezustände, die nicht abgefragt wurden. `Player.GetActivePlayers`/`Application.GetVolume` liefern nur die Angabe „Antwort erhalten“ oder „keine Antwort“, sofern keine strukturierte Auswertung implementiert und getestet ist.

**M7-7 Sicherheit.** Eine Sitzung erlaubt keine Datei-, Einstellungs- oder Add-on-Zugriffe; diese Trennung wird durch die Befehlsliste (M7-1) und einen Test abgesichert. Zugangsdaten gelangen nicht in Journal oder Status.

**M7-8 Live-Nachweis.** Gegen die portable Testinstallation ist belegt: Navigation (mindestens zwei Richtungen), Wiedergabe-Start/-Pause über eine vorbereitete Wiedergabequelle sowie Lautstärkeabfrage; mit Dokumentation der tatsächlich beobachteten Wirkung und der Grenze, dass ein Wiederaufbau keine Identität belegt. Läufe verändern keine Dateien; `guisettings.xml` wird bytegenau wiederhergestellt, falls der Lauf Einstellungen berührt.

## Nicht Teil dieses Meilensteins

Freie JSON-RPC-Konsole, Dateisystem- oder Einstellungszugriff über die Sitzung, Medienbibliothek-Bearbeitung, Text- oder Spracheingabe, Fernsteuerung mehrerer Geräte gleichzeitig (eine Sitzung je Fenster, siehe A15-Entscheidung), Automatisierung oder Makros.
