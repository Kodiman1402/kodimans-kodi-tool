# Testbericht – Entwicklungsstand

Datum: 05.12.2026. Windows, .NET SDK 10.0.404. Keine Kodi-Version und keine weitere Zielplattform getestet.

- Solution-Release-Build seriell: bestanden, 0 Warnungen, 0 Fehler.
- Lokale Erkennung: sieben automatisierte Prüfungen mit isolierten synthetischen Dateien bestanden; siehe tests/Kodimans.LocalAccess.Tests.
- UI-Interaktion, Netzwerk und echte Kodi-Instanz: nicht durchgeführt.
- Backup, Wiederherstellung, Sicherheits- und vollständige Regressionstests: nicht durchgeführt; Funktionalität fehlt größtenteils.
- Release-Bewertung: blockiert; 0.1.0 ist nicht abnahmefähig.

## Ergänzung: echte portable Testinstallation

05.12.2026: Eine vom Benutzer bereitgestellte portable Windows-Testinstallation unter `test-environment/Kodi` wurde lesend mit `KodiInstallationDetector.DetectAsync` und ausdrücklich ausgewähltem Pfad geprüft. Ergebnis: bestanden; Kodi 21.3 wurde als portable Installation erkannt, einschließlich portablem Userdata-, Add-on- und Datenbankverzeichnis sowie einer Logdatei. Es wurden keine Kodi-Dateien geändert. Geprüft wurde die Detector-API; ein interaktiver UI-Test, JSON-RPC, Fernsteuerung, Sicherung und Wiederherstellung bleiben nicht durchgeführt. Der Testordner ist durch .gitignore ausgeschlossen. Releasebewertung weiterhin blockiert.
