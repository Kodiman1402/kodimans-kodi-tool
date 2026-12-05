# Sicherheit

Kodi-Dateien, XML, Protokolle, Archive und Netzwerkanfragen sind nicht vertrauenswürdig. Diagnosen arbeiten lesend. Netzwerkermittlung erfolgt nur auf ausdrückliche Anforderung und in freigegebenen Netzen. Zugangsdaten gehören nicht in Logs oder Quellcode. XML-Parser müssen DTD und externe Entitäten verbieten. Vor Restore sind Pfade, Reparse Points, Archivgrößen und Integrität zu prüfen; SHA-256 allein belegt keine Authentizität. Änderungen an produktiven Kodi-Daten erfordern eine ausdrücklich autorisierte Aktion. Keine Telemetrie oder Uploads ohne Einwilligung.

Backup und Wiederherstellung sind noch nicht implementiert oder sicherheitsgeprüft. Ein Release ist bis zum Nachweis der Schutzmaßnahmen ausgeschlossen.
