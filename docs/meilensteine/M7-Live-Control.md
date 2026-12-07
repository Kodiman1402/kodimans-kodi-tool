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

**Ehrlich offen (nicht vorgetäuscht):** ein konkreter, HTTP-gebundener Transport, der die dreizehn Kommandos auf die vorhandenen Clients (`KodiNavigationHttpTransport`, `KodiPlaybackControlClient`, `KodiPlaybackStatusClient`, ein noch fehlender Volume-Client) und die Sitzung aus A14/A15 abbildet; die Anbindung an `ShellViewModel`/Oberfläche; sowie der Live-Nachweis gegen die portable Installation (M7-8). M7 ist damit **in Arbeit, nicht abgenommen**.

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
