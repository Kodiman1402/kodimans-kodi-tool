# App-Diensttests

Offline-Konsolen-Harness mit injizierten Testdoubles; keine echten Kodi-Dateien. Start: `dotnet run --project tests/Kodimans.App.Tests --configuration Release`. Prüft Scan, Fehler, Folgeaktionen, Größenwiederholung, Abbruch und Profilanzeige. Kein interaktiver UI-Test.

Live-Nachweise nur auf ausdrückliche Angabe und ausschließlich gegen `test-environment`:

- `--live-reconnect`, `--live-auth`, `--live-addons`: Netzwerk, Anmeldung und Add-on-Inventar (starten Kodi portabel, beenden nur die eigene Instanz).
- `--live-backup`: Sicherung, Verifikation und Wiederherstellung einer **Wegwerfkopie** des Benutzerdatenordners; keine Schreibaktion in der Quelle, keine produktiven Kodi-Daten. Rückgabe `EXIT=0` nur bei bytegenauer Wiederherstellung, unveränderter Quelle, ohne `*.tmp`-Reste und mit erwarteten Journalcodes.
- `--live-control`: Live-Steuerung über eine echte Sitzung — acht Navigationskommandos, `Player.GetActivePlayers`, `Player.PlayPause`/`Player.Stop` an einem über die Testvorbereitung geöffneten Bild-Player, `Application.GetVolume` sowie `Application.SetVolume` (Wert, `increment`, `decrement`). Geprüft werden nur die festen Anzeigetexte der Anwendung; die Lautstärkewirkung wird über `Application.GetProperties` gegengeprüft, und `guisettings.xml` wird bytegenau wiederhergestellt.

