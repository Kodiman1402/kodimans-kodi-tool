# Manifestvalidierung – Entwicklungsgrundlage

Die vorgeschlagene Formatversion 1 akzeptiert ausschließlich Dateieinträge mit relativen, NFC-normalisierten Pfaden und `/` als Trennzeichen. Der Validator begrenzt Anzahl, Länge und Dateigrößen, prüft Windows-Gerätenamen, doppelte Ziele und Konflikte zwischen Datei- und Verzeichnispfaden und kontrolliert die syntaktische Form von SHA-256-Werten. Leere Dateien sind erlaubt.

Die Prüfung arbeitet ausschließlich mit bereits bereitgestellten Objekten. Sie liest und erzeugt keine Archive oder Dateien und prüft weder Dateiinhalte und Prüfsummen noch ZIP-Header, Kompressionsverhältnisse, Links, Reparse Points, Zielverzeichnisse oder konkurrierende Änderungen. SHA-256 belegt keine Authentizität. Das Ergebnis ist keine Freigabe zur Wiederherstellung; ein vollständiger, sicherer Backup- und Restore-Prozess ist nicht implementiert.
