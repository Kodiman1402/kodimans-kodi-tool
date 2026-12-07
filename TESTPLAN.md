# Testplan

Je Meilenstein Build und passende automatisierte Tests ausführen. Echte Kodi-Verbindungen und destruktive Vorgänge nur an isolierten Testdaten testen. Nicht ausgeführte, simulierte und blockierte Tests klar unterscheiden. Vor Release sind insbesondere sichere XML-Verarbeitung, Credential-Redaktion, Archivpfade, Größenlimits, Rollback und UI-Zugänglichkeit zu prüfen.

## Live-Nachweis des Wiederaufbaus (A15)

`dotnet run --project tests\Kodimans.App.Tests -c Debug -- --live-reconnect` prüft den erfolgreichen Wiederaufbau gegen die portable Testinstallation: Der Harness verweigert den Lauf, wenn ein fremder `kodi.exe`-Prozess läuft oder die Ports 8080/9090 belegt sind, startet Kodi mit `-p` (portabel), wartet bis 120 s auf Port 9090, baut die Sitzung `ws://127.0.0.1:9090/jsonrpc` auf, sendet einen Ping, beendet Kodi hart, startet es erneut und wartet bis 90 s auf den automatischen Wiederaufbau samt Ping. Vor dem Lauf wird `portable_data/userdata/guisettings.xml` bytegenau gesichert und am Ende zurückgeschrieben (Vergleich über SHA-256), unabhängig vom Ergebnis. Es gelten die Standard-Wiederholungen der Anwendung (1 s/2 s/4 s); der Lauf braucht exklusiven Zugriff auf die Testinstallation und ist deshalb **nicht** Teil von `scripts/test.ps1`. Andere Kodi-Builds und Plattformen deckt der Harness nicht ab.
