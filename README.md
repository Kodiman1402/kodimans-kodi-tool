# Kodimans Kodi Tool

Unabhängiges Windows-Werkzeug für Kodi. Dieses Projekt ist kein offizielles Produkt des Kodi-Projekts.

**Status: Entwicklung / nicht für den produktiven Einsatz freigegeben.** Version 0.1.0 ist noch nicht fertig; M7 (Live Control) wurde am 07.12.2026 abgenommen, M8 (Release) ist in Bearbeitung, ein Release ist nicht erfolgt. Informationen zu Build und Projektstand stehen in [START.md](START.md) und [FORTSETZUNG.md](FORTSETZUNG.md).

## Was das Tool können soll

Das Zielbild umfasst sieben Funktionsbereiche. Diese Übersicht beschreibt den **geplanten** Umfang, nicht den Ist-Stand – was bereits läuft und was fehlt, steht in [ROADMAP.md](ROADMAP.md) und [FORTSETZUNG.md](FORTSETZUNG.md).

| Bereich | Zielbild |
|---|---|
| Grundgerüst | Windows-Oberfläche mit Einstellungen, hellem und dunklem Design, Fehlerpfad und Diagnosejournal |
| Lokaler Explorer | Kodi-Ordner auswählen und prüfen, Dateien und Ordner durchsuchen, nur gefahrlose Leseoperationen |
| Netzwerk | Kodi-Geräte im lokalen Netz finden (mDNS), verbinden (JSON-RPC über HTTP und WebSocket), Zugangsdaten sicher im Benutzerprofil ablegen (DPAPI), Live-Benachrichtigungen empfangen |
| Diagnose | Kodi-Protokolle einlesen und nach Regeln auswerten, Fehlerbilder verständlich zusammenfassen |
| Add-ons | Installierte Add-ons inventarisieren, Abhängigkeiten und Mehrfachinstallationen erkennen |
| Backup und Wiederherstellung | Konfiguration sichern und zurückspielen, mit Prüfung und Vorschau vor dem Schreiben |
| Live-Steuerung | Wiedergabe und grundlegende Aktionen aus der Oberfläche steuern |

Grundsatz: keine Änderung an produktiven Kodi-Daten ohne ausdrückliche Bestätigung. Verbindliche Grenzen und Schutzmaßnahmen stehen in [SECURITY.md](SECURITY.md).

