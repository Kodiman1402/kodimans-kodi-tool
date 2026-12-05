# Fortsetzung

Stand 05.12.2026: frühe Entwicklungsfassung; M0, M1 und M2 sind noch nicht vollständig abgenommen, kein Release. Kodi 21.3 wurde vom Benutzer als portable Testinstallation unter `test-environment/Kodi` eingerichtet; dieser Ordner ist von Git ausgeschlossen. Die Detector-API wurde zuvor lesend gegen diese Installation geprüft.

Die WPF-Shell bietet Dashboard, Info und lokalen Explorer mit asynchronem Scan, Abbruch, Fortschritt, Ordnerauswahl und Status. Die Erkennung unterstützt direkte userdata-Auswahl, Metadaten von Konfigurationen, freien Speicher und Prozessstatus bezogen auf den ausführbaren Pfad. Ein Prozessnachweis belegt kein aktives Profil. Das neue Core-Modell speichert Fähigkeiten getrennt pro Gerät; es ist noch nicht mit Netzwerk oder UI integriert. Interne Dateiprüfungen können Berechtigungsfehler weiterhin wie fehlende Dateien behandeln; Dateimerkmale allein schließen fremde Ordner nicht sicher aus.

Release-Build erfolgreich, elf synthetische Tests bestanden. Beim UI-Starttest wurde ein WPF-Bindungsfehler gefunden und korrigiert; Start sowie Navigation zum Explorer per Tastatur anschließend beobachtet. Ordnerauswahl, Ergebnisse, Abbruch, DPI und weitere UI-Abläufe sind interaktiv noch nicht nachgewiesen. JSON-RPC, Backup und Fernsteuerung sind nicht implementiert oder gegen Kodi getestet. Keine Kodi-Daten wurden verändert.

Nächste Schritte: M1 vervollständigen (DI, Einstellungen, Theme, Capability-Integration und Fehlerbehandlung), Explorer einschließlich UI-End-to-End und Berechtigungsfehlern prüfen und M2 vervollständigen. Danach M3–M8 nach Master-Prompt umsetzen. Store-Erkennung, Größenanalyse und weitere M2-Daten fehlen. Sicherheitsrelevante Backup-/Restore-Funktionen und Release sind nicht vorhanden.

## Ergänzung: Darstellung und Größenanalyse

05.12.2026: Die App bietet Hell-/Dunkelumschaltung mit lokaler Einstellung und verständlicher Fehlermeldung. Ein einmaliger isolierter Test prüfte Default, Speichern/Laden und ungültige Einstellungen; ein dauerhafter automatisierter Theme-Test und visueller Kontrasttest fehlen. Explorer bietet nach Erkennung eine ausdrücklich gestartete, abbrechbare Größenanalyse von Benutzerdaten, Add-ons und Thumbnails. Sie zeigt logische Größen, überlappende Kategorien und unvollständige Ergebnisse an. Die Erkennung markiert Dateimerkmale als Indiz und meldet soweit möglich Zugriffsfehler. Reparse-Prüfungen sind nicht atomar gegen gleichzeitige Änderungen.

Serieller Solution-Build bestanden, keine Warnungen/Fehler. Vierzehn automatisierte Prüfungen bestanden; zwei Reparse-Link-Prüfungen übersprungen, da symbolische Links in der Umgebung nicht erstellt werden konnten. Abbruch während der Dateiarbeit ist nicht deterministisch getestet. Die App startet; Navigation zum Explorer und deaktivierter Größenknopf vor der Erkennung wurden beobachtet. UI-Ordnerauswahl, echte Größenausgabe, Theme-Umschaltung, DPI und Kontrast sind nicht interaktiv geprüft. Keine Kodi-Daten verändert.

Nächster Schritt: UI-End-to-End für Auswahl, Größen und Abbruch, dauerhafte Theme-Tests und Reparse-Tests in geeigneter Umgebung. M1 (u. a. DI und Capability-Integration) sowie M2 (u. a. Store-Erkennung und zusätzliche Metadaten) sind weiterhin offen; anschließend M3 bis M8 umsetzen.
