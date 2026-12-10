# Offene Entscheidungen zu M4–M8

Zwei Punkte aus dem A15-Abschluss sind keine Testlücken, sondern Entscheidungen beziehungsweise Umgebungsgrenzen. Sie stehen hier, damit sie nicht als „offen“ verschwinden:

**Stand 07.12.2026: Alle vier Punkte entschieden.** Die Entscheidung ist jeweils am Ende des Abschnitts mit Datum und Begründung festgehalten; die Alternativen bleiben zur Nachvollziehbarkeit stehen.

**Nachtrag 09.12.2026: Zwei weitere Produktentscheidungen schließen die beiden letzten Restgrenzen.** `Kodiman_Himself` hat entschieden, dass dieses Werkzeug **keinen Screenreader** braucht (Nachtrag am Ende von Abschnitt 3) und dass die Backup-Archive **nicht verschlüsselt** werden (neuer Abschnitt 5). Der akustische Hörtest ist damit keine Anforderung mehr und wird nicht mehr als Release-Einschränkung geführt.

## 1. Plattform-Live-Nachweis (Linux/macOS) — entschieden 07.12.2026

Stand der Umgebung, geprüft am 07.12.2026: kein WSL (`wsl -l -v` meldet keine installierte Distribution), kein Docker (`docker` nicht vorhanden), kein Linux-Host. Auf dieser Maschine ist ein Live-Lauf gegen Kodi unter Linux **nicht durchführbar**; eine WSL-Installation erfordert Administratorrechte, einen Neustart und einen mehrstelligen GB-Download und wäre zudem eine VM, kein Desktop — also ein anderer Nachweis als „läuft auf Linux“.

Prüfplan für einen Linux-Host (Ubuntu 24.04, reproduzierbar):

1. Portable Kodi 21.3 von `https://mirrors.kodi.tv/releases/linux/` entpacken, `xbmc-x86_64`-Paket, Start mit `kodi -p --standalone` unter `xvfb-run -a`.
2. `portable_data/userdata/guisettings.xml` bytegenau sichern (SHA-256) wie in den Windows-Harnesses.
3. `dotnet run --project tests/Kodimans.App.Tests -c Debug -- --live-reconnect --kodi-dir <pfad>`; der Harness prüft die Ports 8080/9090 und den fremden Prozess bereits plattformneutral, erwartet aber heute `kodi.exe` und Windows-Pfadgrenzen.
4. Erst nach einem erfolgreichen Lauf darf „Linux unterstützt“ irgendwo behauptet werden; bis dahin bleibt die Aussage auf Windows 11 x64 beschränkt.

Was die Anwendung selbst angeht: `KodiWebSocketEndpoint`, die Parser, die Sitzung und das Journal sind plattformneutral (keine Windows-APIs außer `DpapiCredentialStore` in `Kodimans.Infrastructure`, das ausschließlich `net10.0-windows` zielt). Der Live-Harness ist die einzige Stelle mit Windows-Annahmen (`kodi.exe`, Pfadprüfung innerhalb `test-environment`, Prozessnamen). Statische Gegenprüfung am 07.12.2026 über `src/Kodimans.Core` (alle `.cs`, ohne `obj`/`bin`) auf `Microsoft.Win32`, `Registry`, `DllImport`, `Environment.SpecialFolder`, `\Windows` und Pfadtrenner: ein einziger Treffer, `Path.DirectorySeparatorChar` in `Backup/AddonManifestBackupWriter.cs` — plattformneutral (liefert unter Linux `/`). Diagnose-Leser und Add-on-Regeln enthalten keine Windows-spezifische API.

**Entscheidung nötig:** (a) Harness plattformfähig machen und Linux-Lauf auf einem echten Linux-Host nachholen, (b) Aussage dauerhaft auf Windows begrenzen und im README so ausweisen, (c) WSL-Installation autorisieren und dort einen eingeschränkten Nachweis führen (bleibt VM-Nachweis, kein Desktop-Nachweis).

