# Änderungsprotokoll

## Unveröffentlicht

- Kontrastmessung nach WCAG 2.1 und eine einheitliche Farbquelle: Die neun semantischen Farbschlüssel liegen jetzt in `ThemePalette` (dunkel und hell, einzige Quelle), `ThemeSettings.Apply` setzt nur noch diese Palette, und `ContrastRatio` rechnet relative Leuchtdichte und Kontrastverhältnis als reine Funktionen. Befund: Alle Textpaare erreichen mindestens 4,5 zu 1 (hell `#172435` auf Seitenfläche 14,57; dunkel `#E9F0F6` auf Seitenfläche 15,64; Hinweistext 8,39 beziehungsweise 8,99; Akzent auf Karte 6,43 beziehungsweise 8,25), der Rahmen `BorderBrush` des dunklen Designs fiel dagegen unter die 3,0-zu-1-Grenze für Bedienelemente (`#465970`: Seitenfläche 2,50, Schaltfläche 1,80, Karte 2,00) und wurde auf `#70869B` angehoben (Seitenfläche 4,77, Schaltfläche 3,43, Karte 3,81, Seitenleiste 4,20); `MainWindow.xaml` führt den neuen Standardwert. 5 neue Prüfungen im Theme-Harness (WCAG-Referenzwerte, Schlüsselgleichlauf beider Designs, Textkontrast ≥ 4,5 zu 1, Rahmenkontrast ≥ 3,0 zu 1, Gleichlauf von XAML-Standardpinseln und Palette); `scripts/test.ps1` meldet 205 `PASS` (vorher 200). In der laufenden Release-Anwendung nachgemessen: der Rahmen der Profilliste zeigt `#70869B` (dunkel) und `#65798C` (hell), je 1230 exakte Pixel bei 168 dpi.

- Live-Region tatsächlich ausgelöst: Die fünf Statusfelder sind jetzt `Kodimans.App.LiveRegionTextBlock`; die Klasse beobachtet `TextProperty` über einen eigenen Metadaten-Callback (ein Überschreiben von `OnPropertyChanged` ist wegen der Versiegelung in `TextBlock` unmöglich) und löst bei tatsächlich geändertem Text über `UIElementAutomationPeer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)` aus, solange das Feld geladen und sichtbar ist. Standardwert, Flags und Koersion der Basismetadaten bleiben erhalten; `AutomationProperties.LiveSetting` bleibt gesetzt, wird von WPF aber weiterhin nicht ausgewertet. Neuer Harness `tests/Kodimans.LiveRegion.Tests` mit echtem UIA-Abonnement und 8 Prüfungen (200 Prüfungen in `scripts/test.ps1`). In der laufenden Release-Anwendung wurden nach „Netzwerk durchsuchen“ 2 Ereignisse mit dem Statustext empfangen; die 0-Ereignis-Messung aus dem vorigen Paket erwies sich als Grenze des PowerShell-UIA-Clients, der auch das Kontrollereignis `WindowOpened` nicht erhält. Akustische Ansage weiterhin ungeprüft.

- Helle Darstellung, Live-Region und Skalierungswechsel abgenommen: helles Design bei 150 % im Mindestfenster 640×420 DIP geprüft (Seitenfläche `#E1E9F1`, Kartenfläche `#FFFFFF`, Treffer-Schaltfläche vollständig sichtbar und ohne Treffer deaktiviert); Umschalten auf hell und zurück schreibt `settings.json` mit `light` beziehungsweise `dark`, der Ausgangszustand der Maschine wurde danach wiederhergestellt. Befund: `AutomationProperties.LiveSetting="Polite"` bleibt in WPF wirkungslos — 0 `LiveRegionChanged`-Ereignisse nach einem Statustextwechsel, UIA-Eigenschaft 30135 wird nicht unterstützt; das Ereignis muss über `AutomationPeer.RaiseAutomationEvent` ausgelöst werden. Monitorwechsel live geprüft: `GetDpiForWindow` 144 → 168 dpi, Fenster 1680×1080 → 1960×1260 Pixel (Faktor 1,1667). Keine Codeänderung, daher unveränderter Teststand (223 Unit-Tests, 1 UI-Test, 192 Prüfungen in `scripts/test.ps1`).

