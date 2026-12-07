# M8 Release – Abnahmekriterien

Ziel: Release-Reife nachweisen statt behaupten. M8 wird nicht „fertiggestellt“, sondern **abgenommen**: Jedes Kriterium braucht einen überprüfbaren Nachweis, und was fehlt, wird ausdrücklich benannt.

Ausgangslage: M8 ist in `ROADMAP.md` als blockiert geführt, weil M4–M7 offen sind und `SECURITY.md` ein Release bis zum Nachweis der Schutzmaßnahmen ausschließt.

## Kriterien

**M8-1 Vorbedingung.** M1–M7 sind abgenommen und die Abnahmen sind in `docs/reports/TEST-REPORT.md` mit Datum, Prüfumfang und Grenzen dokumentiert. Solange ein Meilenstein offen ist, ist M8 nicht abnehmbar.

**M8-2 Build und Qualität.** Release-Build ohne Warnungen und ohne Fehler; `dotnet format --verify-no-changes` ohne Befund; keine `TODO`-, `NotImplementedException`- oder Platzhalterstellen; keine als verfügbar dargestellte Funktion ohne Umsetzung. Ein Skript prüft die Platzhalterfreiheit.

**M8-3 Tests.** `dotnet test` und `scripts/test.ps1` grün; die Sicherheitstests (`tests/Kodimans.SecurityTests`) und die Sicherheitskriterien aus M4–M7 sind enthalten; jeder Live-Harness (`--live-reconnect`, `--live-auth`, neue Harnesses) ist mindestens einmal gegen die portable Testinstallation gelaufen und das Ergebnis ist dokumentiert.

**M8-4 Sicherheit.** `SECURITY.md` enthält keine offenen Hochrisiko-Punkte ohne dokumentierte Entscheidung. Belegt sind: keine Geheimnisse in Protokoll, Quellcode oder Archiv (Prüfung), Pfadgrenzen beim Restore (Zip-Slip-Tests), DTD- und Entity-Verbot in allen XML-Parsern, keine Telemetrie oder Uploads, Rechteprüfung vor schreibenden Aktionen an Kodi-Daten.

**M8-5 Datenschutz und Protokollierung.** Das Journal ist lokal, inhaltsarm und ohne Freitexte; eine Stichprobe eines Release-Laufs enthält nur Codes, Zeitstempel und Schweregrad. Es gibt keine Netzwerkverbindung ohne ausdrückliche Anforderung; ein Test belegt, dass ohne Benutzeraktion keine ausgehende Verbindung entsteht.

**M8-6 Barrierefreiheit.** Live-Region-Ereignisse sind belegt, Tastaturbedienbarkeit der Hauptaktionen ist geprüft, und ein Screenreader-Test ist **durchgeführt** oder ausdrücklich als offene Einschränkung benannt — nicht als erledigt behauptet. Die Grenze „PowerShell-UIA-Clients erhalten keine Ereignisse“ bleibt dokumentiert.

**M8-7 Plattform.** Der Nachweis gilt für die erklärte Zielplattform Windows 11 x64. Läufe auf weiteren Plattformen sind benannt und belegt oder ausdrücklich ausgeschlossen; eine Plattform, die nicht geprüft wurde, wird nicht als unterstützt dargestellt.

**M8-8 Auslieferung.** Version, Änderungsprotokoll (`CHANGELOG.md`), README mit Systemvoraussetzungen und Grenzen, Ablageorte (`AppPaths`) und Deinstallationshinweis sind vorhanden. Über Signatur, Installer und Update-Weg ist ausdrücklich entschieden und die Entscheidung begründet. Ein Rollback-Weg ist beschrieben.

**M8-9 Abnahme.** Eine Release-Checkliste führt jedes Kriterium mit Häkchen, Nachweisverweis und Datum; der Nutzer (Kodiman_Himself) bestätigt die Abnahme ausdrücklich. Ohne diese Bestätigung gilt M8 als offen, unabhängig vom technischen Stand.

## Nicht Teil dieses Meilensteins

Automatische Updates, Store-Verteilung, Lizenzierung und Preisgestaltung, Marketingtexte sowie jede Zusage über nicht geprüfte Plattformen oder Kodi-Versionen.