**Entscheidung (07.12.2026): Variante (b) umgesetzt.** Die Aussage bleibt dauerhaft auf **Windows 11 x64** beschränkt; Linux/macOS werden nicht unterstützt und im README/ARCHITECTURE ausdrücklich ausgeschlossen. Begründung: In der Nachweisumgebung gibt es keinen Linux-Host, kein WSL und kein Docker; ein nicht belegbarer Plattformnachweis wird nicht behauptet. Variante (a) (plattformfähiger Harness + echter Linux-Lauf) bleibt ein mögliches, eigenes Arbeitspaket, ist aber kein offener Punkt dieses Releases und setzt einen echten Linux-Host voraus.

**Nachtrag 10.12.2026 – gilt weiter, mit einer Ergänzung.** Diese Entscheidung betrifft die **Windows-Fassung** (`Kodimans.App`, WPF) und bleibt dort unverändert in Kraft. Für macOS entsteht seit dem 10.12.2026 eine **zweite, eigene Oberfläche** mit Avalonia (`src/Kodimans.App.Cross`, `net10.0`, `M14`), weil der Vega-Entwicklermodus nur mit dem macOS-/Ubuntu-SDK möglich ist. Ein macOS-*Lauf* ist weiterhin nicht nachgewiesen; die neue Fassung ist als Phase 1 gekennzeichnet und wird nicht als fertige macOS-Unterstützung ausgewiesen.


## 2. Mehrere gleichzeitige Sitzungen je Fenster — entschieden 07.12.2026

Stand: `NetworkViewModel` führt genau eine Sitzung (`SessionContext`, Sperre über `CanEdit`), abgesichert durch einen Test. Das ist eine Design-Grenze, kein Fehler.

Umsetzung mehrerer Sitzungen bedeutet: Sitzungsliste statt Einzelfeld, Auswahl und Trennung je Sitzung, Wiederaufbau je Sitzung mit eigener Generation, zugeordnete Journalfolge, neue Sperrlogik (welche Aktion gilt welcher Sitzung), Umbau von Oberfläche und Tests. Sicherheitsfolgen: mehrere gleichzeitige Verbindungen zu möglicherweise verschiedenen Geräten, mehrere Endpunkte im Journal-Kontext (der Code bleibt gleich, aber die Zuordnung fehlt), zusätzliche Zustände im Fehlerpfad.

**Entscheidung nötig:** (a) Grenze festschreiben (eine Sitzung je Fenster, zweites Fenster als Weg zu einem zweiten Gerät) und in README/ARCHITECTURE als Entscheidung führen, (b) Umbau auf mehrere Sitzungen als eigenes Arbeitspaket mit Kriterien und Sicherheitsprüfung, (c) Zwischenweg: mehrere Fenster erlauben, je Fenster eine Sitzung, mit gemeinsamer Geräteablage und Hinweis auf Parallelzugriff.

**Entscheidung (07.12.2026): Variante (a) umgesetzt.** Die Grenze „genau eine Sitzung je Fenster“ ist als bewusste Design-Entscheidung festgeschrieben (erzwungen über `_session`/`CanEdit`, durch einen App-Diensttest abgesichert) und im README/ARCHITECTURE geführt; ein zweites Gerät wird über ein zweites Fenster bedient. Variante (b) (mehrere Sitzungen je Fenster) bleibt ein mögliches, eigenes Arbeitspaket mit Kriterien und Sicherheitsprüfung.

## 3. Akustische Live-Region-Ansage (Sprachausgabe) — entschieden 07.12.2026

Stand 07.12.2026: Das UIA-Ereignis `LiveRegionChanged` und der Text als Automationsname sind belegt (`tests/Kodimans.LiveRegion.Tests`, acht Prüfungen, dazu zwei Ereignisse in der laufenden Release-Anwendung). Eine akustische Ansage durch eine reale Sprachausgabe (etwa NVDA oder die Windows-Sprachausgabe) ist **nicht** belegt: In dieser Umgebung empfangen PowerShell-UIA-Clients keine Ereignisse, und eine Sprachausgabe lässt sich nicht automatisiert „hören“. Das ist eine Messgrenze der Umgebung, keine Produktlücke.

