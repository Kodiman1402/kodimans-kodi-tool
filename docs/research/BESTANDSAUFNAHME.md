# Technische Bestandsaufnahme

Datum: 05.12.2026 (Europe/Berlin). Das Projektverzeichnis enthielt nur den leeren Ordner tool; kein Repository oder vorhandener Code. Lokales Git-Repository initialisiert. Windows: .NET SDK 10.0.404 und weitere SDKs einschließlich 8.0.428, WindowsDesktop Runtime 10.0.15, Git 2.55.0.windows.5. Python: WindowsApps-Alias nicht ausführbar, py fand keine Installation. Kodi: übliche Installations- und Userdata-Pfade sowie Store-Pakete und laufende Prozesse geprüft; keine Installation gefunden. Portable oder benutzerdefinierte Installationen auf anderen Pfaden wurden nicht umfassend gesucht. Eine isolierte Kodi-Testinstallation ist nicht vorhanden. Folglich sind echte Kodi- und LAN-Tests derzeit nicht durchgeführt.

## Schnittstellen und Vergleich

Kodi empfiehlt die Introspektion der tatsächlich vorhandenen JSON-RPC-Methoden: https://kodi.wiki/view/JSON-RPC_API . HTTP und WebSocket haben getrennte Konfigurationen; Dateizugriff folgt nicht automatisch aus RPC: https://kodi.wiki/view/Webserver . Offizielle Windows-Downloads und Entwicklungsstände: https://kodi.tv/download/windows/ und https://mirrors.kodi.tv/releases/windows/win64/ . Versionen und Methoden müssen gegen das konkrete Gerät geprüft werden.

Kore bietet bereits eine Kodi-Fernbedienung für Android (Apache-2.0): https://github.com/xbmc/Kore . Yatse bietet ebenfalls Android-Fernbedienung, mit optional kostenpflichtigen Funktionen: https://www.yatse.tv/ . Differenzierungshypothese: lokale Offline-Diagnose, nachvollziehbare Add-on-Abhängigkeiten und geprüfte Backups unter Windows. Dies ist keine umfassende Marktanalyse.

Weitere Grundlagen: https://kodi.wiki/view/Userdata , https://kodi.wiki/view/Advancedsettings.xml , https://learn.microsoft.com/dotnet/ . Lizenzprüfung einzelner eingebundener Pakete erfolgt bei deren Aufnahme; Kodi selbst wird nicht eingebunden.
