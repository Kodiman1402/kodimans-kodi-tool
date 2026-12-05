# Fortsetzung

Stand 05.12.2026: frühe Entwicklungsfassung, kein Release. M0, M1 und M2 sind noch nicht vollständig abgenommen. Die vom Benutzer eingerichtete portable Kodi-21.3-Testinstallation liegt unter `test-environment/Kodi` und ist von Git ausgeschlossen. Sie wurde nur lesend geprüft.

## Implementiert

WPF-Shell mit Dashboard, Info, Local Explorer, Hell-/Dunkelmodus und lokaler Theme-Einstellung. Die Dienste für Erkennung, Größen- und Profilanalyse sowie Einstellungen werden beim Start über Schnittstellen manuell injiziert; Microsoft.Extensions.DependencyInjection ist nicht eingebunden. Der Explorer erkennt Standard-, portable und bekannte Store-Datenpfade anhand von Indizien, zeigt Metadaten und Prozessstatus mit Einschränkungen und erlaubt explizit gestartete, abbrechbare Größen- und Profilanalysen. Die Profilanalyse liest nur Profil-ID und Name aus `profiles.xml`; DTDs sind verboten, Eingabe und Ausgabe begrenzt. Keine Sperrcodes oder Profilpfade werden daraus ausgegeben. Quelle zum Dateiformat: https://kodi.wiki/view/Profiles .

Das Capability-Modell ist noch nicht mit Geräten oder UI integriert. Dateimerkmale belegen Identität und Integrität nicht. Die Store-App selbst und ihre Version werden nicht nachgewiesen. Reparse-Prüfungen sind nicht atomar und können bei gleichzeitigem Austausch nicht als starke Pfadgrenze gelten.

## Prüfungen und offene Aufgaben

Serieller Solution-Release-Build und beide Test-Harnesses bestanden: 33 Prüfungen, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Abschließender App-Build nach deutscher Statusanzeige bestanden. UI-End-to-End: portable Installation ausgewählt, Kodi 21.3 und Größen angezeigt; zusätzlich Profilübersicht des echten Testprofils erfolgreich angezeigt. Deutsche Statusbezeichnung nachträglich gebaut, noch nicht erneut interaktiv geprüft. UI-Abbruch, DPI und Kontrast, echte Store-Erkennung und Test von Reparse Points in einer geeigneten Umgebung bleiben offen. Echte LAN-Verbindung, JSON-RPC, Backup und Fernsteuerung nicht implementiert/getestet.

Nächste Schritte: M1 vervollständigen und injizierte Dienste gezielt automatisiert testen; M2 um weitere Akzeptanzkriterien und Fehlerfälle erweitern. Anschließend M3 bis M8 nach Master-Prompt umsetzen, Sicherheits- und Releasekriterien berücksichtigen. Keine produktiven Kodi-Daten verändern. Der vollständige Verlauf steht in CHANGELOG.md und docs/reports/TEST-REPORT.md.
