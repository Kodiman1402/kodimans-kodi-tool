# Offene Entscheidungen zu M4–M8

Zwei Punkte aus dem A15-Abschluss sind keine Testlücken, sondern Entscheidungen beziehungsweise Umgebungsgrenzen. Sie stehen hier, damit sie nicht als „offen“ verschwinden:

## 1. Plattform-Live-Nachweis (Linux/macOS)

Stand der Umgebung, geprüft am 07.12.2026: kein WSL (`wsl -l -v` meldet keine installierte Distribution), kein Docker (`docker` nicht vorhanden), kein Linux-Host. Auf dieser Maschine ist ein Live-Lauf gegen Kodi unter Linux **nicht durchführbar**; eine WSL-Installation erfordert Administratorrechte, einen Neustart und einen mehrstelligen GB-Download und wäre zudem eine VM, kein Desktop — also ein anderer Nachweis als „läuft auf Linux“.

Prüfplan für einen Linux-Host (Ubuntu 24.04, reproduzierbar):

1. Portable Kodi 21.3 von `https://mirrors.kodi.tv/releases/linux/` entpacken, `xbmc-x86_64`-Paket, Start mit `kodi -p --standalone` unter `xvfb-run -a`.
2. `portable_data/userdata/guisettings.xml` bytegenau sichern (SHA-256) wie in den Windows-Harnesses.
3. `dotnet run --project tests/Kodimans.App.Tests -c Debug -- --live-reconnect --kodi-dir <pfad>`; der Harness prüft die Ports 8080/9090 und den fremden Prozess bereits plattformneutral, erwartet aber heute `kodi.exe` und Windows-Pfadgrenzen.
4. Erst nach einem erfolgreichen Lauf darf „Linux unterstützt“ irgendwo behauptet werden; bis dahin bleibt die Aussage auf Windows 11 x64 beschränkt.

Was die Anwendung selbst angeht: `KodiWebSocketEndpoint`, die Parser, die Sitzung und das Journal sind plattformneutral (keine Windows-APIs außer `DpapiCredentialStore` in `Kodimans.Infrastructure`, das ausschließlich `net10.0-windows` zielt). Der Live-Harness ist die einzige Stelle mit Windows-Annahmen (`kodi.exe`, Pfadprüfung innerhalb `test-environment`, Prozessnamen). Statische Gegenprüfung am 07.12.2026 über `src/Kodimans.Core` (alle `.cs`, ohne `obj`/`bin`) auf `Microsoft.Win32`, `Registry`, `DllImport`, `Environment.SpecialFolder`, `\Windows` und Pfadtrenner: ein einziger Treffer, `Path.DirectorySeparatorChar` in `Backup/AddonManifestBackupWriter.cs` — plattformneutral (liefert unter Linux `/`). Diagnose-Leser und Add-on-Regeln enthalten keine Windows-spezifische API.

**Entscheidung nötig:** (a) Harness plattformfähig machen und Linux-Lauf auf einem echten Linux-Host nachholen, (b) Aussage dauerhaft auf Windows begrenzen und im README so ausweisen, (c) WSL-Installation autorisieren und dort einen eingeschränkten Nachweis führen (bleibt VM-Nachweis, kein Desktop-Nachweis).

## 2. Mehrere gleichzeitige Sitzungen je Fenster

Stand: `NetworkViewModel` führt genau eine Sitzung (`SessionContext`, Sperre über `CanEdit`), abgesichert durch einen Test. Das ist eine Design-Grenze, kein Fehler.

Umsetzung mehrerer Sitzungen bedeutet: Sitzungsliste statt Einzelfeld, Auswahl und Trennung je Sitzung, Wiederaufbau je Sitzung mit eigener Generation, zugeordnete Journalfolge, neue Sperrlogik (welche Aktion gilt welcher Sitzung), Umbau von Oberfläche und Tests. Sicherheitsfolgen: mehrere gleichzeitige Verbindungen zu möglicherweise verschiedenen Geräten, mehrere Endpunkte im Journal-Kontext (der Code bleibt gleich, aber die Zuordnung fehlt), zusätzliche Zustände im Fehlerpfad.

**Entscheidung nötig:** (a) Grenze festschreiben (eine Sitzung je Fenster, zweites Fenster als Weg zu einem zweiten Gerät) und in README/ARCHITECTURE als Entscheidung führen, (b) Umbau auf mehrere Sitzungen als eigenes Arbeitspaket mit Kriterien und Sicherheitsprüfung, (c) Zwischenweg: mehrere Fenster erlauben, je Fenster eine Sitzung, mit gemeinsamer Geräteablage und Hinweis auf Parallelzugriff.

