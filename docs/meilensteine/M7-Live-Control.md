# M7 Live Control – Abnahmekriterien

Ziel: Eine verbundene Sitzung für eine begrenzte, ausdrücklich ausgelöste Steuerung nutzen — jede Aktion einzeln, ohne Autorepeat, mit fester Rückmeldung und ohne Zugriff auf Dateisystem oder Einstellungen.

Ausgangslage im Code: `KodiNavigationController`, `KodiNavigationHttpTransport`, `KodiPlaybackControlClient`, `KodiPlaybackStatusClient` in `Kodimans.Core.RemoteControl`; seit A14/A15 Sitzung mit Ping und begrenztem Wiederaufbau. Laut `ARCHITECTURE.md` ist keine Steuerung an die Sitzung angeschlossen.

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
