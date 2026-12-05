# Fortsetzung

Stand 05.12.2026: frühe Entwicklungsfassung; M0, M1 und M2 sind noch nicht vollständig abgenommen, kein Release. Kodi 21.3 wurde vom Benutzer als portable Testinstallation unter `test-environment/Kodi` eingerichtet; dieser Ordner ist von Git ausgeschlossen. Die Detector-API wurde zuvor lesend gegen diese Installation geprüft.

Die WPF-Shell bietet Dashboard, Info und lokalen Explorer mit asynchronem Scan, Abbruch, Fortschritt, Ordnerauswahl und Status. Die Erkennung unterstützt direkte userdata-Auswahl, Metadaten von Konfigurationen, freien Speicher und Prozessstatus bezogen auf den ausführbaren Pfad. Ein Prozessnachweis belegt kein aktives Profil. Das neue Core-Modell speichert Fähigkeiten getrennt pro Gerät; es ist noch nicht mit Netzwerk oder UI integriert. Interne Dateiprüfungen können Berechtigungsfehler weiterhin wie fehlende Dateien behandeln; Dateimerkmale allein schließen fremde Ordner nicht sicher aus.

Release-Build erfolgreich, elf synthetische Tests bestanden. Beim UI-Starttest wurde ein WPF-Bindungsfehler gefunden und korrigiert; Start sowie Navigation zum Explorer per Tastatur anschließend beobachtet. Ordnerauswahl, Ergebnisse, Abbruch, DPI und weitere UI-Abläufe sind interaktiv noch nicht nachgewiesen. JSON-RPC, Backup und Fernsteuerung sind nicht implementiert oder gegen Kodi getestet. Keine Kodi-Daten wurden verändert.

Nächste Schritte: M1 vervollständigen (DI, Einstellungen, Theme, Capability-Integration und Fehlerbehandlung), Explorer einschließlich UI-End-to-End und Berechtigungsfehlern prüfen und M2 vervollständigen. Danach M3–M8 nach Master-Prompt umsetzen. Store-Erkennung, Größenanalyse und weitere M2-Daten fehlen. Sicherheitsrelevante Backup-/Restore-Funktionen und Release sind nicht vorhanden.
