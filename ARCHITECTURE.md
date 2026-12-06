# Architektur

Das M1-Ereignisprotokoll ist ein begrenzter Speicherpuffer mit festen Codes; es speichert keine benutzerdefinierten Inhalte. Der M3-Ping sendet ausschließlich nach explizitem UI-Aufruf JSONRPC.Ping an den eingegebenen Endpunkt, validiert ID und Antwort und folgt keinen Weiterleitungen. Geräteidentität und weitere RPC-Fähigkeiten werden daraus nicht abgeleitet. Die M4-Regeln verarbeiten nur typisierte Logzähler und sind noch nicht in die Oberfläche integriert. Die Test-Harnesses laufen in einem separaten Artefaktordner.

Zielplattform ist Windows 11 x64, UI WPF und .NET 10 LTS. Die Oberfläche soll die Geschäftslogik über getrennte, testbare Dienste ansprechen. JSON-RPC und Dateizugriff sind separate Vertrauensgrenzen: Eine erfolgreiche RPC-Verbindung erlaubt keine Annahme über Dateizugriff. Verfügbarkeiten müssen durch tatsächliche Prüfungen belegt werden.

Der Aufbau erfolgt inkrementell. Noch nicht implementierte Dienste und UI-Funktionen dürfen nicht als verfügbar dargestellt werden. Bibliotheken und ihre Lizenzen werden vor ihrer Aufnahme geprüft; mögliche Abweichungen vom bevorzugten Stack werden hier bei ihrer Einführung begründet.

Aktuell wird ein selbstständiger Offline-Konsolen-Test-Harness statt xUnit eingesetzt, da xUnit im lokalen NuGet-Cache nicht vorhanden war. Die Shell verwendet zunächst ein kleines eigenes MVVM-Grundgerüst statt CommunityToolkit und DI; beides ist für M1 noch zu entscheiden und zu ergänzen. Diese Entwicklungsabweichungen begründen keine Abnahme von M1.

Die Core-Bibliothek enthält ein gerätebezogenes Fähigkeitsmodell mit begründeten Beobachtungen und explizitem Zustand „nicht geprüft“. Zwischen RPC und Dateizugriff besteht keine implizite Ableitung. Die Integration in tatsächliche Geräteverbindungen und die Oberfläche steht aus.

Die Größenanalyse ist eine explizite, lesende Operation mit Abbruch und Zuständen vollständig/teilweise/nicht verfügbar. Bekannte Reparse Points werden ausgelassen; die Prüfung ist nicht atomar gegen konkurrierende Dateisystemänderungen. Die Kategorien überlappen sich und enthalten logische statt belegter Größen. Das Theme wird lokal in einer App-Einstellung gespeichert, nicht in Kodi-Daten.

Die Store-Erkennung liest nur den bekannten Kodi-Paketfamilien-Datenpfad des aktuellen Windows-Profils; sie belegt weder App-Installation noch Programmversion. Theme-Tests verlinken den Produktionsquelltext in einen separaten Windows-Test-Harness; die Testskripte führen beide Harnesses explizit aus.

Lokale Dienste und Theme-Einstellungen werden über Schnittstellen am App-Start manuell zusammengesetzt; ein DI-Container ist noch nicht eingebunden. Der begrenzte Profilparser liest nur ID und Anzeigename, verbietet DTD-Verarbeitung und externe Resolver und gibt keine Profilpfade oder Sperrdaten aus. Profilnamen bleiben nicht vertrauenswürdige Eingaben. Das Kodi-Wiki beschreibt profiles.xml und mögliche Sperrdaten: https://kodi.wiki/view/Profiles .

Die XML-Syntaxprüfung untersucht sechs bekannte Dateinamen mit einem asynchronen, begrenzten Parser ohne DTD oder externen Resolver. Ergebnisse enthalten keine XML-Inhalte oder rohe Parserfehler und bewerten keine Kodi-Semantik. Dateipfadprüfungen gegen Reparse Points sind best effort und nicht atomar. Der App-Test-Harness verwendet injizierte Testdoubles und wird durch scripts/test.ps1 ausgeführt.

Das lokale Add-on-Inventar untersucht nur direkte Unterordner des erkannten Benutzer-Add-on-Pfads, führt keine Add-ons aus und liest begrenzte Manifeste ohne DTD/externen Resolver. Der Befund belegt weder Aktivierung noch Vollständigkeit des gesamten Kodi-Bestands. Die UI zeigt höchstens 200 Datensätze. Reparse-Prüfungen sind best effort und nicht atomar.

Ein gefundenes Programm ohne nachgewiesenes Benutzerprofil wird als InstallationOnly mit null Datenpfad dargestellt; daraus folgen keine datenbezogenen Fähigkeiten. Lokale Add-on-Daten decken weder Kodi-System-Add-ons noch deren Aktivierung oder Kompatibilität ab. Fehlende Manifeste und Versionsangaben sind als Einschränkung ausgewiesen; Kodi-kompatible Versionsregeln sind noch nicht implementiert.

Lokale Scanergebnisse erhalten eine konservative Fähigkeitsanzeige. Ein ermittelter Pfad belegt keine umfassende Berechtigung; Netzwerkfähigkeiten bleiben ungeprüft. Backup und Restore sind App-seitig nicht implementiert. Mehrere Programme werden nicht zusammengelegt, redundante reine Datenprofile jedoch entfernt; bei geteilter angenommener Profilzuordnung erscheint ein Hinweis.

Unterprofile werden nur nach expliziter Auswahl und anhand konservativer Strukturmerkmale erkannt. Es wird keine Registrierung, aktive Nutzung oder Programmzuordnung behauptet. Lexikalische Pfadnormalisierung löst keine physischen Aliase auf; Reparse-Prüfungen bleiben nicht atomar.

Die Installationserkennung kontrolliert Pfadkomponenten und Marker best effort auf Reparse Points. Dies schützt nicht atomar gegen gleichzeitige Pfadänderungen; geeignete Reparse-Tests müssen noch in einer Umgebung mit Link-Erstellungsrechten ausgeführt werden. Der UI-Automation-Name des Prüfstatus spiegelt den aktuellen Text; ein Screenreader-Test steht aus.