**Entscheidung nötig:** (a) manuellen Hörtest durch den Nutzer mit aktivem Screenreader als Abnahmeschritt protokollieren, (b) `AutomationEvents.LiveRegionChanged` als technischen Nachweis akzeptieren und die akustische Wirkung dauerhaft als „nicht geprüft“ führen.

**Entscheidung (07.12.2026): Variante (b) umgesetzt.** Der technische Nachweis (`LiveRegionChanged` und Text als Automationsname) gilt als erbracht; die akustische Wirkung durch eine reale Sprachausgabe bleibt dauerhaft als **nicht geprüft** benannt (README, Barrierefreiheit). Ein Hörtest (Variante a) kann jederzeit ergänzend protokolliert werden, ist aber ausschließlich durch einen Menschen möglich und daher keine automatisierbare Testlücke.

**Nachtrag 09.12.2026: Die Anforderung entfällt.** `Kodiman_Himself` hat entschieden, dass dieses Werkzeug **keinen Screenreader** braucht. Damit ist der akustische Hörtest **keine Anforderung** mehr: Er wurde nicht durchgeführt und wird auch nicht nachgeholt; er wird ab jetzt weder als offener Punkt noch als Release-Einschränkung geführt. Das ist eine bewusste Produktentscheidung, **kein** bestandener Test — der Unterschied bleibt wichtig.

Was dadurch **nicht** entfällt: Der technische Nachweis (`LiveRegionChanged`, Text als Automationsname, Live-Region-Felder in der Oberfläche, Tastaturbedienbarkeit, benannte Knöpfe) bleibt gültig und wird nicht zurückgebaut; die zugehörigen Tests bleiben im Lauf. Wer später doch einen Screenreader einsetzt, findet eine technisch belegte, aber akustisch ungeprüfte Grundlage vor — das wäre dann eine neue Entscheidung und keine stille Zusage.

## 4. Auslieferung: Signatur, Installer, Update und Rollback (M8-8, entschieden 07.12.2026, überarbeitet 07.12.2026: Installer ergänzt)

**Entscheidung (überarbeitet 07.12.2026):** Version 0.1.0 wird **ohne Codesignatur und ohne automatisches Update** ausgeliefert. Zusätzlich zum portablen ZIP des Publish-Ordners steht jetzt ein **unsignierter MSI-Installer** bereit (WiX Toolset v4+, self-contained win-x64, per-machine nach `Program Files`, Startmenü-Verknüpfung für den installierenden Benutzer, `MajorUpgrade`). Der Installer wird reproduzierbar aus dem Publish-Ordner gebaut (`scripts/build-installer.ps1`); Signatur- und Update-Entscheidung bleiben unverändert.

Begründung:

- Das Werkzeug ist für einzelne Arbeitsplätze im lokalen Netz gedacht; es gibt keine Store-Verteilung und keinen Nutzerkreis, der stille Updates erwartet.
- Ein automatisches Update ohne Signatur würde fremden Code nachladen und nachträglich ausführen; das ist ein Vertrauens- und Angriffsrisiko, das ohne Signaturinfrastruktur nicht vertretbar ist.
- Eine Codesignatur erfordert ein Zertifikat (Beschaffung, Kosten, Aufbewahrung des privaten Schlüssels, Widerruf). Das steht in keinem Verhältnis zum aktuellen Umfang und würde eine Release-Infrastruktur voraussetzen, die es noch nicht gibt.
- Der Installer bleibt bewusst minimal und wird aus denselben Quellen gebaut (kein separater Installer-Code, nur `installer/Kodimans.Kodi.Tool.wxs`). Er ist unsigniert und hat keinen Update-Kanal; der portable Ordner bleibt als gleichwertige Alternative bestehen.

**Rollback:** Die vorherige Programm-ZIP wird zurückkopiert (oder der alte Programmordner wiederhergestellt). Der Datenordner unter `%LOCALAPPDATA%\Kodimans Kodi Tool` bleibt kompatibel, weil das Geräteformat unverändert ist und `devices.json` keine Geheimnisse enthält. Führt eine neue Version zu einem Problem, kann der Datenordner umbenannt werden; beim nächsten Start entsteht ein leerer, sauberer Zustand (Profile und DPAPI-Zugangsdaten werden dann neu angelegt). Ein Datenverlust betrifft nur die eigene Geräte-/Zugangsdatenablage, nie Kodi-Daten.