## 3. Akustische Live-Region-Ansage (Sprachausgabe)

Stand 07.12.2026: Das UIA-Ereignis `LiveRegionChanged` und der Text als Automationsname sind belegt (`tests/Kodimans.LiveRegion.Tests`, acht Prüfungen, dazu zwei Ereignisse in der laufenden Release-Anwendung). Eine akustische Ansage durch eine reale Sprachausgabe (etwa NVDA oder die Windows-Sprachausgabe) ist **nicht** belegt: In dieser Umgebung empfangen PowerShell-UIA-Clients keine Ereignisse, und eine Sprachausgabe lässt sich nicht automatisiert „hören“. Das ist eine Messgrenze der Umgebung, keine Produktlücke.

**Entscheidung nötig:** (a) manuellen Hörtest durch den Nutzer mit aktivem Screenreader als Abnahmeschritt protokollieren, (b) `AutomationEvents.LiveRegionChanged` als technischen Nachweis akzeptieren und die akustische Wirkung dauerhaft als „nicht geprüft“ führen.

## 4. Auslieferung: Signatur, Installer, Update und Rollback (M8-8, entschieden 07.12.2026, überarbeitet 07.12.2026: Installer ergänzt)

**Entscheidung (überarbeitet 07.12.2026):** Version 0.1.0 wird **ohne Codesignatur und ohne automatisches Update** ausgeliefert. Zusätzlich zum portablen ZIP des Publish-Ordners steht jetzt ein **unsignierter MSI-Installer** bereit (WiX Toolset v4+, self-contained win-x64, per-machine nach `Program Files`, Startmenü-Verknüpfung für den installierenden Benutzer, `MajorUpgrade`). Der Installer wird reproduzierbar aus dem Publish-Ordner gebaut (`scripts/build-installer.ps1`); Signatur- und Update-Entscheidung bleiben unverändert.

Begründung:

- Das Werkzeug ist für einzelne Arbeitsplätze im lokalen Netz gedacht; es gibt keine Store-Verteilung und keinen Nutzerkreis, der stille Updates erwartet.
- Ein automatisches Update ohne Signatur würde fremden Code nachladen und nachträglich ausführen; das ist ein Vertrauens- und Angriffsrisiko, das ohne Signaturinfrastruktur nicht vertretbar ist.
- Eine Codesignatur erfordert ein Zertifikat (Beschaffung, Kosten, Aufbewahrung des privaten Schlüssels, Widerruf). Das steht in keinem Verhältnis zum aktuellen Umfang und würde eine Release-Infrastruktur voraussetzen, die es noch nicht gibt.
- Der Installer bleibt bewusst minimal und wird aus denselben Quellen gebaut (kein separater Installer-Code, nur `installer/Kodimans.Kodi.Tool.wxs`). Er ist unsigniert und hat keinen Update-Kanal; der portable Ordner bleibt als gleichwertige Alternative bestehen.

**Rollback:** Die vorherige Programm-ZIP wird zurückkopiert (oder der alte Programmordner wiederhergestellt). Der Datenordner unter `%LOCALAPPDATA%\Kodimans Kodi Tool` bleibt kompatibel, weil das Geräteformat unverändert ist und `devices.json` keine Geheimnisse enthält. Führt eine neue Version zu einem Problem, kann der Datenordner umbenannt werden; beim nächsten Start entsteht ein leerer, sauberer Zustand (Profile und DPAPI-Zugangsdaten werden dann neu angelegt). Ein Datenverlust betrifft nur die eigene Geräte-/Zugangsdatenablage, nie Kodi-Daten.

**Installer-Prüfung (07.12.2026):** Erzeugt mit `scripts/build-installer.ps1` (self-contained `win-x64`); `wix msi validate` meldet keine ICE-Fehler (Exit 0); eine administrative Extraktion enthielt alle 258 Publish-Dateien inklusive `Kodimans.App.exe`. Deinstallation über *Einstellungen → Apps*; der Datenordner bleibt erhalten.

**Später neu zu bewerten, wenn:** ein zentraler Mehrplatz-Betrieb, eine Store-Verteilung oder automatische Sicherheitsupdates gefordert werden. Dann sind Signatur und Update-Kanal mit derselben Sorgfalt zu entscheiden.