- Treffer als Geräteprofil speicherbar: Ein ausdrücklich ausgewählter Netzwerktreffer lässt sich über die neue Schaltfläche „Treffer als Profil speichern“ ablegen. Gespeichert werden nur Anzeigename (Steuerzeichen entfernt, auf 128 Zeichen begrenzt, Rückfall auf den Host, dann „Kodi“) und die bereits validierte Adresse; keine Zugangsdaten, kein Verbindungsaufbau, keine Beteiligung von `DeviceStore`. Bereits gespeicherte Endpunkte werden nicht doppelt abgelegt, Speicherfehler erscheinen ohne Details. 3 neue App-Diensttests (192 Prüfungen in `scripts/test.ps1`).

- Hohe DPI und kleines Fenster abgenommen: neues `app.manifest` mit `dpiAware=true/pm` und `dpiAwareness=permonitorv2`, über `<ApplicationManifest>` in die Release-Anwendung eingebettet. Interaktiv bei 150 % geprüft: Mindestgröße 640×420 DIP (960×630 Pixel), alle drei Treffer-Schaltflächen vollständig sichtbar, Tab-Reihenfolge wie visuelle Anordnung, deaktivierte Schaltflächen werden übersprungen. Der Hinweis über der Suchzeile behauptet nicht mehr, es werde nichts gespeichert.

- mDNS-Ergebnisse an die Netzwerkseite angebunden: ausdrücklich gestartete, abbrechbare Suche mit Trefferliste, konservativer Adressableitung (IPv4, dann IPv6, dann Hostname; nur über `KodiHttpEndpoint` gültige Adressen) und Übernahme nur auf Befehl, wobei Passwortfeld, Benutzername und Anmeldenachweis geleert werden. Keine automatische Verbindung, keine Speicherung, keine `DeviceStore`-Anbindung; 5 neue App-Diensttests (189 Prüfungen in `scripts/test.ps1`).

- mDNS-Grundlage (A2) ergänzt: strenger Leser für DNS-Antworten (PTR/SRV/A/AAAA, TXT nur gezählt; Grenzen für Paket-, Namens-, Label- und Sprunglängen), Anfragebau für Kodis drei Diensttypen sowie eine einmalige Suche mit festem Zeitfenster, festen Zuständen und ohne Verbindung zu Funden; 51 neue xUnit-Tests (223 gesamt). Befund: Kodi 21.3 unter Windows veröffentlicht keinen mDNS-Dienst; Fremdgeräte-Antworten im Testnetz wurden fehlerfrei verarbeitet.

- M3-WebSocket-Grundlage live gegen Kodi 21.3 verifiziert: Verbindungsaufbau, Empfang selbst ausgelöster Notifications (`Other.live`, `Application.OnVolumeChanged`), `System.OnQuit` vor dem Sitzungsende beim Herunterfahren. Formal unpassende Textnachrichten beenden die Sitzung nicht mehr, sondern werden verworfen (Kodi erzeugt über `JSONRPC.NotifyAll` freie Methodennamen); Binärframes, Übergröße und Transportfehler beenden sie weiterhin. Manueller Live-Harness `--live`/`--raw`/`--listen` ergänzt.
- M3-WebSocket-Grundlage ergänzt: begrenzter Lesesaustausch für JSON-RPC-Notifications über `ClientWebSocket` mit striktem Nachrichtenparser, festen Ergebniszuständen und 71 neuen xUnit-Tests (171 gesamt), Nachweis über echte Loopback-Sitzungen auf 127.0.0.1.
- Geräteverwaltung als Grundlage ergänzt: Modelle `KodiDevice`/`KodiVersion`/`CapabilityProfile` nun verwendet, `ICredentialStore` mit DPAPI-Umsetzung und begrenzter `DeviceStore`; 75 xUnit-Tests in `Kodimans.UnitTests`.
- M1-Fehlerpfad ergänzt: drei globale Fehlerquellen werden auf feste Codes abgebildet, mit begrenzter Weiterarbeit und fester Benutzermeldung. Neues inhaltsarmes Diagnosejournal `RollingFileDiagnosticJournal` (UTC, Schweregrad, Code; 256 KiB, drei Dateien) samt Anbindung an `DiagnosticEventLog`; Fehlerpfad- und Journaltests ergänzt (100 xUnit-Tests). Modale Ordnerauswahl erhält das Hauptfenster als Besitzer; DI-/MVVM-Entscheidung dokumentiert (kein Container).
- Lokale Geräteprofile, explizite lesende Wiedergabestatus-Abfrage und rein informative Restore-Vorschau ergänzt; Kodi-Test ohne aktiven Player durchgeführt.