**Installer-Prüfung (07.12.2026):** Erzeugt mit `scripts/build-installer.ps1` (self-contained `win-x64`); `wix msi validate` meldet keine ICE-Fehler (Exit 0); eine administrative Extraktion enthielt alle 258 Publish-Dateien inklusive `Kodimans.App.exe`. Deinstallation über *Einstellungen → Apps*; der Datenordner bleibt erhalten.

**Status (07.12.2026): entschieden, kein offener Punkt.** Eine erneute Bewertung erfolgt nur, wenn Mehrplatzbetrieb, Store-Verteilung oder automatische Sicherheitsupdates gefordert werden.

**Später neu zu bewerten, wenn:** ein zentraler Mehrplatz-Betrieb, eine Store-Verteilung oder automatische Sicherheitsupdates gefordert werden. Dann sind Signatur und Update-Kanal mit derselben Sorgfalt zu entscheiden.
## 5. Verschlüsselung der Backup-Archive (M6) — entschieden 09.12.2026: keine Verschlüsselung

Stand: Die Sicherung schreibt ein ZIP der Kodi-Benutzerdaten (`UserDataBackupWriter`), geprüft durch `UserDataBackupVerifier` (SHA-256 je Eintrag, Pfadgrenzen, Zip-Slip-Schutz) und geprüft vor dem Schreiben durch `KodiBackupPreflight`. Eine Verschlüsselung des Archivs war in `M6-Backup-Recovery.md` und `M6-ABNAHME.md` ausdrücklich als „offene Entscheidung für die Release-Planung“ geführt.

**Entscheidung nötig:** (a) keine Verschlüsselung, Grenze im README ausweisen, (b) passphrasebasiertes verschlüsseltes Archiv (Schlüsselableitung, Passphrasen-Eingabe, Fehlbedienung, vergessene Passphrase = unbrauchbares Backup), (c) Verschlüsselung nur optional über Windows-Bordmittel (DPAPI an den Windows-Benutzer gebunden — auf anderen Rechnern nicht lesbar, also für Umzüge untauglich).

**Entscheidung (09.12.2026): Variante (a) — keine Verschlüsselung.** `Kodiman_Himself` hat entschieden, dass die Backup-Archive **nicht** verschlüsselt werden. Begründung:

- Das Werkzeug sichert in einen Ordner, den der Benutzer selbst wählt (lokal oder selbst eingebundenes Netzlaufwerk). Wer dort lesen kann, hat in aller Regel auch Zugriff auf den Kodi-Datenordner selbst — die Verschlüsselung der Kopie schützt in diesem Bedrohungsmodell fast nichts.
- Eine Passphrase erzeugt ein neues Verlustrisiko: vergessene Passphrase heißt unbrauchbares Backup — genau in der Situation, in der die Sicherung gebraucht wird.
- Eine DPAPI-Bindung an den Windows-Benutzer würde Sicherungen auf einen anderen Rechner unlesbar machen und den Wiederherstellungsweg verschlechtern.

Zugangsdaten sind davon **nicht** betroffen: Benutzername und Passwort der Geräteprofile liegen weiterhin DPAPI-verschlüsselt in `devices.json` (`DpapiCredentialStore`), unabhängig von der Frage, ob eine Sicherung sie enthält.

**Bewusst benannte Grenze (steht im README):** Die erzeugten Backup-ZIPs sind **unverschlüsselt**; jeder mit Lese- oder Kopierzugriff auf den Zielordner kann Kodi-Benutzerdaten im Klartext lesen. Wer Sicherungen auf fremden Datenträgern, in Cloud-Ordnern oder auf Wechselmedien ablegt, muss selbst für Verschlüsselung oder Zugriffsschutz des Zielorts sorgen.

**Später neu zu bewerten, wenn:** Cloud- oder Netzwerkziele als eigenes Feature dazukommen, Sicherungen automatisch an einen Ort außerhalb des Rechners geschrieben werden oder ein Mehrbenutzerbetrieb mit getrennten Rechten eingeführt wird.

