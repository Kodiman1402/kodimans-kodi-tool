# Fortsetzung

Stand 05.12.2026: frühe Entwicklungsfassung, kein Meilenstein vollständig abgenommen und kein Release. Initialisierung und Recherche in docs/research/BESTANDSAUFNAHME.md; erster Commit f1edb1b. .NET 10 und Git vorhanden; keine Kodi-Installation in den geprüften Standardpfaden. Keine isolierte echte Kodi-Instanz; echte Kodi- und LAN-Tests nicht durchgeführt.

Die WPF-Shell bietet Dashboard, Info und einen Local Explorer mit asynchroner lesender Erkennung und expliziter Ordnerauswahl. Die Klassenbibliothek erkennt Standard- und portable Daten anhand von Merkmalen, gibt Hinweise aus und kennzeichnet die Zuordnung eines Standardprofils als unbestätigt. Keine Kodi-Dateien werden verändert. UI-Interaktion, Store-Erkennung, Prozessstatus, Größen und viele weitere Anforderungen fehlen. Weitere Module sind nicht implementiert. Die Shell hat noch keine DI, vollständige Navigation, Abbruchbedienung oder Themes.

Die Solution baut seriell in Release mit null Warnungen und Fehlern. Sieben isolierte synthetische Tests des Offline-Konsolen-Harness bestehen; xUnit ist lokal nicht verfügbar und wurde noch nicht eingebunden. Kein UI-Test oder echter Kodi-End-to-End-Test. Der Standard-Parallelbuild scheiterte in dieser Sandbox ohne ausgegebene Compilerdiagnose; `scripts/build.ps1` nutzt daher -m:1. Es gibt keinen Release-Build und keine geprüfte Wiederherstellung.

Nächster Schritt: UI interaktiv prüfen, M0/M1 vervollständigen (DI, Einstellungen, Navigation, Theme, Capability-Modell, Fehlerbehandlung und Tests), danach M2 nach Akzeptanzkriterien abschließen. Erst dann M3–M8 umsetzen. Weitere Tests, Lizenzprüfung neu aufgenommener Pakete, Sicherheitsprüfung und Dokumentation fortlaufend ergänzen. RPC nicht mit Dateizugriff gleichsetzen. Sicherheitsrelevante Backup-/Restore-Funktionen sind noch nicht implementiert.

## Ergänzung: portable Testinstallation

Der Benutzer hat Kodi 21.3 unter `test-environment/Kodi` im portablen Modus eingerichtet. Der Ordner ist von Git ausgeschlossen. Ein lesender Test der Detector-API mit diesem expliziten Pfad hat die Installation und portable Datenverzeichnisse erkannt. UI, JSON-RPC, Fernsteuerung, Backup und Wiederherstellung sind weiterhin nicht gegen Kodi getestet. Keine Kodi-Dateien wurden bei der Prüfung verändert. Nächster Schritt bleibt die Vervollständigung und interaktive Prüfung von M1 und M2.
