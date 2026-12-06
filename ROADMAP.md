# Roadmap

M0 Bestandsaufnahme und Grundlage; M1 Application Foundation; M2 Local Explorer; M3 Netzwerk; M4 Diagnose; M5 Add-ons; M6 Backup & Recovery; M7 Live Control; M8 Release. Die vollständigen Akzeptanzkriterien stehen im ursprünglichen Master-Prompt. Kein Meilenstein gilt allein durch ein Gerüst als abgeschlossen.

Stand 06.12.2026: M1 und M2 sind teilweise umgesetzt, aber noch nicht vollständig abgenommen. M3 bietet einen manuellen Ping ohne Authentifizierung oder Geräteverwaltung; M4 enthält eine isolierte Regelgrundlage, M5 ein teilweises Inventar. M6 und M7 fehlen, M8 ist blockiert. Prioritäten: M1-Fehlerpfad und M2-Dateisystem-Provider/Abnahme, echte M3-Verbindung und Authentifizierung, danach belastbare Diagnose-, Add-on-, Backup- und Steuerungsfunktionen samt Sicherheits- und Integrationstests.

Ergänzung: Ein erster Dateisystem-Provider ist in der Quellenanalyse im Einsatz, M4-Logbeobachtungen und M5-Abhängigkeitsgraph sind in bestehende Ansichten integriert. M6 enthält lediglich eine reine Manifestvalidierung; Backup und Restore fehlen weiterhin.

Ergänzung 06.12.2026: M3 umfasst inzwischen optionale HTTP-Basic-Anmeldung, eine lokale Geräte- und Zugangsdatengrundlage sowie einen begrenzten Lesesaustausch für JSON-RPC-Notifications über WebSocket. Die Netzwerkebene der Notifications wurde live gegen die portable Testinstallation (Kodi 21.3) geprüft: Port 9090 bedient rohes JSON-RPC und WebSocket, belegt sind `Other.live`, `Application.OnVolumeChanged` und `System.OnQuit` vor dem Sitzungsende. Discovery, Verbindungsaufbau und Steuerung aus der Oberfläche fehlen weiterhin; M1-Fehlerpfad und Diagnosejournal sind ergänzt. Nächster Schwerpunkt: mDNS-Discovery (A2) und interaktive Abnahme der Ordnerauswahl.