- Eingeschränkte Backup-Archive lesend verifizieren, lokale Fehlerausgaben bereinigen und festen Kodi-Navigationstransport mit Berechtigungsprüfung ergänzen; Input.Up gegen Kodi 21.3 getestet.

- Einmalige HTTP-Basic-Anmeldung für manuellen Ping, konservativen Mindestversionsvergleich und eingeschränkten Add-on-Manifest-Backup-Writer ergänzt; echte lokale Kodi-Verbindung getestet.

- Dateisystem-Provider für Quellenanalyse, Logbeobachtungen, Add-on-Abhängigkeitsgraph und reine Backup-Manifestvalidierung ergänzt.

- Ereignispuffer für App-Start und lokale Scans, manuellen begrenzten JSON-RPC-Ping und erste reine Logbeobachtungsregeln ergänzt; Testausgaben isoliert.

- Lesende, begrenzte Logübersicht mit Zählung erkannter Kodi-21-Schweregrade und ohne Ausgabe von Logzeilen ergänzt.

- Lesende, datensparsame Strukturübersicht für sources.xml mit begrenzter XML-Verarbeitung und Tests ergänzt.

- Mehrere explizite Explorer-Ordner auswählbar; alte Ergebnisse bei Auswahländerungen verwerfen und Pfadkomponenten der Folgeanalysen von der Wurzel aus prüfen.

- Projektinitialisierung, Bestandsaufnahme und erste Entwicklungsgrundlagen.
- Erste WPF-Entwicklungsoberfläche und lesende lokale Erkennung; sieben synthetische Prüfungen.
- Portable Testinstallation aus Git ausgeschlossen und lokale Erkennung gegen Kodi 21.3 lesend geprüft.
- Explorer um Abbruch, Status, direkte userdata-Auswahl und lesende Metadaten ergänzt; WPF-Startfehler behoben. Gerätebezogene Fähigkeitsgrundlage hinzugefügt.
- Explizite Größenanalyse, Hell-/Dunkelmodus und verbesserte Hinweise auf Erkennungs- und Zugriffsgrenzen ergänzt.
- Erkennung des Kodi-Store-Datenpfads, dauerhafte Theme-Tests und Korrektur veralteter Größenresultate ergänzt; Explorer gegen portable Kodi-Testinstallation interaktiv geprüft.
- Austauschbare lokale Dienste und explizite, XML-sichere Profilübersicht integriert; Theme-Abbruch und Zustand nach Ordnerdialogfehler korrigiert.
- Lesende XML-Syntaxprüfung im Explorer und App-Diensttests ergänzt; Profilparser gegen verschachtelte Sperrdaten gehärtet.
- Lokales Add-on-Inventar mit begrenztem XML-Parser, UI-Verbesserungen und zusätzlichen Tests ergänzt; Profil-/XML-Prüfung vom UI-Thread entkoppelt.
- Nicht zugeordnete Kodi-Programme als eigenen Zustand anzeigen; Add-on-Abdeckung und asynchrone Fehler-/Abbruchtests präzisiert.
- Lokale Fähigkeits-Momentaufnahme integriert und doppelte Datenprofile sowie mehrdeutige Mehrfachzuordnungen behandelt.
- Ausdrücklich ausgewählte Unterprofile anhand begrenzter Merkmale erkennen und lexikalische Pfadduplikate vermeiden.
- Lokale Erkennung prüft Pfadkomponenten best effort auf Verweise; dynamischen Prüfstatus für UI Automation zugänglich gemacht.
