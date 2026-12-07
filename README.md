# Kodimans Kodi Tool

Unabhängiges Windows-Werkzeug für Kodi. Dieses Projekt ist kein offizielles Produkt des Kodi-Projekts.

**Status: Version 0.1.0 abgenommen am 07.12.2026.** Die Meilensteine M1–M7 und das Release-Paket M8 wurden durch `Kodiman_Himself` abgenommen (Nachweise in `docs/meilensteine/M*-ABNAHME.md`). Es gibt **keinen signierten Installer und kein automatisches Update** (Entscheidung siehe unten). Für produktive Kodi-Daten gilt weiterhin: keine Änderung ohne ausdrückliche Bestätigung. Informationen zu Build und Projektstand stehen in [START.md](START.md) und [FORTSETZUNG.md](FORTSETZUNG.md).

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

## Systemvoraussetzungen

- **Betriebssystem:** Windows 11 x64 (belegt: Build 10.0.26300). Linux und macOS werden **nicht** unterstützt und nicht als unterstützt dargestellt.
- **Laufzeit:** .NET Desktop Runtime 10 (WPF, `net10.0-windows`).
- **Zum Bauen:** .NET SDK 10.0.404 oder neuer.
- **Rechte:** keine Administratorrechte nötig; Zugangsdaten werden mit DPAPI im Benutzerprofil geschützt.
- **Kodi:** keine Installation erforderlich, Kodi-Daten werden rein lesend gelesen. Live-Funktionen wurden gegen portable Kodi 21.3 (JSON-RPC 13.5.0) und Kodi 20.5 belegt.
- **Netzwerk:** nur im lokalen Netz; mDNS (UDP 5353) und JSON-RPC (HTTP/WebSocket) müssen erreichbar sein.

## Installation, Ablageorte und Deinstallation

Es gibt **keinen Installer**: Die Anwendung wird als Ordner verteilt (Ergebnis von `dotnet publish` bzw. aus dem Build-Ausgabeverzeichnis). Die Deinstallation besteht aus dem Löschen dieses Programmordners.

- **Programmdaten** liegen unter `%LOCALAPPDATA%\Kodimans Kodi Tool` (siehe `AppPaths`): `logs` (Diagnosejournal, UTC, inhaltsarm) und `devices.json` (Geräteprofile **ohne** Geheimnisse). Zugangsdaten liegen ausschließlich als DPAPI-Chiffrat im Benutzerprofil.
- **Keine Registry-Einträge, kein Dienst, kein Autostart.** Das Löschen des Datenordners entfernt alle gespeicherten Profile und Zugangsdaten.
- **Kodi-Daten** werden nicht verändert; ausgenommen ist die ausdrücklich bestätigte Wiederherstellung aus einem Backup (M6), die jede Datei vor dem Schreiben prüft.

## Auslieferung: Signatur, Installer und Update (Entscheidung)

Bewusste Entscheidung für Version 0.1.0: **kein Installer, keine Codesignatur, kein automatisches Update**. Verteilung als ZIP des Publish-Ordners. Begründung und Rollback-Weg stehen in [docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md](docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md), Abschnitt 4. Kurzfassung: Das Werkzeug ist für einzelne Arbeitsplätze gedacht (kein Store), ein Auto-Update birgt ohne Signatur ein Vertrauens- und Rollback-Risiko, und ein Zertifikat müsste beschafft und gepflegt werden. Der **Rollback** ist das Zurückkopieren der vorherigen Programm-ZIP; der Datenordner bleibt kompatibel (Geräteformat unverändert), notfalls durch Umbenennen des Datenordners als leerer Neustart.

## Barrierefreiheit: benannte Einschränkung

Gleitchreibung mit Live-Region: Das UIA-Ereignis `LiveRegionChanged` und der Text als Automationsname sind real belegt (siehe `Kodimans.LiveRegion.Tests` und `docs/meilensteine/M8-ABNAHME.md`, M8-6). Ein **Hörtest mit einer realen Sprachausgabe (NVDA/Windows-Sprachausgabe) wurde nicht durchgeführt** und ist daher eine ausdrückliche Release-Einschränkung.

