# Offene Entscheidungen zu M4–M8

Zwei Punkte aus dem A15-Abschluss sind keine Testlücken, sondern Entscheidungen beziehungsweise Umgebungsgrenzen. Sie stehen hier, damit sie nicht als „offen“ verschwinden:

## 1. Plattform-Live-Nachweis (Linux/macOS)

Stand der Umgebung, geprüft am 07.12.2026: kein WSL (`wsl -l -v` meldet keine installierte Distribution), kein Docker (`docker` nicht vorhanden), kein Linux-Host. Auf dieser Maschine ist ein Live-Lauf gegen Kodi unter Linux **nicht durchführbar**; eine WSL-Installation erfordert Administratorrechte, einen Neustart und einen mehrstelligen GB-Download und wäre zudem eine VM, kein Desktop — also ein anderer Nachweis als „läuft auf Linux“.

Prüfplan für einen Linux-Host (Ubuntu 24.04, reproduzierbar):

1. Portable Kodi 21.3 von `https://mirrors.kodi.tv/releases/linux/` entpacken, `xbmc-x86_64`-Paket, Start mit `kodi -p --standalone` unter `xvfb-run -a`.
2. `portable_data/userdata/guisettings.xml` bytegenau sichern (SHA-256) wie in den Windows-Harnesses.
3. `dotnet run --project tests/Kodimans.App.Tests -c Debug -- --live-reconnect --kodi-dir <pfad>`; der Harness prüft die Ports 8080/9090 und den fremden Prozess bereits plattformneutral, erwartet aber heute `kodi.exe` und Windows-Pfadgrenzen.
4. Erst nach einem erfolgreichen Lauf darf „Linux unterstützt“ irgendwo behauptet werden; bis dahin bleibt die Aussage auf Windows 11 x64 beschränkt.

Was die Anwendung selbst angeht: `KodiWebSocketEndpoint`, die Parser, die Sitzung und das Journal sind plattformneutral (keine Windows-APIs außer `DpapiCredentialStore` in `Kodimans.Infrastructure`, das ausschließlich `net10.0-windows` zielt). Der Live-Harness ist die einzige Stelle mit Windows-Annahmen (`kodi.exe`, Pfadprüfung innerhalb `test-environment`, Prozessnamen).

**Entscheidung nötig:** (a) Harness plattformfähig machen und Linux-Lauf auf einem echten Linux-Host nachholen, (b) Aussage dauerhaft auf Windows begrenzen und im README so ausweisen, (c) WSL-Installation autorisieren und dort einen eingeschränkten Nachweis führen (bleibt VM-Nachweis, kein Desktop-Nachweis).

## 2. Mehrere gleichzeitige Sitzungen je Fenster

Stand: `NetworkViewModel` führt genau eine Sitzung (`SessionContext`, Sperre über `CanEdit`), abgesichert durch einen Test. Das ist eine Design-Grenze, kein Fehler.

Umsetzung mehrerer Sitzungen bedeutet: Sitzungsliste statt Einzelfeld, Auswahl und Trennung je Sitzung, Wiederaufbau je Sitzung mit eigener Generation, zugeordnete Journalfolge, neue Sperrlogik (welche Aktion gilt welcher Sitzung), Umbau von Oberfläche und Tests. Sicherheitsfolgen: mehrere gleichzeitige Verbindungen zu möglicherweise verschiedenen Geräten, mehrere Endpunkte im Journal-Kontext (der Code bleibt gleich, aber die Zuordnung fehlt), zusätzliche Zustände im Fehlerpfad.

**Entscheidung nötig:** (a) Grenze festschreiben (eine Sitzung je Fenster, zweites Fenster als Weg zu einem zweiten Gerät) und in README/ARCHITECTURE als Entscheidung führen, (b) Umbau auf mehrere Sitzungen als eigenes Arbeitspaket mit Kriterien und Sicherheitsprüfung, (c) Zwischenweg: mehrere Fenster erlauben, je Fenster eine Sitzung, mit gemeinsamer Geräteablage und Hinweis auf Parallelzugriff.
