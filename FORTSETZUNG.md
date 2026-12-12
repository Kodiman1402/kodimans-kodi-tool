# Fortsetzung

## Pause 12.12.2026: Arbeitsstand gesichert (Projektwechsel)

- **Auslöser:** `Kodiman_Himself` möchte zwischendurch an einem anderen Projekt arbeiten; alles
  soll abgespeichert sein.
- **Prüfbefund:** Arbeitsbaum **sauber** (`git status --porcelain` leer), `alpha` steht auf
  `a527a98` und ist mit `origin/alpha` gleichauf (**0** Commits voraus, **0** zurück). Kein
  Stash, kein lokaler Branch mit ungepushten Commits (`master` war lediglich hinterher).
- **Nachgezogen:** Die Tags **v0.4.3** (`7cd1843`) und **v0.4.4** (`8ba7d27`) existierten nur auf
  GitHub; `git fetch --tags` hat sie lokal angelegt. `master` steht jetzt auf `origin/master`
  (`d73913f`, Merge von `alpha`); der Inhalt ist in `alpha` bereits enthalten, nichts fehlt.
- **Bewusst nicht versioniert:** `artifacts/` (MSI und portables ZIP 0.4.4, Prüfsummen,
  Bildschirmfotos, Messprotokolle), `builds/`, `bin/`/`obj/` und Arbeitsdateien wie `_state.txt`.
  Die 0.4.4-Pakete sind als Release-Assets auf GitHub gesichert
  (<https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.4>), nicht im Repo.
- **Wiedereinstieg:** Beim Abschnitt „Nächste Schritte“ des fünfunddreißigsten Teils ansetzen:
  0.4.4-MSI als Administrator installieren, Gecko-Logo und **ALPHA · 0.4.4** im installierten
  Fenster sichten, 150 %-Skalierung prüfen, sauberer Deinstallations-/Neuinstallationsgang.
- **Nichts behauptet:** In dieser Sitzung wurden **weder Build noch Tests** erneut ausgeführt; es
  waren keine Änderungen zu sichern. Der letzte belegte Messstand bleibt der des
  fünfunddreißigsten Teils (Release-Build 0 Warnungen/0 Fehler, 379 `PASS`/0 `FAIL`/1 `SKIP`).

## Stand 11.12.2026 (fünfunddreißigster Teil): Gecko-Logo im Fensterinhalt – 0.4.4 paketiert

- **Auslöser:** `Kodiman_Himself` fragte, wo das Markenzeichen zu sehen sei. Es lag nur in
  Titelleiste, Taskleiste, EXE/MSI, Deinstallationsliste und Verknüpfungen; die Seitenleiste
  zeigte ausschließlich **KODIMANS** / **Kodi Tool**. Wunsch: „Im Fensterinhalt auch einbauen“.
- **Änderung:** Über **KODIMANS** steht jetzt das Gecko-Logo, 64 × 64 px, transparent, auf jeder
  Seite. Neu `assets/Icons/Kodimans.Kodi.Tool-256.png` (256 × 256 px, **89 695 Byte**), erzeugt
  mit `scripts/make-icon.ps1` (Standardziel); das ICO blieb bytegleich
  (`0F4F246E…52D87`). `Kodimans.App.csproj` bindet die PNG als WPF-`Resource` mit Link
  `Assets/Kodimans.Kodi.Tool-256.png` ein. Das Bild sitzt in einem `Label` mit
  `AutomationId="AppBrandMark"` und Automationsnamen „Kodimans Kodi Tool – Markenzeichen“; das
  Label stellt die Auffindbarkeit über UI Automation sicher.
- **Version 0.4.4:** `Directory.Build.props` = 0.4.4 / 0.4.4.0; die MSI entfernt 0.4.3 per
  `MajorUpgrade`.
- **Tests:** Release-Build **0 Warnungen/0 Fehler**; `scripts/test.ps1` **Exit 0**,
  **379 `PASS`/0 `FAIL`/1 `SKIP`**; neuer FlaUI-Test `Startseite_Zeigt_Das_Markenzeichen`
  (Element vorhanden, nicht außerhalb des Bildschirms, ≥ 48 px breit), UITests **3/3**.
- **Sichtprüfung:** Release- und Publish-Build zeigen das Logo über **KODIMANS** und
  **ALPHA · 0.4.4**; UI Automation liest `Text 'Kodimans Kodi Tool - Markenzeichen'
  [AppBrandMark]`. Bilder `artifacts/dashboard-brand-0.4.4.png` und
  `artifacts/installer/publish-dashboard-0.4.4.png` (nicht versioniert).
- **Pakete:** MSI `Kodimans.Kodi.Tool-0.4.4-x64.msi` **52 088 832 Byte** (SHA-256
  `5CDE250913CFA32D2B905564FD475AA1EC1E7E9A2D11CCA65BAFF7E7E6A646B2`), portables ZIP
  **62 856 190 Byte** (SHA-256
  `B4D6BF6F5F54F4F51A0AAD0429EA411C8316EEA002A15A796FCFD8243F25B003`), `wix msi validate`
  Exit 0 (bekannte ICE61-Warnung dokumentiert); Publish-EXE **0.4.4.0**, **359 936 Byte**,
  SHA-256 `4F25211766BD2366BDB44081D8E715D93C81464C10EF7D7AC5FB422243D37288`.
- **Grenzen:** Die 0.4.4-MSI ist **noch nicht installiert** (keine Adminrechte; installiert
  bleibt 0.4.3). 150 % Skalierung weiterhin nicht gesichtet; keine Codesignatur.
- **Nächste Schritte:** GitHub Release **v0.4.4** (Pre-release) mit MSI, ZIP und
  `SHA256SUMS.txt` ist veröffentlicht:
  <https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.4>. Die 0.4.4-MSI als
  Administrator installieren, Logo und **ALPHA · 0.4.4** im installierten Fenster sichten,
  Deinstallationsliste prüfen; danach 150 %-Skalierung und ein sauberer
  Deinstallations-/Neuinstallationsgang.


## Stand 11.12.2026 (vierunddreißigster Teil): 0.4.3 installiert – Startseiten-Links belegt

- **Installation durch `Kodiman_Himself`:** 0.4.3-MSI als Administrator installiert; die
  Deinstallationsliste führt nur noch **Kodimans Kodi Tool 0.4.3** (0.4.2 entfernt).
  `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe` = Dateiversion **0.4.3.0**, **359 936
  Byte**, SHA-256 `5B3FC098…985B5` – bytegleich mit dem Publish-Build.
- **Sichtprüfung:** installiertes Programm gestartet, per UI Automation gelesen: **ALPHA · 0.4.3**,
  Karte „Unterstützen und Links“, vier Knöpfe (`DashboardSupportButton`, `DashboardWebsiteButton`,
  `DashboardGitHubButton`, `DashboardTelegramButton`), Live-Feld `DashboardLinkStatus`;
  Bildschirmfoto `artifacts/installed-dashboard-0.4.3.png` (nicht versioniert).
- **Linkklicks real belegt:** Alle vier Knöpfe im installierten Programm ausgelöst. Status jeweils
  „Im Standardbrowser geöffnet: <Host>.“ für `website.kodiman.uk`, `kodiman1402.github.io`,
  `ko-fi.com`, `t.me`; Chrome öffnete je einen neuen Tab (u. a. „KODIMAN - Home“, „Kodiman_Himself
  – Official Portfolio“, „Telegram: Contact @Kodiman“). Prüftabs über die Tab-Schließen-Schaltfläche
  geschlossen, Tab-Anzahl jeweils zurück auf 6. Protokoll `artifacts/link-click-results.txt`.
- **Hilfsmittel:** `artifacts/check-installed-ui.ps1` um `-ClickLink <AutomationId>` erweitert
  (Knopf auslösen, drei Sekunden warten, Baum erneut ausgeben); neues Prüfskript
  `artifacts/verify-link-clicks.ps1` (Tabs vorher/nachher, Status, Tab schließen). Beide liegen im
  ignorierten `artifacts/`-Ordner.
- **Grenzen:** 150 % Skalierung nicht gesichtet (Prüfsystem 100 %, DPI 96); Deinstallation und
  Neuinstallation nicht erneut ausgeführt (keine Adminrechte); Ko-fi-Tab blieb „Unbenannt“ –
  Öffnen belegt, Seitenaufbau nicht bewertet.
- **Nächste Schritte:** GitHub Release **v0.4.3** (Pre-release) mit MSI, ZIP und `SHA256SUMS.txt`
  ist veröffentlicht: <https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.3>.
  Offen bleiben nur der 150 %-Skalierungsblick und ein erneuter Deinstallations-/Neuinstallationsgang.

## Stand 11.12.2026 (dreiunddreißigster Teil): Support-Links auf der Startseite – 0.4.3 paketiert

- **Auslöser:** Nach der Installation von 0.4.2 meldete `Kodiman_Himself`, die neuen Sachen nicht zu
  sehen; das Bildschirmfoto zeigte die Startseite mit korrektem Gecko-Symbol, **KODIMANS** und
  **ALPHA · 0.4.2**. Die vier Links lagen nur auf „Über das Programm“, also nicht dort, wo die App
  startet.
- **Änderung:** Die Startseite hat jetzt über der Übersicht die Karte **„Unterstützen und Links“**
  mit denselben vier Knöpfen (Ko-fi, Webseite, GitHub, Telegram) und denselben Befehlen wie die
  Über-Seite. Es wird weiterhin nur nach ausdrücklichem Klick genau eine feste **https**-Adresse über
  `ProductLinks.TryOpen` geöffnet; beim Laden passiert nichts. Die Knöpfe haben eigene
  Automationsnamen („Startseite: …“) und `AutomationId`s (`DashboardSupportButton` usw.); der
  Linkstatus ist dort ein zweites Live-Feld (`DashboardLinkStatus`). Die Über-Seite bleibt unverändert.
- **Version 0.4.3:** 0.4.2 ist installiert; eine nachträglich geänderte gleiche Version wäre kein
  sauberes Upgrade. `Directory.Build.props` = 0.4.3 / 0.4.3.0, MSI mit `MajorUpgrade` entfernt 0.4.2.
- **Tests:** Live-Region-Prüfung **22 → 23** Statusfelder, ausdrücklich **zwei** `LinkStatus`-
  Einbindungen und `AutomationId="DashboardLinkStatus"`; neuer FlaUI-Test
  `Startseite_Zeigt_Die_Vier_Linkknoepfe` (vier Knöpfe + Statusfeld im laufenden Fenster), UITests
  **2/2** bestanden. `scripts/test.ps1`: **Exit 0**, **379 `PASS`/0 `FAIL`/1 `SKIP`** (unverändert;
  UITests laufen nicht in diesem Skript). Release-Build 0 Warnungen/0 Fehler.
- **Nachweise:** Sichtprüfung des Publish-Builds über UI Automation und Bildschirmfoto
  `artifacts/dashboard-links.png` (Karte mit vier Knöpfen, **ALPHA · 0.4.3**); MSI
  `Kodimans.Kodi.Tool-0.4.3-x64.msi` **52 068 352 Byte** (SHA-256 `888682F3…`), portables ZIP
  **62 765 413 Byte** (SHA-256 `0CC260E1…`), `wix msi validate` Exit 0 (ICE61-Warnung bei gleicher
  Version dokumentiert); Publish-EXE **0.4.3.0** mit 32 × 32-Symbol.
- **Grenzen:** Die 0.4.3-MSI ist **noch nicht installiert** (diese Sitzung hat keine Adminrechte);
  kein Link wurde angeklickt, 150 % Skalierung nicht gesichtet, Avalonia-/macOS-Fassung ohne Symbol.
- **Nächste Schritte:** 0.4.3-MSI als Administrator installieren (Upgrade von 0.4.2), Startseite
  sichten, Links einzeln anklicken, Skalierung prüfen; danach Release-Notiz und Pakete veröffentlichen
  (GitHub Release erst nach Sichtprüfung).

## Stand 11.12.2026 (zweiunddreißigster Teil): Gecko-Logo, Name und Support-Links – 0.4.2 paketiert

- **Wunsch von `Kodiman_Himself`:** Das gelieferte Gecko-Logo soll das **echte** Anwendungssymbol
  sein (Fenster, Taskleiste, EXE, Installer), die Anwendung soll überall **Kodimans Kodi Tool**
  heißen, und die Seite „Über“ soll **Ko-fi, Webseite, GitHub und Telegram** verlinken.
- **Symbol:** Quelle ist die gelieferte Datei `assets/Icons/Kodiman.Kodi.Tool.png` (1254 × 1254 px,
  versioniert). `scripts/make-icon.ps1` ist neu geschrieben: Es entfernt **nur das vom Rand
  zusammenhängende** Fast-Weiß (Kanäle ≥ 235, Abweichung ≤ 12, 4er-Nachbarschaft, Start an allen
  Rändern) und macht es transparent; eingeschlossene helle Flächen (etwa im Buchstaben „K“ oder in
  den Brillengläsern) bleiben erhalten. Danach quadratischer Zuschnitt auf den sichtbaren Rand mit
  2 % Luft. Ausgabe: zehn Größen (16–256 px), 16–96 px als 32-Bit-DIB mit AND-Maske, 128 und 256 px
  als eingebettetes PNG; Kopf, Verzeichnis und Datenlängen prüft das Skript selbst. Ergebnis:
  `assets/Icons/Kodimans.Kodi.Tool.ico`, **196 823 Byte**. Der alte Zeichner bleibt als
  `scripts/make-icon-placeholder.ps1` erhalten, wird aber nicht mehr verwendet.
- **Einbau:** `<ApplicationIcon>` in `Kodimans.App.csproj` (EXE), dieselbe Datei als
  `<Resource Include=… Link="Assets/Kodimans.Kodi.Tool.ico" />` und `Icon=` am Fenster; die MSI
  nutzt weiterhin denselben Pfad über `$(var.IconPath)` für `Icon`/`ARPPRODUCTICON` und beide
  Verknüpfungen.
- **Name:** Seitenleiste zeigt jetzt **KODIMANS**; der Warndialog beim Start nennt
  `AppPaths.ProductName` statt „Kodimans All-In-One“. Produktname, Fenstertitel und MSI-Anzeigename
  waren bereits „Kodimans Kodi Tool“. Keine „Kodiman“-Reststelle in der Oberfläche gefunden.
- **Links:** Neu `src/Kodimans.App/ProductLinks.cs` mit vier festen **https**-Adressen und `TryOpen`.
  `TryOpen` akzeptiert nur absolute https-Adressen und startet den Standardbrowser; Fehler werden
  abgefangen und nennen **nur den Host**, nie die volle Adresse oder Systemtexte. Im
  `ShellViewModel` vier Befehle, vier Anzeigeadressen und ein Statusfeld; auf der Über-Seite vier
  Knöpfe mit Tooltip und Automationsnamen sowie ein Live-Feld (`AutomationId="AboutLinkStatus"`).
  **Nichts wird beim Laden geöffnet**, nichts gespeichert und nichts übertragen außer der Adresse an
  den Browser nach ausdrücklichem Klick. Der Detailtext nennt keine rohen URLs mehr.
- **Version 0.4.2:** 0.4.1 ist veröffentlicht (mit Platzhalter-Symbol); deshalb neue Version statt
  stillem Austausch derselben Pakete. `Directory.Build.props` = 0.4.2 / 0.4.2.0.
- **Tests:** Neuer App-Test `Über-Seite: vier feste Links, nur auf Klick` (exakte Adressen, https und
  Host, alle vier Befehle ausführbar, `IsAbout`/`DetailText`-Meldungen, Status bleibt leer, also
  kein Browserstart im Test); Live-Region-Prüfung von **21 auf 22** Statusfelder erweitert und
  `LinkStatus` ausdrücklich verlangt. `scripts/test.ps1`: Exit 0, **379 `PASS`/0 `FAIL`/1 `SKIP`**
  (vorher 378).
- **Nachweise:** Release-Build 0 Warnungen/0 Fehler; Installer neu gebaut:
  `Kodimans.Kodi.Tool-0.4.2-x64.msi` **52 076 544 Byte**, portables ZIP **62 764 774 Byte**,
  `wix msi validate` Exit 0 (ICE43/ICE57 wie bisher dokumentiert unterdrückt); Publish-EXE meldet
  Produktversion `0.4.2+…` und trägt ein 32 × 32-Symbol (`Icon.ExtractAssociatedIcon`); in der MSI
  ist der Symbol-Stream `Icon.AppIcon` vorhanden; Start des gebauten Programms zeigt Titel
  „Kodimans Kodi Tool – Alpha“, und das Fenster blieb offen (manuell beendet).
- **Grenzen:** Der Test **klickt die Links nicht an** (kein Browserstart, keine Netzverbindung);
  geprüft sind Adresse, Befehlsausführbarkeit und der sichere `TryOpen`-Pfad. Die 0.4.2-MSI wurde
  am 11.12.2026 installiert (Status 0); Symbolquellen in Startmenü/Desktop stimmen bytegleich mit dem
  ICO überein, die 16-px-Darstellung auf echtem Bildschirm steht noch aus. Die Avalonia-/macOS-Fassung
  hat weiterhin kein eigenes Symbol (kein `.icns`).
- **Nächste Schritte:** Die 0.4.2-MSI ist installiert (Status 0, `install-0.4.2.log`); Symbolquellen
  von Startmenü/Desktop stimmen bytegleich mit dem ICO überein, und die installierte Oberfläche zeigt
  KODIMANS, ALPHA · 0.4.2 und die vier Knöpfe auf „Über das Programm“. Offen bleiben: Links im
  installierten Paket anklicken (Ko-fi, Webseite, GitHub, Telegram) und Sichtprüfung bei 150 %
  Skalierung. Der Commit `32e0482` ist auf `origin/alpha` gepusht; die Seite `website.kodiman.uk` und
  das Portfolio `kodiman1402.github.io` wurden am 11.12.2026 abgerufen, `t.me/Kodiman` antwortet als
  „👽Kodiman👽 Himself“, Ko-fi blockt automatisierte Abrufe (403), ist aber auf der eigenen Webseite
  als `@KodimanHimself` verlinkt.


## Stand 10.12.2026 (einunddreißigster Teil): Kodi-Sitzung, Ablage-Ansicht und .app-Bündel

- **Ausgangslage:** Phase 4 war belegt, aber die Avalonia-Fassung konnte weder eine Kodi-Verbindung
  aufbauen noch etwas in der Ablage speichern; ein `.app`-Bündel gab es nicht.
- **Phase 5 – Kodi-Sitzung und Live-Steuerung:** Neue Seite `src/Kodimans.App.Cross/KodiSessionViewModel.cs`.
  Die Oberfläche kennt nur `IKodiSessionGateway` (produktiv `KodiSessionGateway`), das unverändert
  `KodiJsonRpcProbe` für die Verbindung, `KodiPlaybackStatusClient` für den Status und
  `KodiLiveControlHttpTransport` als Transport nutzt. Ablauf: Adresse prüfen über
  `KodiHttpEndpoint.TryCreate` (nur http/https, ohne eingebettete Zugangsdaten, Pfadzusatz, Abfrage
  oder Sprungmarke) → **ein** `JSONRPC.Ping` → Sitzung nur bei `Pong`. Danach gehen alle Aktionen über
  **eine** `KodiLiveControl`-Instanz mit `isSessionActive: () => IsConnected`; damit greifen die
  vorhandenen Sperren (eine Aktion zur Zeit, `SessionInactive`, `Busy`, feste Anzeigetexte). Zwölf
  Knöpfe: acht `Input.*`, `Player.PlayPause`/`Stop`, `Application.SetVolume` als Schritt auf und ab.
  Der Status wird getrennt und rein lesend gelesen und als **feste Zahlenangabe** angezeigt
  („1 Player aktiv: Video 42 % 0:01:20/0:45:00") – keine Titel, Pfade oder Servertexte.
  Adresse und Zugangsdaten stehen nur im Arbeitsspeicher; „Trennen“ verwirft die Sitzung und leert das
  Passwortfeld. Gespeichert wird nichts.
- **Phase 4c – Ablage-Ansicht:** Neue Seite `CredentialStoreViewModel` („Ablage auf diesem Rechner“)
  über `CrossCredentialStoreFactory`. Sie zeigt nur Schlüsselnamen, nie Werte, speichert erst auf Klick,
  prüft Schlüssel mit `CredentialKey.IsValid`, leert das Eingabefeld nach dem Speichern und erlaubt
  Löschen genau eines ausgewählten Eintrags. Ohne geschützte Ablage bleibt die Seite **gesperrt** und
  nennt den Grund; Klartext öffnet sie nur nach ausdrücklicher Checkbox mit sichtbarer Warnung. Auf
  macOS ist der Schlüsselbund voreingestellt.
- **Phase 6 – `.app`-Bündel:** `scripts/macos/make-app-bundle.ps1` (PowerShell 7, läuft auch auf macOS)
  publiziert `Kodimans.App.Cross` und legt `Kodimans Kodi Tool.app` mit `Contents/Info.plist`,
  `Contents/MacOS/launcher`, `Contents/MacOS/app` und `Contents/Resources` an. `CFBundleExecutable`
  ist ein Shell-Launcher, der seinen Ort selbst berechnet (Finder startet nicht im Bündelordner) und
  zuerst ein eigenständiges Programm, sonst `dotnet …/Kodimans.App.Cross.dll` startet; die Datei wird
  bewusst mit **LF** geschrieben, weil ein Shebang mit CR auf macOS als „bad interpreter“ endet.
  Optionen: `-Runtime osx-arm64` (self-contained), `-AdHocSign` (`codesign --sign -`), `-SkipPublish`.
  Das Skript prüft sein Ergebnis selbst (Plist, Launcher, Programmdatei) und bricht sonst ab.
- **Nachweise:** `Kodimans.Cross.Tests` **20 → 32** Prüfungen (acht für die Sitzung: gesperrte Aktionen
  ohne Sitzung, ungültige und nicht erreichbare Adresse, Ping setzt die Sitzung und normalisiert die
  Adresse, genau eine gesendete Aktion samt festem Satz, gegenläufige Volume-Schritte, Status ohne
  Titel, Trennen sperrt und leert das Passwort; vier für die Ablage: gesperrt ohne geschützte Ablage,
  Klartext erst nach Erlaubnis samt Datei und ohne Geheimnis im Text, ungültiger Schlüssel ohne Datei,
  Löschen genau eines Eintrags). `scripts/test.ps1` Exit 0 mit **378 `PASS`/0 `FAIL`/1 `SKIP`**
  (vorher 366); Release-Build der Lösung **0 Warnungen/0 Fehler**; `dotnet format whitespace
  --verify-no-changes` Exit 0. Das Bündel-Skript wurde unter Windows vollständig ausgeführt: Bündel
  angelegt, `Info.plist` mit `launcher` als Programm, Launcher **ohne ein einziges CR**.
  Rauchprobe der Avalonia-Fassung: Prozess startet, Fenster bleibt über 8 Sekunden offen, keine
  Fehlerausgabe. Die Windows-Fassung `Kodimans.App` und `Kodimans.Infrastructure` sind unverändert.
- **Grenzen (nicht behauptet):** Kein Lauf auf einem Mac. Der Schlüsselbund ist weiterhin nur gegen
  einen Stub belegt, `security` wurde **nie ausgeführt**; die Ablage-Prüfungen liefen gegen die
  Klartextablage in einem temporären Ordner. Die Kodi-Sitzung wurde **nicht** gegen ein echtes Gerät
  geprüft – alle Prüfungen nutzen Stubs, es lief kein Kodi-Server in der Nachweisumgebung; die
  Ping-Sperre des Core (keine Wiederholung, keine Suche) ist damit belegt, die Netzantwort nicht.
  Das Bündel wurde zweimal gebaut: framework-dependent und eigenständig für `osx-arm64` (224
  Dateien, apphost mit Mach-O-Kopf `cffaedfe` = ARM64) – **gestartet und signiert wurde keines**.
  Der framework-dependent Publish unter Windows enthält einen `win-x64`-apphost und ist auf macOS
  so nicht startfähig; für den Mac gilt die `osx-arm64`-Variante. Ein Skriptfehler wurde dabei
  behoben: Bei relativem Zielordner entstand ein verschachteltes `app/app`; Pfade werden jetzt absolut
  gemacht und das Kopierergebnis geprüft.
- **Nächste Schritte:** (1) Umzug auf das MacBook und dort `dotnet publish` samt Bündel starten;
  (2) Kodi-Sitzung gegen ein echtes Kodi (Ping, Status, eine Aktion) belegen; (3) Sicherung mit
  macOS-Pfaden; (4) Entscheidung WPF → Avalonia (offen).

## Stand 10.12.2026 (dreißigster Teil): Ablageorte je System und Schlüsselbund statt DPAPI

- **Ausgangslage:** Phase 3 war belegt, aber zwei Windows-Annahmen standen der macOS-Fassung im Weg:
  `KodiHostPaths`/`KodiInstallationDetector` suchten fest `kodi.exe` unter `%APPDATA%`, und
  Geheimnisse gab es nur über `DpapiCredentialStore` aus `Kodimans.Infrastructure` (`net10.0-windows`).
- **Phase 4a – Pfade:** `KodiInstallationDetector` bekommt `KodiHostPaths` injiziert (Vorgabe
  `KodiHostPaths.Current`) und ersetzt jedes `kodi.exe`-Literal durch `hostPaths.ExecutableName`
  (Windows `kodi.exe`, macOS `Kodi.app/Contents/MacOS/Kodi`, Linux `kodi`). Der ungenutzte
  `AddPath`-Helfer ist entfernt. **Windows bleibt zeichengleich** – gleiche Ordnerreihenfolge, gleiche
  Fehlertexte minus Plattformname.
- **Phase 4b – neue Bibliothek:** `src/Kodimans.Infrastructure.Cross` (`net10.0`, ohne `-windows`,
  ohne Paketabhängigkeit) mit `CrossAppPaths`, `IProcessRunner`/`SystemProcessRunner`,
  `SecureFileSystem`, `PlainFileCredentialStore`, `MacOsKeychainCredentialStore` und
  `CrossCredentialStoreFactory`. Unix-Pfade werden mit `/` gebaut statt über `Path.Combine`, damit
  ein auf Windows berechneter macOS-Pfad keinen Backslash bekommt.
- **Schlüsselbund:** `security add-generic-password`/`find-generic-password`/`delete-generic-password`
  mit Dienstname `Kodimans Kodi Tool/<Schlüssel>`. **Das Geheimnis geht über die Standardeingabe,
  nie über die Argumentliste** (`ps` zeigt Argumente). Rückgabewert 44 gilt als „nicht vorhanden" –
  weder Fehler noch Löschbestätigung. Da der Schlüsselbund nicht nach Dienst filtern kann, führt ein
  `.key`-Marker je Eintrag den Index; ein abgelehnter Eintrag schreibt keinen Marker.
- **Klartextablage nur auf Erlaubnis:** `CrossCredentialStoreFactory.Create` wirft für Windows und
  Linux `NotSupportedException`, solange nicht ausdrücklich `allowPlaintext: true` gesetzt ist;
  macOS nimmt den Schlüsselbund. `PlainFileCredentialStore` schreibt 0700/0600 auf Unix, über
  temporäre Datei plus `File.Move(overwrite)` und mit Größengrenzen (4096 Zeichen, 16 KiB); leere
  oder zu große Dateien gelten als beschädigt (`InvalidDataException`), fremde Dateiendungen werden
  nicht gelistet.
- **Nachweise:** `Kodimans.Cross.Tests` **14 → 20** Prüfungen (sechs neue: Standardeingabe statt
  Argument, fehlender Eintrag ohne Fehler, abgelehnter/unlesbarer/leerer Eintrag, Klartext-Rundlauf
  samt Index und Wiederanlage, Fabrik ohne und mit Erlaubnis), `Kodimans.LocalAccess.Tests` +4
  (Pfadstil je System, `.app`-Erkennung, abweichende Namen). `scripts/test.ps1` Exit 0 mit
  **366 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 356); Release-Build der Lösung **0 Warnungen/0 Fehler**;
  `dotnet format whitespace --verify-no-changes` Exit 0. Beide neuen Projekte stehen in `.sln` und
  `.slnx`.
- **Grenzen (nicht behauptet):** Kein macOS-Lauf; der Schlüsselbund ist ausschließlich gegen einen
  Stub belegt (`security` wurde nie ausgeführt), Pfad- und Attributprüfungen auf Unix sind auf
  Windows nicht durchführbar. Die Geräteablage ist noch nicht an eine Oberfläche angeschlossen –
  gespeichert wird in dieser Version weiterhin nichts. Windows nutzt unverändert DPAPI.
- **Nächste Schritte:** (1) Kodi-Sitzung und Live-Steuerung; (2) `.app`-Bundle; (3) Lauf auf dem
  MacBook; (4) Entscheidung WPF → Avalonia (offen).


- **Ausgangslage:** Phase 1 der Avalonia-Fassung (`src/Kodimans.App.Cross`) konnte nur die
  Vega-Diagnose und die Fähigkeitsliste. `AdbToolLocator` war Windows-only (`adb.exe`, `Program
  Files`, `LocalApplicationData`) und damit auf macOS unbrauchbar.
- **Phase 2 – Werkzeugsuche:** Neues `AdbHostPlatform` (`Windows`, `MacOs`, `Linux`) mit
  `AdbToolLocator.DetectPlatform()` und `ExecutableNameFor(...)`; `ExecutableName` ist jetzt eine
  Eigenschaft des laufenden Systems (`adb.exe` beziehungsweise `adb`). Suchorte je System: macOS
  zusätzlich `~/Library/Android/sdk/platform-tools`, `~/Android/Sdk/platform-tools`,
  `/opt/homebrew/bin`, `/usr/local/bin` und die beiden `android-commandlinetools`-Ordner; Linux
  zusätzlich `~/Android/Sdk/platform-tools`, `/usr/lib/android-sdk/platform-tools`,
  `/opt/android-sdk/platform-tools`. Unix-Pfade werden mit `/` gebaut, nur absolut und nur mit
  exaktem Dateinamen angenommen, der PATH-Trenner ist je System `;` oder `:`. **Windows bleibt
  zeichengleich:** gleiche Reihenfolge (mitgelieferte `platform-tools` zuerst, dann
  `LocalApplicationData`, `Program Files`, `Program Files (x86)`), gleicher Name, gleiche
  Normalisierung; der bestehende Fire-TV-Test läuft unverändert grün.
- **Prüfbarkeit ohne Systemwechsel:** `Locate(...)` und `CandidateDirectories(...)` nehmen
  `platform` und `homeDirectory` optional an. Damit prüfen die Tests den macOS- und den
  Linux-Zweig auf Windows: gefunden wird `/opt/homebrew/bin/adb` beziehungsweise `/usr/bin/adb`, und
  `adb.exe` wird auf macOS abgelehnt. Ein nachgebildetes System normalisiert den Pfad nicht.
- **Phase 3 – ADB-Ansicht:** Neues `AdbViewModel` (nur `Kodimans.Core`): Werkzeugsuche mit optionalem
  Pfad, Versionsprüfung (`AdbVersionParser.MinimumVersion`), Geräteliste, Geräteeigenschaften. Die
  Ursache kommt aus `AdbFailureClassifier.DescribeWithFallback`, also auch
  `ShellCommandMissing` („Die Shell des Geräts läuft, kennt den Befehl aber nicht …"). Seriennummern
  erscheinen gekürzt (`ABC1…`), es gibt keinen Befehl ohne Klick, keinen Download, keine
  Wiederholung; ohne nutzbares Gerät bleibt das Eigenschaften-Lesen gesperrt. Das Fenster hängt jetzt
  an `MainViewModel` (Vega + ADB), `App` setzt es einmal.
- **Nachweise:** `Kodimans.FireTv.Tests` +1 Test (beide Zweige), `Kodimans.Cross.Tests` **7 → 14**
  Prüfungen; `scripts/test.ps1` Exit 0 mit **356 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 348); Release-Build
  der Lösung **0 Warnungen/0 Fehler**; `dotnet format whitespace --verify-no-changes` Exit 0. **Live
  unter Windows über UI Automation:** 27 Textknoten, „Werkzeug suchen" → „Werkzeug gefunden und
  verwendbar (Version 1.0.41)", „Geräteliste lesen" → „Kein Gerät gemeldet …", „Geräteeigenschaften
  lesen" korrekt gesperrt.
- **Grenzen (nicht behauptet):** Kein macOS-Lauf in dieser Umgebung; kein Gerät angeschlossen, also
  Eigenschaften und `ShellCommandMissing` nur gegen den Stub belegt; Sicherung, Installation,
  Kodi-Steuerung und `.app`-Bundle fehlen weiterhin.
- **Nächste Schritte:** (1) Geräteablage und Sicherung mit macOS-Pfaden und Keychain statt DPAPI;
  (2) Kodi-Sitzung und Live-Steuerung; (3) `.app`-Bundle; (4) Lauf auf dem MacBook; (5) Entscheidung
  WPF → Avalonia (offen).
- **Offene Entscheidung unverändert:** Soll die Windows-Fassung dauerhaft WPF bleiben oder später
  ebenfalls auf Avalonia wechseln? Nicht vorweggenommen.

## Stand 10.12.2026 (achtundzwanzigster Teil): Vega OS ist per ADB erreichbar – Aussage berichtigt

- **Auslöser:** `Kodiman_Himself` zeigte im laufenden Programm (0.4.1) einen Abnahmelauf. Ein Gerät
  stand als „Modell unbekannt · autorisiert · 192…“ in der ADB-Liste, die Geräteeigenschaften ließen
  sich aber nicht lesen, und die Gerätesuche hatte im selben Adressbereich `AFTCR001` („Vega OS
  vermutet“) gemeldet. Der Zustand war eine Sackgasse: „Die Geräteeigenschaften konnten nicht gelesen
  werden. Ohne sie wird nichts installiert oder übertragen.“ – ohne jeden Grund.
- **Live gemessen (nur lesend, Gerät `192.168.178.124`):** `adb devices -l` → `device`
  (`transport_id:5`); `adb shell echo ok` → `ok`; `adb shell getprop` → `/bin/sh: getprop: command
  not found`; `command -v getprop|pm|input|am|dumpsys|logcat` → nichts davon vorhanden;
  `ls /system/bin` → `No such file or directory`; `echo $PATH` → reiner Linux-Pfad; `uname -a` →
  `Linux … 6.1.25-mainline … armv7l`. **Ergebnis: Vega OS hat einen ADB-Dienst, aber kein Android.**
- **Berichtigt:** Der Satz „ADB gibt es dort nicht“ stand bis 0.4.1 in der Gerätesuche sowie in `M9`,
  `M10` und `M11`. Er ist falsch und in Quelltext und Meilenstein-Dokumenten ersetzt;
  `docs/releases/0.4.1.md` bleibt als historischer Auslieferungsstand unverändert. Die **Ablehnung**
  von APK-Installation, Fernbedienung und Kodi-Steuerung bleibt – aber mit richtigem Grund: `pm`,
  `input` und `am` fehlen. Zwei weitere Stellen standen falsch und sind berichtigt: die
  „Über das Programm“-Beschreibung („Nur Fire OS und Android unterstützen ADB“) und die Vega-Diagnose,
  die eine ADB-Kennung als Beleg für „Fire OS oder Android“ deutete. Neu gilt überall: eine
  ADB-Kennung belegt einen ADB-Dienst, **kein** Betriebssystem; M12 ist entsprechend korrigiert.
- **Ursache wird jetzt benannt:** neue `AdbFailureReason.ShellCommandMissing` (Marker `: command not
  found`, `inaccessible or not found`, geprüft **vor** den „not found“-Markern, sonst gälte die
  Antwort als fehlendes Gerät) mit festem Ursachentext; `AdbPropertiesResult` trägt sie als
  `Failure`; `FireTvViewModel` hängt sie per `DescribeWithFallback` an den Sammelsatz. Unbekannte
  Ursachen bleiben beim alten Satz – keine erfundene Diagnose.
- **Tests:** sechs zusätzliche Prüfungen im FireTv-Harness (zwei Klassifizierungsfälle, Textprüfung
  „Vega OS“/„getprop“, Erhalt der Ursache, `Kind` bleibt `Unknown`, Ursache erreicht die
  Oberfläche) und drei im Vega-Harness (ADB-Kennung belegt kein Betriebssystem, Grenze wird genannt,
  stille Antwort nennt Vega-Beobachtung). `scripts/test.ps1` Exit 0, **341 PASS / 0 FAIL / 1 SKIP**
  (Testzahl unverändert, die Prüfungen liegen in bestehenden Blöcken).
- **Live geprüft (Debug-Build, Fenstertext per UI Automation gelesen):** „adb.exe suchen“ →
  „Geräteliste lesen“ → „Geräteeigenschaften lesen“ zeigt am echten Vega-Gerät „… Ursache: Die Shell
  des Geräts läuft, kennt den Befehl aber nicht …“; die Vega-Diagnose gegen `192.168.178.124:5555`
  meldet „Der Port antwortet, sendet aber nichts … so verhielt sich am 10.12.2026 ein Vega-OS-Gerät.
  Auch das ist kein Beweis.“; „Über das Programm“ und die Vega-Beschreibung tragen die neuen Texte.
- **Grenze:** Der Befund gilt für **ein** Gerät. Ob Vega ADB ab Werk anbietet oder Developer-Optionen
  nötig waren, ist **nicht** geprüft (die Verbindung war bereits autorisiert). Fehlende
  Android-Werkzeuge belegen „kein Android“, nicht „Vega OS“ (M13-7).
- **Nächster Schritt:** M13-Nachtrag als Grundlage für die Vega-Diagnose nutzen — dort ist die
  Ursache jetzt sichtbar; offen bleiben die Fragen oben (ADB-Aktivierung, weitere Bauformen,
  Pairing-Weg).

## Stand 10.12.2026 (siebenundzwanzigster Teil): Eigenes Anwendungssymbol – 0.4.1 paketiert

- **Wunsch von `Kodiman_Himself`:** Die Anwendung soll ein eigenes Symbol bekommen, **per Skript
  erzeugt** (keine Fremddatei), und es soll in der EXE **und** in der MSI erscheinen — an den
  Verknüpfungen und in der Liste der installierten Programme.
- **Erzeugung:** `scripts/make-icon.ps1` zeichnet das Bild mit GDI+ (abgerundetes Quadrat, blauer
  Verlauf, weißes Wiedergabe-Dreieck) und schreibt `assets/Icons/Kodimans.Kodi.Tool.ico` mit zehn
  Größen (16/20/24/32/40/48/64/96 px als DIB, 128/256 px als PNG; 89 980 Byte). Keine Zeitstempel,
  gleiche Eingabe → gleiche Bytes; `-PreviewPath` legt zusätzlich ein PNG zur Sichtprüfung ab.
- **Fehler im ersten Lauf (behoben):** Ein über einen `if`-Ausdruck zurückgegebenes `[byte[]]` wurde
  zu `System.Object[]` verflacht; `BinaryWriter.Write` schrieb dadurch je Bild ein Byte, die Datei war
  176 Byte groß. Jetzt ausdrückliche `[byte[]]`-Umwandlung, Prüfung `-isnot [byte[]]` und
  Längenkontrolle je Eintrag.
- **EXE:** `<ApplicationIcon>..\..\assets\Icons\Kodimans.Kodi.Tool.ico</ApplicationIcon>` in
  `src/Kodimans.App/Kodimans.App.csproj`.
- **MSI (`installer/Kodimans.Kodi.Tool.wxs`):** `<Icon Id="AppIcon">`,
  `<Property Id="ARPPRODUCTICON" Value="AppIcon">` und `Icon="AppIcon"` an Startmenü- und
  Desktop-Verknüpfung. **Befund:** WiX löst `SourceFile` relativ zum **Arbeitsverzeichnis** auf,
  nicht relativ zur `.wxs` — der erste Bau brach mit **WIX0103** ab. Der Pfad kommt jetzt als
  `-d IconPath=…` aus `scripts/build-installer.ps1`, das bei fehlender Datei mit klarer Meldung
  abbricht.
- **Belegt am gebauten Paket (10.12.2026):** ICO (89 980 Byte) **bytegleich** in der MSI (Offset
  20 480), 256-px-PNG **bytegleich** in `Kodimans.App.exe`; MSI-Tabellen: genau ein `Icon`-Eintrag
  `AppIcon`, `ARPPRODUCTICON = AppIcon`, beide Verknüpfungen `Icon_ = AppIcon` mit
  `Target = [#KodimansAppExe]`; `wix msi validate` Exit 0 (nur ICE61). Dateiversion `0.4.1.0`.
- **Nebenbefund (im Test, nicht im Produkt):** Ein Wiederholungslauf meldete „Genau eine Sitzung je
  Fenster …: Erste Sitzung wurde nicht geschlossen.“ `NetworkViewModel.RunSessionLoopAsync` setzt
  `IsSessionActive` vor `DisposeSessionAsync`; die Prüfung fragte `Closed` sofort danach ab. Sie
  wartet jetzt auf das Schließen (weiterhin 5-s-Grenze); Produktcode blieb unverändert. Drei
  zusätzliche App-Harness-Läufe waren grün.
- **Pakete neu gebaut:** MSI **49,29 MB** (`F745E996…B52E53`), portables ZIP **59,45 MB**
  (`2CD558F3…E5D02`), `SHA256SUMS.txt` neu geschrieben. Die alten Größen 51,57/62,31 MB stammten aus
  einem Testbau **mit** eingebetteten Platform-Tools; ausgeliefert wird weiterhin **ohne** (Lizenz
  der Android-SDK-Tools).
- **Prüfstand:** Release-Build 0 Warnungen/0 Fehler,
  `dotnet format KodimansAllInOne.sln whitespace --verify-no-changes` Exit 0 (die Lösungsdatei muss
  genannt werden — im Wurzelverzeichnis liegen `.sln` und `.slnx`, sonst bricht `dotnet format` mit
  „mehrere MSBuild-Projektmappendateien“ ab), `scripts/test.ps1` Exit **0** mit **341 `PASS`/0
  `FAIL`/1 `SKIP`**; das ICO ist reproduzierbar (zweiter Lauf in `%TEMP%` ergab denselben SHA-256
  `D464002E…54DB18`).
- **Doku:** `CHANGELOG.md`, `docs/releases/0.4.1.md`, `docs/reports/TEST-REPORT.md` (zwanzigster
  Teil), `CONTRIBUTING.md` (Testzahl nachgezogen).
- **Veröffentlicht (10.12.2026):** Commit `452d1aa` auf `alpha` gepusht, `master` per
  Fast-Forward nachgezogen (`--ff-only`, Exit 0), Prüfsummen mit `build-release.ps1 -SkipBuild
  -Verify` bestätigt (Exit 0). Tag **`v0.4.1`** zeigt auf `452d1aa`; Release
  <https://github.com/Kodiman1402/kodimans-kodi-tool/releases/tag/v0.4.1> als Vorabversion mit MSI
  (51 687 424 Byte), portables ZIP (62 338 136 Byte) und `SHA256SUMS.txt` — `gh release view`
  meldet alle drei Assets im Zustand `uploaded`. Die hier genannten Größen sind **MiB** (so rechnet
  `build-release.ps1`); die früher notierten „51,57/62,31 MB“ waren der Bau **vor** dem Symbol in
  Dezimal-MB und damit eine andere Datei, kein Rechenfehler.
- **Offen:** Das Symbol wurde nach einer echten Installation **nicht** erneut gesichtet — belegt
  sind nur Tabellen und Bytes; Windows 10/8.1 und Codesignatur bleiben ungeprüft.

## Stand 10.12.2026 (sechsundzwanzigster Teil): Vega-OS-Erkennung berichtigt – 0.4.1

- **Meldung von `Kodiman_Himself`:** „Gerät Fire Stick Vega OS wurde gefunden es wird aber FireOS
  vermutet. Bitte fixen“ — es war ein echter Fehler, keine Anzeigefrage.
- **Ursache (belegt, nicht vermutet):** `MediaDeviceClassifier` stufte jedes Modell mit dem Präfix
  `AFT…` als Fire OS ein. Amazon vergibt diesen Präfix aber auch für Vega OS: Der Stick im Netz
  meldet `AFTCR001` und ist laut FTVDB, DeviceAtlas und AFTVnews der **Fire TV Stick 4K, 3.
  Generation (2026)** mit **Vega OS 2.0** (Paket `com.amazon.carnival.kepler.os`). Die alte Annahme
  stammte aus der Fire-OS-Zeit und war überholt.
- **Fix:** `MediaDeviceClassifier.VegaModelPrefixes` (Stand 10.12.2026: `AFTCR`) wird **vor** dem
  `AFT…`-Muster geprüft; `IsKnownVegaModel` verlangt einen vollständigen Code (`AFTCR001` ja,
  `AFTCR` nein, Leerzeichen/Groß-/Kleinschreibung egal). Neue Prüfreihenfolge: belegter
  Vega-Modellcode → `AFT…` → Hersteller Amazon → Serverkopf. `MediaDeviceCandidate.KindText`
  unterscheidet „Vega OS vermutet (Modellcode ist als Vega-Gerät belegt)“ von „möglicherweise
  Vega OS – nicht bestätigt“; der Detail-Status ergänzt „… ADB gibt es dort nicht“. Kommentare in
  `AdbDeviceClassifier`/`MediaDeviceCandidate` sagen jetzt ausdrücklich, dass `AFT…` allein kein
  Betriebssystem beweist.
- **Belegt:** Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit **0** mit **341
  `PASS`/0 `FAIL`/1 `SKIP`** (neuer Test „belegter Vega-Modellcode schlägt das AFT-Muster“);
  `dotnet format whitespace --verify-no-changes` Exit 0.
- **Live am installierten Paket (10.12.2026):** MSI **0.4.1** (49,18 MB) über 0.4.0 installiert
  (`msiexec /qn`, Exit 0), `FileVersion 0.4.1.0`, Seitenleiste **„ALPHA · 0.4.1“**.
  `uia-check.ps1 -Step discovery` Exit **0**: vier DIAL-Kandidaten, `AFTCR001` erscheint als
  **„Vega OS vermutet (Modellcode ist als Vega-Gerät belegt)“** samt Hinweis „ADB gibt es dort
  nicht“, `AFTR` weiter als **„Fire OS vermutet“**. IP-Adressen und Gerätenamen stehen nicht im
  Protokoll.
- **Version:** `Directory.Build.props` **0.4.1** / `0.4.1.0`, Release-Notiz
  `docs/releases/0.4.1.md`, `CHANGELOG.md`, `docs/meilensteine/M13-Netz-Erkundung.md` (M13-8 jetzt
  **erfüllt**), `README.md`.
- **Offen:** Für den *Fire TV Stick 4K Select* und den *Fire TV Stick HD (2. Gen)* sind keine
  Modellcodes öffentlich belegt — sie bleiben bei „Fire OS vermutet“, bis ein Beleg vorliegt. Ein
  Vega-Gerät ohne DIAL bleibt unsichtbar; ADB gibt es auf Vega OS nicht (dort VDA). Ebenso offen
  wie bisher: M9/M10/M11-Hardware, M12-8, E3 (Kodi-VPKG).

## Stand 10.12.2026 (fünfundzwanzigster Teil): Gerätesuche im lokalen Netz (M13, E2 = b1)

- **Frage von `Kodiman_Himself`:** „Kann man eine automatische Suche für FireSticks einrichten und
  auch eine Vega OS Erkennung?“ **Befund vorher:** An drei Stellen galt ausdrücklich „keine Suche im
  Netz“ (`SECURITY.md` Zeile 21 und 37, M10, M12); **E2** der Vega-Vorstudie verlangte für jede
  Erkundung eine ausdrückliche Genehmigung. Die Frage war damit eine Produktentscheidung, keine
  Codefrage — deshalb wurde sie vorgelegt statt stillschweigend umgeworfen.
- **Entscheidung:** Auf „Was du für besser hältst“ die Empfehlung übernommen und **E2 = (b1)**
  festgelegt: **eine** SSDP-Anfrage im **eigenen** Subnetz, Kandidatenliste, „Adresse übernehmen“ nur
  per Klick, **kein Portscan, keine Wiederholung, kein Auto-Connect**.
- **Primärquellen vorher geprüft:** Fire-TV-ADB (`adb connect <ip>:5555`, Developer Options;
  developer.amazon.com, zuletzt geändert 28.06.2022) und Vega-VDA über TCP (Port 5555 oder eigener
  Port > 1024, Developer Mode + `Connection Mode`; zuletzt geändert 20.11.2026) nennen **beide
  keine automatische Erkennung**. Die Fire-TV-Modellcodes (`AFT…`, `amazon.hardware.fire_tv`) sind
  laut Amazon nur **am Gerät** über ADB/`getprop` prüfbar, nicht über das Netz.
- **Neu (Core, `src/Kodimans.Core/Networking/`):** `MediaDeviceCandidate` (Kandidat, Einordnung,
  Zustand), `SsdpResponseParser` (2048 B, 32 Kopfzeilen, Pflichtfeld `ST`, keine Steuerzeichen),
  `MediaDeviceDiscovery` (genau ein `M-SEARCH` `ST: urn:dial-multiscreen-org:service:dial:1` an
  `239.255.255.250:1900`, TTL 2, 3 s, höchstens 32 Kandidaten, doppelte Antworten zusammengefasst),
  `MediaDeviceDescriptionReader` (nur auf Klick, nur `http` auf IP-Literal mit ausdrücklichem Port,
  ohne Weiterleitung/Cookies/Proxy, 64 KiB, 4 s, DTDs verboten, übernimmt nur `friendlyName`,
  `modelName`, `manufacturer`) und `MediaDeviceClassifier` (`AFT…` → Fire OS vermutet, Amazon ohne
  Modellcode → Vega-Verdacht, sonst unbekannt).
- **Neu (Oberfläche):** `src/Kodimans.App/DeviceDiscoveryViewModel.cs` (Suche, Auswahl, „Details
  laden“, Abbrechpunkt, feste Texte) und in `MainWindow.xaml` der Abschnitt „Geräte im Netz suchen
  (SSDP)“ im Fire-TV-Bereich (Suchen/Details/Abbrechen/„Adresse für kabelloses ADB übernehmen“) sowie
  „Adresse aus der Gerätesuche übernehmen“ im Vega-Bereich. `ShellViewModel` teilt **eine** Instanz an
  `FireTv` und `Vega`; Übernahme setzt nur die Adresse, nie den Port und nie eine Verbindung.
- **Journal:** sechs neue feste Codes `DeviceDiscoveryStarted`/`Completed`/`Cancelled`/`Failed` und
  `DeviceDescriptionLoaded`/`Failed` mit fester Schweregradzuordnung; Adressen, Namen und Modelle
  gelangen nicht hinein.
- **Tests:** acht neue Prüfungen in `tests/Kodimans.Network.Tests/Program.cs` (feste Anfrage,
  strenger Parser, Suche gegen lokalen UDP-Antwortgeber inklusive Doppelantwort, DIAL-Filter,
  Klassifizierer-Reihenfolge, Adresszulassung, Fire-OS/Vega-Trennung, Grenzfälle). Der UI-Test der
  Live-Regionen zählt jetzt **21** Statusfelder (die zwei neuen Discovery-Statustexte) und prüft
  beide namentlich.
- **Belegt:** Release-Build **0 Warnungen/0 Fehler**; `scripts/test.ps1` Exit **0** mit **340
  `PASS`/0 `FAIL`/1 `SKIP`** (der Skip ist der bekannte Reparse-Test ohne Symbol-Link-Recht).
  **Stolperstein:** `http://192.0.2.10/dd.xml` wurde zuerst akzeptiert, weil `Uri` fehlende Ports
  auf 80 normalisiert — jetzt wird `IsDefaultPort` ausdrücklich abgelehnt (nur gemeldete Ports).
- **Live am installierten Paket (10.12.2026):** MSI 0.4.0 (49,16 MB) über 0.3.9 installiert
  (`msiexec /qn`, Exit 0), `FileVersion 0.4.0.0`, 246 Dateien im Programmordner,
  Deinstallationsliste zeigt nur „Kodimans Kodi Tool 0.4.0“. Neuer Abnahmeschritt
  `scripts/live/uia-check.ps1 -Step discovery`: Fenstertitel, Seitenleiste **„ALPHA · 0.4.0“**,
  Live-Feld `FireTvDiscoveryStatus` vorhanden, Suche ausgelöst → **vier DIAL-Kandidaten** im eigenen
  Netz, darunter **zwei Fire-TV-Geräte** (Modellcodes `AFTCR001` und `AFTR`, Hersteller Amazon →
  „Fire OS vermutet“), ein Samsung-Fernseher und eine MagentaTV-Box („Typ unbekannt“, Hersteller
  SEI Robotics). IP-Adressen und Gerätenamen sind Angaben der Geräte des Nutzers und stehen deshalb
  **nicht** im Protokoll. **Ehrlich:** Vega OS wurde **nicht** gefunden; ohne Vega-Gerät bleibt das
  ein Verdacht (M13-8 nur teilweise erfüllt).
- **Textfehler beim Live-Test gefunden und behoben:** Der Hinweis „Kodi ist auf Vega OS nicht
  verfügbar“ hing an jedem Detail-Ergebnis, auch bei Fire OS. Er erscheint jetzt nur noch bei
  `MediaDeviceKind.VegaSuspected`; MSI neu gebaut und neu installiert, Live-Test danach Exit 0.
- **Version:** `Directory.Build.props` **0.4.0** / `0.4.0.0`, `docs/releases/0.4.0.md`,
  `docs/meilensteine/M13-Netz-Erkundung.md`, `CHANGELOG.md`, `SECURITY.md` (neuer Abschnitt; die
  alten „keine Suche im Netz“-Sätze gelten jetzt erkennbar nur noch für den ADB- bzw. VDA-Weg),
  `ARCHITECTURE.md`, `README.md`.
- **Grenzen:** **DIAL ist von Amazon nicht als Erkennungsweg dokumentiert** — wer DIAL nicht
  ankündigt (möglicherweise Vega OS), wird nicht gefunden. SSDP bleibt im eigenen Subnetz; eine
  leere Liste ist **kein** Beweis für „kein Gerät“. Adresse, Name und Modell sind Angaben des
  Absenders und fälschbar. Vega OS bleibt ein Verdacht, weil Windows keine VDA-Werkzeugkette hat
  (E1 = a, E5).
- **Offen:** **Vega OS ist nicht belegt** — es wurde kein Vega-Gerät gefunden (M13-8 nur teilweise
  erfüllt); die Erkennung von Fire OS ist dagegen live belegt. Ebenso offen wie bisher: M9/M10/M11-
  Hardware, M12-8, E3 (Kodi-VPKG).


## Stand 10.12.2026 (vierundzwanzigster Teil): Desktop-Verknüpfung im Installer – 0.3.9 installiert

- **Auftrag von `Kodiman_Himself`:** „Wie starte ich das Tool nun? Oder installiere die neueste Version?
  Es muss ein Icon auf dem Desktop sein.“ **Befund vorher (gemessen):** 0.3.8 war installiert
  (`C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe`, `FileVersion 0.3.8.0`), es gab **nur** die
  Startmenü-Verknüpfung (`…\Start Menu\Programs\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk`); auf dem
  Desktop (`C:\Users\ungat\Desktop`, `C:\Users\Public\Desktop`) lag **keine** Verknüpfung.
- **Änderung (nur Installer):** `installer/Kodimans.Kodi.Tool.wxs` hat das Standardverzeichnis
  `DesktopFolder` und einen zweiten `Shortcut` `ShortcutKodimansKodiToolDesktop` an **derselben**
  Datei-Komponente (`MainExecutable`, KeyPath = `Kodimans.App.exe`) wie die Startmenü-Verknüpfung.
  Bei `ALLUSERS=1`/`Scope="perMachine"` löst `DesktopFolder` auf den gemeinsamen Desktop
  `C:\Users\Public\Desktop` auf. **Kein C#-Code, keine Testdatei und keine Oberfläche geändert**
  (Suche nach `0.3.` in `src/`/`tests/` ohne Treffer — kein Test hängt an der Versionsnummer).
- **Version 0.3.9:** `Directory.Build.props` (`0.3.9` / `0.3.9.0`), Release-Notiz
  `docs/releases/0.3.9.md`, `CHANGELOG.md` (Abschnitt „Nicht veröffentlicht (Branch `alpha`)“),
  `README.md` (Status, Installations- und Deinstallationsabschnitt).
- **Belegt:** `scripts/build-installer.ps1` Exit **0** → `Kodimans.Kodi.Tool-0.3.9-x64.msi`
  (**49,16 MB**) und `Kodimans.Kodi.Tool-0.3.9-x64-portable.zip` (**59,41 MB**); `wix msi validate`
  Exit 0 mit **nur** dem bekannten `ICE61` (`AllowSameVersionUpgrades`), **kein** neuer ICE-Befund
  durch den Desktop-Shortcut. Publish self-contained (Microsoft.NETCore.App 10.0.16,
  Microsoft.WindowsDesktop.App 10.0.16).
- **Installation mit Erhöhung:** `msiexec /i …0.3.9-x64.msi /qn /norestart /l*v
  artifacts/installer/install-0.3.9.log`, UAC bestätigt; Protokoll endet mit
  `MainEngineThread is returning 0`, `OSBUILDNUMBER = 26300`, `RemoveExistingProducts`
  Rückgabewert 1 (0.3.8 entfernt). Danach: Deinstallationsliste **nur** „Kodimans Kodi Tool 0.3.9“
  (`InstallDate 20261210`), `Kodimans.App.exe` `FileVersion 0.3.9.0`, 246 Dateien im Programmordner
  (258 Dateien inklusive `de`-Unterordner = Publish-Umfang).
- **Verknüpfungen geprüft (COM `WScript.Shell`):** `C:\Users\Public\Desktop\Kodimans Kodi Tool.lnk`
  und `…\Start Menu\Programs\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk` zeigen beide auf
  `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe`, Arbeitsverzeichnis `C:\Program Files\Kodimans Kodi Tool\`.
- **Start über die Desktop-Verknüpfung wirklich ausgeführt:** Prozess `Kodimans.App` (PID 38564),
  Fenstertitel **„Kodimans Kodi Tool – Alpha“**, Pfad `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe`.
  Danach `scripts/live/uia-check.ps1 -Step vega` am installierten Paket: Seitenleiste
  **„ALPHA · 0.3.9“**, Live-Region-Feld `VegaDiagnosisStatus` vorhanden, fünf Fähigkeitszeilen mit
  genanntem Grund, Diagnose gegen `192.0.2.10:5555` endet mit dem festen Zeitlimit-Satz — **Exit 0**.
  Die Anwendung wurde danach wieder geschlossen.
- **Messstand:** `scripts/test.ps1` Exit **0** mit **332 `PASS`/0 `FAIL`/1 `SKIP`** (unverändert, weil
  kein Programmcode geändert wurde); Prüfsummen über `scripts/build-release.ps1 -SkipBuild` Exit 0 →
  `EEAB57F3…BE8F` (MSI), `3F2A13FF…DE7A5` (ZIP).
- **Bewusst nicht gemacht:** kein eigener Icon-Asset (`ApplicationIcon` bleibt leer, unter `assets/`
  liegt keine `.ico`/`.png` — die Verknüpfung zeigt das Standardsymbol der EXE), kein Tag, kein
  GitHub-Release, kein Push, keine Installation auf Windows 10/8.1 geprüft.
- **Nicht separat belegt:** dass die **Deinstallation** die Desktop-Verknüpfung entfernt. Sie hängt an
  derselben Komponente wie die Startmenü-Verknüpfung, deren restlose Entfernung am 08.12.2026 live
  geprüft wurde; ein Deinstallations-/Neuinstallationslauf wurde in dieser Sitzung nicht ausgeführt.
- **Unverändert offen:** Fire-TV-Hardware (M9, M10-7, M11-10), Vega-Hardware samt SDK-Host (M12-8),
  Entscheidung E3 (Kodi-VPKG).

## Stand 09.12.2026 (dreiundzwanzigster Teil): Kein Screenreader, keine Backup-Verschlüsselung

- **Entscheidungen des Nutzers:** „Wir brauchen keinen Screenreader. Auch keine M6-Verschlüsselung.“
  Beides waren bisher als **offene Punkte** geführt (README „Design-Grenzen“, `ROADMAP.md`, Abschnitt 3
  und die M6-Dateien). Sie sind jetzt **entschieden** — und zwar als **Verzicht**, nicht als Nachweis.
  Der Unterschied steht überall ausdrücklich dabei: Ein nicht gefordertes Merkmal ist kein bestandener Test.
- **Screenreader (Nachtrag zu `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 3):** Der akustische Hörtest ist
  **keine Anforderung** mehr und wird weder als offener Punkt noch als Release-Einschränkung geführt.
  **Nicht** zurückgebaut werden die Barrierefreiheits-Merkmale: technischer Nachweis
  (`LiveRegionChanged`, Text als Automationsname), Live-Region-Felder, benannte Knöpfe,
  Tastaturbedienbarkeit — die zugehörigen Tests laufen unverändert mit. Nachtrag auch in
  `M8-ABNAHME.md` (Punkt 4 und Sign-off), damit der Sign-off vom 07.12.2026 nicht stillschweigend
  anders gelesen wird, als er damals gemeint war.
- **Backup-Verschlüsselung (neuer Abschnitt 5 in `OFFENE-ENTSCHEIDUNGEN.md`):** entschieden **gegen**
  ein verschlüsseltes Archiv. Begründung: Der Zielordner ist vom Benutzer gewählt; wer dort lesen kann,
  hat in aller Regel auch Zugriff auf den Kodi-Datenordner — die Verschlüsselung der Kopie schützt in
  diesem Bedrohungsmodell fast nichts, während eine Passphrase ein neues Verlustrisiko erzeugt
  (vergessene Passphrase = unbrauchbares Backup, genau dann, wenn es gebraucht wird). Eine
  DPAPI-Bindung an den Windows-Benutzer wurde ebenfalls verworfen, weil sie Sicherungen auf einem
  anderen Rechner unlesbar macht. **Neue Grenze im README:** Die Backup-ZIPs liegen im Klartext im
  Zielordner; wer auf fremden Datenträgern, in Cloud-Ordnern oder auf Wechselmedien sichert, muss den
  Zielort selbst schützen.
- **Unberührt:** Die DPAPI-Verschlüsselung der Geräte-Zugangsdaten (`DpapiCredentialStore`,
  `devices.json`) bleibt, wie sie ist — sie ist keine Backup-Verschlüsselung. Es wurde **kein
  Programmcode geändert**, weil beide Punkte reine Anforderungen betrafen: Im Code gibt es keinen
  Schalter, keinen Platzhalter und keinen Text zur Archivverschlüsselung (geprüft per Suche nach
  `Verschl|Encrypt|Protect` in `src/` — Treffer nur bei Zugangsdaten und `protected override`).
- **Doku-Synchronisierung (der eigentliche Aufwand):** `README.md` (Barrierefreiheit + zwei neue
  Design-Grenzen), `ROADMAP.md` (offene Punkte bereinigt, neue Ergänzung), `docs/meilensteine/README.md`
  (M1- und M6-Zeile, Schlussabsatz), `M6-ABNAHME.md`, `M6-Backup-Recovery.md`, `M8-ABNAHME.md`,
  `CHANGELOG.md`. **Dabei zwei Altlasten korrigiert:** (1) `FORTSETZUNG.md` hatte zwei Abschnitte mit
  der Nummer „achtzehnter Teil“ (09.12. und 08.12.); der neue Abschnitt zum Release-Skript heißt jetzt
  **zweiundzwanzigster Teil**, dieser hier **dreiundzwanzigster** (höchste vorhandene Nummer war 21).
  (2) `ROADMAP.md` behauptete noch, die Live-Prüfwerkzeuge unter `artifacts/live-check/` seien nicht
  versioniert — sie liegen seit dem 09.12.2026 versioniert unter `scripts/live/` (`uia-check.ps1`,
  `kodi-rpc.ps1`, `rotate-webserver-password.ps1`).
- **Release-Workflow nachgezogen:** `.github/workflows/release.yml` erzeugte die Prüfsummendatei noch mit
  dem alten Inline-Snippet (kulturabhängige Reihenfolge, `Set-Content -Encoding ascii`) und hätte damit
  beim nächsten Tag eine **andere** Datei erzeugt als das geprüfte Skript. Der Schritt ruft jetzt
  `pwsh -NoProfile -File scripts/build-release.ps1 -SkipBuild`. Lokal belegt: Exit **0**, Datei danach
  **bytegleich**; YAML per Parser geprüft. **Nicht belegt:** ein echter Tag-Lauf (kommt erst beim
  nächsten Release).
- **Messstand:** unverändert, weil kein Code angefasst wurde — `scripts/test.ps1` Exit **0** mit
  332 `PASS`/0 `FAIL`/1 `SKIP`, CI auf `alpha` grün.
- **Unverändert offen:** Live-Nachweis gegen Fire-TV-Hardware (M9, M10-7, M11-10), Live-Nachweis gegen
  Vega-Hardware samt SDK-Host (M12-8), Entscheidung E3 (Kodi-VPKG), Windows 10/8.1-Installation,
  Codesignatur/Auto-Update (bewusst nicht), `PSScriptAnalyzer`-Lint (nicht installiert).


## Stand 09.12.2026 (zweiundzwanzigster Teil): Release-Kette als geprüftes Skript (`scripts/build-release.ps1`)

- **Ausgangslage:** Schritt 3 der Arbeitsweise (Version, Paket, Prüfsummen, Tag, Release) hatte eine
  Lücke aus Handarbeit: `artifacts/installer/SHA256SUMS.txt` zur 0.3.8 wurde am 09.12.2026 von Hand
  aus `Get-FileHash`-Ausgaben zusammengesetzt. Ein Tippfehler hätte weder Build noch Release gestoppt.
- **Neu:** `scripts/build-release.ps1` (PowerShell 7, gleiche Bauweise wie die übrigen Skripte) ruft
  `scripts/build-installer.ps1` auf, berechnet SHA256 für MSI und portables ZIP und schreibt
  `SHA256SUMS.txt`. Modi: ohne Schalter **bauen + schreiben**, `-SkipBuild` **nur Prüfsummen aus
  vorhandenen Paketen**, `-Verify` **nur vergleichen** (Exitcode 1 bei Abweichung, fehlendem Paket
  oder unlesbarem Eintrag). `-AdbDirectory` und `-Configuration` werden durchgereicht. Fehlt
  `docs/releases/<Version>.md`, warnt das Skript; Tags, Releases und Push macht es ausdrücklich nicht.
- **Format, festgeschrieben:** `<64 Hexziffern groß>  <Dateiname>`, zwei Leerzeichen, CRLF, kein
  Kopf, keine Leerzeile, Reihenfolge **MSI, dann ZIP**. Die Reihenfolge wird nicht sortiert: ein
  Ordinalvergleich stellt `…-x64-portable.zip` vor `…-x64.msi` (Bindestrich `-` vor Punkt `.`),
  `Sort-Object` hängt an der Systemsprache — beides wurde bei der Umsetzung gemessen und verworfen.
- **Zwei Fehler beim ersten Wurf, beide behoben:** (a) `Write-Output` innerhalb einer Zuweisung
  (`$ergebnis = foreach …`) mischte Textobjekte in die Ergebnisliste, wodurch `.Name`/`.Hash` leer
  blieben und `ContainsKey($null)` eine Ausnahme auslöste — Ergebnis und Ausgabe sind jetzt getrennt;
  (b) die sortierte Reihenfolge kehrte MSI und ZIP um — jetzt feste Reihenfolge.
- **Belegt (alle Läufe gegen die vorhandenen 0.3.8-Pakete):** `-SkipBuild -Verify` → zweimal `OK`,
  Exit **0**; `-SkipBuild` schreibt eine **bytegleiche** Datei (209 Bytes, also exakt das
  veröffentlichte Format; `F537B4FF…` MSI, `2EF1A328…` ZIP = Serverwerte); absichtlich verfälschte
  Prüfsumme → Exit **1** mit „Datei“/„Protokoll“-Werten; umbenanntes ZIP → Exit **1** mit
  „Paket fehlt“; `Parser::ParseFile` → 0 Syntaxfehler. PSScriptAnalyzer ist auf diesem Rechner nicht
  installiert, deshalb kein Lint-Lauf.
- **Doku:** `CONTRIBUTING.md` Schritt 3b/3c nutzt jetzt das Skript (statt `Get-FileHash`-Handarbeit);
  `CHANGELOG.md` hat einen Abschnitt „Nicht veröffentlicht (Branch `alpha`)“.
- **Messstand (auch für eine reine Werkzeugänderung erhoben):** `scripts/test.ps1` Exit **0** mit
  **332 `PASS`/0 `FAIL`/1 `SKIP`** — unverändert zum 0.3.8-Lauf, wie erwartet, weil kein C#-Code
  angefasst wurde; Prüfsummenprüfung Exit **0**; CI-Lauf `48275443562` für `alpha` grün (Build in
  Debug und Release, Formatierungsprüfung).
- **Bewusst nicht gemacht:** keine Versionserhöhung, kein neues Release, kein Tag, keine Änderung an
  C#-Code oder Tests.
- **Weiter offen (unverändert):** Fire-TV-Hardware (M9, M10-7, M11-10), Vega-Hardware und SDK-Host
  (M12-8), akustischer Screenreader-Hörtest, Verschlüsselung der Backup-Archive als
  Produktentscheidung, E3 (Kodi-VPKG), Installation auf echtem Windows 10/8.1.

## Stand 09.12.2026 (siebzehnter Teil): Die 0.3.7-MSI war nicht installierbar – 0.3.8 repariert das Gatter, Abnahme am installierten Paket

- **Ausgangslage:** Der sechzehnte Teil ließ die Abnahme der 0.3.7 offen. Die Installation scheiterte
  tatsächlich: `msiexec /i Kodimans.Kodi.Tool-0.3.7-x64.msi /qn /norestart /l*v …` endete mit **1603**;
  im Protokoll `artifacts/installer/install-0.3.7.log` steht die Meldung „Kodimans Kodi Tool benoetigt
  Windows 10 ab Version 1607 (Build 14393) oder Windows 11, 64 Bit.“ bei `LaunchConditions`
  Rückgabewert 3.
- **Ursache (gemessen):** Windows Installer meldete auf diesem Windows 11 (Build 26300) `VersionNT = 603`
  und `WindowsBuild = 9600`, also Windows 8.1 — obwohl die Registry `CurrentMajorVersionNumber = 10` und
  `CurrentBuildNumber = 26300` führt. Gegenprobe: dieselben Werte bei einer **fremden** MSI
  (`Bonjour64.msi`, administrativer Auszug, Exit 0) und in allen Protokollen 0.3.4–0.3.6; die Elevation
  war aktiv („Running product … with elevated privileges“). Kein Rechte-, sondern ein
  Eigenschaftsproblem des Installers auf diesem Rechner.
- **Behebung:** `installer/Kodimans.Kodi.Tool.wxs` liest den Build über `RegistrySearch` (Wert
  `CurrentBuildNumber`, `Type="raw"`, Eigenschaft `OSBUILDNUMBER`) und prüft
  `Installed OR (VersionNT64 >= 603 AND OSBUILDNUMBER >= 14393)`. `VersionNT`/`WindowsBuild` sind keine
  Wahrheitsquelle mehr. **Verworfen:** `Type="integer"` (existiert in WiX 7 nicht, `WIX0021`) und
  `CurrentMajorVersionNumber`, weil Windows Installer den Wert als `#10` ablegt (`WINMAJORVERSION = #10`
  im Protokoll) — kein Zahlenvergleich.
- **Version und Pakete:** `Directory.Build.props` auf **0.3.8**; MSI
  `artifacts/installer/Kodimans.Kodi.Tool-0.3.8-x64.msi` (**49,18 MB**, SHA256
  `F537B4FF4579C6BA1B4AE03BE3DF7F9D3D2D45A0F5EB46484158E250D1060765`), portables ZIP (**59,41 MB**,
  SHA256 `2EF1A328C12300EA023A59EE551360DE873FADDFF87B9AF3577E0253348DFE08`), `SHA256SUMS.txt` im
  Ausgabeverzeichnis aktualisiert; `wix msi validate` Exit 0 mit dem bekannten `ICE61`.
- **Installation und Abnahme:** `msiexec` Exit **0**, im Protokoll `Property(S): OSBUILDNUMBER = 26300`;
  Erhöhung 0.3.6 → 0.3.8 (`RemoveExistingProducts` nennt `Kodimans.Kodi.Tool-0.3.6-x64.msi`, alter
  Eintrag `{91A47738…}` fort, Deinstallations-Eintrag 0.3.8); `C:\Program Files\Kodimans Kodi Tool` mit
  **258 Dateien** = Nutzdateien des administrativen Auszugs (259 inklusive MSI); `Kodimans.App.exe`
  `FileVersion 0.3.8.0`; Startmenü-Verknüpfung vorhanden.
- **Oberfläche:** neuer Schritt `scripts/live/uia-check.ps1 -Step vega` (ohne Gerät, `192.0.2.10:5555`):
  Titel „Kodimans Kodi Tool – Alpha“ zeichengenau (U+2013), Seitenleiste „ALPHA · 0.3.8“, Seite „Vega OS
  (Diagnose)“ erreichbar, fünf Fähigkeitszeilen (Diagnose frei, vier gesperrt, jeder Grund genannt),
  Live-Region-Feld `VegaDiagnosisStatus` und nach der Prüfung der feste Satz „Keine Antwort innerhalb
  des Zeitlimits … Es wurde genau ein Versuch unternommen.“
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **332 `PASS`/0
  `FAIL`/1 `SKIP`**; MSI ohne Verify-Fehler.
- **Doku nachgezogen:** neu `docs/releases/0.3.8.md`; `CHANGELOG.md` (Abschnitt 0.3.8), `README.md`
  (Status), `ROADMAP.md` (Stand + Ergänzung + offene Punkte), `docs/reports/TEST-REPORT.md`
  (Standhinweis + siebzehnter Teil), `docs/meilensteine/M12-Vega-OS-Vorstudie.md` (Status, Nachtrag,
  „Nicht umgesetzt“, nächster Schritt), `docs/meilensteine/README.md`, `scripts/live/README.md`.
- **Bewusst nicht gemacht:** kein VDA, kein VPKG, keine Geräteprotokolle, keine Kodi-Aktionen; keine
  Live-Behauptung ohne Gerät; keine Installation auf einem echten Windows 10/8.1 geprüft.
- **Veröffentlicht am 09.12.2026:** Pre-Release `v0.3.8` mit MSI, portablem ZIP, `SHA256SUMS.txt` und
  den Notizen aus `docs/releases/0.3.8.md`; das Release `v0.3.7` trägt jetzt einen Warnhinweis auf die
  nicht installierbare MSI.
- **Weiter offen:** unabhängig davon bleiben M9/M10/M11 ohne Live-Nachweis gegen
  Fire-TV-Hardware, M12-8 ohne Vega-Gerät und SDK-Host, der Screenreader-Hörtest ohne Screenreader und
  E3 offen.

- **Branch-Modell (09.12.2026, Wunsch von `Kodiman_Himself`):** `master` bleibt unverändert auf dem
  veröffentlichten Stand (`adb44a1`, Version 0.3.8, Tag `v0.3.8`). Die weitere Arbeit läuft auf dem
  neuen Branch **`alpha`**, angelegt aus `master` und zunächst inhaltsgleich; lokal ist `alpha`
  ausgecheckt und verfolgt `origin/alpha`. Der Build-Workflow prüft jetzt `master` **und** `alpha`,
  `release.yml` bleibt taggesteuert. Beschreibung des Ablaufs in `README.md`, Abschnitt „Branches“,
  und verbindlich mit Befehlen in **`CONTRIBUTING.md`** (neu, 09.12.2026): Arbeit auf `alpha` →
  `scripts/test.ps1` grün → Merge nach `master` → Version in `Directory.Build.props`, MSI/ZIP über
  `scripts/build-installer.ps1`, Tag und `gh release create` → Rückfluss `master` nach `alpha`.
  Offen (nicht eingerichtet, weil eine Entscheidung des Repository-Inhabers): Branch-Schutz für
  `master`, damit dort nur noch geprüfte Stände landen.

## Stand 09.12.2026 (sechzehnter Teil): M12 – Oberfläche angebunden, Version 0.3.7 und MSI gebaut

- **Fortsetzung der Empfehlung aus dem fünfzehnten Teil.** Der Kern der Vega-Diagnose ist jetzt
  bedienbar; der Umfang bleibt E1(a) — nur Diagnose einer eingegebenen Adresse, alles andere
  gesperrt.
- **Neu `src/Kodimans.App/VegaViewModel.cs`:** Adress- und Portfeld **ohne Vorbelegung** (kein
  stiller Standardport), `DiagnoseCommand` = genau ein Versuch je Klick über
  `VegaDiagnosisService`, eigener Abbrechpunkt (`CancelCommand`), gesperrte Knöpfe während des
  Laufs, fester Fehlertext statt Ausnahme. `VegaCapabilityItem` zeigt Titel, „verfügbar“/„gesperrt“
  und den Grund aus `VegaCapabilities`; `ToString()` liefert die Anzeige (kein technischer Datensatz
  im Listeneintrag).
- **`ShellViewModel`:** `Vega`, `ShowVegaCommand`, `IsVega` (auch in `SetPage` benachrichtigt),
  Seitentexte „Vega OS (Diagnose)“ und eine Zeile in `DashboardItems` mit `Vega.Status` (jetzt
  **7** Einträge).
- **`MainWindow.xaml`:** Seitenleisten-Knopf „Vega OS (Diagnose)“, Seite mit Adresse/Port,
  „Adresse prüfen“, „Abbrechen“, Fortschrittsbalken, Fähigkeitsliste und neuem Live-Region-Feld
  `VegaDiagnosisStatus` (**19** Statusfelder).
- **Tests:** neuer App-Diensttest „Vega-Seite prüft genau eine Adresse und nennt jede Sperre mit
  Grund“ (nur `Diagnosis` frei, Gründe vorhanden, leere Eingabe → fester Satz + genau ein
  Journalcode, Loopback-`CNXN` → „Antwort mit ADB-Kennung“, Status ohne Adresse/Port, geprüfte
  Adresse → Start- und Ergebnis-Code); Live-Region-Prüfung von 18 auf **19** Felder samt
  `Vega.Status`; Übersichtstest von 6 auf **7** Einträge samt Vega-Zeile.
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **332
  `PASS`/0 `FAIL`/1 `SKIP`** (vorher 331, +1 App-Test); `dotnet test` **303** Tests (273 Unit + 29
  Sicherheit + 1 UI), 0 Fehler; `dotnet format whitespace --verify-no-changes` Exit 0.
- **Version und Paket:** `Directory.Build.props` auf **0.3.7**; MSI
  `artifacts/installer/Kodimans.Kodi.Tool-0.3.7-x64.msi` (**49,18 MB**) über
  `scripts/build-installer.ps1` (**Exit 0**, `wix msi validate` Exit 0, nur der bekannte
  `ICE61`-Hinweis), Publish `FileVersion 0.3.7.0`, `ProductVersion 0.3.7+cf7111b`. **Nicht
  installiert** — die Abnahme am installierten Paket steht aus.
- **Doku nachgezogen:** `docs/releases/0.3.7.md`, `CHANGELOG.md`, `docs/meilensteine/
  M12-Vega-OS-Vorstudie.md` (Kriterienstände, Umsetzungsstand, offene Punkte), `README.md`,
  `ROADMAP.md`, `docs/meilensteine/README.md`, `ARCHITECTURE.md`.
- **Bewusst nicht gemacht:** kein VDA, kein VPKG, keine Geräteprotokolle, keine Kodi-Aktionen, keine
  Werkzeugsuche nach `vega`/`vda`, keine Netzwerksuche, keine Live-Behauptung. M12-8 bleibt ohne
  Gerät und ohne SDK-Host nicht möglich.
- **Nächster Schritt:** Abnahme der 0.3.7 am installierten Paket (Installation, Fensterprüfung der
  Seite und des Live-Felds) und danach die Entscheidung, ob E3 (Kodi-VPKG) weiterverfolgt wird;
  unabhängig davon bleiben M9/M10/M11 ohne Live-Nachweis gegen Fire-TV-Hardware.

## Stand 09.12.2026 (fünfzehnter Teil): M12 – Entscheidung E1(a) und Kern-Diagnose umgesetzt (ohne Oberfläche)

- **Entscheidung von `Kodiman_Himself`:** **E1 = (a)** – auf Windows nur Diagnose und Abgrenzung;
  VDA-Verbindung, VPKG-Installation und Protokolle bleiben gesperrt. Damit ist auch E2 praktisch
  festgelegt (nur eingegebene Adresse, kein Netz-Scan); E3 (Kodi-VPKG) bleibt offen und der
  Kodi-Teil ungebaut. E4 ist gegenstandslos (kein VDA-Läufer), E5 gilt als „nein“ und ist als
  Sperre im Code benannt.
- **Neu in `src/Kodimans.Core/Vega/`:** `VegaTarget` (strenge Prüfung von IPv4/Name und Port
  1–65535, kein Standardport, feste Fehlerzustände), `TcpVegaProbe` (genau ein Verbindungsversuch,
  4 s Verbindungs- und 750 ms Lesezeitlimit, **sendet nichts**, liest maximal 24 Byte; Beleg ist
  ausschließlich das ADB-Kommando `CNXN`), `VegaDiagnosisService`/`VegaDiagnosisText` (je Ergebnis
  genau ein fester deutscher Satz ohne Adresse und Port) und `VegaCapabilities` (nur `Diagnosis`
  frei; VDA, VPKG, Protokolle, Kodi gesperrt mit benanntem Grund inklusive Plattformgrenze).
- **Journal:** fünf neue feste Codes `VegaProbeStarted`, `VegaProbeAnswered`, `VegaProbeCancelled`
  (Information), `VegaProbeUnanswered` (Warnung), `VegaProbeFailed` (Fehler) in
  `DiagnosticEventLog` samt Schweregradzuordnung; keine Adressen, Ports oder Protokollinhalte.
- **Neu angelegt:** `tests/Kodimans.Vega.Tests` (Konsolenharness wie `Kodimans.FireTv.Tests`,
  12 Prüfungen) und Eintrag in `KodimansAllInOne.sln` sowie `scripts/test.ps1`.
- **Belegt:** 12/12 Prüfungen grün – 25 ungültige Eingaben mit erwartetem Fehler abgelehnt,
  ungültige Adresse ohne Verbindungsversuch, `CNXN`-Loopback als ADB-Beleg, fremde Antwort als
  „möglicherweise Vega OS – nicht bestätigt“, stiller Port als „keine Aussage“, abgelehnter Port
  benannt, **eine** Verbindung und **null** gesendete Bytes, Abbruch verbindet nicht, Zeitlimits
  geprüft, Journalcodes mit festen Schweregraden, Meldungen ohne Adresse und Port.
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **331
  `PASS`/0 `FAIL`/1 `SKIP`** (vorher 319, +12 Vega); `dotnet test` unverändert 303 (273 Unit + 29
  Sicherheit + 1 UI), 0 Fehler; `dotnet format whitespace --verify-no-changes` Exit 0.
- **Bewusst nicht gemacht:** keine Oberfläche (`VegaViewModel`, Seite, Dashboard-Zeile,
  Live-Region-Feld), keine Werkzeugsuche nach `vega`/`vda`, kein VDA, kein VPKG, keine
  Protokolle, keine Kodi-Aktionen, **keine Versionserhöhung, kein MSI, keine Abnahme** – der Kern
  ist für Nutzer noch nicht sichtbar.
- **Nächster Schritt:** Oberfläche an `VegaDiagnosisService`/`VegaCapabilities` anbinden (Seite
  „Vega OS (VDA)“, Dashboard-Eintrag, Live-Region-Feld, Zählungen in `Kodimans.LiveRegion.Tests`
  und `Kodimans.App.Tests` nachziehen) und erst dann Version 0.3.7 mit CHANGELOG und MSI bauen.


## Stand 09.12.2026 (vierzehnter Teil): „Vega Device Manager“ als Vorstudie vorgemerkt – keine Umsetzung

- **Auftrag:** „Ich würde langfristig ein zusätzliches Modul namens Vega Device Manager einplanen“ mit
  acht Wünschen: Vega-Geräte im Netzwerk erkennen, Fire OS und Vega OS unterscheiden, VDA-Verbindungen
  verwalten, VPKG-Dateien installieren, Kodi starten und beenden, Debug-Protokolle auslesen,
  Kodi-Versionen aktualisieren, Verbindungsprobleme diagnostizieren.
- **Primärquellen am 09.12.2026 gelesen:** `developer.amazon.com/docs/vega/0.21/install-vega-sdk.html`
  (Systemanforderungen: **macOS 10.15+ oder Ubuntu 20.4+**; kein Windows), `…/0.24/vda-over-tcpip`
  (VDA = Vega Device Adapter, Standard USB, TCP/IP auf Port 5555 oder eigenem Port, Umstellen auch am
  Gerät über `Developer Options > Connection Mode`, Befehle `vega exec vda devices|connect|…`),
  `…/0.24/developer-mode` (Developer Mode verlangt Amazon-Developer-Konto und Neustart; Werkzeuge
  Developer Shell, VDA, Paketverwaltung, `loggingctl log`, `vlcm list`), `…/0.24/vega-overview`
  (VDA Utility, Package and Lifecycle Manager) und `…/0.24/install-vega-sdk` (`vega run-app <vpkg> <app-id>`).
- **Vier harte Grenzen:** (1) Vega-Werkzeugkette nicht für Windows; (2) VDA ist SDK-Teil, kein offener
  Dienst – das Protokoll wird nicht nachgebaut; (3) Port 5555 ist auch der ADB-Port aus M10, ein
  offener Port ist daher nur ein **Verdacht** auf Vega OS; (4) **Kodi gibt es auf Vega OS nicht** (keine
  APKs, kein Sideload, nicht im Appstore) – „Kodi starten/beenden/aktualisieren“ setzt einen eigenen
  Kodi-VPKG-Port voraus, den es nicht gibt.
- **Neu angelegt:** `docs/meilensteine/M12-Vega-OS-Vorstudie.md` – Prüfstand der Quellen,
  Wunsch-gegen-Machbarkeit-Tabelle (acht Zeilen, je „möglich/teilweise/nicht möglich“),
  Architekturentwurf (`Kodimans.Core/Vega/`, `VegaViewModel`, Seite „Vega OS (VDA)“, Journalcodes
  `Vega*`), Kriterienentwurf **M12-1 … M12-8** (kein Kriterium erfüllt), Sicherheitsplan und fünf
  offene Entscheidungen **E1–E5** (Strategie ohne Windows-Werkzeug, Erkennung ohne Netz-Scan,
  Kodi-VPKG, Prozessläufer, kein Protokoll-Nachbau).
- **Geändert:** `ROADMAP.md` (Absatz zur Planung), `docs/meilensteine/README.md` (Zeile M12, Titel).
- **Ausdrücklich nicht gemacht:** kein Produktionscode, keine Tests, keine Versionserhöhung, kein MSI,
  keine Abnahme. `src/`, `tests/`, `installer/` und `Directory.Build.props` sind unverändert.
- **Nächster Schritt:** Entscheidung E1–E3 durch `Kodiman_Himself`. Ohne E3 (Kodi-VPKG) ist der
  Kodi-Teil nicht planbar; ohne E1 bleibt es bei einer reinen Diagnose- und Abgrenzungsseite.

## Stand 08.12.2026 (dreizehnter Teil): 0.3.4 installiert und abgenommen, 0.3.5 behebt den vorgelesenen Datensatz

- **Auftrag:** „weiter" — der offene Punkt aus dem zwölften Teil war die Installation der 0.3.4.
- **Installation der 0.3.4 wirklich ausgeführt:** `Start-Process msiexec -Verb RunAs` mit `/i …0.3.4-x64.msi /qn /norestart /l*v`, UAC bestätigt, **Exit 0** („Die Installation wurde erfolgreich abgeschlossen."). Protokoll: `artifacts/installer/install-0.3.4.log`. Danach: Deinstallationsliste **nur** „Kodimans Kodi Tool 0.3.4", `Kodimans.App.exe` `FileVersion 0.3.4.0`, 258 Dateien, Startmenü-Verknüpfung mit gültigem Ziel. `ProductVersion` lautet `0.3.4+089c5e2…` (Paket vor dem Commit gebaut); die installierte `Kodimans.App.dll` enthält die neuen Texte „Ausgewählt" und „Mit „Profil übernehmen“" — der Fix steckt also im Paket.
- **Abnahme der 0.3.4 (installierte Fassung, UI Automation, Kodi 21.3 unter `http://192.0.2.121:8080`):** Nach „Profile laden" ist ein Profil ausgewählt, „Profil übernehmen" `enabled=True` **ohne** manuelle Auswahl, das Adressfeld bleibt leer (`''`); Klick → „Geräteprofil gewählt; gespeicherte Anmeldung übernommen …"; Verbindungstest → „JSON-RPC-Antwort entspricht Ping … Live-Steuerung bereit"; Live „Hoch" → „Aktion bestätigt." Alle Schritte **ohne** Passwort auf der Kommandozeile (Anmeldung aus dem DPAPI-Eintrag).
- **Dabei gefunden (echter Screenreader-Fehler):** Der Listeneintrag von „Gespeicherte Geräteprofile" hieß als zugänglicher Name `KodiDeviceProfile { Id = 4c9f4f67-…, Name = …, Endpoint = http://192.0.2.121:8080/jsonrpc }` — WPF bildet den Container-Namen aus `ToString()`, eine Sprachausgabe hätte GUID und Adresse vorgelesen. Gleiche Fehlerklasse wie `FireTvRemoteKey` (in 0.3.0 behoben).
- **Behoben in 0.3.5:** `KodiDeviceProfile.ToString()` liefert den Profilnamen (`src/Kodimans.Core/Networking/KodiDeviceProfileStore.cs`). Keine Verhaltensänderung an Speichern, Laden, Übernehmen, Entfernen; Kennung und Adresse bleiben gespeichert.
- **Version 0.3.5:** `Directory.Build.props` (0.3.5 / 0.3.5.0), `docs/releases/0.3.5.md`, CHANGELOG, README.
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.sln` 303 Tests (273 Unit + 29 Sicherheit + 1 UI) bestanden; `Kodimans.DeviceProfiles.Tests` 5/5 (neue Zusatzprüfung auf `ToString()`); `scripts/test.ps1` **Exit 0** mit **319 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format whitespace KodimansAllInOne.sln --verify-no-changes` **Exit 0**; MSI `artifacts/installer/Kodimans.Kodi.Tool-0.3.5-x64.msi` gebaut (`scripts/build-installer.ps1` Exit 0, `wix msi validate` Exit 0 mit bekanntem `ICE61`); Installation mit Erhöhung **Exit 0**, danach `FileVersion 0.3.5.0`, `ProductVersion 0.3.5+45cc53c`, Deinstallationsliste „Kodimans Kodi Tool 0.3.5", Startmenü-Verknüpfung vorhanden.
- **Selbsttest der installierten 0.3.5:** `Auswahl nach Laden: 1 -> Kodi (kodi-beispiel.invalid)` (kein technischer Datensatz mehr), „Profil übernehmen" `enabled=True`, Adresse leer, Übernahme mit gespeicherter Anmeldung, Verbindungstest Ping, Live „Hoch" „Aktion bestätigt.". Rohlauf: `artifacts/live-check/abnahme-0.3.5-installiert.txt`.
- **Prüfwerkzeug erweitert:** `artifacts/live-check/uia-check.ps1` hat den Schritt `loadcheck` (Status nach „Profile laden", `enabled` von „Profil übernehmen", tatsächliche Auswahl über `SelectionPattern`, Wert des Adressfelds). Der Schritt `loadcheck` meldet beim zweiten Lauf hintereinander „(keine neue Meldung)", weil die Statusmeldung textgleich bleibt — die Differenzmessung findet dann korrekt nichts Neues; der Zustand ist trotzdem an `enabled`/Auswahl/Adresse ablesbar.
- **Offen:** Kodi-Passwort wechseln (war im Gesprächsverlauf sichtbar, steht in keiner Repository-Datei); akustischer Screenreader-Hörtest; Fire-TV-Abnahme (M9, M10-7, M11-10) mangels Gerät; von den 15 Live-Befehlen ist weiterhin nur „Hoch" in der installierten Fassung geprüft; bei mehreren Profilen wird schlicht das erste ausgewählt.

## Stand 08.12.2026 (zwölfter Teil): 0.3.4 – „Profil laden" wirkt jetzt

- **Rückmeldung des Nutzers:** „Profil laden geht nicht" (aus der installierten 0.3.3).
- **Nachgestellt und Ursache gemessen:** „Profile laden" meldet „Geräteprofile geladen: 1.", die Liste enthält den Eintrag, aber `ReplaceProfiles` setzte `SelectedProfile = null`. Dadurch war „Profil übernehmen" **`enabled=False`** (per UI Automation belegt) — für den Benutzer sah es aus, als würde Laden nichts bewirken.
- **Behoben in 0.3.4:** `ReplaceProfiles` wählt das erste Profil aus; nach „Profil speichern" bleibt das gespeicherte Profil ausgewählt; der Status nennt Anzahl, Auswahl und nächsten Schritt bzw. erklärt bei leerer Ablage, wie ein Profil entsteht. Auswahl bleibt ausdrücklich **keine** Verbindung: Adressfelder bleiben leer, nichts wird automatisch übernommen.
- **Belegt (Release-Build, echte Anwendung):** Nach „Profile laden" ist „Profil übernehmen" `enabled=True` → „Geräteprofil gewählt; gespeicherte Anmeldung übernommen …" → „JSON-RPC-Antwort entspricht Ping." → Live „Hoch" → „Aktion bestätigt." (ohne Sitzung).
- **Test:** Der bestehende App-Diensttest prüft jetzt zusätzlich, dass nach dem Laden ein Profil ausgewählt und `UseProfileCommand` ausführbar ist und die Adresse weiterhin leer bleibt. Release-Build 0 Fehler, App-Diensttests bestanden.
- **Version 0.3.4:** `Directory.Build.props` (0.3.4 / 0.3.4.0), CHANGELOG, `docs/releases/0.3.4.md`, README.
- **Offen:** Installation der 0.3.4 (MSI mit Erhöhung starten); Kodi-Passwort wechseln; Fire-TV-Abnahme (M9/M10-7/M11-10).

## Stand 08.12.2026 (elfter Teil): 0.3.3 installiert und vom Nutzer abgenommen

- **Rückmeldung des Nutzers:** „Jetzt funktioniert es auch der Start und die Verbindung." Damit sind Start, Verbindungstest und – nach dem Live-Nachweis im zehnten Teil – auch die Live-Steuerung und die gespeicherte Profil-Anmeldung in der **installierten** Fassung bestätigt.
- **Installationsnachweis (nachgeprüft, nicht angenommen):**
  - `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe`: `FileVersion 0.3.3.0`.
  - Deinstallationsliste: **nur** „Kodimans Kodi Tool 0.3.3" (`InstallDate 20261208`) neben den anderen Kodimans-Werkzeugen — keine 0.3.2 mehr.
  - `Kodimans.App.dll` (Zeitstempel 08.12.2026 11:19:34) enthält die neuen Texte „Passwort im Profil speichern", „Passwortfeld ist leer" und „Live-Steuerung gesperrt" — das Paket trägt den Fix also wirklich.
  - `ProductVersion` lautet `0.3.3+dd5a0c0…`: Das Paket wurde **vor** dem Commit gebaut, daher stammt der eingebettete Revisionsstempel noch vom vorherigen Commit. Der Inhalt entspricht dem gepushten Stand `b811159` (durch die Textsuche oben belegt).
  - Ablage unter `%LOCALAPPDATA%\Kodimans Kodi Tool`: `devices.json` (0,2 KB) und `credentials\cred-4c9f4f67….cred` — die Geräteliste bleibt ohne Zugangsdaten, die Anmeldung liegt ausschließlich im DPAPI-Blob des angemeldeten Benutzers.
- **Selbsttest der installierten Fassung (08.12.2026, 14:31):** Nicht der Entwicklungsbuild, sondern `C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe` (`FileVersion 0.3.3.0`) automatisiert bedient — Schritt `use` (Profile laden → Profil wählen → übernehmen), ohne Passwort auf der Kommandozeile, die Anmeldung kam aus dem DPAPI-Eintrag. Ergebnis: „Geräteprofil gewählt; gespeicherte Anmeldung übernommen …" → „JSON-RPC-Antwort entspricht Ping … Live-Steuerung bereit: je Klick genau eine Anfrage an 192.0.2.121:8080." → Knopf „Live-Steuerung: Hoch" **enabled** → „Aktion bestätigt." — alles **ohne** WebSocket-Sitzung. Protokoll: `docs/releases/0.3.3-abnahme.md`; Rohlauf `artifacts/live-check/abnahme-0.3.3-installiert.txt` (kein Passwort enthalten).
- **Prüfwerkzeug erweitert:** `artifacts/live-check/uia-check.ps1` hat jetzt den Schritt `use` und liest Statusmeldungen über eine Differenzmessung der LiveRegion-Texte (`Get-LiveTexts`/`Invoke-AndReport`) statt über nicht vorhandene AutomationIds — vorher meldete der Lauf irreführend „(kein Element NetworkStatus)".
- **Offen:** Kodi-Passwort wechseln (es war im Gesprächsverlauf sichtbar; in keiner Repository-Datei enthalten); Live-Abnahme auf dem Fire-TV (M9/M10-7/M11-10) mangels Gerät weiterhin nicht möglich; von den 15 Live-Befehlen wurde in der installierten Fassung nur „Hoch" geprüft.

## Stand 08.12.2026 (zehnter Teil): 0.3.3 — Passwort im Profil, Live-Steuerung ohne Sitzung

- **Anlass:** „Es geht immer noch nicht. Alles überprüfen! Das Passwort soll mit im Profil gespeichert werden können! Fixen dann pushen."
- **Selbst nachgestellt (UI Automation in der echten Anwendung, Kodi 21.3, `http://192.0.2.121:8080`):** Verbindungstest meldet „JSON-RPC-Antwort entspricht Ping“; alle **15** Live-Knöpfe sind vorher `IsEnabled=false`; nach Sitzungsaufbau meldet der Live-Klick „Kodi ist nicht erreichbar.“ — tatsächlich **401**, weil `TryRequest` das Passwortfeld nach jeder Aktion leert; nach erneuter Eingabe meldet derselbe Knopf „Aktion bestätigt.“
- **Drei Änderungen in 0.3.3:**
  1. Live-Steuerung hängt nicht mehr an der WebSocket-Sitzung; Bindung nach erfolgreichem Verbindungstest an den geprüften HTTP-Endpunkt (`AttachLiveControl(KodiHttpEndpoint)`, `LiveControlAvailable`/`CanLiveControl`, Fassade `() => true`).
  2. Neues Kästchen **„Passwort im Profil speichern (verschlüsselt, nur dieser Windows-Benutzer)“** (`Network.RememberPassword`), Ablage über `ProfileCredentialStore` in der vorhandenen DPAPI-Ablage (`ICredentialStore`, `DpapiCredentialStore`, Schlüssel `cred-<Profilkennung>`). Feld bleibt gefüllt, „Profil speichern“ legt die Anmeldung ab, „Profil übernehmen“ stellt sie wieder her, „Profil entfernen“ löscht sie. `devices.json` bleibt frei von Zugangsdaten.
  3. Leeres Passwortfeld wird ausdrücklich gemeldet („Passwortfeld ist leer … (401)“), statt einen Erreichbarkeitsfehler zu behaupten.
- **Dabei gefunden und behoben:** „Profil speichern“ scheiterte an der Adresse, für die bereits ein Profil existierte (`DeviceStore` lehnt doppelte Endpunkte ab). Jetzt werden die Zugangsdaten am **bestehenden** Profil hinterlegt (Status nennt dessen Namen).
- **Live belegt (portabel, identischer Code):** Profil „Kodi (kodi-beispiel.invalid)“ + Haken → Status „Anmeldung am bereits gespeicherten Profil … hinterlegt“ → `%LOCALAPPDATA%\Kodimans Kodi Tool\credentials\cred-4c9f4f67….cred` (262 Byte, **kein** Klartext) → Verbindungstest → Live-Knopf **ohne** Sitzung → **„Aktion bestätigt.“**
- **Tests:** neu „Profil speichert Zugangsdaten verschlüsselt und übernimmt sie beim Profilwechsel“ und „Live-Steuerung arbeitet nach dem Verbindungstest ohne WebSocket-Sitzung“; `dotnet test` 303 grün, App-Diensttests grün, Release-Build 0 Warnungen/0 Fehler.
- **MSI:** `artifacts/installer/Kodimans.Kodi.Tool-0.3.3-x64.msi` gebaut (`build-installer.ps1`). **Installation in dieser Sitzung nicht erfolgt:** Die Shell läuft nicht erhöht; `msiexec /qn` endet mit **1603** (Protokoll zeigt `Error 1402` auf `HKLM\…\Installer\Rollback\Scripts`). Nötig ist ein Start mit Erhöhung (Doppelklick auf das MSI und UAC bestätigen). Die installierte 0.3.2 bleibt bis dahin unverändert.
- **Sicherheit:** Das Kodi-Passwort wurde im Gesprächsverlauf sichtbar und sollte gewechselt werden; es steht in keiner Repository-Datei. Auf der Platte liegt nur der DPAPI-Blob des angemeldeten Benutzers.
- **Offen:** Installation der 0.3.3 mit Erhöhung; Live-Abnahme durch den Nutzer mit eigenem Passwort; M9/M10-7/M11-10 weiterhin ohne Gerät.

## Stand 08.12.2026 (achter Teil): Version 0.3.1 gebaut und installiert

- **Anlass:** Auf die Rückmeldung „Geht nicht! Installiere neue Version" wurde der Meldungs-Fix aus dem siebten Teil in eine eigene Version gebracht, damit er installierbar ist.
- **Version 0.3.1:** `Directory.Build.props` auf **0.3.1** (`AssemblyVersion`/`FileVersion` 0.3.1.0); Release-Notes `docs/releases/0.3.1.md`; README-Status und Auslieferungsentscheidung auf 0.3.1.
- **MSI gebaut:** `scripts/build-installer.ps1` **Exit 0** → `artifacts/installer/Kodimans.Kodi.Tool-0.3.1-x64.msi`; `wix msi validate` Exit 0 mit ausschließlich dem bekannten `ICE61`-Hinweis (`AllowSameVersionUpgrades`, Maximum-Version = aktuelle Version).
- **Installiert:** `msiexec /i …0.3.1-x64.msi /qn /norestart /l*v` mit UAC-Erhöhung → **Exit 0**. Protokoll: `artifacts/installer/install-0.3.1.log`.
- **Belege nach der Installation:**
  - Deinstallationsverzeichnis: **nur** „Kodimans Kodi Tool 0.3.1" (`{9F7B86E8-7800-499D-A302-F1D6F60C0B1F}`) — 0.3.0 wurde per `MajorUpgrade` entfernt.
  - `Kodimans.App.exe`: `FileVersion 0.3.1.0`, `ProductVersion 0.3.1+589e70d`.
  - Programmordner `C:\Program Files\Kodimans Kodi Tool`: **258** Dateien; Startmenü-Verknüpfung `…\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk` vorhanden.
  - `Kodimans.App.dll` enthält die neuen Meldungstexte (`ist nicht angehakt`, `das Passwortfeld leert sich nach jeder Aktion`) — der Fix ist also im Paket.
  - Fensterprüfung (UI Automation): „Kodimans Kodi Tool – Development", Anzeige „DEVELOPMENT · 0.3.1" und „Version 0.3.1".
- **Verbindungsbefund aus dem Fenster (Nutzer-Screenshot):** Mit angehaktes Kästchen „HTTP-Basic-Anmeldung verwenden", Benutzer `kodi` und Passwort meldet die App „JSON-RPC-Antwort entspricht Ping. Identität und Echtheit des Geräts sind nicht nachgewiesen." — die Kodi-Verbindung zum MacBook funktioniert damit; der 401-Fall von vorher war die fehlende Anmeldung.
- **Offen:** Für weitere Aktionen (Wiedergabe abfragen, Navigationsfähigkeiten, Befehle) muss das Passwort jeweils neu eingegeben werden; ein Live-Nachweis dieser Folgeaktionen gegen das MacBook steht aus (dafür ist das Kodi-Passwort nötig). Fire-TV-Hardware-Nachweise (M9, M10-7, M11-10) bleiben offen.

## Stand 08.12.2026 (siebter Teil): Kodi-Verbindung zum MacBook – 401 durch nicht angehaktes Anmeldekästchen

- **Befund (Nutzermeldung „Verbindung zum MacBook (Kodi) geht nicht"):** Der Mac ist erreichbar; Port **8080** und **9090** sind offen (Port 80 geschlossen). Ein HTTP-POST mit `JSONRPC.Ping` an `http://192.0.2.121:8080/jsonrpc` antwortet **ohne** Anmeldung mit **401 Unauthorized**, derselbe Ping über einen rohen TCP-Socket an Port **9090** liefert `{"id":1,"jsonrpc":"2.0","result":"pong"}`. Port 8080 verlangt also Zugangsdaten, Port 9090 nicht (deckt sich mit dem Befund aus `--live-auth`).
- **Ursache:** Im Formular waren Benutzername `kodi` und ein Passwort eingetragen, das Kästchen **„HTTP-Basic-Anmeldung verwenden"** war aber **nicht angehakt**. `NetworkViewModel.TryRequest` gibt ohne Haken `credentials = null` zurück (`if (!UseAuthentication) return true;`) — es wurden also gar keine Zugangsdaten gesendet. Die Oberfläche zeigte nur „Authentifizierung erforderlich oder Zugriff verweigert." und damit keinen Hinweis auf die eigentliche Ursache.
- **Fix (nur Meldungstext, kein Verhaltenswechsel):** Verbindungstest (`TestAsync`), Wiedergabeabfrage (`ReadPlaybackAsync`) und Sitzungsaufbau (`ConnectSessionAsync`) unterscheiden jetzt nach dem Zustand des Kästchens: nicht angehakt → das Kästchen wird als Ursache benannt („… ist nicht angehakt, deshalb wurden keine Zugangsdaten gesendet"), mit Aufforderung es zu aktivieren; angehakt → Benutzername und Passwort prüfen, dazu der Hinweis, dass sich das Passwortfeld nach jeder Aktion leert. Auth-Übertragung, `CanExecute`-Logik, Abbruch- und Fehlerpfade unverändert.
- **Bedienhinweis für den Live-Test:** Kästchen anhaken, Benutzername und Passwort eingeben, **Verbindung testen**; das Passwort muss vor **jeder** weiteren Aktion erneut eingetippt werden (es wird bewusst nicht gespeichert). Ohne Anmeldung führt nur der WebSocket-Pfad zum Ziel: `ws://192.0.2.121:9090/jsonrpc` (Port 9090 prüft keine Anmeldung).
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; neuer App-Diensttest „Verbindungstest nennt fehlendes Anmeldekästchen statt nur Zugriff verweigert"; `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **316 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 315), Exit 0.
- **Nicht geprüft:** ein erfolgreicher Verbindungstest gegen das MacBook selbst (dafür wäre das Kodi-Passwort nötig); belegt sind nur Erreichbarkeit und die 401-Antwort ohne Anmeldung.

## Stand 08.12.2026 (sechster Teil): MSI installiert – Upgrade, Deinstallation und Startmenü belegt

- **Installiert und geprüft (08.12.2026):** `artifacts/installer/Kodimans.Kodi.Tool-0.3.0-x64.msi` wurde mit UAC-Erhöhung wirklich installiert (`msiexec /i … /qn /norestart /l*v`, **Exit 0**). Vorher war **0.1.0** installiert (keine 0.2.0). Beide Pakete teilen den `UpgradeCode` `{8A3F1C2D-6B4E-4F7A-9D10-5C2E8B7A1F63}`, daher entfernt `MajorUpgrade` die alte Version: Im Deinstallationsverzeichnis stand danach **nur 0.3.0**, der Programmordner enthält **258** Dateien und ist **deckungsgleich** mit dem Paketinhalt (keine Reste der 0.1.0), `Kodimans.App.exe` trägt `FileVersion 0.3.0.0`. Damit ist die Anforderung „neue Version überschreibt bzw. deinstalliert die alte“ live belegt.
- **Zwei echte Installer-Fehler gefunden und behoben:**
  1. **Startmenü-Verknüpfung entstand nicht.** Die Komponente war per-user ausgelegt (`AppDataFolder` + `HKCU`-KeyPath). In einem erhöhten per-machine-Lauf legt Windows Installer per-user-Komponenten nicht an (`ICE91`) — bisher unentdeckt, weil immer eine Altlast-`.lnk` der 0.1.0 im Profil lag.
  2. **Tote Verknüpfung nach der Deinstallation.** Die `.lnk` vom 07.12.2026 blieb zurück, ihr Ziel existierte nicht mehr.
  Neuer Aufbau in `installer/Kodimans.Kodi.Tool.wxs`: Shortcut im `ProgramMenuFolder` (= gemeinsames Startmenü bei `ALLUSERS=1`) und an der **Datei-Komponente** (`KeyPath = Kodimans.App.exe`) statt an einem `HKCU`-Registrywert, dazu `RemoveFolder` für den Ordner. `ICE38/43/57` sind damit die bekannten Fehlalarme für per-machine-Startmenü-Verknüpfungen; die Prüfung läuft jetzt im Build-Skript mit begründeter Unterdrückung (`wix msi validate -sice ICE43 -sice ICE57`, Exit 0, nur `ICE61`).
- **Live-Nachweise nach dem Umbau:** Installation Exit 0 → Verknüpfung `C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Kodimans Kodi Tool\Kodimans Kodi Tool.lnk` mit gültigem Ziel; Start **über diese Verknüpfung** öffnete die Anwendung („DEVELOPMENT · 0.3.0“, „Version 0.3.0“, Prozess aus `C:\Program Files\Kodimans Kodi Tool`); Deinstallation Exit 0 → Programmordner, Startmenü-Ordner samt Verknüpfung und Registry-Eintrag **restlos weg**, nur `%LOCALAPPDATA%\Kodimans Kodi Tool` (Einstellungen, Protokolle) bleibt. Danach wurde 0.3.0 **wieder installiert** — die App ist auf diesem Rechner betriebsbereit.
- **Hinweis für die Deinstallation:** Nach einem Neubau vergibt WiX v4 einen neuen `ProductCode`; `msiexec /x <alter Code>` endet dann mit `1605`. Immer über *Einstellungen → Apps* oder den aktuell registrierten Code deinstallieren.
- **Weiterhin offen:** Live-Nachweis gegen Fire-TV-Hardware für **M9**, **M10-7** und **M11-10** (Ablauf unten, unverändert); die historische Beobachtung zum einmaligen `test.ps1`-Fehlschlag ist im Testbericht vermerkt.
- **Protokolle der Läufe:** `artifacts/installer/install-0.3.0.log`, `artifacts/installer/uninstall-0.3.0.log` (nicht versioniert).

## Stand 08.12.2026 (fünfter Teil): Version 0.3.0 und MSI gebaut

- **Version 0.3.0 (08.12.2026):** `Directory.Build.props` von 0.2.0 auf **0.3.0** (inklusive `AssemblyVersion`/`FileVersion` 0.3.0.0). Grund: Das MSI 0.2.0 enthielt die in M11 ergänzte Fire-TV-Fernbedienung nicht. Release-Notes: `docs/releases/0.3.0.md`; README-Status (M9/M10/M11 umgesetzt, nicht abgenommen) und Auslieferungsentscheidung nachgezogen.
- **MSI gebaut und geprüft:** `artifacts/installer/Kodimans.Kodi.Tool-0.3.0-x64.msi` (**49,17 MB**; self-contained `win-x64`, per-machine nach `C:\Program Files\Kodimans Kodi Tool`, Startmenü-Verknüpfung, MajorUpgrade). `wix msi validate` **Exit 0** mit den bekannten Hinweisen `ICE61` und `ICE91`. `scripts/build-installer.ps1` Exit 0; Publish trägt `FileVersion 0.3.0.0`.
- **Vollständigkeit belegt:** administrative Extraktion mit `msiexec /a` (Exit 0) ergab **259** Dateien. Die extrahierte `Kodimans.App.dll` ist byte-identisch zum Publish (SHA-256 `E55724F6B8D428C3848D535F0EAFD4E0D820D72043DA3B17E3D0EEDE72409795`) und enthält `FireTvRemoteKey`, `RemoteKeys`, `RemoteText` und `SendRemoteTextCommand` — die Fernbedienung ist im Paket. Die extrahierten Dateien liegen unter `artifacts\installer\verify030` (nicht versioniert).
- **Live-Prüfung im Fenster (UI Automation, 08.12.2026):** Die gestartete Anwendung zeigte „DEVELOPMENT · 0.3.0“ und „Version 0.3.0“ in der Übersicht; die Fire-TV-Seite ließ sich über „Modul Fire TV (ADB) öffnen“ aufrufen. Dort waren **14** Tastenschaltflächen mit eigenem zugänglichen Namen vorhanden, alle **deaktiviert** (`IsEnabled = false`) und ebenso „Text senden“ — die Sperre ohne Gerät greift also im echten Fenster, nicht nur im Test. **Dabei gefunden und behoben:** Die Eintrags-Container des `ItemsControl` trugen den technischen Datensatz als Namen (`FireTvRemoteKey { Key = Back, … }`), was eine Sprachausgabe vorgelesen hätte. `FireTvRemoteKey.ToString()` gibt jetzt die Beschriftung zurück (`Zurück` … `Stumm`, erneut im Fenster geprüft), abgesichert durch einen App-Test. Danach wurden Publish und MSI neu gebaut.
- **Messstand 08.12.2026 (fünfter Teil):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit + 29 Sicherheit + 1 UI) bestanden; `scripts/test.ps1` Exit 0 mit **315 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format --verify-no-changes` Exit 0; Platzhalter-Check OK (95 Dateien).
- **Offen:** Das MSI wurde **nicht installiert** (kein Installationslauf in dieser Sitzung) und es gibt weiterhin **keinen Live-Nachweis** gegen Fire-TV-Hardware für M9, M10-7 und M11-10. Rollback-Weg bleibt: vorherige MSI 0.2.0 installieren.

## Stand 08.12.2026 (vierter Teil): M11 Fire-TV-Fernbedienung über ADB

- **Neu umgesetzt (08.12.2026):** Arbeitspaket **M11 „Fire-TV-Fernbedienung über ADB“**. Kriterienpapier zuerst: `docs/meilensteine/M11-FireTV-Fernbedienung.md` (M11-1 … M11-10 mit Sicherheitsplan und ausdrücklichen Grenzen). Kern in `src/Kodimans.Core/FireTv/`: `AdbKey.cs` mit **geschlossener** Aufzählung von 14 Tasten und festen Android-Keycodes (`AdbKeys.ToKeyCode`, undefinierter Wert wirft), `AdbCommands.Remote.cs` mit `KeyEvent`/`TextInput`/`IsValidInputText`/`EncodeInputText` (1–64 Zeichen druckbares ASCII ohne `%`, Leerzeichen → `%s`), `AdbSession.Remote.cs` mit `SendKeyAsync`/`SendTextAsync` und `AdbRemoteResult` (`Sent`/`Failed`/`TimedOut` plus feste Ursache); Erfolg nur bei Rückgabewert 0 **und** ohne Fehlermarker.
- **Oberfläche:** Abschnitt „Fernbedienung“ auf der Seite „Fire TV (ADB)“ — 14 Knöpfe mit eigenem zugänglichen Namen (`FireTvRemoteKey`), Textfeld mit „Text senden“, neuer Live-Region-Status `FireTvRemoteStatus` (jetzt **18** Statusfelder). Alles nur bei gefundenem `adb.exe` und autorisiertem Gerät aktiv. Der gesendete Text wird nach dem Versuch aus dem Feld entfernt und erscheint in keinem Status und keinem Journal; `Power`, Zurücksetzen, Entsperren und Koordinaten-Tippen sind bewusst nicht enthalten.
- **Messstand 08.12.2026 (vierter Teil, mit sichtbarer Ausgabe):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit + 29 Sicherheit + 1 UI), 0 Fehler; `Kodimans.FireTv.Tests` **18/18** (zwei neue Tests); `Kodimans.LiveRegion.Tests` alle bestanden mit **18** Feldern; `Kodimans.App.Tests` alle `PASS`; `scripts/test.ps1` Exit 0 mit **315 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format --verify-no-changes` Exit 0; Platzhalter-Check OK (**95** Dateien).
- **Beobachtung, offen:** Ein Zwischenlauf von `scripts/test.ps1` endete mit Exit 1 und einer nicht gesicherten `FAIL`-Zeile; zwei folgende Läufe waren vollständig grün. Die betroffene Prüfung ist **nicht** bestimmt — im Testbericht als Beobachtung vermerkt, nicht als grün verbucht.
- **Offen:** Live-Nachweis für M11-10 (Tasten gegen Launcher, Text in einem Suchfeld) — wie M9/M10 ohne Gerät zurückgestellt. Version bleibt **0.2.0**; ob M11 als 0.3.0 ausgeliefert wird, ist vor dem nächsten MSI zu entscheiden (das vorhandene MSI 0.2.0 enthält die Fernbedienung nicht).

## Gemerkt: Fire-TV-Hardware-Abnahme (zurückgestellt am 08.12.2026)

**Auftrag von `Kodiman_Himself`:** „Hardware-Test machen wir später. Merken." Der Live-Nachweis für **M9** (Installation, Pull, Push), **M10-7** (WLAN: `tcpip`, Koppeln, Verbinden) und **M11-10** (Fernbedienung: Tasten, Texteingabe) wird **nicht** aufgegeben, sondern bei der nächsten Sitzung mit Gerät zuerst erledigt. Bis dahin bleibt der Status „umgesetzt, nicht abgenommen". Es sind **keine** zusätzlichen Codeänderungen nötig; es fehlt nur der Lauf gegen echte Hardware.

Ablauf, wenn ein Fire TV verfügbar ist:

1. Am Gerät: Einstellungen → My Fire TV → Info → siebenmal „Build" (Entwicklermodus), dann „Debugging über ADB" einschalten; Gerät per USB anschließen und die Autorisierungsabfrage am Bildschirm bestätigen.
2. `adb.exe` der Platform-Tools im PATH oder in einem der festen Suchorte (≥ 1.0.39) bereitstellen; die Anwendung bündelt und lädt nichts nach.
3. Werkzeug- und Geräteprüfung: `dotnet run --project tests\Kodimans.FireTv.Tests -c Release -- --live` (erwartet 16/16 sowie eine nicht leere Geräteliste).
4. In der Anwendung „Fire TV (ADB)": Geräteliste, Eigenschaften, APK prüfen und installieren, Sicherung (Pull), Wiederherstellung (Push mit vorheriger Sicherung) — je mit Datum und Ergebnis.
5. WLAN (M10): `adb tcpip` (Fire OS 7) oder Koppeln mit sechsstelligem Code und Kopplungsport (Fire OS 8), dann Verbinden und Trennen; Kabel danach wieder ziehen, WLAN-Verbindung ausdrücklich trennen.
6. Fernbedienung (M11): jede der 14 Tasten gegen Launcher beziehungsweise Kodi prüfen und einen kurzen Text in ein Suchfeld tippen (nur ASCII ohne `%`); zusätzlich gegenprüfen, dass nach dem Senden weder im Feld noch im Journal ein Textrest steht.
7. Nachweise eintragen: `docs/meilensteine/M9-FireTV-ADB.md`, `docs/meilensteine/M10-WLAN-ADB.md` (M10-7), `docs/meilensteine/M11-FireTV-Fernbedienung.md` (M11-10), `docs/reports/TEST-REPORT.md`; dann `FORTSETZUNG.md` und `ROADMAP.md` fortschreiben und committen.

Nicht Teil dieses Nachweises: Vega OS (kein ADB, bleibt abgelehnt) und produktive Kodi-Daten ohne ausdrückliche Autorisierung.

## Stand 08.12.2026 (dritter Teil): Startübersicht, Version 0.2.0, MSI gebaut

- **Startübersicht (08.12.2026):** Neues `DashboardItem` und `ShellViewModel.DashboardItems` mit sechs Einträgen (lokaler Bestand, Kodi-Verbindung, Fire TV, Sicherung, Diagnosejournal, Version), je mit Status, Hinweis und „Öffnen“-Befehl; `RefreshDashboardCommand` liest die Anzeige neu. Die Übersicht prüft, verbindet und verändert nichts. **Nebenbei behoben:** `SetPage` benachrichtigte `IsFireTv` nicht — der Fire-TV-Bereich konnte nach einem Seitenwechsel sichtbar bleiben; `IsFireTv` und `IsDashboard` werden jetzt mitbenachrichtigt (App-Test „Startseite zeigt den Stand aller Module ohne eigene Aktion“).
- **Version 0.2.0 (08.12.2026):** `Directory.Build.props` auf 0.2.0; Seitenleiste, „Über das Programm“ und Übersicht lesen die Version aus der Assembly (`ProductVersion`, `VersionLabel`) — eine Quelle. Release-Notes in `docs/releases/0.2.0.md`, README-Status und Auslieferungsentscheidung angepasst.
- **MSI gebaut:** `artifacts/installer/Kodimans.Kodi.Tool-0.2.0-x64.msi` (49,2 MB, self-contained win-x64, per-machine, Startmenü-Verknüpfung). `wix msi validate` Exit 0 mit den bekannten Hinweisen ICE61 (`AllowSameVersionUpgrades`) und ICE91 (per-user Verknüpfung).
- **Messstand 08.12.2026 (dritter Teil):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit + 29 Sicherheit + 1 UI) bestanden; `scripts/test.ps1` Exit 0 mit 313 `PASS`/0 `FAIL`/1 `SKIP`; `dotnet format --verify-no-changes` Exit 0; Platzhalter-Check OK (91 Dateien).
- **Weiterhin offen:** Live-Nachweis gegen echte Fire-TV-Hardware für M9 und M10; akustischer Screenreader-Hörtest; andere Plattformen als Windows 11 x64. **Keine Freigabe** von M9/M10 ohne diese Nachweise.


## Stand 08.12.2026 (zweiter Teil): M9 nachgehärtet, M10 „Kabelloses Fire TV“ umgesetzt

- **M9-Härtung (08.12.2026):** Neuer `AdbFailureClassifier` (`src/Kodimans.Core/FireTv/AdbFailureClassifier.cs`) mit festem `AdbFailureReason` und genau einem festen deutschen Text je Ursache; die begrenzte `adb`-Ausgabe wird in fester Reihenfolge ausgewertet und nie durchgereicht. `AdbKodiBackupResult`, `AdbKodiRestoreResult` und `AdbUserDataResult` tragen die Ursache mit (`Failure`), dadurch wird **Scoped Storage** von „Ordner nicht gefunden“ getrennt und in der Oberfläche benannt. `AdbDeviceClassifier` erkennt Fire OS zusätzlich über den Amazon-Modellcode (`AFT…`) und lehnt Vega-Kennzeichnungen (`ro.build.characteristics`/Modell) auch bei vorhandenen Android-Eigenschaften ab.
- **M10 „Kabelloses Fire TV“ (08.12.2026):** Neuer Befehl `AdbCommands.TcpIp` und `AdbSession.EnableTcpIpAsync` mit `AdbTcpIpStatus`; `ConnectAsync`, `PairAsync`, `DisconnectAsync` sind jetzt über die Oberfläche erreichbar. `FireTvViewModel` hat `WirelessHost`, `WirelessPort`, `PairingPort`, `PairingCode`, `WirelessStatus` und vier Befehle; der Kopplungscode wird nach dem Versuch aus dem Feld entfernt, Adresse/Port/Code werden weder gespeichert noch journalisiert, es gibt kein automatisches Verbinden oder Wiederverbinden. XAML-Abschnitt „Kabelloses ADB über WLAN“ mit Warnung zur Unverschlüsselung. Kriterien und Sicherheitsplan in `docs/meilensteine/M10-WLAN-ADB.md`.
- **Messstand 08.12.2026 (zweiter Teil, alles mit sichtbarer Ausgabe erhoben):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit + 29 Sicherheit + 1 UI); `scripts/test.ps1` **Exit 0**, **312 `PASS`/0 `FAIL`/1 `SKIP`** inklusive 16 Fire-TV-Tests; `dotnet format --verify-no-changes` Exit 0; Platzhalter-Check OK (90 Dateien, 0 Treffer).
- **Offen:** Live-Nachweis gegen echte Hardware für M9 (Installation, Pull, Push) und M10 (Umstellung, Kopplung, Verbinden) – es ist weiterhin kein Fire-TV angeschlossen. Vega OS bleibt dauerhaft ausgeschlossen.

## Stand 08.12.2026: M9 (Fire TV / ADB) umgesetzt, Live-Nachweis mit Gerät offen

- **Neu umgesetzt (08.12.2026):** Arbeitspaket **M9 „Fire TV / ADB“** – Kern in `src/Kodimans.Core/FireTv/` (Werkzeugsuche, Versionsprüfung, Geräteliste, Geräteklassifizierung, APK-Inspektor, Installationsauswertung, Sicherung und Wiederherstellung über ADB), Oberflächenseite „Fire TV (ADB)“ mit `FireTvViewModel`, eigenes Testprojekt `tests/Kodimans.FireTv.Tests` (12 Tests, u. a. Backup-/Restore-Ablauf mit simuliertem `adb`), Kriterien und Sicherheitsplan in `docs/meilensteine/M9-FireTV-ADB.md`.
- **Harte Grenze:** Fire OS (Android) wird unterstützt; **Vega OS** (Fire TV Stick 4K Select / Stick HD 2026) bietet kein ADB und wird abgelehnt. ADB wird weder gebündelt noch heruntergeladen.
- **Messstand 08.12.2026:** Release-Build 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.slnx` 303 Tests (273 Unit + 29 Sicherheit + 1 UI) bestanden; `scripts/test.ps1` Exit 0 inklusive der 12 Fire-Tv-Tests; `dotnet format --verify-no-changes` ohne Befund; Platzhalter-Check OK (89 Dateien, 0 Treffer).
- **Live-Stand ADB:** `adb.exe` der Platform-Tools gefunden (Version 1.0.41), `adb devices` liefert **0 Geräte** – es war kein Fire TV angeschlossen. Paarung, Installation, Pull und Push sind daher nur gegen den deterministischen Testrunner belegt, **nicht** gegen Hardware. Diese Lücke ist in `M9-FireTV-ADB.md` ausdrücklich benannt.
- **Nächster Schritt:** Mit angeschlossenem Fire-TV-Gerät (Developer Mode + USB-Debugging) den Live-Nachweis führen: Geräteliste, Eigenschaften, APK-Installation, Sicherung (Pull) und Wiederherstellung (Push mit vorheriger Sicherung) – Ergebnis mit Datum in `M9-FireTV-ADB.md` und `docs/reports/TEST-REPORT.md` nachtragen.

## Stand 07.12.2026: M8 abgenommen, Version 0.1.0

- **Abgenommen am 07.12.2026 durch `Kodiman_Himself`:** M1 (`M1-ABNAHME.md`), M2 (`M2-ABNAHME.md`), M3 (`M3-ABNAHME.md`), M4 (`M4-ABNAHME.md`), M5, M6 (`M6-ABNAHME.md`), M7 und M8 (`M8-ABNAHME.md`, alle M8-1 … M8-9 „erfüllt“). Übersicht: `docs/meilensteine/README.md`.
- **Sicherheitstests echt:** `tests/Kodimans.SecurityTests` hat 29 Tests (Zip-Slip/Pfadgrenzen, DTD-/Entity-Verbot, Geheimnis-Leck, Schreibwächter, keine Verbindung ohne Benutzeraktion) gegen die echten Produktionstypen, ohne Mocks.
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 Tests (273 Unit + 29 Sicherheit + 1 UI) bestanden, 0 Fehler; `scripts/test.ps1` 286 `PASS`/0 `FAIL`/5 `SKIP`, Exit 0; `dotnet format --verify-no-changes` ohne Befund; Platzhalter-Check OK (72 Dateien, 0 Treffer).
- **README erweitert:** Systemvoraussetzungen, Installation/Deinstallation, Auslieferungsentscheidung (unsignierter MSI-Installer, keine Signatur/kein Auto-Update, mit Rollback) und benannte Screenreader-Einschränkung; Detailentscheidung in `docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 4.
- **Installer (MSI) ergänzt (07.12.2026):** `installer/Kodimans.Kodi.Tool.wxs` + `scripts/build-installer.ps1` (WiX v4+, self-contained `win-x64`, per-machine nach `Program Files`, Startmenü, `MajorUpgrade`). Ergebnis `artifacts/installer/Kodimans.Kodi.Tool-0.1.0-x64.msi` (~51 MB). `wix msi validate` Exit 0; administrative Extraktion 258 Dateien inkl. `Kodimans.App.exe`. Install-Helfer `scripts/install.ps1` (absoluter Pfad + Admin-Abfrage). Codesignatur/Auto-Update weiterhin abgelehnt.
- **Startmenü-Verknüpfung der MSI repariert (07.12.2026):** MSI installierte Dateien und ARP-Eintrag, aber keine `.lnk`. Grund: per-machine (`ALLUSERS=1`) biegt `ProgramMenuFolder` auf das All-Users-Startmenü um; die per-user-Shortcut-Komponente (`HKCU`) wird dadurch nur teilweise installiert (ICE57). Fix: Verknüpfung jetzt über explizites Benutzerprofil `AppDataFolder`→`Microsoft\Windows\Start Menu\Programs` mit `HKCU`-KeyPath und `RemoveFolder` (ICE64); `wix msi validate` Exit 0 (Hinweise ICE61/ICE91 akzeptiert). Shortcut erscheint im Startmenü des installierenden Benutzers. Build: `artifacts/installer/Kodimans.Kodi.Tool-0.1.0-x64-startmenue-fix.msi`.

- **Dokumentierte Release-Einschränkungen (keine Blocker):** kein Screenreader-Hörtest; nur Windows 11 x64; keine bewiesene authentifizierte WebSocket-Sitzung; keine umfassende RPC-Fähigkeitsprüfung; kein Linux-Live-Nachweis (kein WSL/Docker in dieser Umgebung).
- **Nächster Schritt:** Neue Arbeitspakete nur mit eigenem Kriterien- und Sicherheitsplan starten; dieser Stand ist versioniert (Commit mit Betreff „M8 abnehmen“).



## Repository- und Buildzustand nach Commit `afd5f20`

**Messstand:** 2026-12-06, im Arbeitsbaum nach Commit `afd5f20`. Alle Zahlen sind an diesem Stand erhoben und nicht fortgeschrieben; die jeweils zugrunde liegende Erhebung ist genannt.

### Commit

- `afd5f209fba8181c0141e1d43aefd751a948a003` (Kurzform `afd5f20`) – Betreff: `Arbeitsstand mit echten Quellen versionieren und Build-Test-Gruen sichern`
- Commit-Zeitpunkt: 2026-12-06 14:24:23 +0100
- Eltern-Commit: `811a53d5c1e14ddfce630f2c8112cd5fb50ecfb3` – Betreff: `Geräteprofile und Wiedergabestatus ergänzen`, 2026-12-06 10:15:03
- Diffstat: `31 files changed, 1160 insertions(+), 11 deletions(-)`
- `git status --porcelain` im Messstand: **1 Zeile** – ` M FORTSETZUNG.md`, weil diese Überarbeitung zu diesem Zeitpunkt noch nicht committet war. Über den Zustand unmittelbar nach Commit `afd5f20` sagt das nichts aus; ein damals sauberer Arbeitsbaum ist nicht belegt und wird hier nicht behauptet.

### Versionierter Bestand

- Getrackte Dateien gesamt: 102 – davon 16 im Wurzelverzeichnis und 86 in Unterverzeichnissen (16 + 86 = 102; Ermittlung: `git ls-tree -r --name-only HEAD`)
- C#-Quellen: 48 getrackte `.cs`-Dateien, davon **11** unter `tests/` – zehn `Program.cs` der Testprogramme und `Kodimans.UITests/AppLaunchTests.cs`
- Unter `tests/` sind 28 getrackte Einträge versioniert (Ermittlung: `git ls-tree -r --name-only HEAD`)
- Zwei Projektmappendateien sind versioniert, beide mit LF im Blob und CRLF im Arbeitsbaum:
  - `KodimansAllInOne.slnx` – 121 Byte (Blob) / 126 Byte (Arbeitsbaum), 5 Zeilen; enthält ausschließlich `src/Kodimans.Core/Kodimans.Core.csproj`
  - `KodimansAllInOne.sln` – 16 818 Byte (Blob) / 17 039 Byte (Arbeitsbaum), 221 Zeilen; enthält 13 Projekte (3 unter `src/`, 10 unter `tests/`) in zwei Ordnern

### Arbeitsverzeichnis (nicht versioniert)

- Wurzel: 79 Dateien, 14 Verzeichnisse (inklusive `.git`; ohne das versteckte `.git` sind es 13)
- Verzeichnisse im Wurzelverzeichnis: `.dotnet-local`, `.git`, `.inventory`, `.vscode`, `artifacts`, `assets`, `builds`, `docs`, `scripts`, `src`, `test-environment`, `testdata`, `tests`, `tool`
- `artifacts/`: 2 Einträge auf oberster Ebene, 374 Dateien insgesamt
- Nicht vorhanden im Wurzelverzeichnis: `build/`, `dist/`, `bin/`, `obj/`. Ein Verzeichnis `builds/` existiert und ist davon zu unterscheiden.
- `git status --ignored --porcelain`: 109 ignorierte Einträge im Messstand (frühere Erhebung derselben Sitzung: 107). Die Zahl ist flüchtig, weil jeder Build `bin/`- und `obj/`-Verzeichnisse erzeugt; inhaltlich überwiegen Reste früherer Sitzungen (`_*.txt`, `state*.txt`, `*.log`) sowie Build-Ausgaben (`src/**/obj/`, `src/**/bin/`, `tests/**/obj/`, `tests/**/bin/`)
- `.gitignore`: 47 Zeilen, davon 44 aktive Muster (drei Leer- oder Kommentarzeilen)

### Dokumentationsdatei `FORTSETZUNG.md`

- Fassung von Commit `afd5f20` (`git show afd5f20:FORTSETZUNG.md`): 25 516 Byte, 133 Zeilen, 1 H1, 16 H2, 0 H3, 43 Treffer auf `Kodi`
- Arbeitsbaum nach dieser Überarbeitung: reine LF-Zeilenenden, kein BOM, genau 1 H1. Größen- und Abschnittszahlen des Arbeitsbaums werden hier bewusst nicht genannt, weil sie sich mit jeder weiteren Textänderung verschieben; die oben genannten Zahlen der Fassung von `afd5f20` sind über den genannten `git show`-Aufruf reproduzierbar.
- Das Wort `Commit` kam in der versionierten Fassung nicht vor (0 Treffer); dieser Abschnitt führt es – zusammen mit dem Kurz-Hash `afd5f20` – erstmals ein

### Build- und Prüfnachweis

- `dotnet build KodimansAllInOne.sln -c Release` (SDK 10.0.404): Exit 0, 0 Warnungen, 0 Fehler über alle 13 Projekte.
- `dotnet test` über `KodimansAllInOne.sln` oder `KodimansAllInOne.slnx` führt **keine** Tests aus: Die zehn unter `tests/` eingetragenen Projekte sind Konsolenprogramme (`OutputType=Exe`, ohne `Microsoft.NET.Test.Sdk`) mit je einer `Program.cs`. `dotnet test` baut sie nur und endet mit Exit 0, ohne ein Testergebnis zu melden – Exit 0 ist hier **kein** Testnachweis.
- Echte Testausführung: `dotnet test tests/Kodimans.UITests` (xunit) meldet `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1`. Die xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests` und `Kodimans.SecurityTests` enthalten keine Testquelldateien; dort findet `dotnet test` keinen Test. Keines der vier xunit-Projekte ist in einer der beiden Projektmappendateien eingetragen.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes`: Exit 2 mit 45 WHITESPACE-Befunden in vier Dateien – `src/Kodimans.Core/Networking/KodiJsonRpcProbe.cs`, `src/Kodimans.Core/RemoteControl/KodiNavigationHttpTransport.cs`, `src/Kodimans.Core/RemoteControl/KodiPlaybackControlClient.cs`, `src/Kodimans.Core/RemoteControl/KodiPlaybackStatusClient.cs`. Die Formatierung ist damit nicht konform.

### Grenzen dieser Messung

- Erhoben wurden Bestands-, Git-, Build-, Test- und Formatdaten. Ein Release wurde nicht erzeugt; eine Release-Abnahme fand nicht statt.
- Im Arbeitsablauf traten zwei Auffälligkeiten auf: eine Löschung vor der Bestandsaufnahme und eine `--stdin`-Anomalie. Beide sind hier als Abweichung dokumentiert und **nicht** behoben.
- Mit diesem Abschnitt ist keine Aussage über Release-Reife verbunden.

## Ergänzung: Geräteprofile, Wiedergabestatus und Restore-Vorschau (06.12.2026)

Die Netzwerkseite kann Geräteprofile ausdrücklich speichern, laden, übernehmen und entfernen. Gespeichert werden ID, Name und validierte HTTP(S)-Adresse, keine gesonderten Zugangsdaten. Ein Profilwechsel leert das Passwortfeld und verwirft Verbindungs- und Fähigkeitsnachweise; es erfolgt keine automatische Verbindung. Der Speicher ist begrenzt und verwendet eine temporäre Datei; Reparse-Prüfungen sind nicht atomar, mehrere parallel schreibende Instanzen nicht koordiniert.

Die Wiedergabeabfrage ist explizit und lesend; sie unterscheidet keine aktiven Player von Fehlern und zeigt nur begrenzte Typ-, Zeit- und Fortschrittswerte, keine Titel oder Pfade. Kein Polling oder Playback-Steuerung. Ein echter Kodi-21.3-Test bestätigte den Zustand ohne aktiven Player; ein aktiver Player und die UI Ende zu Ende mit Kodi wurden noch nicht geprüft. Kodi beendet, ursprüngliche Testeinstellungen wiederhergestellt und Webserver deaktiviert.

Die Restore-Vorschau aggregiert ausschließlich übergebene Metadaten ohne Dateizugriff. Sie ist nicht an Archiv-Snapshot oder Ziel gebunden, prüft keine Authentizität und autorisiert keine Wiederherstellung. Für Restore fehlen insbesondere gegen Verzeichnisaustausch abgesicherte handlegebundene Zugriffe, sichere Snapshot-Bindung, Konsistenzprüfung laufender Datenbanken, Staging, Rollback/Crash-Recovery und Sicherheitsabnahme.

Der erste vollständige Build scheiterte an einem Compilerfehler in einem neuen Geräteprofiltest; nach Korrektur bestanden isolierter Release-Build und zehn Testprogramme mit 0 Warnungen/Fehlern. Fünf symbolische Linktests wurden übersprungen. Die Geräte- und Statusseite wurde im Ausgangszustand visuell geprüft; Speicherung und Statusablauf wurden automatisiert mit Testdoubles, nicht interaktiv gegen Kodi geprüft. Alle M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: Archivprüfung und Navigation (06.12.2026)

Der eingeschränkte Add-on-Backup-Prüfer liest explizit geöffnete Archive ohne Extraktion, begrenzt Eingabe und Erweiterung und prüft Manifest, Dateinamen, Duplikate, zusätzliche Einträge, Größen und SHA-256 der Inhalte. Er belegt weder Authentizität noch eine sichere Wiederherstellung; der Aufrufer muss einen sicher geöffneten, stabilen Stream bereitstellen. Vollständiges Backup/Restore fehlt.

M7 enthält einen HTTP-Transport und eine Oberfläche für acht feste Navigationsmethoden. Nach explizitem Ping und gesonderter Fähigkeitenprüfung werden Aktionen einzeln freigegeben. Vor jedem Befehl werden Berechtigung und Methodenbeschreibung erneut geprüft; nach einem verlorenen Ergebnis bleibt der Ausgang ungewiss, es gibt keine automatische Wiederholung. Bei aktivierter Anmeldung muss das Passwort für jede Aktion neu eingegeben werden. Fähigkeitsprüfung und Aktion sind nicht atomar. Playback, Geräteverwaltung und vollständige Fernbedienung fehlen.

Ein echter Test gegen die portable Kodi-21.3-Testinstallation zeigte zuerst, dass Kodi `Navigate` statt `navigate` liefert; vor Korrektur wurde kein Navigationsbefehl gesendet. Der Parser akzeptiert jetzt beide Formen und lehnt widersprüchliche Werte ab. Beim erneuten Test wurden Berechtigung und Methode nachgewiesen und `Input.Up` mit `OK` beantwortet. Kodi wurde beendet und die ursprüngliche Konfiguration wiederhergestellt; Webserver anschließend deaktiviert. Die Bestätigung belegt eine RPC-Antwort, nicht visuelle Prüfung der Bedienwirkung.

Der Dateisystem-Provider wird auch von Profil- und XML-Prüfung verwendet; der Detector und andere Analysen nutzen weiterhin direkt System.IO. Shell und Detector geben keine rohen Ausnahmeinhalte mehr aus; angezeigte Pfade können trotzdem sensible Informationen enthalten. Isolierter Release-Build und neun Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Die Navigationsoberfläche wurde im Ausgangszustand mit deaktivierten Aktionen visuell geprüft; der geringe Kontrast der Anmeldebeschriftung wurde korrigiert, erneut gebaut und visuell geprüft. Die Oberfläche selbst wurde nicht Ende zu Ende mit laufendem Kodi getestet. M1/M2 sowie vollständige Diagnose, Backup/Restore, Fernsteuerung und Release bleiben offen.

## Ergänzung: Authentifizierung, Kodi-Livetest und Sicherheitsprüfung (06.12.2026)

Die manuelle Verbindung unterstützt optional HTTP Basic für eine einzelne Ping-Anfrage. Zugangsdaten werden nicht dauerhaft gespeichert, das Passwortfeld beim Testaufruf geleert; während der Anfrage liegen verwaltete Strings und Header temporär im Prozessspeicher. Die Oberfläche warnt, dass HTTP Zugangsdaten unverschlüsselt überträgt. Keine Discovery, dauerhaften Geräteprofile oder WebSocket-Integration.

Echter lokaler Integrationstest mit der ausdrücklich freigegebenen portablen Kodi-21.3-Testinstallation: kurzzeitig Webserver mit zufälligen Testzugangsdaten auf 127.0.0.1 angesprochen; ohne Anmeldung und mit falschem Passwort Zugriff verweigert, mit Testdaten JSON-RPC-Pong erhalten. Kodi beendet, ursprüngliche guisettings.xml wiederhergestellt und deaktivierter Webserver überprüft. Andere Testdaten können durch den Kodi-Start geändert worden sein; produktive Kodi-Daten wurden nicht verändert.

M5 vergleicht numerische Punkt-Mindestversionen bei eindeutigen IDs konservativ; andere Kodi-Versionsvarianten bleiben unbekannt. M6 enthält zusätzlich einen nicht in die Oberfläche integrierten Writer für ausdrücklich gewählte addon.xml-Dateien außerhalb userdata. Er sichert keine vollständige Installation, prüft Inhalte nicht auf Geheimnisse und garantiert keine atomare Reparse-Grenze. Backup/Restore bleiben für die Abnahme unvollständig.

Serieller isolierter Release-Build und acht Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Eine begrenzte Security-Quellprüfung untersuchte insbesondere Netzwerk/Anmeldung und Backup, fand dort keinen aktuell erreichbaren bestätigten Befund; die nicht atomare Backup-Pfadprüfung bleibt vor Einbindung offen. Der Scan umfasst nicht vollständig alle Module und ist keine Sicherheits- oder Releaseabnahme. Scan-ID 652a3933-d710-4281-98ef-f82709f0e944. M1/M2 sowie vollständige Diagnose, Add-on-Prüfung, Backup/Restore, Fernsteuerung und Release bleiben offen.

## Ergänzung: Dateisystem, Diagnose, Add-ons und Manifest (06.12.2026)

M2: Ein austauschbarer lesender Dateisystem-Provider wird zunächst in der Quellenanalyse verwendet; andere Analysatoren verwenden weiter System.IO. Testdoubles simulieren fehlende Dateien, verweigerten Zugriff und Reparse-Vorfahren. Das Add-on-Inventar prüft Vorfahren nun ebenfalls von der Wurzel abwärts. Reparse-Prüfungen bleiben nicht atomar.

M4: Die Logübersicht ordnet erkannte Warnungs-, Fehler- und Fatalmarker mit den typisierten Regeln ein. Ein Nullbefund ist kein Gesundheitsurteil; ungelesene Formate und Dateiteile bleiben Einschränkungen.

M5: Ein begrenzter Abhängigkeitsgraph ist in das lokale Inventar eingebunden. Er unterscheidet optionale und erforderliche sowie nicht im Benutzerinventar zugeordnete und mehrdeutige Kanten und zeigt zyklische Gruppen. Das Benutzerinventar enthält nicht alle Kodi-System-Add-ons; Aktivierung, Versionen und vollständige Abhängigkeiten sind nicht geprüft. Keine Installationen oder Reparaturen.

M6: Eine reine Manifestvalidierung prüft Versionsnummer, Begrenzungen, SHA-256-Format und restriktive Windows-Archivpfade einschließlich Traversal, ADS, Reservenamen, Duplikaten und Datei-/Verzeichniskollisionen. Leere Dateien sind erlaubt. Sie liest keine Archive und verifiziert weder Dateiinhalte, Prüfsummen, Authentizität noch Extraktionspfade; Backup und Restore bleiben nicht implementiert.

Serieller isolierter Release-Build und acht Testprogramme bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen. Die neuen UI-Ergebnisse wurden automatisiert mit Testdoubles geprüft, nicht interaktiv gegen Kodi. Keine Kodi-Daten verändert. Alle M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: M1-, M3- und M4-Grundlagen (06.12.2026)

M1: Ein begrenzter Ereignispuffer protokolliert App-Start und den Ablauf lokaler Scans mit festen Codes, Schweregrad und Zeitstempel im Speicher. Er enthält keine Pfade, Freitexte, Ausnahmeinhalte oder Zugangsdaten und wird nicht gespeichert oder übertragen. Ein umfassender Fehlerpfad, persistentes redigiertes Logging und die vollständige M1-Abnahme fehlen.

M3: Die neue Seite „Kodi-Verbindung“ bietet einen ausdrücklich gestarteten, abbrechbaren JSON-RPC-Ping an einen manuell angegebenen HTTP(S)-Endpunkt. Kein automatischer Scan, keine Zugangsdaten, keine Weiterleitungen, Cookies oder Proxy; die Antwort ist auf 64 KiB und fünf Sekunden begrenzt und muss JSON-RPC-Version, Request-ID und pong enthalten. Eine passende Antwort belegt weder Identität noch weitere Fähigkeiten. Authentifizierung, Geräteprofile, Discovery und WebSocket fehlen. Tests verwenden HTTP-Doubles; eine echte Kodi-Verbindung ist nicht nachgewiesen. Die UI wurde interaktiv geöffnet und die Ablehnung einer leeren Adresse überprüft; kein Netzwerkzugriff wurde ausgelöst.

M4: Eine reine Kernregel ordnet explizit übergebene Logzähler als begrenzte Beobachtungen ein. Keine Datei-/Netzwerkzugriffe, Ursachenbehauptungen, Gesundmeldung, Punktzahl oder Reparatur; die Regel ist noch nicht mit der Oberfläche verbunden. Eine vollständige Diagnoseengine fehlt.

Erster serieller Build scheiterte an gesperrten DLLs im regulären Ausgabeordner. `scripts/test.ps1` nutzt jetzt einen isolierten, Git-ignorierten Artefaktordner; der anschließende Release-Build und alle sechs Testprogramme bestanden mit 0 Warnungen/Fehlern. Fünf bisherige Reparse-Linktests wurden übersprungen, weil die Umgebung keine symbolischen Links erstellen konnte. Keine produktiven Kodi-Daten verändert. Alle Meilensteine M1–M8 bleiben unvollständig; kein Release.

## Ergänzung: Logübersicht (06.12.2026)

Der Explorer bietet eine explizit gestartete, abbrechbare, lesende Übersicht für `kodi.log` und `kodi.old.log` im erkannten Kodi-Datenstamm. Sie zählt ausschließlich erkannte Schweregradpräfixe im Kodi-21-Format, gibt keine Logzeilen aus und stellt keine Diagnose. Pro Datei werden höchstens die ersten 1 MiB und 10.000 Zeilen gelesen; bei Überschreitung oder erkennbarer Dateiänderung wird der Status als teilweise gelesen angezeigt. Andere Logformate werden nicht erfasst. Eine gleichzeitige Rotation oder Änderung ist nicht in allen Fällen erkennbar. Unterprofile ohne nachgewiesenen Datenstamm bleiben unzugeordnet. Die Best-Effort-Reparse-Prüfung ist nicht atomar. Ein Beispiel für das unterstützte Format: https://github.com/xbmc/xbmc/issues/26791 (abgerufen 06.12.2026).

Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen, weil die Umgebung keine Links erstellen konnte. Synthetische Tests prüfen beide Dateien, Präfixe, sensible Inhalte, Grenzwerte, fehlende Dateien, Abbruch, Deduplizierung und Dienstfehler. Interaktiver Test am portablen Kodi-Testprofil: kodi.log ausgewertet und fehlende kodi.old.log gemeldet, ohne Logzeilen anzuzeigen. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; kein Release.

## Ergänzung: Quellenstruktur (06.12.2026)

Der Explorer bietet eine explizite, abbrechbare, lesende Übersicht für `sources.xml`: direkte `source`-Elemente der bekannten Kategorien video, music, pictures, programs und files werden gezählt. Namen, Adressen und Zugangsdaten werden nicht ausgegeben. Unbekannte oder doppelte Kategorien und abweichende Strukturen kennzeichnet die Analyse als möglicherweise unvollständig; sie prüft weder Quelleninhalt noch Erreichbarkeit. Eingabe auf 4 MiB begrenzt, DTDs verboten, Reparse-Prüfung best effort und nicht atomar. Kodi-Dokumentation zum Format und möglichen Zugangsdaten: https://kodi.wiki/view/Sources.xml (abgerufen 06.12.2026).

Serieller Solution-Release-Build und drei Test-Harnesses bestanden, 0 Warnungen/Fehler; fünf symbolische Linktests wurden übersprungen, weil die Umgebung keine Links erstellen konnte. Synthetische Tests prüfen Zählung, abweichende Strukturen, Geheimnisschutz, Fehler, Größenlimit und Abbruch. In der Oberfläche wurde die Quellenaktion am portablen Testprofil geprüft; dort ist `sources.xml` nicht vorhanden und dieser Status wurde angezeigt. Die Anzeige vorhandener echter Quellen wurde nicht interaktiv geprüft. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; kein Release.

## Ergänzung: Ordnerauswahl und Pfadprüfung (06.12.2026)

Der Explorer sammelt mehrere ausdrücklich ausgewählte Ordner und prüft sie gemeinsam mit bekannten Standardorten. Einzelne Ordner oder die gesamte Auswahl lassen sich entfernen; Änderungen verwerfen frühere Ergebnisse. Während einer Prüfung ist die Auswahl gesperrt. Es findet keine automatische Laufwerks- oder Netzwerksuche statt. Die Auswahl wird nicht dauerhaft gespeichert.

Profil-, XML- und Größenanalyse prüfen Pfadkomponenten nun von der Wurzel zum Ziel auf bekannte Reparse Points. Dies bleibt eine nicht atomare Best-Effort-Prüfung; gleichzeitig ausgetauschte Pfade können nicht sicher ausgeschlossen werden.

Serieller Solution-Release-Build und alle drei Test-Harnesses bestanden, 0 Build-Warnungen und -Fehler. Neue Tests decken unter anderem mehrere Pfade, Duplikate, fehlende Pfade, Abbruch, Auswahländerungen und Ergebnisinvalidierung ab. Fünf Reparse-Tests wurden übersprungen, weil sich in der Umgebung keine symbolischen Links erstellen ließen. Am 06.12.2026 wurden in der Oberfläche zwei Ordner derselben portablen Testinstallation hinzugefügt, gemeinsam lesend geprüft und ein Eintrag entfernt; die Installation wurde einmal erkannt und alte Ergebnisse wurden gelöscht. Zwei tatsächlich getrennte Installationen wurden in der Oberfläche nicht geprüft. M1/M2 sowie M3–M8 bleiben offen; kein Release.

Stand 05.12.2026: frühe Entwicklungsfassung, kein Release. M0, M1 und M2 sind noch nicht vollständig abgenommen. Die vom Benutzer eingerichtete portable Kodi-21.3-Testinstallation liegt unter `test-environment/Kodi` und ist von Git ausgeschlossen. Sie wurde nur lesend geprüft.

## Implementiert

WPF-Shell mit Dashboard, Info, Local Explorer, Hell-/Dunkelmodus und lokaler Theme-Einstellung. Die Dienste für Erkennung, Größen- und Profilanalyse sowie Einstellungen werden beim Start über Schnittstellen manuell injiziert; Microsoft.Extensions.DependencyInjection ist nicht eingebunden. Der Explorer erkennt Standard-, portable und bekannte Store-Datenpfade anhand von Indizien, zeigt Metadaten und Prozessstatus mit Einschränkungen und erlaubt explizit gestartete, abbrechbare Größen- und Profilanalysen. Die Profilanalyse liest nur Profil-ID und Name aus `profiles.xml`; DTDs sind verboten, Eingabe und Ausgabe begrenzt. Keine Sperrcodes oder Profilpfade werden daraus ausgegeben. Quelle zum Dateiformat: https://kodi.wiki/view/Profiles .

Das Capability-Modell ist noch nicht mit Geräten oder UI integriert. Dateimerkmale belegen Identität und Integrität nicht. Die Store-App selbst und ihre Version werden nicht nachgewiesen. Reparse-Prüfungen sind nicht atomar und können bei gleichzeitigem Austausch nicht als starke Pfadgrenze gelten.

## Prüfungen und offene Aufgaben

Serieller Solution-Release-Build und beide Test-Harnesses bestanden: 33 Prüfungen, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Abschließender App-Build nach deutscher Statusanzeige bestanden. UI-End-to-End: portable Installation ausgewählt, Kodi 21.3 und Größen angezeigt; zusätzlich Profilübersicht des echten Testprofils erfolgreich angezeigt. Deutsche Statusbezeichnung nachträglich gebaut, noch nicht erneut interaktiv geprüft. UI-Abbruch, DPI und Kontrast, echte Store-Erkennung und Test von Reparse Points in einer geeigneten Umgebung bleiben offen. Echte LAN-Verbindung, JSON-RPC, Backup und Fernsteuerung nicht implementiert/getestet.

Nächste Schritte: M1 vervollständigen und injizierte Dienste gezielt automatisiert testen; M2 um weitere Akzeptanzkriterien und Fehlerfälle erweitern. Anschließend M3 bis M8 nach Master-Prompt umsetzen, Sicherheits- und Releasekriterien berücksichtigen. Keine produktiven Kodi-Daten verändern. Der vollständige Verlauf steht in CHANGELOG.md und docs/reports/TEST-REPORT.md.

## Ergänzung: XML-Prüfung und App-Diensttests

05.12.2026: Der Explorer bietet eine explizite, abbrechbare XML-Syntaxprüfung für sechs bekannte Konfigurationsdateien. Sie ist lesend, beschränkt Dateigröße, verbietet DTD und externe Entitäten und gibt weder XML-Inhalte noch Parserausnahmen aus. Eine gültige Syntax belegt keine korrekte Kodi-Konfiguration. Bekannte Reparse-Points im Dateipfad werden best effort ausgeschlossen; die Prüfung ist nicht atomar.

Ein Review fand, dass verschachtelte XML-Elemente im Profilnamen Sperrdaten hätten einschleusen können. Profilnamen und -IDs mit verschachtelten Elementen werden nun verworfen; Vorfahren werden auf Reparse-Points geprüft. Die isolierte Regression und XML-Sicherheitsprüfungen bestehen.

Serieller Solution-Build: bestanden, 0 Warnungen/Fehler. 43 automatisierte Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Link-Erstellungsrecht übersprungen. Neuer App-Dienst-Harness prüft Scan, Größenwiederholung, Fehlerzustand, laufenden Abbruch und Profilanzeige mit Testdoubles. Die XML-Syntaxprüfung wurde über die Oberfläche an der portablen Kodi-21.3-Testinstallation lesend ausgeführt; guisettings.xml und profiles.xml wurden als syntaktisch gültig erkannt, vier weitere Dateien waren nicht vorhanden. Keine Kodi-Daten verändert.

Weiter offen: M1/M2 vollständig abnehmen, u. a. interaktiven Abbruch, Theme-/DPI-/Kontrast- und echte Store-Tests sowie Reparse-Tests in geeigneter Umgebung. Danach M3–M8 implementieren; Netzwerk, Diagnoseengine, Backup, Restore und Fernsteuerung sind nicht fertig.

## Ergänzung: Add-on-Inventar und Bedienbarkeit

05.12.2026: Ein explizit gestartetes lesendes Inventar erfasst aus dem nachgewiesenen lokalen Benutzer-Add-on-Verzeichnis IDs, Versionen und Importmetadaten. Die Oberfläche zeigt maximal 200 Einträge und nur die Anzahl der Abhängigkeiten. Ein vollständiger Dependency Doctor, Kodi-System-Add-ons, Aktivierungszustand und Kodi-API-Abgleich fehlen; die Anzeige stellt die Daten nicht als vollständigen Kodi-Bestand dar. DTDs sind verboten, Manifestgröße und Eintragszahlen begrenzt, Add-ons werden nicht ausgeführt. Bekannte Reparse-Points werden best effort ausgeschlossen, ohne atomare Garantie.

Die Oberfläche hat eine scrollbarere Navigation und sichtbare Fokus-/deaktivierte Zustände. Heller und dunkler Modus wurden interaktiv umgeschaltet; nach visueller Prüfung wurde die abgeschnittene Theme-Beschriftung gekürzt und gebaut, aber nicht erneut visuell geprüft. DPI-Skalierung und kleines Fenster sind nicht nachgewiesen. Auf langsamen Netzwerkpfaden laufen Profil- und XML-Prüfungen nun außerhalb des UI-Threads; ein bereits blockierter Betriebssystemzugriff ist dennoch nicht garantiert unmittelbar abbrechbar.

Solution-Release-Build und Tests: 51 bestanden, zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen; 0 Build-Warnungen/-Fehler. Abschließender App-Build nach Textkürzung bestanden. UI-Test mit portabler Kodi-21.3-Installation: acht lokale Add-ons gelesen, keine Kodi-Daten verändert. Weiterhin offen: M1/M2 vollständig abnehmen, zugriffsgeschützte/Store-/Reparse-/DPI-/interaktive Abbruchfälle, unbekannte Installation getrennt darstellen und volle M3–M8 implementieren.

## Ergänzung: Programm ohne Profil und Fehlerfälle

05.12.2026: Die Erkennung kann ein ausdrücklich gewähltes Programmverzeichnis beziehungsweise API-seitig kodi.exe als InstallationOnly ausweisen, wenn kein Benutzerprofil zugeordnet werden kann. UserDataDirectory ist dann null; ein separat gefundenes Profil bleibt getrennt. Datenabhängige UI-Aktionen sind ohne nachgewiesenen Pfad deaktiviert. Die Ordnerauswahl der UI wählt weiterhin Verzeichnisse, nicht einzelne EXE-Dateien. Dateiname und Metadaten verifizieren keine Identität.

Die Add-on-Inventarisierung markiert nicht eingeordnete Verzeichnisse ohne addon.xml und fehlende Versionsangaben; Anzeige benennt ausdrücklich, dass System-Add-ons, Aktivierung und Kompatibilität ungeprüft sind. Kodi-Versionsregeln sind nicht implementiert; die eigene Validierung kann Varianten auslassen. Quellen: https://kodi.wiki/view/Addon.xml und https://github.com/xbmc/addon-check/blob/master/kodi_addon_checker/check_dependencies.py .

Serieller Solution-Build bestanden, 0 Warnungen/Fehler. 58 automatisierte Prüfungen bestanden; zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen. Zusätzliche Testdoubles prüfen laufenden Abbruch und Fehler von XML-/Add-on-Diensten. Die neue InstallationOnly-UI wurde nur mit Testdoubles geprüft, nicht interaktiv gegen echte getrennte Profile. Weiterhin bleiben M1/M2 und M3–M8 offen; Release blockiert.

## Ergänzung: Fähigkeiten und Mehrfachinstallationen

05.12.2026: Die lokale Scanansicht zeigt pro Eintrag eine vorsichtige Fähigkeits-Momentaufnahme: gelesene Versionsmetadaten, ungeprüften Profil-/Netzwerkzugriff und in der App nicht implementiertes Backup/Restore. Dies belegt weder Kodi-Identität noch Gerätefähigkeiten; eine dynamische RPC-Fähigkeitsermittlung fehlt. Bei Mehrfachauswahl werden reine Datenverzeichnisse dedupliziert, wenn derselbe Datenpfad schon einer Programm- oder Store-Erkennung zugeordnet ist. Unterschiedliche Programme bleiben getrennt. Teilen mehrere Standardprogramme ein vermutetes Profil, wird die ungeklärte Zuordnung gesondert gemeldet. Gleiche Folgeprüfungen laufen pro Datenpfad nur einmal; Größenpfade berücksichtigen Userdata, Add-ons und Thumbnails.

Serieller Solution-Build und drei Test-Harnesses bestanden: 66 Prüfungen bestanden, zwei Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen; 0 Build-Warnungen/-Fehler. Tests decken mehrere portable Installationen, Reihenfolge gemischter Auswahl, mehrdeutige Standardprofile und deduplizierte Folgeaktionen ab. Die neue Fähigkeitsansicht wurde über die Oberfläche an der portablen Kodi-21.3-Testinstallation geprüft. Kodi-Dateien wurden nicht geändert. Direkt ausgewählte Unterprofile, echte Store-/Reparse-/DPI-/interaktive Abbruchfälle und vollständige M1/M2 sowie M3–M8 bleiben offen.

## Ergänzung: Unterprofile und Pfadnormalisierung

05.12.2026: Ausdrücklich gewählte Verzeichnisse in der Struktur `userdata/profiles/<Name>` können anhand eines vorhandenen profiles.xml im Hauptprofil und eines lokalen guisettings.xml- oder sources.xml-Merkmals als Unterprofil erkannt werden. Registrierung, aktives Profil und Programmzuordnung bleiben ausdrücklich ungeprüft; abweichend angelegte Profile oder Profile ohne diese Merkmale bleiben unerkannt. Das Unterprofil wird lesend behandelt, ohne gemeinsame Add-on- oder Datenbankpfade abzuleiten. Eine Hauptprofilübersicht wird für allein erkannte Unterprofile nicht angeboten. Reparse-Prüfung ist nicht atomar.

Lexikalisch gleiche Pfade mit/ohne abschließenden Separator werden für Installationserkennung und Folgeaktionen gleich behandelt. Junctions/Hardlinks oder andere physische Alias-Pfade werden nicht auf Identität geprüft. Die Fähigkeitsanzeige bleibt eine Scan-Momentaufnahme und wird durch Folgeprüfungen nicht automatisch aktualisiert.

Serieller Solution-Build bestanden, 0 Warnungen/Fehler. Erster Testlauf: zwei synthetische Unterprofil-Tests scheiterten wegen gemischter Pfadtrenner in Fixtures; nach Normalisierung der Fixture-Pfade wurden alle drei Harnesses erneut erfolgreich ausgeführt: 73 Prüfungen bestanden, zwei Reparse-Link-Prüfungen mangels Berechtigung übersprungen. Neue Tests decken gültige/ungültige Unterprofilstruktur, Abbruch, Separatorvarianten, getrennte Fähigkeiten und Mehrfach-Folgeanalysen ab. Keine echte Unterprofilinstallation oder UI für diese Änderung getestet. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: Pfadverweise und UI-Status

05.12.2026: Die Installationserkennung kontrolliert ausgewählte Programm-, Daten- und Store-Pfade sowie deren Komponenten und Marker best effort auf Reparse Points und meldet ausgelassene Pfade. Dies ist wegen möglicher Änderungen zwischen Prüfung und Nutzung keine atomare Sicherheitsgrenze. Drei neue isolierte Reparse-Tests wurden ergänzt, konnten aber mangels Link-Erstellungsrecht nicht ausgeführt werden. Der Accessibility-Name des Prüfstatus ist nun an den aktuellen Status gebunden; der Ausgangsstatus war im UI-Automation-Baum sichtbar, ein Screenreader-Test fehlt.

Serieller Solution-Build bestanden, 0 Warnungen/Fehler; 73 automatisierte Prüfungen bestanden, fünf Reparse-Link-Prüfungen wegen fehlendem Recht übersprungen. Ein Versuch, das App-Fenster interaktiv zu verkleinern, hat die Größe nicht nachweislich verändert; kleines Fenster/DPI bleiben ungeprüft. Statisches UI-Review nennt fehlende Windows-Hochkontrast-Unterstützung, feste Mindestbreite und mögliche abgeschnittene Sidebar-Texte bei hoher Skalierung als offene Punkte. Keine Kodi-Daten verändert. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: Berichteter CS0246 ist kein Codedefekt

06.12.2026: Ein berichteter Compilerfehler CS0246 („Der Typ- oder Namespacename 'KodiVersion' wurde nicht gefunden", gemeldet für `src/Kodimans.Core/Infrastructure/KodiDevice.cs:48`) wurde untersucht und als Umgebungsbefund, nicht als Quelltextfehler eingestuft. `KodiDevice.cs` liegt im Namespace `Kodimans.Core.Domain`; der Typ `KodiVersion` wird in `src/Kodimans.Core/Domain/KodiVersion.cs` im selben Namespace deklariert, daher ist weder ein `using` noch eine Projektverweisänderung erforderlich. In `HEAD` (`1b34c11`) ist `KodiVersion.cs` nachweislich versioniert (`git ls-files` / `git grep`); der Arbeitsbaum ist unverändert (`git status` clean).

Die Fehlerursache liegt in den mitgelieferten Statusaufzeichnungen `.r10.txt` und `.r22.txt`: Beide enthalten übereinstimmend die Zeile `?? src/Kodimans.Core/Domain/KodiVersion.cs`, sind also ältere `git status`-Ausgaben aus der Zeit vor Commit `afd5f20`, in dem die Datei erstmals erfasst wurde. Ein Arbeitsstand, der vor diesem Commit ausgecheckt wurde, enthält die Datei nicht und erzeugt CS0246 reproduzierbar. Abhilfe ist ausschließlich das Aktualisieren des Arbeitsstands (`git pull` beziehungsweise Sicherstellen, dass `src/Kodimans.Core/Domain/KodiVersion.cs` vorhanden und getrackt ist); eine Codeänderung ist nicht angezeigt und wurde nicht vorgenommen.

Verifikation am aktuellen Stand: `Kodimans.Core` und alle 13 Projekte der Solution bauen in Release, ebenso die 11 Projekte außerhalb der Solution; ein erzwungener Rebuild (`-t:Rebuild`) über alle 24 `.csproj` endet mit 0 Fehlern und 0 Warnungen. Damit ist belegt, dass der gemeldete Fehler nicht aus dem versionierten Quelltext stammt. Es wurden keine Quelltextdateien und `START.md` nicht verändert; die Snapshots `.r10.txt`/`.r22.txt` bleiben als historische Aufzeichnung erhalten. M1/M2 sowie M3–M8 bleiben offen; Release blockiert.

## Ergänzung: CS0246 nicht reproduzierbar, echter Testfehler behoben (06.12.2026)

06.12.2026: Der als Arbeitsauftrag gemeldete Compilerfehler CS0246 („Der Typ- oder Namespacename 'KodiVersion' wurde nicht gefunden") in `src/Kodimans.Core/Domain/KodiDevice.cs` tritt am Stand `1b34c11` nicht auf. `KodiDevice.cs` deklariert den Namespace `Kodimans.Core.Domain` und nutzt `KodiVersion` ausschließlich in Zeile 48 (`public KodiVersion Version { get; init; } = KodiVersion.Zero;`); der Typ wird in `src/Kodimans.Core/Domain/KodiVersion.cs` im selben Namespace deklariert. `git grep -n KodiVersion` liefert genau diese beiden Dateien, `Kodimans.Core.csproj` enthält keine Compile-Filter. Ein erzwungener Rebuild von `Kodimans.Core` in Release endet mit 0 Warnungen und 0 Fehlern. Ein zusätzliches `using` oder eine sonstige Codeänderung in `KodiDevice.cs` wäre wirkungslos und wurde deshalb nicht vorgenommen; der frühere Befund aus dem Abschnitt „Berichteter CS0246 ist kein Codedefekt" bleibt damit bestätigt.

Der tatsächlich rote Punkt war `dotnet test`: `tests/Kodimans.UITests/AppLaunchTests.cs` suchte `Kodimans.App.exe` fest im Verzeichnis `src/Kodimans.App/bin/Debug`. In einem Release- oder `--artifacts-path`-Build existiert dieses Verzeichnis nicht; der Testlauf brach mit `System.IO.FileNotFoundException` ab (Fehler: 1, erfolgreich: 0). Das war ein Fehler der Testinfrastruktur, nicht der Anwendung.

Behoben: `FindAppExecutable` ermittelt das Projektverzeichnis durch Aufwärtssuche ab `AppContext.BaseDirectory` nach `KodimansAllInOne.sln` und durchsucht danach in fester Reihenfolge `src/Kodimans.App/bin/Debug`, `src/Kodimans.App/bin/Release` und `artifacts/test-run/bin/Kodimans.App` rekursiv nach der EXE. Fehlt jede Build-Ausgabe, nennt die Ausnahme alle gesuchten Pfade, statt stillschweigend zu überspringen. Der Test selbst prüft weiterhin nur, dass die Anwendung startet, ein Hauptfenster mit nicht leerem Titel zeigt, und dass sie wieder beendet wird; er wurde während des Laufs tatsächlich ausgeführt.

Nachweis nach der Änderung: `dotnet build KodimansAllInOne.sln -c Release --artifacts-path artifacts/test-run -m:1` endet mit 0 Warnungen und 0 Fehlern; `dotnet test tests/Kodimans.UITests/Kodimans.UITests.csproj -c Release` und dieselbe Prüfung zusätzlich mit `--artifacts-path artifacts/test-run` melden jeweils `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1` bei Exit 0; `scripts/test.ps1` über die zehn Konsolen-Testprogramme endet mit Exit 0, 184 `PASS`-Zeilen und 0 `FAIL`, wobei der Harness `Kodimans.LocalAccess.Tests` weiterhin 5 Reparse-Linktests überspringt, weil sich in dieser Umgebung keine symbolischen Links erstellen lassen. `dotnet test KodimansAllInOne.sln` endet mit Exit 0, führt aber weiterhin keine Tests aus (die eingetragenen Projekte sind Konsolenprogramme). `dotnet format KodimansAllInOne.slnx --verify-no-changes` bleibt mit Exit 2 und 45 WHITESPACE-Befunden in vier Dateien unverändert offen; das Projekt `Kodimans.UITests` ist formatkonform (Exit 0).

Es wurden keine Kodi-Installationen, Kodi-Konfigurationen oder produktiven Kodi-Daten verändert; nach dem Testlauf war kein `Kodimans.App`-Prozess mehr aktiv. Alle Meilensteine M1–M8 bleiben unvollständig; ein Release wurde nicht erzeugt und bleibt blockiert.



## Ergänzung: Solution-Vollständigkeit und Formatkonformität (06.12.2026)

06.12.2026: Beide Projektmappendateien enthielten nur einen Teil des Bestands. `KodimansAllInOne.sln` führte 13 von 24 `.csproj`; die sieben `src`-Projekte `Kodimans.AddonManager`, `Kodimans.Backup`, `Kodimans.Diagnostics`, `Kodimans.Infrastructure`, `Kodimans.KodiClient`, `Kodimans.Network` und `Kodimans.RemoteControl` sowie die vier xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests`, `Kodimans.SecurityTests` und `Kodimans.UITests` wurden von `dotnet build` über die Solution nicht erfasst. `KodimansAllInOne.slnx` enthielt ausschließlich `Kodimans.Core`, weshalb `dotnet format` nur dort prüfte.

Beide Dateien sind nun vollständig: je 24 Projektverweise (10 unter `src`, 14 unter `tests`), keine Duplikate, Ordnerzuordnung `src`/`tests` erhalten. Die `.sln` wurde per `dotnet sln add` geändert und blieb byte-strukturell unverändert (CRLF, eine BOM, 165 eingefügte Zeilen, 0 gelöschte). Die `.slnx` wuchs um 25 Zeilen. Ein `dotnet sln add` auf `tests` scheiterte zuerst an `tests/Fixtures`, das kein Projekt ist; die 14 Testprojekte wurden danach einzeln aufgenommen.

Formatierung: `dotnet format KodimansAllInOne.slnx --verify-no-changes` meldete nach der Erweiterung 365 WHITESPACE-Befunde (vorher 45, weil nur Core geprüft wurde) in 15 Dateien, Schwerpunkt `tests/Kodimans.App.Tests/Program.cs` mit 155 und `tests/Kodimans.LocalAccess.Tests/Program.cs` mit 87. Alle Befunde wurden mit `dotnet format whitespace` behoben (im Wesentlichen umgebrochene Lambda-Klammern und Einrückungen). Zeichengenauer Nachweis, dass nur Whitespace verändert wurde: Nach Entfernen aller Whitespace-Zeichen aus `git show HEAD:<datei>` und der Arbeitsdatei sind alle 15 Dateien identisch. `dotnet format KodimansAllInOne.slnx --verify-no-changes` endet jetzt mit Exit 0.

Messstand nach den Änderungen: `dotnet build KodimansAllInOne.sln -c Release -t:Rebuild --artifacts-path artifacts/test-run -m:1` baut 24 Projekte mit 0 Warnungen und 0 Fehlern (Exit 0). `dotnet test KodimansAllInOne.sln` führt erstmals einen echten Test aus: `Kodimans.UITests` meldet `Bestanden! : Fehler: 0, erfolgreich: 1, übersprungen: 0, gesamt: 1`, Exit 0; die drei xunit-Projekte `Kodimans.UnitTests`, `Kodimans.IntegrationTests` und `Kodimans.SecurityTests` enthalten weiterhin keine Testquelldateien. `scripts/test.ps1` endet mit Exit 0, 184 `PASS`-Zeilen und 0 `FAIL`; `Kodimans.LocalAccess.Tests` überspringt weiterhin 5 Reparse-Linktests, weil sich in dieser Umgebung keine symbolischen Links erstellen lassen.

Mit diesem Abschnitt sind die Angaben des vorherigen Abschnitts überholt, wonach `dotnet test KodimansAllInOne.sln` keine Tests ausführt und 45 Formulbefunde offen bleiben. Damit ist nur die Projekt- und Formatstruktur belegt, nicht die Release-Reife: Die Formatprüfung deckt ausschließlich Whitespace ab (Style- und Analyzer-Regeln sind nicht konfiguriert, es gibt keine `.editorconfig`), es wurde kein Release erzeugt, und produktive oder Test-Kodi-Daten wurden nicht verändert. Alle Meilensteine M1–M8 bleiben unvollständig; Release bleibt blockiert.


## Arbeitspaket A1: M3-Grundlage Geräteverwaltung und Zugangsdaten (06.12.2026)

06.12.2026: Die M3-Modelle `KodiDevice`, `KodiVersion` und `CapabilityProfile` waren bisher ungenutzt, `ICredentialStore` existierte nur als Kommentarverweis, und `Kodimans.Infrastructure` enthielt ausschließlich eine leere Projektdatei. Neu ist eine zusammenhängende Grundlage ohne Anbindung an Oberfläche oder Verbindungsaufbau.

In `Kodimans.Core` neu: `Security/CredentialKey.cs` (Schlüsselnamen nur mit A–Z, a–z, 0–9, `-`, `_`, höchstens 64 Zeichen; damit sind Pfadtrenner, Punktfolgen und Steuerzeichen vor jeder Dateinamenbildung ausgeschlossen) und `Security/ICredentialStore.cs` (Vertrag: kein Geheimnis in Logs oder Ausnahmen, fehlender Eintrag ist kein Fehler, unlesbarer Eintrag ist `InvalidDataException`, Schreiben atomar). Ebenfalls neu: `Networking/DeviceStore.cs`, das Geräte als JSON mit Schema-Version 1 speichert. Persistiert werden ausschließlich `id`, `name`, `host`, `port`, `transport`, `source` sowie optional `userName` und `credentialKey`; Version, Fähigkeiten und `LastSeenUtc` sind Laufzeitergebnisse und werden bewusst nicht gespeichert. Der Store begrenzt auf 128 Geräte und 256 KiB, kanonisiert Name (Trim), Host (klein) und Benutzername, lehnt unbekannte und doppelte JSON-Felder, unbekannte Transport-/Herkunftswerte, leere IDs, doppelte IDs, doppelte Endpunkte, ungültige Ports, Hosts mit Trenner- oder Leerzeichen sowie ungültige Zugangsdatenverweise ab und schreibt über eine temporäre Datei mit Reparse-Prüfung der Elternkette.

In `Kodimans.Infrastructure` (bisher ohne Quelltext, von keinem Projekt referenziert) neu: `Security/DpapiCredentialStore.cs`. Das Projekt zielt jetzt auf `net10.0-windows` und referenziert `System.Security.Cryptography.ProtectedData` 10.0.0 (Version liegt im lokalen NuGet-Cache, Einbindung daher offline möglich) sowie `Kodimans.Core`. Ein Geheimnis wird je Schlüssel als DPAPI-Blob (`DataProtectionScope.CurrentUser`, zusätzliche statische Entropie) in `<schlüssel>.cred` abgelegt, über temporäre Datei und `File.Move` ersetzt und nach Gebrauch per `CryptographicOperations.ZeroMemory` überschrieben. `RetrieveAsync` liefert `null` nur bei fehlender Datei; beschädigte, leere oder zu große Einträge ergeben `InvalidDataException`. `ListKeysAsync` liest nur Dateinamen, die der Schlüsselregel entsprechen, und ignoriert fremde Dateien.

Testbasis: `tests/Kodimans.UnitTests` war ein xUnit-Projekt ohne Testdatei und ohne Projektverweis. Es zielt jetzt ebenfalls auf `net10.0-windows`, referenziert `Kodimans.Core` und `Kodimans.Infrastructure` und enthält 75 xUnit-Tests in sechs Dateien: `CredentialKeyTests`, `KodiDeviceTests` (Endpunkt-, Anzeige- und Warnregeln, Reflexionsprüfung auf fehlende Geheimnis-Eigenschaften), `CapabilityProfileTests`, `DeviceStoreTests` (Roundtrip, Nichtpersistenz von Laufzeitwerten, Limits, Duplikate, Kanonisierung, neun abgelehnte Dateiformate, Klartextfreiheit), `DpapiCredentialStoreTests` (Roundtrip, kein Klartext in der Datei, Überschreiben, Entfernen, Sortierung, beschädigte und leere Einträge) und `TemporaryDirectory`.

Messstand: `dotnet test tests/Kodimans.UnitTests` → `Bestanden! Fehler: 0, erfolgreich: 75, übersprungen: 0, gesamt: 75` (der DPAPI-Roundtrip lief real, nicht simuliert). `dotnet test KodimansAllInOne.sln -c Release --artifacts-path artifacts/test-run` → 75 + 1 (UITest) erfolgreich, Exit 0. `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler über 24 Projekte. `dotnet format KodimansAllInOne.slnx --verify-no-changes` → Exit 0. `scripts/test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL` (unverändert, da die Konsolen-Harnesses unberührt blieben).

Grenzen: Es gibt keine mDNS-Discovery, keine WebSocket-Notifications, keine RPC-basierte Fähigkeitsprüfung, keinen Verbindungsaufbau und keine UI-Anbindung; `DeviceStore` und `DpapiCredentialStore` werden von der Anwendung noch nicht verwendet. DPAPI schützt gegen kopierte Dateien und andere Benutzerkonten, nicht gegen Schadcode im angemeldeten Benutzerkontext. Reparse-Prüfungen beider Stores sind best effort und nicht atomar, parallele Schreiber werden nicht koordiniert. Es wurden keine echten Kodi-Geräte kontaktiert und keine produktiven Kodi-Daten verändert. M3 bleibt damit offen und nicht abgenommen; `ARCHITECTURE.md` und `CHANGELOG.md` wurden entsprechend korrigiert, einschließlich der dort bisher falschen Aussage, xUnit sei im NuGet-Cache nicht vorhanden.


## Arbeitspaket A4/A5: M1-Fehlerpfad, Diagnosejournal und DI-Entscheidung (06.12.2026)

Umgesetzt (A4): `ApplicationErrorClassifier` in `Kodimans.Core.Diagnostics` bildet die drei Ausnahmequellen auf `UnhandledUiException`, `UnhandledTaskException` und `UnhandledBackgroundException` ab und liefert Weiterarbeitsentscheidung sowie feste Benutzermeldung; keine Ausnahmetexte, Pfade oder Eingaben. `DiagnosticEventLog` kennt jetzt ein optionales `IDiagnosticJournal`, meldet Journalausfälle einmalig als `DiagnosticJournalFailed` (nur im Speicherpuffer) und protokolliert weiter. Neu: `Kodimans.Infrastructure.Diagnostics.RollingFileDiagnosticJournal` schreibt `UTC-Zeitstempel, Schweregrad, Code` nach `%LOCALAPPDATA%\Kodimans All In One Tool\logs`, rotiert bei 256 KiB auf maximal drei Dateien und prüft das Verzeichnis best effort auf Reparse Points. Die App registriert Dispatcher-, Task- und AppDomain-Fehlerpfad, begrenzt abgefangene Oberflächenfehler auf fünf je Sitzung, zeigt höchstens eine feste Meldung und protokolliert Start und Ende. `Kodimans.App` referenziert dafür `Kodimans.Infrastructure`.

Umgesetzt (A5): Entscheidung in ARCHITECTURE.md dokumentiert – keine DI-Container-Bibliothek und kein CommunityToolkit; der manuelle Kompositionspunkt in `App.OnStartup` mit Konstruktorinjektion bleibt. Begründung: sieben feste Abhängigkeiten, keine Laufzeitauflösung, keine zusätzliche Paket- und Lizenzfläche, ViewModels vollständig über Schnittstellen testbar. Grenzen: kein Lebenszeit-/Scope-Management; Neubewertung, sobald verbindungsbezogene Dienste mit eigener Lebenszeit hinzukommen.

Gemessene Befehle (06.12.2026): `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler; `dotnet test tests\Kodimans.UnitTests -c Release` → 100 von 100 erfolgreich; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet format --verify-no-changes` → ohne Befund.

Live-Nachweis: Die gestartete Release-App schrieb `ApplicationStarted`; ein per UI-Automation ausgelöster Scan schrieb `LocalScanStarted` und `LocalScanCompleted`; sauberes Schließen schrieb `ApplicationStopped`. Details stehen im Testbericht.

Offen/Befund: Der modale `OpenFolderDialog` blockierte in der Automationssitzung den Oberflächenthread; das Fenster war nicht mehr über `CloseMainWindow` schließbar, es entstand kein `ApplicationStopped`, und es musste `Stop-Process -Force` verwendet werden. Der Owner-Fix (Hauptfenster als Besitzer) ist eingebaut, das Blockieren blieb in dieser Sitzung jedoch reproduzierbar. Eine echte unbehandelte UI-Ausnahme im laufenden Prozess wurde nicht ausgelöst. M1 ist damit nicht abgenommen; die Kodi-Testumgebung wurde nicht geöffnet, es wurden keine Kodi-Daten berührt.

Nächste Schritte: interaktive Prüfung der Ordnerauswahl und des UI-Fehlerpfads; danach A2 (mDNS-Discovery). Die Netzwerkebene von M3 ist live gegen Kodi 21.3 belegt (siehe unten), die Anbindung an Oberfläche und `DeviceStore` bleibt offen. Zuletzt A6 (Provider-Rollout) und A9 (M6-Restore).

## Arbeitspaket A3: M3-WebSocket-Grundlage für Notifications (06.12.2026)

Umgesetzt: `Kodimans.Core.Networking.KodiWebSocketNotificationClient` liest JSON-RPC-Notifications über eine ausdrücklich aufgebaute Sitzung mit `System.Net.WebSockets.ClientWebSocket` (BCL, keine neue Paketfläche). Feste Zustände statt Ausnahmetexten: Verbindungsaufbau endet als `Connected`, `AuthenticationRequired` (HTTP 401/403, ermittelt über `CollectHttpResponseDetails`), `RejectedByServer`, `Unreachable` oder `Timeout`; ein Lesevorgang endet als `Notification`, `ClosedByServer`, `InvalidMessage`, `MessageTooLarge` oder `TransportError`. Zeitlimit standardmäßig 10 s (zulässig bis 1 min) für Aufbau und Schließen, höchstens 64 KiB je Nachricht, genau eine Sitzung je Instanz; Transportfehler, Binärframes und Übergröße beenden die Sitzung, formal unpassende Textnachrichten werden verworfen, ein Wiederaufbau ist nicht implementiert. Optional übergebene Basic-Zugangsdaten gelten nur für den Aufbau, das Passwort liegt dabei als Base64-Kopfzeile temporär im Arbeitsspeicher.

Nachrichtenprüfung: `KodiNotificationParser` akzeptiert ausschließlich JSON-Objekte mit genau `jsonrpc` = `"2.0"`, `method` und optional `params` (Objekt oder Array), Tiefe ≤ 8. Abgelehnt werden Antworten mit `id`, unbekannte und doppelte Felder, `params` mit falschem Typ, Methodennamen ohne Punkt, außerhalb ASCII-alphanumerischer Punktsegmente (Abschnitt ≤ 32, gesamt ≤ 64), verschachtelte Tiefe über dem Limit und ungültige UTF-8-Folgen. Übernommen wird nur der Methodenname; `KodiNotification` hat genau eine Eigenschaft, und `ToString()` liefert einen festen Text, sodass Titel, Pfade und IDs nicht in Anzeige oder Protokoll gelangen. `KodiWebSocketEndpoint` akzeptiert nur `ws`/`wss` mit Ursprung oder `/jsonrpc` und verbietet eingebettete Zugangsdaten, Abfrage, Fragment und fremde Pfade; `FromHost` prüft Host und Port.

Befund aus dem Testlauf: `System.Text.Json` wirft bei ungültigem UTF-8 in Feldnamen `InvalidOperationException` (inner `DecoderFallbackException`) statt `JsonException`. Der Parser behandelt beide Fälle als Ablehnung; ohne diesen Zusatz wäre eine fremde Nachricht als Laufzeitfehler aus der Prüfmethode entwichen.

Testbasis: 72 neue xUnit-Tests in `tests/Kodimans.UnitTests` (`KodiNotificationParserTests` mit 37 Fällen, `KodiWebSocketNotificationClientTests` mit 35 Fällen) sowie der Helfer `LoopbackWebSocketServer`: `TcpListener` auf `127.0.0.1` mit echtem HTTP-Upgrade-Handshake (eigene `Sec-WebSocket-Accept`-Berechnung) und serverseitigem `WebSocket.CreateFromStream`; damit laufen echte TCP- und WebSocket-Sitzungen ohne Netzwerkzugriff nach außen und ohne Administratorrechte. Abgedeckt sind unter anderem Fragmentierung, zwei Nachrichten nacheinander, Überspringen von Antworten mit `id` und freien Methodennamen, Ablehnung von Binärframes, Abbruch bei Überschreitung des Größenlimits, Schließen durch den Server, korrekte Base64-Basic-Kopfzeile, fehlende Kopfzeile ohne Zugangsdaten, 401-Handshake, nicht erreichbarer Port, Zeitlimit bei stummem Server, doppelte Verbindung sowie Endpunktvalidierung.

Messstand (06.12.2026): `dotnet test tests\Kodimans.UnitTests -c Release` → 172 von 172 erfolgreich (vorher 100). `dotnet test KodimansAllInOne.slnx -c Release` → 172 Unit- und 1 UI-Test erfolgreich. `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler. `dotnet format KodimansAllInOne.slnx --verify-no-changes` → ohne Befund. `scripts\test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL` (die Konsolen-Harnesses blieben unverändert, der Live-Block läuft nur mit `--live`).

Grenzen: Der Nachweis bestand zunächst nur aus Loopback-Sitzungen; ergänzend wurde die Grundlage am 06.12.2026 gegen die portable Kodi-Testinstallation (21.3) verifiziert (Abschnitt „Live-Verifikation gegen Kodi 21.3“). Nicht implementiert sind mDNS-Discovery, eine RPC-basierte Fähigkeitsprüfung, das Senden von Anfragen über die Sitzung, Wiederaufbau nach Abbruch, mehrere gleichzeitige Sitzungen und jede Anbindung an Oberfläche oder `DeviceStore`. Der Parser ist bewusst eng und verwirft Notifications mit `params: null`, zusätzlichen Feldern oder Nicht-ASCII-Methodennamen; sie beenden die Sitzung nicht mehr, sind aber auch nicht gegen reale Kodi-Add-ons geprüft. M3 bleibt offen und nicht abgenommen; es wurden keine produktiven Kodi-Daten verändert.

## Live-Verifikation gegen Kodi 21.3 (06.12.2026)

Vorgehen: Kodi 21.3 aus `test-environment/Kodi` mit `kodi.exe -p` gestartet, `guisettings.xml` vorher bytegenau gesichert, nach dem Lauf aus der Sicherung zurückgeschrieben (SHA-256 vorher/nachher `4A8993D6…13E0D6`), Mute auf den Ausgangswert zurückgesetzt, Kodi über `Application.Quit` beendet. Der Live-Lauf nutzt den manuellen Harness `tests\Kodimans.Network.Tests` mit `--live ws://127.0.0.1:9090 --raw` (nicht Teil von `scripts/test.ps1`).

Ergebnis: Verbindung `Connected`; `JSONRPC.NotifyAll` mit `message: live` erschien als `Other.live` und wurde als gültige Notification übernommen; `Application.SetMute` erzeugte zweimal `Application.OnVolumeChanged` (`muted: true`, dann `false`); `Application.Quit` lieferte `System.OnQuit` und beendete anschließend die Sitzung (`TransportError`). Alle Live-Prüfungen bestanden.

Befunde: Kodi ignoriert `portable_data` ohne `-p` und arbeitet dann unter `%APPDATA%\Kodi` (in dieser Sitzung versehentlich angelegt, ungenutzt belassen). In `guisettings.xml` hat `default="true"` die Bedeutung „Wert gleich Standard“, der Elementinhalt wird ignoriert. Der HTTP-Webserver (8080) blieb aus, weil das Aktivieren über `Settings.SetSettingValue` einen modalen Bestätigungsdialog erzeugt, der in der Automationssitzung nicht bedienbar war; Port 9090 bedient dagegen rohes JSON-RPC (JSON-Zeile mit `\n`, Antworten **ohne** Trennzeichen) und echtes WebSocket-Upgrade. Drei Fehler wurden dabei behoben: zeilenweises Lesen im Harness (Kodi sendet ohne Zeilenumbruch), Sitzungsabbruch bei freien Methodennamen wie `Other.a3-live` (wird nun verworfen) und ein zu strenger Live-Test für das Herunterfahren (`System.OnQuit` vor dem Sitzungsende).

Gemessen: `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test tests\Kodimans.UnitTests -c Release` → 172 von 172; `scripts\test.ps1` → Exit 0, 184 PASS, 0 FAIL; `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund.

Offen: WebSocket samt Basic-Authentifizierung gegen den HTTP-Webserver (`ws://…:8080/jsonrpc`) ist nicht geprüft, weil der Webserver sich nicht aktivieren ließ; ebenso ungeprüft bleiben Add-on-Notifications mit `params: null`, Zusatzfeldern oder Nicht-ASCII-Namen, Wiederaufbau, parallele Sitzungen und die UI-Anbindung.


## Arbeitspaket A2: mDNS-Grundlage für die Geräteerkennung (06.12.2026)

Umgesetzt: `Kodimans.Core.Networking` enthält einen rein lesenden mDNS/DNS-SD-Pfad ohne neue Paketabhängigkeit. `KodiDiscoveryServiceType` kennt genau drei Diensttypen — `_xbmc-jsonrpc-h._tcp.local` (mit Anmeldung), `_xbmc-jsonrpc._tcp.local` (ohne) und `_xbmc-events._tcp.local` — und leitet den Anmeldehinweis ausschließlich aus dem Diensttyp ab. `MdnsQueryBuilder` erzeugt eine einzelne PTR-Anfrage für 1 bis 8 Diensttypen und akzeptiert nur die Form `_dienst._tcp.local` (Abschnitt 2 bis 32 Zeichen, ASCII-alphanumerisch mit Bindestrich, `_tcp`/`_udp`, `local`). `MdnsMessageReader` liest Antworten nach DNS-Nachrichtenformat (RFC 1035/6762) und übernimmt PTR-, SRV-, A- und AAAA-Daten; TXT-Datensätze werden nur gezählt, unbekannte Typen übersprungen.

Grenzen der Prüfung im Leser: Paket höchstens 9000 Bytes und höchstens 256 Datensätze, Fragen 0 bis 256; nur Antworten (QR = 1) mit Standard-Opcode, ohne Kürzung (TC) und ohne Fehlercode (RCODE 0); ausschließlich Klasse IN, wobei das Cache-Flush-Bit zulässig ist. Namen werden über höchstens 255 Zeichen, Labels über höchstens 63 Zeichen und Kompression über höchstens acht Sprünge begrenzt; Zeiger dürfen nur auf frühere Bytes zeigen, Vorwärts- und Selbstverweise werden abgelehnt. Labeltexte werden strikt als UTF-8 gelesen, ungültige Folgen und Steuerzeichen führen zur Ablehnung des gesamten Pakets. PTR- und SRV-RDLängen müssen exakt zum gelesenen Namen passen; A hat 4, AAAA 16 Bytes, TXT höchstens 64 Einträge. Damit kann ein fehlerhaftes oder bösartiges Paket weder Rekursion noch Speicherüberlauf erzwingen.

Ablauf: `KodiMdnsDiscovery.DiscoverAsync` sendet genau eine Anfrage — standardmäßig an `224.0.0.251:5353` mit Multicast-TTL 255, ein abweichendes Ziel ist für Prüfungen zulässig — und sammelt für ein festes Zeitfenster (Standard 3 s, höchstens 30 s). PTR-, SRV- und Adressdatensätze werden über mehrere Antworten hinweg zusammengeführt, doppelte Ankündigungen über den vollen Instanznamen erkannt und höchstens 32 Dienste übernommen; Ankündigungen ohne Dienstbeschreibung, SRV mit Port 0 oder fremde Absender werden verworfen. Als Ergebnis entsteht je Dienst `KodiDiscoveredService` mit Diensttyp, Instanzname, Host, Port und bis zu acht Adressen. Zustände: `Completed`, `Cancelled`, `Unreachable` (Anfrage konnte nicht gesendet werden). Es wird keine Verbindung zu gefundenen Diensten aufgebaut, nichts gespeichert, nichts protokolliert und keine Anmeldung versucht; `ToString()` liefert feste Texte.

Befund vor der Umsetzung: Die portable Testinstallation (Kodi 21.3, Windows) bietet kein mDNS an. Diagnose am 06.12.2026: Kodi lauscht nach dem Start nur auf UDP `0.0.0.0:56764` und `127.0.0.1:9777`; Anfragen an `224.0.0.251:5353` und an `127.0.0.1:5353` blieben unbeantwortet, ebenso eine Kontrollanfrage an `127.0.0.1:9090`. Eine Live-Erkennung von Kodi über mDNS ist auf dieser Plattform daher nicht möglich; Kodi-Installationen mit Avahi oder Bonjour (Linux/macOS) sind ungeprüft.

Live-Kontrolllauf (06.12.2026, echtes Netz, nur lesend): `KodiMdnsDiscovery` lief einmal mit 4 s Zeitfenster gegen die Gruppenadresse und endete als `Completed` mit 0 Diensten. Eine zusätzliche Anfrage nach der DNS-SD-Dienstliste erhielt 23 Datagramme mit 48 Dienstnamen (unter anderem `_matter._tcp`, `_smb._tcp`, `_googlecast._tcp`, `_spotify-connect._tcp`), aber keinen `_xbmc*`-Dienst. Damit sind Sendepfad, Empfangspfad und Parser gegen echte Geräteantworten belegt — nur meldet kein Gerät im Netz Kodi-Dienste. Die Rohausgabe des Kontrolllaufs liegt in `artifacts/live-a3` (nicht versioniert); der Harness `artifacts/live-a3/mdns-live` ist ein Wegwerfwerkzeug.

Testbasis: 51 neue xUnit-Testfälle in `tests/Kodimans.UnitTests` (`MdnsMessageReaderTests` mit 24, `MdnsQueryBuilderTests` mit 15, `KodiMdnsDiscoveryTests` mit 12 Fällen) sowie die Helfer `MdnsPacket` (Paketbau) und `LoopbackUdpResponder` (UDP-Antwortgeber auf `127.0.0.1`). Abgedeckt sind unter anderem Namenskompression, Sprunglimit mit genau acht und neun Sprüngen, Selbst- und Vorwärtsverweis, abgeschnittene und übergroße Pakete, ungültige Klasse, Kürzung, Fehlercode, ungültiges UTF-8, Steuerzeichen, TXT-Zählung, unbekannte Typen, Anfrageform, Diensttypenprüfung, Zusammenführung mehrerer Antworten, doppelte Antworten, fehlende SRV-Daten, unbekannte Diensttypen, leere Ergebnisse, Abbruch und ungültige Parameter. Alle Sitzungen laufen über Loopback ohne Multicast und ohne externe Netzwerkziele.

Messstand (06.12.2026): siehe Abschnitt „Messungen nach A2“ am Dateiende.

Grenzen: Es gibt keine Anbindung an Oberfläche oder `DeviceStore`, keine Übernahme gefundener Dienste als Geräteprofil, keine TXT-Auswertung (etwa Pfad oder Version), keine Anmeldung, keine Wiederholungs- oder Cache-/TTL-Logik, kein IPv6-Multicast und keinen Abbruch per UI. Ein gültiges Paket belegt weder, dass der Absender Kodi ist, noch dass der Dienst erreichbar oder authentifiziert ist. M3 bleibt offen.

## Messungen nach A2 (06.12.2026)

`dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler. `dotnet test KodimansAllInOne.sln -c Release` → 223 Unit-Tests und 1 UI-Test erfolgreich (vorher 172 und 1). `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund. `scripts\test.ps1` → Exit 0, 184 `PASS`, 0 `FAIL`. Zusätzlich live gemessen: `KodiMdnsDiscovery` gegen die mDNS-Gruppenadresse endete als `Completed` ohne Fund; eine Kontrollanfrage nach der DNS-SD-Dienstliste erhielt 23 Datagramme mit 48 Dienstnamen und keinen `_xbmc*`-Dienst. Ein versehentlicher Eintrag des Wegwerfprojekts `artifacts/live-a3/mdns-live` in `KodimansAllInOne.slnx` wurde vor dem Commit zurückgesetzt.

Nächste Schritte: interaktive Abnahme der Ordnerauswahl und des UI-Fehlerpfads; danach Anbindung von `DeviceStore` und der mDNS-Ergebnisse an die Oberfläche sowie verbleibende M3-Punkte (Wiederaufbau, parallele Sitzungen, Anfragen über die Sitzung). Discovery bleibt ohne Live-Partner, solange kein Kodi mit mDNS-Responder im Netz steht; Kodi unter Linux/macOS mit Avahi/Bonjour ist ungeprüft.


## Arbeitspaket A6: mDNS-Ergebnisse in der Oberfläche (06.12.2026)

Umgesetzt: Die Netzwerkseite kann eine mDNS-Suche ausdrücklich starten, ihre Treffer anzeigen und eine Adresse ausdrücklich übernehmen. Damit ist der in Abschnitt „Messungen nach A2“ genannte nächste Schritt für die Discovery-Seite umgesetzt; die Anbindung von `DeviceStore` und Geräteprofilen bleibt offen.

Bausteine: `NetworkViewModel` erhält die öffentliche Schnittstelle `IKodiNetworkDiscovery` mit einer Methode (`SearchAsync`); die Umsetzung `KodiNetworkDiscovery` im App-Projekt reicht unverändert an `KodiMdnsDiscovery` weiter und ist nur der Standardwert des Konstruktorparameters. Je Fund entsteht das öffentliche Record `NetworkDiscoveredDevice` mit Instanzname, Diensttyp, übernehmbarer Adresse, Anmeldehinweis und Anzeigetext; `FromService` prüft Kandidaten in fester Reihenfolge (gemeldete IPv4-Adressen, dann IPv6 in Klammern, zuletzt der Hostname ohne abschließenden Punkt) und akzeptiert nur, was `KodiHttpEndpoint.TryCreate` annimmt. Das Schema ist HTTP, weil mDNS keine Verschlüsselung meldet. Ohne gültige Adresse bleibt der Eintrag mit dem Text „keine gültige Adresse“ sichtbar, ist aber nicht übernehmbar.

Ablauf in der Oberfläche: Der Befehl „Netzwerk durchsuchen“ leert die vorherige Trefferliste, setzt denselben Abbruchpfad wie die übrigen Aktionen (deren Befehle während der Suche gesperrt sind, der vorhandene Abbrechen-Befehl gilt auch hier) und gibt `IsTesting` erst nach Abschluss frei. Ergebniszustände werden auf feste Texte abgebildet: `Unreachable` → „konnte keine Anfrage senden“, `Cancelled` → „abgebrochen“, `Completed` ohne Treffer → „kein Kodi-Dienst gemeldet“ mit dem Hinweis, dass Kodi unter Windows nicht in jedem Fall per mDNS meldet, `Completed` mit Treffern → Anzahl plus der Satz, dass ein Fund weder Erreichbarkeit noch Identität belegt. Ausnahmen werden ohne Ausnahmetext als „fehlgeschlagen“ gemeldet.

Übernahme: Der Befehl „Adresse übernehmen“ ist nur mit ausgewähltem Eintrag gültiger Adresse verfügbar. Er leert das übergebene Passwortfeld, verwirft Verbindungs- und Fähigkeitsnachweise, setzt die Adresse, leert Benutzername und Anmeldehinweis und verlangt ausdrücklich einen neuen Verbindungstest; bei einem Diensttyp mit Anmeldekonvention (`_xbmc-jsonrpc-h._tcp.local`) nennt der Statustext zusätzlich, dass Benutzername und Passwort einzugeben sind. Es gibt keine automatische Verbindung, keine Speicherung der Treffer und keinen Profilbezug.

Oberfläche: Die Seite „Kodi-Verbindung“ hat einen Abschnitt „Netzwerksuche (mDNS)“ mit Hinweistext (einmalige Anfrage, wenige Sekunden, keine Zugangsdaten, nichts gespeichert, HTTP angenommen), zwei Schaltflächen, einer Auswahlliste mit Automationsnamen und einem Statusfeld mit `AutomationProperties.LiveSetting="Polite"`. Der allgemeine Netzwerkhinweis im `ShellViewModel` wurde an die neue Möglichkeit angepasst.

Grenzen: keine TXT-Auswertung (Pfad, Version), keine Übernahme in `DeviceStore` oder Geräteprofile, keine Wiederholungs-, Cache- oder TTL-Logik, kein IPv6-Multicast, keine Anmeldung und kein Verbindungsaufbau zu Funden. Link-lokale IPv6-Adressen mit Scope-Bezeichner werden von `KodiHttpEndpoint` verworfen; dann greift der Hostname. Ein gültiger Fund belegt weiterhin nur die Meldung im Netz. Die portable Testinstallation (Kodi 21.3, Windows) veröffentlicht keinen mDNS-Dienst, ein Live-Partner fehlt daher weiterhin. M3 bleibt offen.

Prüfung: Fünf neue App-Diensttests in `tests/Kodimans.App.Tests` (`Netzwerksuche startet nur auf Befehl und setzt keine Adresse`, `Netzwerksuche übernimmt nur Adressen, keine Zugangsdaten`, `Gemeldete Dienste ergeben nur mit gültiger Adresse eine Auswahl`, `Netzwerksuche meldet leeren Fund und Fehler ohne Details`, `Netzwerksuche sperrt andere Aktionen und meldet Abbruch`) mit dem Testdouble `NetworkDiscovery`. Sie prüfen unter anderem, dass ohne Befehl nichts gesendet wird, dass die Adresse vor der Übernahme unverändert bleibt, dass IPv4 vor IPv6 vor Hostname gilt, dass ungültige Adressen nicht übernehmbar sind, dass Benutzername und Anmeldehinweis beim Übernehmen geleert werden, dass Abbruch und Sendefehler gemeldet werden und dass Ausnahmetexte nicht in der Oberfläche erscheinen. Alle Sitzungen laufen mit Testdoubles, ohne Multicast und ohne externe Netzwerkziele.

Messstand (06.12.2026): `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler. `dotnet test KodimansAllInOne.sln -c Release --no-build` → 223 Unit-Tests und 1 UI-Test erfolgreich, 0 Fehler. `scripts\test.ps1` → Exit 0, 189 `PASS`, 0 `FAIL` (vorher 184; die Reparse-Link-Fälle werden wie zuvor übersprungen). `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund. Die Release-Anwendung wurde gestartet und lief ohne Absturz; die neue Seite wurde **nicht** interaktiv abgenommen, und ein Bildschirmfoto wurde nicht ausgewertet.

Nächste Schritte: interaktive Abnahme der Netzwerksuche in der Oberfläche (Fokus, Live-Region, kleines Fenster, hohe DPI), danach Anbindung von `DeviceStore` und Geräteprofilen an Treffer, verbleibende M3-Punkte (Wiederaufbau, parallele Sitzungen, Anfragen über die Sitzung) sowie ein Live-Test mit einem mDNS-fähigen Kodi (Avahi/Bonjour).

## Arbeitspaket A7: Treffer als Geräteprofil speichern, hohe DPI und kleines Fenster (06.12.2026)

Umgesetzt: Ein ausdrücklich ausgewählter Treffer der mDNS-Suche lässt sich über den neuen Befehl „Treffer als Profil speichern“ (`SaveDiscoveredAsProfileCommand`) als lokales Geräteprofil ablegen. Der Befehl ist nur mit `CanEdit` und einem ausgewählten Treffer gültiger Adresse freigegeben; ohne Auswahl ist die Schaltfläche deaktiviert. Gespeichert werden ausschließlich Anzeigename und Adresse — kein Benutzername, kein Passwort, kein Anmeldehinweis, kein Verbindungsaufbau und keine Beteiligung von `DeviceStore` oder des Verbindungsnachweises. Die Ablage läuft über den vorhandenen `IKodiDeviceProfileStorage`; ein Fehler wird als fester Text ohne Ausnahmedetails gemeldet.

Profilname: Steuerzeichen werden entfernt, Leerraum wird getrimmt, das Ergebnis ist auf 128 Zeichen begrenzt (`MaximumProfileNameLength`); bleibt nichts übrig, gilt der Host der Adresse, danach der feste Name „Kodi“. Bereits gespeicherte Endpunkte werden ohne Beachtung der Groß-/Kleinschreibung erkannt und nicht erneut abgelegt; der Status lautet dann „Für diese Adresse ist bereits ein Profil gespeichert; nichts geändert.“ Der Erfolgstext nennt ausdrücklich „nur Name und Adresse, keine Zugangsdaten, keine Verbindung“. Während der Speicherung gilt derselbe Sperrzustand wie bei den übrigen Profilaktionen (`SetProfileBusy`), sodass sich Aktionen nicht überlappen.

Oberfläche: Die Schaltfläche „Treffer als Profil speichern“ sitzt in derselben Zeile wie Suche und Adressübernahme (`AutomationProperties.Name` = „Gefundenen Treffer als Geräteprofil speichern“) und umbricht bei schmalem Fenster in eine eigene Zeile. Der Hinweistext über der Suchzeile wurde korrigiert: Er sagte bisher, es werde „nichts gespeichert“; jetzt nennt er den ausdrücklichen Speicherbefehl und stellt klar, dass dabei keine Verbindung aufgebaut wird. Das Statusfeld behält `AutomationProperties.LiveSetting="Polite"`.

Hohe DPI: Neu ist `src/Kodimans.App/app.manifest` mit `dpiAware=true/pm` (WindowsSettings 2005) und `dpiAwareness=permonitorv2` (2016) sowie `<ApplicationManifest>` in `Kodimans.App.csproj`. Der Manifestsatz ist in der Release-EXE eingebettet nachweisbar; zur Laufzeit meldet `GetProcessDpiAwareness` den Wert 2, `AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(hwnd), DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)` den Wert `True` und `GetDpiForWindow` den Wert 144 (150 %). Eine Gleichheitsprüfung der rohen Handle-Werte wäre falsch, weil Windows Kontexte nur über `AreDpiAwarenessContextsEqual` vergleicht.

Interaktive Abnahme (06.12.2026, Release-EXE, 150 %, dunkler Modus): Das Fenster wurde per `SetWindowPos` auf 400×300 Pixel verkleinert und vom System auf die Mindestgröße 960×630 Pixel begrenzt — genau die 640×420 DIP aus `MainWindow.xaml`. In dieser Größe liegen „Netzwerk durchsuchen“ (407,521 / 250×58), „Gefundene Adresse übernehmen“ (672,521 / 236×58) und „Treffer als Profil speichern“ (407,588 / 277×58) vollständig innerhalb des Fensters; die Auswahlliste „Gemeldete Kodi-Dienste“ beginnt bei y = 664 und ist über den Scrollbereich erreichbar. Der Trefferbereich wurde mit `ScrollPattern` in kleinen Schritten in das Sichtfeld geholt; ein Sprung auf 100 % scrollte zu weit. Ein Bildschirmfoto des Fensters (960×630, 902 Farben, mittlere Helligkeit 55) liegt unter `artifacts/ui-abnahme/netzwerksuche-min-960x630-dpi150.png`; der Ordner `artifacts/` ist per `.gitignore` von der Versionierung ausgenommen.

Tab-Reihenfolge (12 Schritte, gemessen über `AutomationElement.FocusedElement`): Profilname → Profile laden → Profil speichern → Netzwerk durchsuchen → Kodi HTTP-Adresse → HTTP-Basic-Anmeldung verwenden → Benutzername → Passwort → Verbindung testen → Dashboard → Local Kodi Explorer → Kodi-Verbindung. Die Reihenfolge entspricht der visuellen Anordnung; Schaltflächen ohne erfüllte Vorbedingung („Profil übernehmen“, „Profil entfernen“, „Adresse übernehmen“, „Treffer als Profil speichern“, „Test abbrechen“, Wiedergabe-Befehle) werden übersprungen. Nicht geprüft: das Passwortfeld wurde nur fokussiert und nicht beschrieben; eine Live-Region-Ansage wurde nicht akustisch kontrolliert; der aktivierte Zustand der neuen Schaltfläche ist nur automatisiert mit Testdoubles belegt, weil beim Abnahmelauf kein echter Treffer vorlag.

Nicht abgenommen: ein echter mDNS-Treffer in der Oberfläche (die portable Kodi-21.3-Installation meldet keinen mDNS-Dienst), die helle Darstellung bei hoher DPI, ein Skalierungswechsel zwischen Monitoren mit unterschiedlicher DPI und eine Kontrastmessung.

Prüfung: Drei neue App-Diensttests in `tests/Kodimans.App.Tests` — `Treffer als Profil speichert nur Name und Adresse und keine Duplikate` (Auswahlpflicht, Steuerzeichen und 200-Zeichen-Instanzname, gespeicherte Adresse `http://192.0.2.20:8080/jsonrpc`, unveränderte Adresseingabe, Hinweis auf nicht gespeicherte Zugangsdaten, zweites Speichern ohne zweite Ablage), `Treffer ohne brauchbaren Namen erhält den Host als Profilnamen` (Rückfall auf `192.0.2.22`) und `Trefferprofilspeicher meldet Fehler ohne Details` (fester Statustext, keine Ausnahmedetails, kein Profil in der Liste). Zusätzlich prüft der bestehende Auswahltest, dass eine unbrauchbare Adresse nicht als Profil speicherbar ist. Alle Sitzungen laufen mit Testdoubles, ohne Multicast und ohne externe Ziele.

Messstand (06.12.2026): `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler. `dotnet test KodimansAllInOne.sln -c Release --no-build` → 223 Unit-Tests und 1 UI-Test erfolgreich, 0 Fehler. `scripts\test.ps1` → Exit 0, 192 `PASS`, 0 `FAIL` (vorher 189; die fünf Reparse-Link-Fälle bleiben mangels Erstellungsrecht übersprungen). `dotnet format KodimansAllInOne.sln --verify-no-changes` → ohne Befund. Ein Release-Build während laufender Abnahme-Instanz scheiterte zuerst mit MSB3026/MSB3027/MSB3021, weil die laufende `Kodimans.App.exe` die kopierte `Kodimans.Infrastructure.dll` sperrte; nach Beenden der Instanz war der Build fehlerfrei. Ein erster, fehlerhafter CHANGELOG-Einschub (Anker am Dateianfang statt an der Abschnittsüberschrift) hat den Dateikopf abgeschnitten und wurde in derselben Sitzung vollständig wiederhergestellt und byteweise geprüft (CRLF-Zählung, keine gemischten Zeilenenden).

Nächste Schritte: interaktive Abnahme mit einem echten mDNS-Treffer und einem mDNS-fähigen Kodi (Avahi/Bonjour), Prüfung, ob Treffer zusätzlich an `DeviceStore` beziehungsweise den Verbindungsnachweis angebunden werden sollen, helle Darstellung und Monitorgrenzen mit unterschiedlicher DPI sowie die verbleibenden M3-Punkte.

## Arbeitspaket A8: Helle Darstellung, Live-Region und Skalierungswechsel abgenommen (06.12.2026)

Umfang: Interaktive Abnahme der in A7 offen gebliebenen Punkte — helle Darstellung bei 150 %, Verhalten der Live-Region und Wechsel zwischen Monitoren mit unterschiedlicher Skalierung. Es wurden **keine Code- oder Testdateien geändert**; deshalb in diesem Arbeitspaket kein neuer Build- und Testlauf. Messumgebung: Release-Anwendung aus `src/Kodimans.App/bin/Release/net10.0-windows`, drei Monitore; `GetDpiForMonitor` meldet für alle drei 144 dpi, also 150 %. Ein Monitor mit kleinerem Faktor ist auf diesem System nicht vorhanden.

Helle Darstellung (150 %, Fenster 960×630 Pixel = 640×420 DIP): Die Seitenfläche erscheint mit (225, 233, 241) = `#E1E9F1`, die Kartenfläche mit (255, 255, 255) = `#FFFFFF` — das sind die Werte von `SidebarBrush` und `CardBrush` des hellen Designs, die Farbzuordnung greift also. Die Schaltfläche „Gefundenen Treffer als Geräteprofil speichern“ liegt bei (407, 588) in der Größe 277×58 Pixel vollständig innerhalb des Fensters und ist ohne ausgewählten Treffer deaktiviert. Bildschirmfoto: `artifacts/ui-abnahme/netzwerksuche-hell-min-dpi150.png` (Ordner ist gitignoriert, nicht im Ablageverlauf).

Persistenz der Darstellung: Umschalten auf hell schreibt `%LOCALAPPDATA%\Kodimans All In One Tool\settings.json` mit `{"theme":"light"}`, Zurückschalten auf dunkel mit `{"theme":"dark"}`. Der Ausgangszustand der Maschine (Datei nicht vorhanden, damit dunkel) wurde nach der Abnahme wiederhergestellt, die Datei und ihr Ordner wurden entfernt.

Live-Region: `AutomationProperties.LiveSetting="Polite"` am Statusfeld ist in WPF **wirkungslos**. Nach dem Abonnieren von `LiveRegionChanged` (UIA, gesamter Teilbaum des Fensters) und einem ausgelösten Statustextwechsel über „Profile laden“ (nur lesend) wurden 0 Ereignisse empfangen. Die UIA-Eigenschaft 30135 (`AutomationElementIdentifiers.LiveSettingProperty`) wird für alle Elemente mit „Nicht unterstützte Eigenschaft“ abgewiesen. WPF löst das Ereignis für ein `TextBlock` nicht selbst aus; es muss nach dem Textwechsel ausdrücklich über `AutomationPeer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)` ausgelöst werden. Eine akustische Ansage ist damit weiterhin nicht belegt; die XAML-Eigenschaft allein genügt nicht.

Skalierungswechsel zwischen Monitoren: Beim Verschieben von Monitor 3 (150 %) auf Monitor 1 meldet `GetDpiForWindow` 168 dpi (175 %), beim Zurückschieben wieder 144 dpi. WPF übernimmt den Vorschlag aus `WM_DPICHANGED`: bei unverändertem `SetWindowPos`-Aufruf mit 1680×1080 Pixeln wächst das Fenster auf 1960×1260 Pixel, also Faktor 1,1667 = 168/144. Der Inhalt wird damit per Monitor neu skaliert statt hochgezogen; die Treffer-Schaltfläche bleibt innerhalb des Fensters. Der Wechsel zurück auf 150 % verkleinert das Fenster entsprechend.

Messgrenzen dieses Pakets: `GetDpiForMonitor` (MDT_EFFECTIVE_DPI) meldet für Monitor 1 weiterhin 144 dpi, während `GetDpiForWindow` dort 168 dpi liefert — eine Abweichung der Windows-Konfiguration, nicht der Anwendung; maßgeblich ist der Fensterwert. Die UIA-Begrenzungsrechtecke der Schaltflächen ändern sich beim DPI-Wechsel nur um wenige Pixel und taugen nicht als Skalierungsbeleg. Ein Ersatzverfahren über die Pixelbreite der Seitenleiste lieferte widersprüchliche Werte (9 px gegenüber 160 px) und wurde verworfen. Faktoren unter 150 % (100 %, 125 %) und ein Wechsel auf einen kleineren Faktor bleiben ungeprüft; ebenso ungeprüft bleiben die Kontrastmessung im hellen Design und die akustische Prüfung der Live-Region.

Offene Punkte (aus A7 übernommen): Freigabe der neuen Schaltfläche bei einem echten mDNS-Treffer (weiterhin kein mDNS-Partner verfügbar, nur Testdoubles); Kontrastmessung im hellen Design; Wechsel auf einen Skalierungsfaktor unter 150 %. Neu hinzu: Live-Region tatsächlich auslösen.

Nächste Schritte: kleines Arbeitspaket für die Live-Region (Ereignis über `AutomationPeer` auslösen, Automationsnamen für die Ansage prüfen), danach Kontrastmessung, interaktive Abnahme mit einem mDNS-fähigen Kodi, Anbindung von Treffern an `DeviceStore` und Geräteprofile sowie die verbleibenden M3-Punkte.

## Arbeitspaket A9: Live-Region tatsächlich auslösen (06.12.2026)

Umgesetzt und in der laufenden Anwendung gemessen: Die fünf Statusfelder der Oberfläche melden ihre Textänderungen selbst als Live-Region. Damit ist der in A8 offen gebliebene Punkt abgearbeitet.

Baustein: Neu `src/Kodimans.App/LiveRegionTextBlock.cs`, eine versiegelte `TextBlock`-Ableitung. Zwei Sackgassen wurden belegt statt vermutet: `protected override void OnPropertyChanged(...)` scheitert mit CS0239, weil `TextBlock` die geerbte Methode bereits überschreibt und versiegelt; `FrameworkPropertyMetadata.Flags` ist nicht öffentlich. Umgesetzt ist deshalb ein eigener `PropertyChangedCallback` über `TextProperty.OverrideMetadata(typeof(LiveRegionTextBlock), ...)`, der Standardwert und `CoerceValueCallback` aus `TextProperty.GetMetadata(typeof(TextBlock))` übernimmt. Die Optionsflags werden über die öffentlichen Einzelabfragen abgebildet (`AffectsMeasure`, `AffectsArrange`, `AffectsRender`, `AffectsParentMeasure`, `AffectsParentArrange`, `BindsTwoWayByDefault`, `Journal`, `SubPropertiesDoNotAffectRender`, `Inherits`); `OverridesDefaultStyle`, `IsAnimationProhibited` und `IsNotDataBindable` sind ebenfalls nicht öffentlich lesbar und für `TextProperty` nicht gesetzt. WPF verkettet Basis- und abgeleiteten Callback, der Basiscallback bleibt wirksam.

Meldeverhalten: Das Ereignis wird nur bei tatsächlich verschiedenem Text ausgelöst, nur wenn das Feld geladen und sichtbar ist (`IsLoaded && IsVisible`), und über den Automationspeer des Elements (`FromElement` beziehungsweise `CreatePeerForElement` → `RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)`). `InvalidOperationException` und `ElementNotAvailableException` werden verschluckt, damit eine nicht bedienbare Sprachausgabe die Oberfläche nicht stört. Textänderungen vor dem Laden und auf ausgeblendeten Seiten melden nichts; nach dem Einblenden meldet das Feld wieder.

Oberfläche: `MainWindow.xaml` führt `xmlns:local="clr-namespace:Kodimans.App"`; alle fünf Statusfelder (`ThemeStatus`, `Network.DiscoveryStatus`, `Network.Status`, `Network.PlaybackStatus`, `ScanStatus`) sind jetzt `local:LiveRegionTextBlock` mit unverändertem `AutomationProperties.LiveSetting="Polite"`. Die vier Netzwerk- und Scanfelder behalten ihren gebundenen `AutomationProperties.Name`; `ThemeStatus` hat keinen eigenen Namen und nutzt den Textrückfall des `TextBlockAutomationPeer`.

Prüfung: Neuer Harness `tests/Kodimans.LiveRegion.Tests` (acht Prüfungen) mit echtem UIA-Client: eigenes Fenster, `EnsureHandle` vor `Show`, damit Ereignisse während des Ladens erfasst werden, und Dispatcher-Pump für die Rückrufe. Belegt sind: ein Textwechsel löst genau ein `LiveRegionChanged` aus und der Automationsname folgt dem Text; gleicher Text löst nichts aus; das Anzeigen allein löst nichts aus; ein ausgeblendetes Feld meldet nichts und nach dem Einblenden wieder; ohne `AutomationProperties.Name` nennt der Peer den Text; ein gesetzter Name hat Vorrang und bleibt bei Textänderungen stabil; das Layout entspricht dem Basistyp (gleiche `DesiredSize` bei kurzem und langem Text, Wachstum mit dem Text), was den Erhalt von Flags und Basiscallback belegt; die fünf Statusfelder in `MainWindow.xaml` tragen `LiveSetting` und Namen beziehungsweise Textrückfall, und kein einfaches `TextBlock` trägt noch `LiveSetting`.

Messung in der laufenden Anwendung (06.12.2026, Release-Build, WPF-UIA-Client in `artifacts/watch-live`): Nach dem Wechsel auf „Kodi-Verbindung“ und dem Auslösen von „Netzwerk durchsuchen“ wurden 2 `LiveRegionChanged`-Ereignisse empfangen, mit den Texten „Netzwerksuche läuft; sie endet nach wenigen Sekunden.“ und „Netzwerksuche abgeschlossen: kein Kodi-Dienst gemeldet. Kodi unter Windows meldet sich nicht in jedem Fall per mDNS.“ Der Ablauf ist rein lesend: keine Speicherung, keine Zugangsdaten, kein angelegter Einstellungsordner durch die Messung.

Messbefund zum Verfahren, wichtig für A8: Ein UIA-Client in PowerShell (`pwsh -STA` mit Dispatcher-Pump) empfängt in derselben Messung 0 Ereignisse, auch für das Kontrollereignis `WindowOpenedEvent`; `AddAutomationEventHandler` auf dem Desktopstamm endet dort mit einer NullReferenceException. Die 0-Ereignis-Messung aus A8 ist daher ein Clientbefund und kein Beweis gegen die Ereignisauslösung; die dortige Folgerung stützt sich weiterhin auf die unabhängig geltende, nicht unterstützte UIA-Eigenschaft 30135.

Grenzen: Eine akustische Ansage durch eine echte Sprachausgabe bleibt ungeprüft; belegt ist nur das UIA-Ereignis mit dem Text als Automationsnamen. Ereignisse entstehen erst beim Einblenden; ein Textwechsel auf einer ausgeblendeten Seite wird nicht nachgeholt. `LiveSetting` bleibt in XAML gesetzt, obwohl WPF es nicht auswertet. Die Hilfsprogramme (`artifacts/watch-live`, `artifacts/accept-live.ps1`, `artifacts/diag-live.ps1`, `artifacts/diag-delivery.ps1`) liegen im ignorierten `artifacts/`-Ordner und sind nicht Teil des Ablageverlaufs.

Messstand (06.12.2026): `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test KodimansAllInOne.sln -c Release --no-build` → 223 Unit-Tests und 1 UI-Test bestanden, 0 Fehler; `scripts\test.ps1` → Exit 0 mit 200 `PASS` und 0 `FAIL` (vorher 192); `dotnet format` ohne Befund.

Nächste Schritte: Kontrastmessung im hellen Design (Ziel aus A8/A7), akustische Prüfung der Live-Region mit einer echten Sprachausgabe, interaktive Abnahme mit einem mDNS-fähigen Kodi, Anbindung von Treffern an `DeviceStore` und Geräteprofile sowie die verbleibenden M3-Punkte.

## Arbeitspaket A10: Kontrastmessung und einheitliche Farbquelle (07.12.2026)

Ziel: Den seit A7/A8 offenen Punkt „Kontrastmessung im hellen Design“ nicht als einmalige Sichtprüfung, sondern als wiederholbare Prüfung abarbeiten und dabei die doppelt geführten Farbwerte zusammenführen.

Bausteine: Neu `src/Kodimans.App/ThemePalette.cs` führt die neun semantischen Farbschlüssel (`PageBrush`, `TextBrush`, `SidebarBrush`, `ButtonBrush`, `MutedBrush`, `AccentBrush`, `CardBrush`, `DetailBrush`, `BorderBrush`) als **einzige Quelle** für beide Designs; `ThemeColor` liefert `Key`, `Hex` und `Color`. Neu `src/Kodimans.App/ContrastRatio.cs` rechnet relative Leuchtdichte und Kontrastverhältnis nach WCAG 2.1 als reine Funktionen ohne Fenster, Ressourcen oder Seiteneffekte. `ThemeSettings.Apply` legt die Pinsel jetzt aus `ThemePalette.For(theme)` an, statt zwei Hexwert-Arrays zu halten — dieselben Werte lagen vorher in `ThemeSettings` und als XAML-Standardpinsel in `MainWindow.xaml` doppelt vor. Beide neuen Klassen bleiben `internal`; der Theme-Harness kompiliert die Produktionsquellen deshalb direkt (drei `<Compile Include>`-Verweise in `tests/Kodimans.Theme.Tests`).

Befund und Korrektur: Alle Textpaare bestanden bereits. Der **Rahmen des dunklen Designs fiel dagegen durch**: `BorderBrush #465970` erreichte gegen Seitenfläche 2,50, gegen Schaltfläche 1,80 und gegen Karte 2,00 und lag damit unter der 3,0-zu-1-Grenze, die WCAG 2.1 für die Grenze von Bedienelementen (Success Criterion 1.4.11) verlangt. Neuer Wert `#70869B`: Seitenfläche 4,77, Schaltfläche 3,43, Karte 3,81, Seitenleiste 4,20. `MainWindow.xaml` führt den neuen Standardwert, damit die Anzeige vor dem ersten `Apply` nicht auf den alten Wert zurückfällt.

Messwerte beider Designs (Verhältnis heller zu dunkler Leuchtdichte, 1 bis 21): Text auf Seitenfläche 14,57 hell / 15,64 dunkel; Text auf Schaltfläche 10,93 / 11,26; Text auf Karte 15,67 / 12,48; Hinweistext auf Seitenfläche 8,39 / 8,99; Hinweistext auf Karte 9,03 / 7,17; Akzenttext auf Seitenfläche 5,98 / 10,34; Akzent auf Karte 6,43 / 8,25; Detailtext auf Karte 9,03 / 9,42. Kleinster Textwert: 5,24 (Akzent auf Seitenleiste, hell). Nicht-Text-Grenzen: Akzent auf Schaltfläche 4,48 / 7,44; Akzent auf Seitenfläche 5,98 / 10,34; Rahmen hell `#65798C` gegen Seitenfläche 4,19, Schaltfläche 3,14, Karte 4,50, Seitenleiste 3,67; Rahmen dunkel `#70869B` wie oben. Kleinster Nicht-Text-Wert: 3,14 (heller Rahmen auf Schaltfläche).

Prüfung: Fünf neue Prüfungen im Theme-Harness — WCAG-Referenzwerte (Schwarz/Weiß 21 zu 1, Reihenfolge egal, gleiche Farbe 1 zu 1), Gleichlauf der neun Schlüssel und ihrer Reihenfolge in beiden Designs samt gültiger Hexwerte, elf Textpaare ≥ 4,5 zu 1 und sieben Rahmenpaare ≥ 3,0 zu 1 je Design, sowie der Gleichlauf der XAML-Standardpinsel mit `ThemePalette.Dark` (die XAML-Werte werden über einen regulären Ausdruck aus `MainWindow.xaml` gelesen; die Repository-Wurzel wird über `KodimansAllInOne.sln` gesucht). Messstand (07.12.2026): `dotnet build KodimansAllInOne.sln` → 0 Warnungen, 0 Fehler; `dotnet test KodimansAllInOne.sln -c Release` → 223 Unit-Tests und 1 UI-Test bestanden, 0 Fehler; `scripts\test.ps1` → Exit 0 mit 205 `PASS` und 0 `FAIL` (vorher 200); die 13 Theme-Prüfungen laufen einzeln bestanden durch.

Messung in der laufenden Anwendung (07.12.2026, Release-Build, Fenster 1680×1080 Pixel bei 168 dpi auf einem Monitor links vom Hauptbildschirm): Fensterinhalt über `PrintWindow` mit `PW_RENDERFULLCONTENT` in eine Bitmap geholt, Rahmen des Listenfelds „Gespeicherte Geräteprofile“ (1262×81 Pixel) gezählt. Dunkles Design: 1230 exakte Pixel `#70869B`, Seitenfläche `#101722`, Seitenleiste `#172334`, Textfarbe `#AAB9C9`. Nach „Heller Modus“: 1230 exakte Pixel `#65798C`, Seitenfläche `#F4F7FA`, Seitenleiste `#E1E9F1`. Beide Male erscheint zusätzlich eine Mischfarbe (`#465667` dunkel, `#A4B1BD` hell) als zweite Rahmenzeile, weil ein Rahmen von 1 DIP bei 168 dpi etwa 1,75 Gerätepixel belegt. Bildschirmfotos: `artifacts/ui-abnahme/fenster-dunkel.png` und `fenster-hell.png` (Ordner ist gitignoriert).

Messbefund zum Verfahren: Ein Bildschirmfoto über `Graphics.CopyFromScreen` in einem PowerShell-Prozess lieferte einen um mehrere hundert Pixel versetzten Ausschnitt — der Zielausschnitt zeigte den Seitenleistenkopf statt des Listenfelds, und die hellen Rahmenpixel des gewählten Werts stimmten nur zufällig. Ursache ist die DPI-Virtualisierung des aufrufenden Prozesses (`SetProcessDPIAware` blieb wirkungslos, weil der Wirtsprozess bereits einen DPI-Kontext besitzt). Verlässlich ist `PrintWindow` mit Fensterkoordinaten aus `GetWindowRect` plus UIA-Rechteck, weil dabei keine Bildschirmkoordinaten des aufrufenden Prozesses ins Spiel kommen. Zweiter Befund: Die erste Messung lief gegen eine **veraltete** Release-Anwendung vom 06.12. und zeigte noch `#465970`; erst nach `dotnet build src\Kodimans.App\Kodimans.App.csproj -c Release` erschien der neue Wert. Ein Messlauf ohne vorherigen Build der Anwendung ist also nicht aussagekräftig.

Grenzen: Gemessen sind nur undurchsichtige Flächenfarben; halbtransparente Pinsel, Verläufe, Bilder und die tatsächliche Darstellung von Schriftglättung sind nicht erfasst — die Werte gelten für die Rechnung, nicht für jeden gerenderten Pixel. Die Kontrastwerte für Text unterstellen normalen Text (keine große Schrift) und die volle Deckkraft der Vordergrundfarbe. Nicht gemessen sind die Rahmen im Zustand „deaktiviert“ (WPF blendet sie selbst ab) und die Fokusumrandung des Systems. Die akustische Prüfung der Live-Region, eine interaktive Abnahme mit einem mDNS-fähigen Kodi, die Anbindung von Treffern an `DeviceStore` sowie die verbleibenden M3-Punkte bleiben offen. Der Einstellungszustand der Maschine war vor der Messung nicht vorhanden und wurde nach dem Umschalten wieder in diesen Zustand gebracht (Datei und Ordner entfernt).

Nächste Schritte: akustische Prüfung der Live-Region mit einer echten Sprachausgabe, interaktive Abnahme mit einem mDNS-fähigen Kodi, Anbindung von Treffern an `DeviceStore` und Geräteprofile sowie die verbleibenden M3-Punkte.


## Arbeitspaket A11: Umbenennung auf „Kodimans Kodi Tool“ und einheitliche Ablage (07.12.2026)

Ziel: Der sichtbare Produktname lautet „Kodimans Kodi Tool“; der Ablageort im Benutzerprofil zieht mit, ohne dass vorhandene Einstellungen, Geräteprofile oder Protokolle verloren gehen.

Bausteine: Neu `src/Kodimans.App/AppPaths.cs` ist die einzige Quelle für Anzeigename (`ProductName`), Ordnername (`LocalDataFolderName`), den alten Ordnernamen (`LegacyLocalDataFolderName`) sowie für `SettingsPath`, `DeviceProfilePath` und `LogDirectory`. Vorher bauten drei Stellen denselben Pfad unabhängig zusammen: `App.DefaultLogDirectory`, `ThemeSettings` (Standardparameter) und `KodiProfileStorage` (Feld für `devices.json`). Alle drei greifen jetzt auf `AppPaths` zu.

Anzeigename geändert: Fenstertitel (`MainWindow.xaml`, jetzt „Kodimans Kodi Tool – Development“), Kopf der Seitenleiste („Kodi Tool“ unter „KODIMAN“), Untertitel der Seite „Über das Programm“ (`ShellViewModel.PageSubtitle`), Produktinformation in `Directory.Build.props` (`<Product>Kodimans Kodi Tool</Product>`, wirkt auf die Dateieigenschaften der Exe), README-Titel, die Pfadangaben in `ARCHITECTURE.md` und `SECURITY.md` sowie die Synopsis von `scripts/scaffold.ps1`.

Bewusst **nicht** geändert: Solution-Dateien `KodimansAllInOne.sln`/`.slnx`, alle Namespaces und Assemblynamen `Kodimans.*` sowie die DPAPI-Entropie `KodimansAllInOne/CredentialStore/v1` in `DpapiCredentialStore`. Eine Änderung der Entropie würde bereits gespeicherte Zugangsdaten unlesbar machen; die Prüfungen suchen die Repository-Wurzel außerdem über `KodimansAllInOne.sln`.

Übernahme des Altbestands: `AppPaths.MigrateLegacyDirectory` verschiebt `%LOCALAPPDATA%\Kodimans All In One Tool` nach `%LOCALAPPDATA%\Kodimans Kodi Tool`, sofern das Ziel fehlt. Scheitert das Verschieben (etwa weil eine Datei geöffnet ist), werden nur die bekannten Dateien kopiert — `settings.json`, `devices.json` und `diagnostics*.log` —, der Altbestand bleibt dann liegen. Fehler werden nicht geworfen: die Anwendung startet auch bei fehlgeschlagener Übernahme und legt ihre Dateien neu an. Aufgerufen wird `AppPaths.EnsureLocalDataDirectory()` in `App.OnStartup` unmittelbar nach `base.OnStartup(e)`, also vor dem ersten Dateizugriff (Journal, Einstellungen, Geräteprofile).

Prüfung: Neuer Harness `tests/Kodimans.AppPaths.Tests` (Konsole wie die übrigen Harnesses, kompiliert `AppPaths.cs` direkt, da `internal`) mit 9 Prüfungen — Name und Ablagepfade, vollständige Übernahme samt Protokoll, keine zweite Übernahme bei vorhandenem Ziel, folgenlose fehlende Quelle, kein Datenverlust bei gesperrter Datei, Benutzbarkeit des übernommenen Verzeichnisses, Aufruf im Startpfad **vor** dem ersten Dateizugriff, keine Namensreste in `src/**/*.cs`, `Directory.Build.props`, `MainWindow.xaml` und `ShellViewModel.cs` sowie formale Prüfung des Anzeigenamens. Der Harness steht in `scripts/test.ps1` und in beiden Solution-Dateien; `tests/Kodimans.Theme.Tests` kompiliert `AppPaths.cs` mit, weil `ThemeSettings` darauf zugreift. Der UI-Test prüft zusätzlich, dass der Fenstertitel „Kodimans Kodi Tool“ enthält.

Messstand (07.12.2026): `dotnet build KodimansAllInOne.sln -c Release` → 0 Warnungen, 0 Fehler; `dotnet test KodimansAllInOne.sln -c Release` → 223 Unit-Tests und 1 UI-Test bestanden, 0 Fehler; `scripts\test.ps1` → Exit 0 mit **214** `PASS` und 0 `FAIL` (vorher 205); `dotnet format KodimansAllInOne.sln --verify-no-changes` ohne Befund.

Messung in der Benutzerumgebung: Vor dem Lauf existierte `%LOCALAPPDATA%\Kodimans All In One Tool` mit einer einzigen Datei `logs\diagnostics.log` (1 026 Byte, Sicherung nach `artifacts\migration-backup`, nach der Prüfung gelöscht). Nach dem Start der Release-Anwendung (der UI-Test startet die Anwendung real): alter Ordner **nicht mehr vorhanden**, neuer Ordner `%LOCALAPPDATA%\Kodimans Kodi Tool` mit `logs\diagnostics.log` (1 197 Byte). Der Altinhalt ist vollständig enthalten — die erste Zeile ist weiterhin `2026-12-06T16:42:42.276Z INFORMATION ApplicationStarted` — und die neue Instanz schreibt daran weiter (letzte Zeile `2026-12-07T04:08:01.843Z INFORMATION ApplicationStopped`, 21 Zeilen). Fenstertitel der laufenden Anwendung laut `MainWindowTitle`: `Kodimans Kodi Tool – Development`.

Messbefund zum Verfahren: Der erste `dotnet test`-Lauf nach der Umbenennung schlug fehl. Ursache war nicht der Code, sondern die Binary-Auswahl des UI-Tests: `FindAppExecutable` nahm die **erste** gefundene `Kodimans.App.exe` und damit die Debug-Ausgabe von 04:48 Uhr, also einen Stand vor der Umbenennung, während der frische Release-Build von 05:01 Uhr unbenutzt blieb. Der Test hat damit stillschweigend veralteten Code geprüft. Behoben: Der UI-Test wählt jetzt unter allen Kandidaten die **jüngste** `Kodimans.App.exe` (`OrderByDescending(File.GetLastWriteTimeUtc)`). Zusätzlich blieb die gestartete Alt-Anwendung nach dem fehlgeschlagenen Lauf als Prozess zurück und musste beendet werden.

Grenzen: Die Übernahme ist nicht atomar, meldet keinen Fehler und protokolliert ihr Ergebnis nicht; schlägt sowohl Verschieben als auch Kopieren fehl, arbeitet die Anwendung im neuen, leeren Verzeichnis weiter, während der Altbestand am alten Ort liegen bleibt. Ein liegen gebliebener Altordner wird nicht aufgeräumt. Relevante Reparse Points im Altordner (Verzeichnisverknüpfungen) sind nicht geprüft. Der Ordnername folgt dem Anzeigenamen; eine spätere erneute Umbenennung braucht wieder eine Übernahmeregel. Nicht geprüft ist, ob ein zweiter gleichzeitig laufender Prozess während der Übernahme Dateien anlegt.

Nächste Schritte: akustische Prüfung der Live-Region mit einer echten Sprachausgabe, interaktive Abnahme mit einem mDNS-fähigen Kodi, Anbindung von Treffern an `DeviceStore` und Geräteprofile sowie die verbleibenden M3-Punkte.


## Veröffentlichung auf GitHub (07.12.2026)

Ziel: Den Arbeitsstand in einem eigenen, privaten GitHub-Repository sichern. Bisher gab es kein Remote; das Projekt war ausschließlich lokal versioniert (36 Commits, `HEAD` = `7843f48`).

Vorgehen: GitHub CLI 2.106.1 über `winget install --id GitHub.cli` installiert, Anmeldung per OAuth-Device-Flow über `gh auth login --web --clipboard` als Konto `Kodiman1402`. Das Token liegt im Windows-Anmeldeinformationsspeicher (keyring), Git-Protokoll `https`; Scopes `repo`, `read:org`, `gist`. Vor dem Upload `git gc --prune=now` ausgeführt: Der Objektspeicher enthielt verwaiste Blobs aus nie committeten `git add`-Läufen (45,2 MB, 4,6 MB, 4,0 MB), die in keiner der 36 Commits erreichbar waren. `size-pack` fiel dadurch von 58,88 MiB auf **705,06 KiB** (909 Objekte, 0 Garbage); die Historie und alle Commit-Hashes blieben unverändert.

Ergebnis: `gh repo create kodimans-kodi-tool --private --source . --remote origin --push` legte `https://github.com/Kodiman1402/kodimans-kodi-tool` an, setzte `origin` (https) und lud `master` hoch; `branch 'master' set up to track 'origin/master'`.

Beleg: `git ls-remote origin` → `7843f4847454baac3e5bb1b778ad99f25dc398e1 refs/heads/master` (= lokaler `HEAD`); lokal 36 Commits, auf `origin/master` 36; `git status -sb` → `## master...origin/master` ohne Abweichung; `gh repo view` meldet `visibility: PRIVATE`, `isEmpty: false`, Default-Branch `master`, `pushedAt: 2026-12-07T04:34:08Z`.

Befund (inzwischen behoben, siehe nächster Abschnitt): `gh api repos/Kodiman1402/kodimans-kodi-tool/commits/master` lieferte `gh_author: null` bei `commit_email: 29462188+Kodiman1402@users.noreply.github.com` und `commit_name: Kodiman_Himself`. Die Commits sind also **keinem** GitHub-Konto zugeordnet, weil die lokale Commit-Adresse nicht mit dem Konto `Kodiman1402` verknüpft ist — auffällig ist außerdem die doppelte Top-Level-Domain `.de.de`. Nicht eigenmächtig geändert: eine Korrektur der Adresse allein ändert nur künftige Commits, eine nachträgliche Zuordnung der 36 vorhandenen Commits erfordert entweder das Hinzufügen der Adresse im GitHub-Konto oder ein Umschreiben der Historie (neue Hashes, Force-Push) — beides ist eine Entscheidung des Eigentümers.

Grenzen: Das Repository ist privat und damit nicht öffentlich auffindbar; eine Lizenz ist im Projekt bisher nicht festgelegt und auf GitHub nicht hinterlegt. Eine CI-Prüfung (GitHub Actions) ist nicht eingerichtet; Build und Tests laufen weiterhin ausschließlich lokal. Die Sichtbarkeit lässt sich später mit `gh repo edit --visibility` ändern.


## Nachträgliche Zuordnung aller Commits zum GitHub-Konto (07.12.2026)

Ziel: Die 37 vorhandenen Commits sollten dem Konto `Kodiman1402` zugeordnet werden, nicht nur die künftigen. Entscheidung des Eigentümers: Historie umschreiben.

Ausgangsbefund: In `master` kamen zwei Autor- und Committer-Adressen vor — `29462188+Kodiman1402@users.noreply.github.com` (Tippfehler, doppelte Top-Level-Domain) und `kodiman@localhost` (Platzhalter früher Sitzungen). Die fehlerhafte Adresse stammte aus der **globalen** Konfiguration `C:/Users/<Benutzer>/.gitconfig`, nicht aus dem Repository. Die im GitHub-Konto hinterlegte und bestätigte Profil-Adresse lautet `29462188+Kodiman1402@users.noreply.github.com` (Ermittlung: `gh api user --jq '{login, id, email}'` → `Kodiman1402`, ID 29462188).

Sicherung vor dem Eingriff: `git bundle create artifacts\pre-rewrite-<Zeitstempel>.bundle --all` (682,3 KB, enthält neben `master` auch die sieben `refs/cline/checkpoints/*`- und `refs/codex/*`-Refs). Zusätzlich hätte `refs/original/refs/heads/master` die alte Spitze gehalten.

Eingriff: `git filter-branch -f --env-filter 'export GIT_AUTHOR_EMAIL=29462188+Kodiman1402@users.noreply.github.com; export GIT_COMMITTER_EMAIL=29462188+Kodiman1402@users.noreply.github.com' master` — bewusst **nur `master`**, nicht `--all`, damit die Cline-Checkpoint-Refs unverändert bleiben (ein Umschreiben würde die Wiederherstellungspunkte des Werkzeugs beschädigen). Die Zuordnung ist pauschal statt bedingt, weil in `master` ausschließlich die beiden Alt-Adressen vorkommen und beide ersetzt werden sollten. Anschließend `git config --global user.email` von `29462188+Kodiman1402@users.noreply.github.com` auf `29462188+Kodiman1402@users.noreply.github.com` korrigiert, damit künftige Commits nicht erneut unzugeordnet bleiben. Force-Push mit `--force-with-lease`.

Nachweis: Autor- und Committer-Adresse aller 37 Commits ist jetzt ausschließlich `29462188+Kodiman1402@users.noreply.github.com` (`git log --format='%ae | %ce' | sort -u`). `git diff 740efc5 HEAD --stat` ist **leer** — der Baum ist byte-identisch, nur die Metadaten (und damit alle Hashes) haben sich geändert. Neuer `HEAD` und Remote-Stand: `11d25d7b4dab5bd1113f4a63b1ab5cb7b4d43efe` (vorher `740efc5bcdde8b71f18824aa286070fd7ad16cca`), lokal 37 = remote 37, `## master...origin/master` ohne Abweichung. Die sieben Checkpoint-Refs sind unverändert. GitHub ordnet die Commits jetzt zu: Stichproben über die API an der Spitze (`11d25d7`), am ältesten Commit (`29f08c3`) und in der Mitte (`c93c619`) liefern jeweils `login: Kodiman1402` und `email: 29462188+Kodiman1402@users.noreply.github.com`.

Grenzen: Alle Commit-Hashes haben sich geändert; alte Hashes — etwa die in früheren Abschnitten dieser Datei genannten `7843f48` (A11) und `740efc5` — sind ab jetzt nur noch über das Bundle und den lokalen Reflog erreichbar. Ein Klon, der vor dem Force-Push entstanden wäre, müsste neu geklont werden. Der Author-Name bleibt `Kodiman_Himself` (er ist nicht Teil der Zuordnung, GitHub ordnet über die Adresse zu). Die alten Objekte liegen weiterhin im lokalen Objektspeicher und im Bundle; ein `git gc --prune=now` nach Ablauf des Reflogs würde sie entfernen. Ist die Adresse `29462188+Kodiman1402@users.noreply.github.com` im Konto später nicht mehr hinterlegt, verlieren die Commits ihre Zuordnung wieder.


## Ergänzung: Netzwerksitzung (WebSocket) in der Oberfläche (07.12.2026)

Die Seite `Kodi-Verbindung` enthält einen eigenen Abschnitt `Netzwerksitzung (WebSocket)`. Er leitet aus einer bereits gültigen HTTP(S)-Adresse optional `ws://…:9090/jsonrpc` beziehungsweise `wss://…:9090/jsonrpc` ab oder nimmt eine WebSocket-Adresse direkt entgegen, baut auf ausdrücklichen Befehl genau eine Sitzung auf und zeigt ausschließlich die empfangenen JSON-RPC-Methodennamen. Nutzdaten, Absender und Zeitpunkte werden weder angezeigt noch gespeichert; die Liste ist auf 20 Einträge begrenzt, neueste zuerst.

Grenzen: keine Anfragen über die Sitzung, kein Wiederaufbau, keine Wiederverbindung, keine Kodi-Authentifizierung. Ein erfolgreicher Handshake belegt weder Identität noch Gerät noch Echtheit und ist kein Testnachweis. Zugangsdaten gelten nur für den Aufbau (Passwortfeld wird sofort geleert) und werden nicht gespeichert; ohne Anmeldung wird der Endpunkt als nicht als Kodi authentifiziert gekennzeichnet. Adress-, Anmeldedaten- und Profilwechsel sowie das Schließen des Fensters brechen eine laufende Sitzung ab. Der Dienst auf Port 9090 muss in Kodi aktiviert sein; die Ableitung sendet nichts und prüft keine Erreichbarkeit. IPv6-Hosts lassen sich nicht ableiten (Klammerform wird abgelehnt) und müssen direkt eingegeben werden.

Technik: `IKodiNotificationSession`/`KodiNotificationSession` sind ein dünner Adapter um den bestehenden `KodiWebSocketNotificationClient` ohne eigene Netzwerklogik; `NetworkViewModel` führt den Zustand über einen `SessionContext` mit eigenem `CancellationTokenSource` und genau einem Empfangsloop. Den Endstatus schreibt ausschließlich der Loop; die Zwischenmeldung `Sitzung wird getrennt …` wird **vor** `Cancel()` gesetzt. Diese Reihenfolge behebt eine im Test beobachtete Wettlaufsituation, in der der Klickpfad den Endstatus überschrieb. Der Sitzungsstatus ist ein `LiveRegionTextBlock` mit `LiveSetting="Polite"`; das Schließen des Fensters ruft `NetworkViewModel.ShutdownSession()`.

Prüfnachweis: Release-Build der Projektmappe mit 0 Warnungen und 0 Fehlern; alle Testprogramme aus `scripts/test.ps1` grün, davon 64 App-Diensttests (sechs neue) und 8 Live-Region-Tests (Zählung angepasst und Prüfung ergänzt, dass der Sitzungsstatus ein Live-Feld ist); `Kodimans.UITests` (Starttest) bestanden. Neue Testfälle: Ableitung nur aus gültiger HTTP(S)-Adresse ohne Übernahme von Zugangsdaten, Abbildung aller vier Aufbaufehler, Liste ausschließlich mit Methodennamen und auf 20 begrenzt, Sitzungsende durch Server, Transportfehler, erneuter Aufbau und ausdrückliche Trennung, einmalige Zugangsdaten mit geleertem Passwortfeld, Trennung bei Adresswechsel sowie der echte Adapter gegen einen geschlossenen lokalen Port.

Interaktive Teilprüfung: Die Anwendung wurde gestartet, der Abschnitt über UI-Automation aufgerufen, `ws://127.0.0.1:9/jsonrpc` in das Feld `Kodi WebSocket-Adresse` eingetragen und `WebSocket-Sitzung verbinden` geklickt. Die Oberfläche meldete `Sitzung nicht aufgebaut: Endpunkt nicht erreichbar.`, danach war `Sitzung trennen` deaktiviert und `Sitzung verbinden` aktiv; das Fenster ließ sich regulär schließen. Damit ist die Kette Oberfläche → ViewModel → Adapter → echter Socket einmal belegt. Eine Sitzung gegen eine echte Kodi-Installation wurde in diesem Arbeitspaket **nicht** wiederholt; Wiederaufbau, Anfragen über die Sitzung und die vollständige Abnahme von A12 stehen aus. Alle M1–M8 bleiben unvollständig; ein Release ist damit nicht verbunden.

## Ergänzung: JSON-RPC-Anfragen über die Sitzung (07.12.2026)

Der WebSocket-Client kann jetzt zusätzlich zu Notifications genau eine parameterlose Anfrage senden und die zugehörige Antwort lesen. Damit existiert erstmals ein Rückkanal über dieselbe Sitzung; die Oberfläche nutzt ihn noch nicht, und gegen eine echte Kodi-Installation wurde nichts geprüft.

Technik: Ein einziges Empfangsgate (`SemaphoreSlim`) serialisiert Lesen und Anfragen, weil `ClientWebSocket` nur einen Empfänger zulässt; ein Demultiplexen über mehrere Empfangsloops wäre nicht zulässig. `KodiJsonRpcResponseParser` prüft Antworten streng: nur Objekte mit `jsonrpc` = `"2.0"`, exakt passender ganzzahliger `id`, genau einem von `result` oder `error`, ohne fremde oder doppelte Felder, Tiefe bis 8. Aus `error` wird ausschließlich der ganzzahlige Code übernommen, aus `result` nur eine Zeichenkette bis 64 Zeichen ohne Steuerzeichen; Servertexte (`message`, `data`) und strukturierte Nutzdaten bleiben unzugänglich und werden nicht protokolliert. Ausgänge sind feste Ergebnisse (`Result`, `ErrorResponse`, `Timeout`, `ClosedByServer`, `InvalidMessage`, `MessageTooLarge`, `TransportError`, `NotConnected`). Anfrage-IDs beginnen zufällig und werden je Sitzung fortlaufend vergeben (mindestens 1). Während einer Anfrage eintreffende Notifications gehen nicht verloren, sondern liegen im Ergebnis. Es gibt keine automatische Wiederholung: Nach einem Zeitlimit bleibt ungewiss, ob der Server die Anfrage ausgeführt hat.

Befund: Bei `ClientWebSocket` beendet ein abgebrochenes `ReceiveAsync` – durch Zeitlimit oder Abbruch des Aufrufers – die zugrunde liegende Verbindung. Die Sitzung ist danach nicht fortsetzbar; der Client räumt sie deshalb auf und meldet `Timeout` beziehungsweise reicht die Abbruchausnahme weiter. Ein neuer Verbindungsaufbau ist nötig. Diese Grenze ist im XML-Kommentar von `SendRequestAsync` dokumentiert und durch einen Test belegt (`ZeitlimitMeldetUngewissesErgebnisUndBeendetDieSitzung`). Zwei weitere Befunde aus den Tests: Ein `result`-Text mit Steuerzeichen oder Überlänge wird verworfen, die Antwort selbst aber angenommen; ein doppeltes Feld im Antwortobjekt wird abgelehnt.

Prüfnachweis: `dotnet build KodimansAllInOne.slnx -c Release` mit 0 Warnungen und 0 Fehlern; `dotnet test` meldet 270 Unit-Tests und 1 UI-Test grün, davon 47 neue JSON-RPC-Prüfungen (Antwortparser, Anfrageablauf über echte Loopback-Sitzungen); `scripts/test.ps1` meldet 221 `PASS`; `dotnet format KodimansAllInOne.slnx --verify-no-changes` ohne Befund. Grundlage sind ausschließlich Loopback-Sitzungen auf `127.0.0.1`; ein Live-Test gegen Kodi fand in diesem Schritt nicht statt.

Offen blieben danach: Befehle in der Oberfläche, Anbindung an `DeviceStore`, Wiederaufbau, Wiederverbindung mit begrenztem Backoff, mehrere gleichzeitige Sitzungen und Kodi-Authentifizierung. M1–M8 bleiben unvollständig; kein Release.


## Ergänzung: Ping-Befehl und begrenzter Wiederaufbau in der Oberfläche (07.12.2026)

Der Abschnitt `Netzwerksitzung (WebSocket)` hat zwei neue Möglichkeiten: die Schaltfläche `Ping senden` und einen begrenzten Wiederaufbau nach einem unerwarteten Sitzungsende. Beides arbeitet ausschließlich mit festen Texten; Servertexte und Nutzdaten bleiben unzugänglich.

Ping: `IKodiNotificationSession.SendRequestAsync(method, token)` reicht die Anfrage an `KodiWebSocketNotificationClient.SendRequestAsync` weiter, `NetworkViewModel.PingSessionAsync` sendet fest `JSONRPC.Ping`. Der Befehl `PingSessionCommand` ist nur bei aktiver Sitzung freigegeben. Angezeigt wird ausschließlich ein fester Satz aus `KodiJsonRpcCallResult.Outcome` und dem ganzzahligen `ErrorCode`: `pong` (mit dem Hinweis, dass das nur die Antwort des Dienstes belegt, nicht Identität oder Echtheit), abweichende Antwort ohne weitere Auswertung, Ablehnung mit Code, auswertungslose Antwort und „nicht mehr verbunden“. Beendet der Ping die Sitzung (Zeitlimit, Transportfehler, Serverende, unerwartete Nachricht), wartet der Befehl auf das Ende-Signal der Empfängerschleife und setzt danach den genaueren Ping-Befund; so überschreibt die Meldung weder den Endstatus noch umgekehrt.

Wiederaufbau: Auslöser sind ausschließlich `ClosedByServer`, `TransportError` und eine unerwartete Ausnahme. Es gibt höchstens drei Versuche mit 1 s, 2 s und 4 s (injizierbar über `sessionReconnectDelays`). Kein Wiederaufbau erfolgt bei `InvalidMessage` und `MessageTooLarge` (die Sitzung gilt als nicht vertrauenswürdig), nach ausdrücklichem Trennen oder beim Schließen des Fensters sowie für Sitzungen, die mit Zugangsdaten aufgebaut wurden — das Passwort wird nicht gespeichert und deshalb nicht erneut verwendet. Ein zusätzlicher Zähler (`SessionContext.ReconnectGeneration`) begrenzt auch eine Folge von Aufbauten, die der Server sofort wieder schließt, auf dieselbe Anzahl; damit kann kein Server eine Endlosschleife erzeugen. Während der Wartezeit ist `Sitzung trennen` aktiv und bricht den Versuch ab (`Wiederaufbau abgebrochen`). Nachrichten aus der Unterbrechung werden nicht nachgeliefert, und die Meldungszählung läuft weiter.

Vorarbeit im Client: `KodiWebSocketNotificationClient` liest den Socket jetzt in genau einer Pumpe statt in einem Empfangsgate. Sie ordnet Antworten mit exakt passender ID der wartenden Anfrage zu und legt Notifications in einen begrenzten Puffer (`MaximumBufferedNotifications` = 128, Rückstau statt Verlust) für `ReceiveAsync`; während einer Anfrage eintreffende Notifications gehen dadurch weder verloren noch blockieren sie das Lesen. Korrektur des A13-Befunds: Ein Abbruch von `ReceiveAsync` beendet die Verbindung nicht mehr, weil der Aufrufer nur den Puffer liest; ein Zeitlimit oder Abbruch einer Anfrage räumt die Sitzung weiterhin auf. Zwei neue Loopback-Tests belegen gleichzeitiges Lesen und Senden sowie 133 Nachrichten bei 128 Plätzen ohne Verlust in Reihenfolge (272 Unit-Tests gesamt).

Befund: Die erste Fassung des Tests `Trennen während des Wiederaufbaus bricht den Versuch ab` wartete auf einen Statustext, der nie kam, weil die Test-Fabrik die erste Sitzung nicht zurückgab und das Schließen deshalb ins Leere lief; der Fehler lag im Test, nicht im ViewModel. Zusätzlich ist `TryReconnectAsync` jetzt gegen unerwartete Ausnahmen abgesichert (fester Statustext statt unbeobachteter Task-Ausnahme).

Prüfnachweis: `dotnet build KodimansAllInOne.slnx -c Release` mit 0 Warnungen und 0 Fehlern; `dotnet test` meldet 272 Unit-Tests und den UI-Starttest grün; `scripts/test.ps1` meldet 228 `PASS` (vorher 221), davon 71 App-Diensttests; `dotnet format KodimansAllInOne.slnx --verify-no-changes` ohne Befund. Neue Testfälle: Ping nur bei aktiver Sitzung, alle Ping-Ausgänge (pong, abweichend, Fehlercode, auswertungslos, getrennt), Sitzungsende durch einen Ping ohne Antwort, Wiederaufbau ohne Anmeldung samt Meldungsempfang danach, kein Wiederaufbau bei Zugangsdaten, erfolglose Versuche mit festem Endtext, Abbruch durch `Sitzung trennen` und kein Wiederaufbau bei fehlerhaften Nachrichten. Grundlage sind ausschließlich synthetische Sitzungen; gegen eine echte Kodi-Installation wurde in diesem Schritt nichts geprüft.

Offen: interaktive Abnahme in der Oberfläche (Fokus, Live-Region, kleines Fenster), Anbindung an `DeviceStore`, Kodi-Authentifizierung über die Sitzung, mehrere gleichzeitige Sitzungen und die Prüfung von Ping und Wiederaufbau gegen eine echte Kodi-Installation. M1–M8 bleiben unvollständig; kein Release.

## Arbeitspaket A15: Geräteablage über `DeviceStore` und Live-Prüfung gegen Kodi 21.3 (07.12.2026)

Umgesetzt: Die Oberfläche legt ihre Geräteliste jetzt über `Kodimans.Core.Networking.DeviceStore` ab. `KodiProfileStorage` (App-Projekt) schreibt dieselbe Datei `devices.json` weiter, aber im Geräteformat mit `host`, `port`, `transport`, `source`, `userName` und `credentialKey`; `userName` und `credentialKey` bleiben leer, weil die Oberfläche weiterhin nur Name und Endpunkt erfasst. Ein Bestand im früheren Profilformat (`version`/`profiles`) wird beim ersten Laden einmalig gelesen, in das Geräteformat übernommen und zurückgeschrieben; eine beschädigte Datei wird wie bisher ohne Dateiinhalt abgelehnt. Der Ablageordner ist jetzt injizierbar (`new KodiProfileStorage(directory)`), damit die Ablage ohne Benutzerprofil prüfbar ist; im Betrieb bleibt `AppPaths.LocalDataDirectory` die Vorgabe. Es wird weiterhin nichts automatisch verbunden und kein Passwort gespeichert.

Live-Prüfung gegen die portable Testinstallation (Kodi 21.3, `test-environment/Kodi`, mit `kodi.exe -p`): `guisettings.xml` vor dem Lauf bytegenau gesichert und nach dem Lauf zurückgeschrieben, SHA-256 vorher/nachher `4A8993D6…13E0D6`; zusätzlich wurde der HTTP-Webserver zeitweise über dieselbe Datei aktiviert und danach zurückgenommen. Der Live-Harness `tests\Kodimans.Network.Tests` hat dafür die Schritte `--ping` (Anfrage über die Sitzung), `--deny` (Aufbau ohne Anmeldung) und einen Abschlussschritt „neuer Aufbau nach dem Kodi-Ende“ erhalten; er bleibt ein manueller Harness außerhalb von `scripts/test.ps1`.

Ergebnis gegen `ws://127.0.0.1:9090`: Verbindung `Connected`; `JSONRPC.Ping` liefert über die Sitzung `Result` mit Text `pong`; `NotifyAll` erscheint als geprüfte Notification `Other.live`; `Application.SetMute` erzeugt `Application.OnVolumeChanged`, der Ausgangswert wird zurückgesetzt; `Application.Quit` liefert `System.OnQuit`, danach endet die Sitzung als `TransportError`; ein neuer Aufbau nach dem Ende der Installation endet als `Unreachable` (keine automatische Wiederholung). Alle Live-Prüfungen bestanden.

Interaktive Abnahme in der laufenden Release-Anwendung (Kodi parallel gestartet, Bedienung und Auslesen über UI Automation): HTTP-Adresse `http://127.0.0.1:8080` eingegeben, „Aus HTTP-Adresse ableiten“ ergab `ws://127.0.0.1:9090/jsonrpc` mit Statustext „WebSocket-Adresse abgeleitet (Port 9090) …“; „Ping senden“ und „Sitzung trennen“ waren vor dem Aufbau gesperrt; nach „Sitzung verbinden“ waren Ping und Trennen freigegeben und „Sitzung verbinden“ gesperrt; der Ping meldete „Ping über die Sitzung beantwortet: „pong“. Das belegt nur die Antwort dieses Dienstes, nicht Identität oder Echtheit des Geräts.“; nach „Sitzung trennen“ erschien „Sitzung getrennt. Es erfolgt kein automatischer Wiederaufbau.“ mit wieder freigegebenem Verbinden und gesperrtem Ping. Damit ist der Weg Oberfläche → Sitzung → echter Dienst einmal vollständig belegt.

Wiederaufbau gegen die echte Installation: In derselben Abnahme wurde Kodi während der verbundenen Sitzung hart beendet. Drei Sekunden später zeigte die Anwendung „Wiederaufbauversuch 1 von 3 läuft; es werden keine Zugangsdaten verwendet.“, ließ „Ping senden“ gesperrt und „Sitzung trennen“ weiterhin aktiv (Abbruch bleibt möglich). Nach fünfzehn Sekunden stand „Transportfehler. Automatischer Wiederaufbau blieb nach 3 Versuchen ohne Erfolg (zuletzt: Endpunkt nicht erreichbar); bitte ausdrücklich neu verbinden.“, „Sitzung verbinden“ war wieder freigegeben, Ping und Trennen gesperrt. Belegt ist damit der Auslöser (Transportfehler durch das Serverende), die Zahl der Versuche, der Verzicht auf Zugangsdaten und der feste Endtext; nicht belegt ist ein Wiederaufbau, der tatsächlich wieder verbindet, weil die Installation während des Versuchs nicht erneut bereitstand.

Befund zur Kodi-Authentifizierung über die Sitzung: Mit aktiviertem HTTP-Webserver (Port 8080) verlangt Kodi 21.3 Basic-Anmeldung — ohne Kopfzeile antwortet der Dienst `401 Unauthorized` mit `WWW-Authenticate: Basic realm="Kodi"`, mit gültiger Kopfzeile liefert `POST /jsonrpc` `200` und `{"id":1,"jsonrpc":"2.0","result":"pong"}`. Ein WebSocket-Upgrade auf `ws://…:8080/jsonrpc` wird dagegen nicht vollzogen: Der Dienst antwortet mit `HTTP/1.1 200 OK` und der vollständigen Methodendokumentation (207 492 Byte) statt `101 Switching Protocols`, unabhängig von `Upgrade`/`Connection`-Schreibweise, `Origin`, `Sec-WebSocket-Protocol` und `Sec-WebSocket-Key`. Der Client meldet das korrekt als `RejectedByServer`, ohne Zugangsdaten als `AuthenticationRequired`. Eine authentifizierte WebSocket-Sitzung über den HTTP-Webserver ist auf dieser Installation damit nicht belegbar; die Anmeldung gilt nur für den Aufbau, und Kodi-Zugangsdaten werden weiterhin nicht gespeichert oder beim Wiederaufbau verwendet.

Prüfnachweis: `dotnet build KodimansAllInOne.slnx -c Release` mit 0 Warnungen und 0 Fehlern; `dotnet test` meldet 272 Unit-Tests und den UI-Starttest grün; `scripts/test.ps1` meldet 230 `PASS` (vorher 228), davon 73 App-Diensttests; `dotnet format KodimansAllInOne.slnx --verify-no-changes` ohne Befund. Neue Testfälle: Rundlauf der Ablage im Geräteformat (HTTP und HTTPS, ohne Zugangsfelder), einmalige Übernahme des Profilbestands samt Umschreiben der Datei und Ablehnung einer ungültigen Gerätedatei ohne Dateiinhalt in der Fehlermeldung.

Offen bleiben: mehrere gleichzeitige Sitzungen (bewusst genau eine je Fenster, im Code durch `_session`/`CanEdit` erzwungen und nicht abgenommen), ein Wiederaufbau, der tatsächlich wieder verbindet (der erfolglose Pfad ist live belegt, der erfolgreiche nicht), jede Prüfung von Ping und Wiederaufbau auf einem zweiten Kodi-Build oder einer anderen Plattform, Protokollpfad der Sitzung sowie M4–M8. M1–M8 bleiben unvollständig; kein Release.


## Ergänzung: Sitzungsereignisse im Journal und erfolgreicher Wiederaufbau (07.12.2026)

Die Netzwerksitzung erscheint jetzt im Diagnosejournal, und der erfolgreiche Wiederaufbau ist gegen eine echte Installation belegt. Damit sind die drei offenen A15-Punkte „Sitzungsereignisse protokollieren“, „Wiederaufbau, der tatsächlich wieder verbindet“ und „eine Sitzung je Fenster“ erledigt; ein zweiter Kodi-Build, eine andere Plattform und M4–M8 bleiben offen.

Journal: Neun feste Codes ergänzt — `NetworkSessionConnected`, `NetworkSessionConnectFailed`, `NetworkSessionDisconnected`, `NetworkSessionProtocolFailure`, `NetworkSessionEnded`, `NetworkSessionReconnectSucceeded`, `NetworkSessionReconnectFailed`, `NetworkSessionPingAnswered`, `NetworkSessionPingEnded`. Schweregrade: Aufbau, Trennung, Ping-Antwort und erfolgreicher Wiederaufbau `Information`; Sitzungsende, Aufbau- und Wiederaufbaufehler sowie Ping-Ende `Warning`; Protokollfehler (`InvalidMessage`/`MessageTooLarge`) `Error`, weil sie keinen Wiederaufbau auslösen. `NetworkViewModel` erhielt einen optionalen Konstruktorparameter `DiagnosticEventLog?`, den `ShellViewModel` mit dem vorhandenen Journal übergibt; ein privater Helfer `RecordDiagnostic(code)` schreibt ausschließlich den Code. Adresse, Endpunkt, Benutzername, Methodennamen, Servertexte und Zugangsdaten gelangen nicht ins Journal. Der Ping-Ende-Pfad wartet wie der Statuspfad auf `context.Ended`, damit der genauere Ping-Befund nicht vom allgemeinen Sitzungsende überschrieben wird.

Tests (synthetisch): Ein xUnit-Test prüft die Schweregradzuordnung aller neun Codes (273 Unit-Tests gesamt). Vier neue App-Diensttests (77 gesamt): (1) Codefolge für Aufbau → Ping → Sitzungsende → Wiederaufbau → Trennung, (2) fehlgeschlagener Aufbau und Protokollfehler ohne Wiederaufbau als Warnung beziehungsweise Fehler, (3) erfolgloser Wiederaufbau und unbeantworteter Ping als Warnungen, (4) genau eine Sitzung je Fenster — während einer laufenden Sitzung sind weitere Aufbauten gesperrt, ein Ende schließt die Sitzung, und erst nach ausdrücklicher Trennung ist ein neuer Aufbau möglich.

Live-Nachweis des erfolgreichen Wiederaufbaus: neuer Harness `dotnet run --project tests\Kodimans.App.Tests -c Debug -- --live-reconnect`. Er verweigert den Lauf, wenn ein fremder `kodi.exe`-Prozess läuft oder die Ports 8080/9090 belegt sind, sichert `portable_data/userdata/guisettings.xml` bytegenau (SHA-256) und aktiviert den JSON-RPC-Dienst nur in dieser Kopie, startet Kodi portabel (`-p`), wartet bis 120 s auf Port 9090, baut `ws://127.0.0.1:9090/jsonrpc` auf, prüft einen Ping, beendet Kodi hart, startet es erneut und wartet bis 90 s auf den automatischen Wiederaufbau samt Ping. Ergebnis von drei Läufen: Kodi war nach 2,1 s, 1,5 s und 2,0 s wieder bereit, die Anwendung meldete jeweils „Wiederaufbau bestätigt: Sitzung wieder aufgebaut (Versuch 1 von 3, ohne Anmeldung). Meldungen aus der Unterbrechung wurden nicht nachgeliefert.“, danach „Ping über die wieder aufgebaute Sitzung beantwortet.“ und schrieb die Codefolge `NetworkSessionConnected, NetworkSessionPingAnswered, NetworkSessionEnded, NetworkSessionReconnectSucceeded, NetworkSessionPingAnswered, NetworkSessionDisconnected`. Es gelten die Standardabstände 1 s/2 s/4 s; alle drei Läufe endeten mit `EXIT=0`, und `guisettings.xml` war jedes Mal bytegenau wiederhergestellt („wiederhergestellt: bytegenau“).

Prüfnachweis: `scripts/test.ps1` → Release-Build mit 0 Warnungen und 0 Fehlern, 234 `PASS`, 0 `FAIL` (vorher 230); `dotnet test KodimansAllInOne.sln -c Release` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler; `dotnet format KodimansAllInOne.sln --verify-no-changes` ohne Befund.

Grenzen: Der Live-Lauf braucht exklusiven Zugriff auf die portable Testinstallation und ist deshalb nicht Teil von `scripts/test.ps1`; geprüft ist genau ein Kodi-Build (21.3) auf Windows. Ein Wiederaufbau belegt nur die Antwort des Dienstes, nicht Identität oder Echtheit des Geräts, und Nachrichten aus der Unterbrechung werden nicht nachgeliefert. Ein Journal-Eintrag belegt nur den Übergang im ViewModel, nicht den Erfolg am Gerät; das Journal hat weiterhin kein prozessübergreifendes Schreibrecht. Offen bleiben: Wiederaufbau auf einem zweiten Kodi-Build oder einer anderen Plattform, mehrere gleichzeitige Sitzungen über ein Fenster hinaus (bewusst eine je Fenster, jetzt auch getestet), Authentifizierung über die WebSocket-Sitzung, Anbindung an `DeviceStore` sowie M4–M8. M1–M8 bleiben unvollständig; ein Release ist damit nicht verbunden.


## Abschluss der offenen A15-Punkte (07.12.2026)

Erledigt sind die vier offenen Punkte aus dem vorigen Abschnitt: Sitzungsadresse aus dem Geräteprofil, Anmeldung über die Sitzung, Protokollpfad im Dauerbetrieb und ein zweiter Kodi-Build. Eine andere Plattform und M4–M8 bleiben offen.

Geräteprofil → Sitzung: Der neue Befehl „Aus Geräteprofil ableiten“ (`DeriveSessionFromProfileCommand`) leitet die WebSocket-Adresse unmittelbar aus dem gewählten Profil der Ablage `devices.json` ab (Port 9090, `wss` bei HTTPS), übernimmt die HTTP-Adresse des Profils, leert Benutzername und Anmeldehinweis und baut nichts auf; während einer laufenden Sitzung ist er wie die übrigen Aufbaubefehle gesperrt. Die Ableitung teilt sich den Helfer `TryApplyDerivedSessionAddress` mit „Aus HTTP-Adresse ableiten“. Neuer App-Diensttest (79 gesamt) prüft Ableitung aus einem HTTPS-Profil (`wss://kodi.example.test:9090/jsonrpc`), Übernahme der HTTP-Adresse, keine Zugangsdaten, keine Sitzung und den Statustext ohne Zugangsdaten; der bestehende Sperrtest prüft den neuen Befehl während einer Sitzung mit.

Live-Nachweis Anmeldung (neuer Harness `--live-auth`): In der portablen Testinstallation werden `services.webserver=true`, `services.webserverauthentication=true` sowie Benutzername und Passwort gesetzt, Kodi portabel gestartet und drei Aufbauten geprüft. Ergebnis auf Kodi 21.3 und Kodi 20.5 gleich: ohne Zugangsdaten, mit falschem und mit richtigem Passwort wurde der WebSocket-Aufbau auf `ws://127.0.0.1:9090/jsonrpc` jeweils angenommen und ein `JSONRPC.Ping` mit `pong` beantwortet. Gegenprobe am HTTP-Dienst (Port 8080) mit denselben Daten: ohne Kopfzeile `AuthenticationRequired`, mit gültiger Kopfzeile `Pong`. Damit ist belegt: Die Zugangsdaten wirken am HTTP-Dienst, der WebSocket-Dienst auf Port 9090 prüft sie nicht. Die App kann Zugangsdaten übergeben, der Dienst unterscheidet die Fälle dort aber nicht; der Hinweistext der Sitzung nennt diesen Live-Stand. `guisettings.xml` war in beiden Läufen bytegenau wiederhergestellt, beide endeten mit `EXIT=0`.

Protokollpfad im Dauerbetrieb: Neuer App-Diensttest schreibt 200 Einträge in ein `RollingFileDiagnosticJournal` (1 KiB, drei Dateien). Geprüft: genau drei Dateien, keine Datei über dem Limit, jede Zeile im festen Format `Zeitstempel (UTC) Schweregrad Code`, jüngster Eintrag in der aktiven Datei, ausschließlich der geschriebene Code, ältere Einträge werden beim Rotieren verworfen, ungültige Grenzen werden abgelehnt. Das Journal bleibt ohne prozessübergreifendes Schreibrecht.

Zweiter Kodi-Build: Kodi 20.5 „Nexus“ (win64, `kodi-20.5-Nexus-x64.exe` von mirrors.kodi.tv) wurde nach `test-environment\Kodi-20.5` installiert und einmal portabel gestartet, damit `guisettings.xml` entsteht (Inhalt: `services.webserver` aus, gleiches Format wie bei 21.3). Beide Harnesses wurden über den neuen Schalter `--kodi-dir` gegen diesen Build gefahren: `--live-reconnect` bestätigte den erfolgreichen Wiederaufbau (Kodi nach 2,0 s wieder bereit, „Versuch 1 von 3, ohne Anmeldung“, anschließend Ping beantwortet, Codefolge `NetworkSessionConnected, NetworkSessionPingAnswered, NetworkSessionEnded, NetworkSessionReconnectSucceeded, NetworkSessionPingAnswered, NetworkSessionDisconnected`, bytegenau wiederhergestellt, `EXIT=0`); `--live-auth` zeigte dasselbe Anmeldeverhalten wie 21.3. Danach wurde `--live-reconnect` erneut gegen die Standardinstallation (21.3) gefahren und bestand ebenfalls. Beide Harnesses nutzen jetzt gemeinsame Helfer (`LiveKodiEnvironment`); `--kodi-dir` akzeptiert nur Verzeichnisse innerhalb von `test-environment` und verweigert den Lauf bei fremdem `kodi.exe` oder belegten Ports 8080/9090.

Prüfnachweis: Release-Build 0 Warnungen/0 Fehler; `dotnet test` 273 Unit-Tests und 1 UI-Starttest; `scripts/test.ps1` 236 `PASS`/0 `FAIL` (vorher 234); `dotnet format --verify-no-changes` ohne Befund. Live-Läufe: `--live-reconnect` gegen 21.3 und 20.5, `--live-auth` gegen 21.3 und 20.5, alle `EXIT=0`.

Grenzen und offen: Andere Plattformen (Linux/macOS mit Avahi/Bonjour) bleiben ungeprüft; der zweite Build lief auf derselben Windows-Installation und ist kein Plattformnachweis. Ein Fenster führt weiterhin genau eine Sitzung; eine zweite gleichzeitige Sitzung ist bewusst ausgeschlossen und nicht vorgesehen, nicht nur ungetestet. Die Anmeldung über die Sitzung ist belegt, hat auf Port 9090 aber keine Wirkung, weil Kodi sie nicht prüft. Das Journal belegt nur Übergänge im ViewModel, nicht den Erfolg am Gerät. M4–M8 sind nicht begonnen: Ihre Akzeptanzkriterien stehen im ursprünglichen Master-Prompt und liegen im Repository nicht vor; ohne sie wäre ein Meilenstein nur vorgetäuscht. M1–M8 bleiben unvollständig; ein Release ist damit nicht verbunden.


## Abnahmekriterien für M4–M8 festgelegt (07.12.2026)

Der Blocker aus dem A15-Abschluss ist geschlossen: Die Akzeptanzkriterien für M4 bis M8 liegen jetzt im Repository unter `docs/meilensteine/` — `README.md` (Herkunft, Abnahmeregeln, Statusmatrix) sowie `M4-Diagnose.md`, `M5-Addons.md`, `M6-Backup-Recovery.md`, `M7-Live-Control.md`, `M8-Release.md`. Sie sind aus ROADMAP, ARCHITECTURE, SECURITY und dem vorhandenen Code abgeleitet und als solche gekennzeichnet; bei Abweichung gilt der Master-Prompt. Jedes Kriterium ist nummeriert (M4-1 … M8-9), prüfbar formuliert und verlangt einen Nachweis in `docs/reports/TEST-REPORT.md`; jeder Meilenstein nennt ausdrücklich, was **nicht** dazugehört. `ROADMAP.md` verweist an der Meilensteinübersicht auf diese Dateien.

Kern der Kriterien: M4 verlangt eine lesende, größenbegrenzte Diagnose einer ausdrücklich gewählten `kodi.log` mit festen Codes, Unveränderlichkeitsnachweis und Live-Lauf; M5 Inventar, Kodi-Versionsregeln, zyklenfesten Graphen und Unveränderlichkeitsnachweis; M6 ein echtes Backup mit Manifest, Zip-Slip-Tests und Wiederherstellung ausschließlich nach Prüfung und Bestätigung; M7 zwölf freigegebene Methoden mit einer Aktion je Auslösung und Live-Beleg; M8 die Abnahme selbst mit Build-, Test-, Sicherheits-, Barrierefreiheits- und Auslieferungskriterien sowie ausdrücklicher Bestätigung durch den Nutzer.

Zwei Punkte sind keine Testlücken, sondern Entscheidungen. Sie stehen mit Umgebungsbefund, Prüfplan und Optionen in `docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md`: (1) Ein Plattform-Live-Nachweis unter Linux/macOS ist auf dieser Maschine strukturell nicht führbar — `wsl -l -v` meldet keine Distribution, `docker` ist nicht installiert, ein Linux-Host fehlt; enthalten ist ein reproduzierbarer Prüfplan für Ubuntu 24.04 mit Xvfb und portablem Kodi. (2) Mehrere gleichzeitige Sitzungen je Fenster sind eine Design-Grenze; ein Umbau ist als eigenes Arbeitspaket mit Sicherheitsfolgen beschrieben.

Nicht geprüft: Es wurde in diesem Schritt kein Meilenstein begonnen und kein Live-Lauf wiederholt; geändert wurden ausschließlich Dokumente. Build, Tests und Format sind deshalb unverändert zum vorigen Messstand (0 Warnungen, 273 Unit-Tests, 1 UI-Starttest, 79 App-Diensttests, `scripts/test.ps1` 236 `PASS`/0 `FAIL`). Nächster Schritt: M4 (Diagnose) umsetzen, mit den Kriterien M4-1 bis M4-8 als Abnahmemaßstab; die beiden Entscheidungen aus `OFFENE-ENTSCHEIDUNGEN.md` sind vorher oder parallel zu treffen.


## M4 erstes Inkrement: lesender Diagnose-Kern (07.12.2026)

Neu: `src/Kodimans.Core/Health/KodiLogDiagnosticsReader.cs` mit `KodiLogDiagnosticsOptions` und `KodiLogDiagnosticsResult`. Der Leser öffnet genau eine ausdrücklich übergebene Datei mit `FileMode.Open`/`FileAccess.Read`/`FileShare.ReadWrite`, dekodiert zeilenweise strikt als UTF-8 und erkennt ausschließlich das Kodi-Präfix `yyyy-MM-dd HH:mm:ss.fff T:thread level` mit `debug`, `info`, `notice`, `warning`, `error`, `fatal`. Fremdformat, Stacktraces, unbekannte Level und Leerzeilen zählen als Zeile, aber nicht als erkannt. Ungültiges UTF-8, NUL-Bytes, überlange Zeilen, erreichte Byte-/Zeilengrenze und eine mitten in der Zeile endende Datei ergeben `PartiallyRead`; ein Abbruch `Cancelled`. Grenzen sind injizierbar (Standard 64 MiB/500 000 Zeilen/8 192 Zeichen, hart 512 MiB/5 000 000/65 536) und werden vor dem Öffnen geprüft. Das Ergebnis enthält nur Enums und Zahlen. `LogObservationState` hat den Wert `Cancelled` erhalten; die Regelprüfung blieb unverändert, weil sie nur `NotChecked`/`Missing`/`Unavailable` auf Zähler prüft. Neue Journalcodes `KodiLogDiagnosticsStarted`/`Completed` (`Information`), `KodiLogDiagnosticsPartial`/`Failed` (`Warning`) — noch ohne Aktion.

Tests: `tests/Kodimans.Health.Tests` hat jetzt 15 Prüfungen (vorher 8), alle `PASS`: Unveränderlichkeit über SHA-256 und Schreibzeitpunkt, Präfixerkennung mit Gegenbeispielen, ungültiges UTF-8/Binärinhalt, Überlänge und Zeilenlimit, Missing/leerer Pfad/`null`/sechs ungültige Grenzen, leere Datei, Abbruch, Reflexionstest auf Inhaltsfreiheit, feste Journal-Schweregrade.

Messstand: Release-Build 0 Warnungen/0 Fehler; `dotnet test KodimansAllInOne.slnx` → 273 Unit-Tests und 1 UI-Starttest, 0 Fehler; `scripts/test.ps1` → 245 `PASS`, 0 `FAIL`; `dotnet format --verify-no-changes` ohne Befund.

Nicht erledigt und ausdrücklich offen: M4-5 (Oberfläche: Auswahl der Logdatei, Anzeige der Befunde, Live-Region, Sperren während des Laufs), der Anschluss der vier Journalcodes an eine Aktion, M4-8 (Live-Lauf gegen eine echte `kodi.log`). Damit ist M4 **nicht** abgenommen. Stand je Kriterium in `docs/meilensteine/M4-Diagnose.md`.


## M4 zweites Inkrement: Oberfläche, Journal-Anschluss und Live-Nachweis (07.12.2026)

Neu in der Oberfläche: `ShellViewModel.DiagnoseLogCommand` mit Button „Kodi-Log diagnostizieren“ in `MainWindow.xaml` (lokaler Explorer, neben „Logübersicht anzeigen“). Der Befehl liest je erkanntem Benutzerdaten-Pfad ausschließlich `kodi.log` über den bestehenden `KodiLogDiagnosticsReader`, ausgeführt auf `Task.Run` und mit `_scanCancellation` abbrechbar. Die Ausgabe ist auf höchstens eine feste Zeile je Befundcode begrenzt, nennt keine Pfade, Logzeilen oder Ursachen, kennzeichnet Teilbefunde und fehlende Dateien fest und wertet einen Nullbefund nicht als Gesundmeldung. Der Zustand erscheint in `ScanStatus`, das als `LiveRegionTextBlock` an eine `Polite`-Live-Region gebunden ist; während des Laufs sind `ScanCommand`, `AnalyzeLogsCommand` und `DiagnoseLogCommand` gesperrt, „Prüfung abbrechen“ bricht ab.

Journal: Start (`KodiLogDiagnosticsStarted`) vor dem Lauf, danach genau ein Abschluss `Completed`/`Partial`/`Failed`; Abbruch nur mit `Started`, ohne Abschluss. Keine Pfade, Zahlen oder Freitexte im Journal.

Tests: fünf neue App-Diensttests in `tests/Kodimans.App.Tests/Program.cs` (Fake-`IKodiLogDiagnostics`): feste Befundzeilen ohne Pfadleck und Journalfolge Start→Completed; Teilbefund → `Partial`; fehlende Datei → `Failed`; Sperre/Abbruch ohne Befundübernahme, nur `Started`; Dienstfehler → `Failed` ohne Geheimnisse, Befehl danach nutzbar. Alle `PASS`.

Live-Nachweis M4-8 (nur lesend, ausdrücklich bereitgestellte Testordner): Leser gegen `test-environment/Kodi/portable_data/kodi.log` (Kodi 21.3, 65 766 Bytes) → `Read`, 542 Zeilen, 537 erkannte Marker, Befund `WarningMarkers: 4`, 0 übersprungen; gegen `test-environment/Kodi-20.5/portable_data/kodi.log` (Kodi 20.5, 66 692 Bytes) → `Read`, 541 Zeilen, 540 erkannte Marker, Befund `WarningMarkers: 2`, 0 übersprungen. Keine Änderung an den Dateien (Leser öffnet `FileAccess.Read`/`FileShare.ReadWrite`).

Nebenläufigkeit ergänzt: Vier Tests in `tests/Kodimans.Health.Tests` decken die Lücke „gleichzeitig von Kodi beschriebene Datei“ ab — „Ein gleichzeitig offener Schreiber blockiert die Diagnose nicht“ (Schreiber hält die Datei offen und hängt vollständige Zeilen an; der Leser liest 4 Zeilen und 3 Befunde, weiteres Anhängen bleibt möglich), „Eine mitten im Schreiben endende Datei ergibt einen Teilbefund“ (abgeschnittene letzte Zeile → `PartiallyRead`, genau eine übersprungene Zeile, keine Ausnahme), „Ein Umbenennen während eines offenen Lesehandles gelingt (Rotation)“ und „Dauerlast: gleichzeitiges Anhängen während wiederholter Läufe bleibt konsistent“ (rund 1,5 s fortlaufend, viele Läufe, nie eine Ausnahme, `SkippedLines` ≤ 1). Dafür teilt der Leser jetzt zusätzlich `FileShare.Delete` mit, damit Kodi die Datei trotz offenem Lesehandle rotieren (umbenennen) kann. Health-Programm meldet 21 `PASS`.

Messstand: Release-Build 0 Warnungen/0 Fehler; `dotnet test` → 273 Unit-Tests und 1 UI-Starttest, 0 Fehler; `scripts/test.ps1` → **254 `PASS`/0 `FAIL`** (vorher 252); `dotnet format --verify-no-changes` ohne Befund.

Offen/nicht geprüft nach diesem Stand: Live-Abbruch am laufenden Fenster (nicht reproduzierbar, weil der Lauf 66 KiB in <0,5 s liest; Abbruch doppelt durch Tests belegt — Reader-`Cancelled` und `ShellViewModel` mit blockierendem Dienst); Lauf gegen weitere produktive Kodi-Daten nur mit ausdrücklicher Autorisierung (es existiert genau eine); Plattformen außerhalb Windows (kein Linux-/macOS-Host; Core per statischer Prüfung plattformneutral, einziger Treffer `Path.DirectorySeparatorChar`); akustische Live-Region-Ansage (UIA-Ereignis und Automationsname über `Kodimans.LiveRegion.Tests` belegt). Förmliche Abnahme M4: Checkliste in `docs/meilensteine/M4-ABNAHME.md`, Nutzerbestätigung offen; Kriterienstand in `docs/meilensteine/M4-Diagnose.md`.

Live-Durchklick der Diagnose am laufenden Fenster (Debug-Build, per UI Automation, nach ausdrücklicher Nutzerfreigabe zum Lesen): „Bekannte Orte und Auswahl prüfen“ erkannte eine echte Kodi-Userdata (`…\AppData\Roaming\Kodi\userdata`, `UserDataOnly`), wodurch „Kodi-Log diagnostizieren“ von gesperrt (`Enabled=False`) auf aktiv (`Enabled=True`) wechselte. Ein Klick las rein lesend `kodi.log` (66.482 Bytes, 493 ms): Status „Kodi-Log-Diagnose abgeschlossen…“, Ausgabe „Kodi-Log 1: vollständig gelesen; Zeilen: 552; erkannte Marker: 547.“ und eine Befundzeile „Befund Warnungsmarker (Warnung): 4.“ — ohne Logzeilen/Pfade. Die Datei blieb bytegenau unverändert (SHA-256 `1F81DF33…F8BB76A` vor=nach, mtime gleich, kein Kodi-Prozess). Live-Abbruch nicht auslösbar (<0,5 s); Abbruch durch `Kodimans.App.Tests` mit blockierendem Dienst belegt. Screenreader-/Höreindruck: das UIA-`LiveRegionChanged` samt Text als Automationsname ist belegt (`Kodimans.LiveRegion.Tests`, acht Prüfungen), eine akustische Ansage durch eine reale Sprachausgabe nicht; PowerShell-UIA erhält in dieser Umgebung keine Ereignisse. Die Standardort-Prüfung meldete erstmals 1 echte Installation (frühere Bestandsaufnahme: keine).


## M5 Add-ons: Live-Nachweis Inventar und Statuskorrektur (07.12.2026)

Ehrliche Bestandsaufnahme: Der Meilenstein war im Code weiter als die README behauptete. `Kodimans.LocalAccess.KodiAddonInventoryAnalyzer` liest bereits `addon.xml` mit einem begrenzten, DTD-freien Parser (1 MiB, kein Resolver, fehlend/ungültig → Auslass mit Hinweis), `AddonDependencyGraph`/`AddonMinimumVersion` prüfen Abhängigkeiten und Mindestversionen, `ShellViewModel.AnalyzeAddonsAsync` begrenzt die Anzeige auf 200 mit sichtbarem Hinweis und blendet `InstallationOnly`/`SubProfile` ohne Datenpfad aus.

Neu (M5-8): Live-Harness `--live-addons` (`tests/Kodimans.App.Tests/LiveAddons.cs`), rein lesend gegen `test-environment/Kodi/addons`. Ergebnis: 55 Manifeste → `Complete`, 55 Add-ons, 0 ausgelassen, 0 ohne Version, 62 Abhängigkeiten; SHA-256-Aggregat der `addon.xml` vor=nach (PASS). Release-Build 0/0, Format sauber.

Damit sind M5-1 bis M5-8 im Kern belegt. Die drei benannten Abweichungen wurden am 07.12.2026 angeglichen: (1) Anzeigename wird jetzt aus `addon.xml` gelesen (max. 128 Zeichen, Steuerzeichen verworfen) und in Oberfläche/Inventar gezeigt; (2) der Versionsvergleich folgt den Kodi-Regeln (`~`-Suffixe, `:`-Epoche, `-`-Revision), ungültige/fehlende Angaben bleiben `Unknown`; (3) Grenzwerte vereinheitlicht auf Manifest 256 KiB und Graph 2 000 Knoten/10 000 Kanten. Nächster Schritt: förmliche M5-Abnahme.

## M5 Add-ons: Anzeigename, Kodi-Versionsregeln und Grenzwerte angeglichen (07.12.2026)

Drei zuvor benannte Abweichungen wurden behoben und mit Tests belegt.

1. Anzeigename: `KodiAddonInventoryAnalyzer` liest jetzt das optionale `name`-Attribut der `<addon>`-Wurzel (nur bei Tiefe 0, auf 128 Zeichen begrenzt, Steuerzeichen verworfen) in `KodiAddonInfo.Name`. Oberfläche und Live-Harness zeigen `Name (id)`, falls vorhanden. Ein Test prüft das gelesene Attribut und das Verwerfen von Steuerzeichen.
2. Kodi-Versionsregeln: `AddonMinimumVersion.Compare` folgt jetzt den Kodi-Regeln — numerische Punktsegmente, `~`-Suffix (kleiner als die Basisversion), `:`-Epoche (gewinnt vor dem Strichvergleich) und `-`-Revision. Ungültige, fehlende oder unpassende Angaben bleiben `Unknown`. Neue Tests decken Suffix, Epoche und Revision ab; das sichtbare Urteil lautet „Mindestversion erreicht“, wenn die Regel erfüllt ist.
3. Grenzwerte: Manifest-Obergrenze 1 MiB → 256 KiB; `AddonDependencyGraph` 5 000/100 000 → 2 000 Knoten/10 000 Kanten (Kette im Test 2 000 Knoten/1 999 Kanten). Der UI-Wächter nutzt die Konstanten bereits dynamisch.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **256 PASS, 0 FAIL** (vorher 254); `dotnet format --verify-no-changes` ohne Befund; Live-`--live-addons` unverändert `Complete` (55 Manifeste, 0 ausgelassen, 0 ohne Version, 62 Abhängigkeiten, SHA-256 vor=nach). Förmliche M5-Abnahme am 07.12.2026 durch den Nutzer bestätigt.

## M6 Backup & Recovery begonnen (07.12.2026)

M5 Add-ons ist abgenommen (Sign-off in `docs/meilensteine/M5-ABNAHME.md`, Status in `docs/meilensteine/README.md`). Nächster Meilenstein ist M6; Kriterien, Ausgangslage und Arbeitspaketliste in `docs/meilensteine/M6-Backup-Recovery.md`.

Erster Increment (M6-3): Die harten Manifest-Grenzen in `BackupManifestValidator` wurden an die Kriterien angeglichen — 50 000 Einträge, 2 GiB je Datei, 20 GiB gesamt (vorher 100 000/100 GiB/1 TiB) — und mit einem Grenzwert-Test belegt (zu viele Einträge → `InvalidEntryCount`, Datei über 2 GiB → `InvalidSize`, Summe über 20 GiB → `TotalSizeExceeded`). Die bestehenden `RestorePreview`- und Addon-Archiv-Tests bleiben unverändert grün.

Nächste Arbeitspakete: vollständiger Backup-Writer über die feste `userdata`-Liste (ohne Caches/`Thumbnails/`) mit UTC-Zeitstempel je Datei und ZIP-Slip-Varianten; Kodi-Prozess-/Sperrerkennung vor dem Start; Restore mit Integritätsprüfung vor dem ersten Schreiben, Trockenlauf und Bestätigung je Konflikt; feste Fehlerfälle mit Statusdatei/Journal; Oberfläche mit Bestätigung und Umfangsanzeige; Live-Lauf gegen eine Wegwerfkopie.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **257 PASS, 0 FAIL** (vorher 256); `dotnet format --verify-no-changes` ohne Befund.

## M6 zweiter Increment: vollständiger `userdata`-Backup-Writer (07.12.2026)

Neu: `src/Kodimans.Core/Backup/UserDataBackupWriter.cs` (mit `UserDataBackupResult`) sichert ein Kodi-Benutzerdatenverzeichnis vollständig als ZIP mit Manifest. Umfang fest und rekursiv; ausgeschlossen sind ausschließlich die **obersten** Verzeichnisse `Cache` und `Thumbnails` (ohne Groß-/Kleinschreibung) — ein gleichnamiges Verzeichnis tiefer in der Struktur bleibt enthalten und ist so getestet. Reparse Points werden nicht verfolgt und nicht aufgeführt (`SkippedEntries`); eine Wurzel, die selbst ein Verweis ist, sowie Verweise in den Elternpfaden von Quelle und Ziel werden abgelehnt (best effort, nicht atomar).

Pfade: Archivnamen relativ, Präfix `userdata/`, Trenner `/`, ordinal sortiert (stabile Reihenfolge). Der `BackupManifestValidator` prüft alle Namen, **bevor** die erste Datei geschrieben wird — Zip-Slip-Abwehr mit acht abgelehnten Varianten (`../escape.txt`, `userdata/../../escape.txt`, `/etc/passwd`, `C:/Windows/win.ini`, `//host/share/x`, `userdata\..\escape.txt`, `userdata/a/../../../x`, `\\?\C:\x`).

Manifest `manifest.json` als letzter Eintrag: Formatversion 1, je Datei relativer Pfad, Größe, SHA-256 und **UTC-Zeitstempel der Quelldatei**. Dafür hat `BackupManifestEntry` das optionale Feld `TimestampUtc` erhalten; es wird bei `null` nicht serialisiert (`JsonIgnore(WhenWritingNull)`), damit das bestehende Add-on-Manifestformat bytegleich bleibt (eigener Test). Neuer Fehlercode `ManifestValidationError.InvalidTimestamp`: Offsets ungleich `+00:00` werden abgelehnt, nicht umgerechnet.

Grenzen: 50 000 Dateien / 2 GiB je Datei / 20 GiB gesamt; im Konstruktor nach unten injizierbar, nie darüber. Anzahl beim Sammeln, Größe vor und während des Lesens. Feste Abbruchtexte ohne Pfade („Sicherungsgrenze für die Dateianzahl überschritten.“, „Sicherungsgrößenlimit überschritten.“, „Der Sicherungsumfang ist leer.“, „Zieldatei existiert bereits.“, „Die Zieldatei darf nicht im gesicherten Verzeichnis liegen.“).

Quellen werden ausschließlich lesend geöffnet (`FileAccess.Read`/`FileShare.Read`); Größe und Schreibzeit werden vor und nach dem Lesen verglichen, eine Änderung bricht ab. Geschrieben wird in eine temporäre Nachbardatei `.kodiman-userdata-backup-<guid>.tmp`, veröffentlicht erst nach dem Schließen per `File.Move(..., overwrite: false)`; Fehler und Abbruch löschen das Teilarchiv.

Befund aus dem ersten Testlauf: `ZipArchiveEntry.LastWriteTime` interpretiert die DOS-Zeit **lokal** und ist zeitzonenlos — eine UTC-Zusicherung über den ZIP-Eintrag wäre falsch. Der DOS-Zeitstempel wird deshalb nicht gesetzt und ist nicht normativ; der exakte UTC-Zeitpunkt steht im Manifest (das ist auch die Grundlage für einen späteren Restore).

Tests: `tests/Kodimans.Backup.Tests` hat jetzt 18 Prüfungen (vorher 13), alle `PASS`. Neu: Zip-Slip mit acht Varianten; Zeitstempel-Regel (UTC gültig, Offset `+02:00` → `InvalidTimestamp`, Add-on-Serialisierung ohne Feld); vollständiger Lauf gegen ein synthetisches `userdata` (fünf Dateien inklusive `addon_data/plugin.test/Cache/keep.dat`, `Cache`/`Thumbnails` der obersten Ebene ausgeschlossen, Manifestreihenfolge ordinal, UTC-Zeitstempel je Datei gleich `File.GetLastWriteTimeUtc`, Größe/SHA-256 je Datei, sechs ZIP-Einträge, Inhalte bytegleich, Manifest deserialisierbar und valide, Quellen-SHA-256 vor=nach, keine temporären Reste); Grenzabbruch für Anzahl und Gesamtgröße inklusive Aufräumen und Abbruch; Ablehnung von fehlender Quelle, Nicht-`.zip`, Ziel im Umfang, vorhandenem Ziel (Inhalt bleibt „existing“) und leerem Umfang (`userdata` nur mit `Cache`). `Check` meldet jetzt die Zeilennummer der fehlgeschlagenen Zusicherung.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **262 `PASS`/0 `FAIL`** (vorher 257); `dotnet test` → 273 Unit-Tests und 1 UI-Starttest, 0 Fehler; `dotnet format --verify-no-changes` ohne Befund. `tests/Kodimans.IntegrationTests` und `tests/Kodimans.SecurityTests` enthalten weiterhin keine Testfälle (`dotnet test` meldet „kein Test verfügbar“).

Nicht erledigt und ausdrücklich offen: Kodi-Prozess- und Dateisperr-Erkennung vor dem Start (M6-2, die Prüfsummen vor=nach sind belegt); Restore mit Integritätsprüfung vor dem ersten Schreiben, Trockenlauf und Bestätigung je Konflikt (M6-4/M6-5); feste Fehlerfälle mit Statusdatei/Journal und Oberfläche (M6-6/M6-7); Live-Lauf gegen eine Wegwerfkopie (M6-8). Ein Test für einen Dateinamen, den der Validator ablehnt, ist auf diesem Dateisystem nicht direkt erzeugbar (Windows lehnt etwa `CON.txt` beim Anlegen ab); abgedeckt ist die Regel über den Validator. Damit ist M6 **nicht** abgenommen. Kriterienstand in `docs/meilensteine/M6-Backup-Recovery.md`.

## M6 dritter Increment: strenger `userdata`-Verifier (07.12.2026)

Neu: `src/Kodimans.Core/Backup/UserDataBackupVerifier.cs` mit `UserDataBackupVerificationState` (`Verified`, `Invalid`, `LimitExceeded`, `Unavailable`) und `UserDataBackupVerification`. Der Verifier liest ein vom `UserDataBackupWriter` erzeugtes Archiv **ohne Extraktion** und prüft es streng gegen dieses Manifestformat; der bisherige `AddonManifestBackupVerifier` akzeptiert nur das Add-on-Format und verwirft Zeitstempel-Manifeste.

Form und Manifest: genau `manifest.json` (`ManifestEntryName`); jeder Archivname beginnt mit `userdata/` (`ArchivePrefix`) und entspricht **exakt** der Manifest-Schreibweise — der Nachschlag ist ohne Groß-/Kleinschreibung, ein Alias wie `Manifest.json` wird aber abgelehnt statt zugeordnet. Wurzelobjekt exakt `FormatVersion` + `Entries`; je Eintrag exakt `Path`, `SizeBytes`, `Sha256`, `TimestampUtc`. Unbekannte, doppelte oder fehlende Felder und falsche Typen ergeben `Invalid`; `TimestampUtc` muss ein expliziter UTC-Zeitpunkt sein (`Z` oder `+00:00`, Offset null), lokale Offsets werden abgelehnt statt umgerechnet. Zusätzlich läuft `BackupManifestValidator.Validate`, und Archiv- und Manifestumfang müssen exakt übereinstimmen (Archiv = Manifesteinträge + 1).

Inhalt und Grenzen: je Eintrag muss ein Archiveintrag gleicher Länge existieren, und der per `IncrementalHash` berechnete SHA-256 muss übereinstimmen (`CryptographicOperations.FixedTimeEquals`); Größe, Anzahl und Summe werden gegen 50 000/2 GiB/20 GiB geprüft. Manifest ≤ 16 MiB, Archiv ≤ Gesamtgrenze + 64 MiB, Erweiterungsverhältnis ≤ 1000. **ZIP64 ist erlaubt** (ein legitimes `userdata`-Archiv über 4 GiB braucht es); symbolische Links werden über die externen Attribute abgelehnt. Rückgabe ist nur ein fester Status und ein Zähler — keine Namen, Daten oder Meldungen. Ein nicht lesbarer oder nicht suchbarer Stream ergibt `Unavailable`; ein fest umrissener Satz von Ausnahmen wird zu `Invalid`, ein Abbruch wird weitergereicht.

Tests: `tests/Kodimans.Backup.Tests` hat jetzt 22 Prüfungen (vorher 18), alle `PASS`. Neu: ein echter Writer-Lauf wird als `Verified` mit `FilesVerified == 5` gelesen, und die Quellen bleiben SHA-256-gleich; manipulierter Inhalt, fehlender, überzähliger und fremder (`addons/`)-Eintrag sowie ein Nicht-ZIP ergeben `Invalid`; strikte Manifestfelder (unbekanntes Wurzel-/Eintragsfeld, doppeltes Wurzelfeld, fehlendes `TimestampUtc`, Offset `+02:00`, falscher Typ, Zeitstempel ohne Zone) werden abgelehnt, das korrekte Manifest ergibt `Verified`; ein Manifest über 16 MiB ergibt `LimitExceeded`, ein vorab abgebrochenes Token `OperationCanceledException`.

Messstand: Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → Exit 0, **266 `PASS`/0 `FAIL`** (vorher 262); `dotnet format --verify-no-changes` ohne Befund.

Nicht erledigt und ausdrücklich offen: Kodi-Prozess- und Dateisperr-Erkennung (M6-2); Restore mit Integritätsprüfung vor dem ersten Schreiben, Trockenlauf und Bestätigung je Konflikt, inklusive Anbindung dieses Verifiers (M6-4/M6-5); feste Fehlerfälle mit Statusdatei/Journal und Oberfläche (M6-6/M6-7); Live-Lauf gegen eine Wegwerfkopie (M6-8); Live-Lauf des Verifiers gegen ein echtes Kodi-`userdata`-Archiv. Damit ist M6 **nicht** abgenommen. Kriterienstand in `docs/meilensteine/M6-Backup-Recovery.md`.


## M6 vierter Increment: Vorprüfung, Restore, Journal und Oberfläche (07.12.2026)

### Neu im Code

- `src/Kodimans.Core/Backup/KodiBackupPreflight.cs` – Prozess- und Sperrprüfung vor dem Start: `IKodiProcessProbe`/`SystemKodiProcessProbe` (Prozessname `kodi`), exklusive Leseprobe auf höchstens 512 Dateien der obersten Ebene, feste Zustände `Ready`/`KodiRunning`/`SourceBusy`/`Unavailable`; keine Schreibaktion, Quelle bleibt unverändert. Nicht entscheidbare Prüfungen gelten als `Unavailable` (keine Freigabe).
- `src/Kodimans.Core/Backup/UserDataBackupService.cs` – ruft die Vorprüfung vor dem Writer auf, verweigert mit festem Zustand ohne Zielanlage und schreibt die neuen Journalcodes.
- `src/Kodimans.Core/Backup/UserDataManifestReader.cs` – interner, strikter Manifestleser (16-MiB-Grenze, exakte Länge, `MaxDepth` 8, exakte Felder, UTC-Pflicht), gemeinsam für Verifier und Restore.
- `src/Kodimans.Core/Backup/UserDataRestoreService.cs` – `InspectAsync` (Trockenlauf ohne Schreiben, Zähler plus höchstens 200 relative Konfliktnamen) und `RestoreAsync` (vollständige Verifikation vor dem ersten Schreiben, exakte Konfliktzahl als Bestätigung, temporäre Nachbardatei je Datei mit erneuter Hashprüfung und atomarer Veröffentlichung, identische Dateien unverändert, feste Zustände, Journal).
- `src/Kodimans.Core/Diagnostics/DiagnosticEventLog.cs` – zehn neue Codes (`UserDataBackupStarted/Completed/Cancelled/Refused/Failed`, `UserDataRestoreStarted/Completed/Cancelled/Refused/Failed`) mit fester Schweregradzuordnung.
- `src/Kodimans.Core/Backup/UserDataBackupVerifier.cs` – reine Anzahlüberschreitung meldet jetzt `LimitExceeded` (vorher `Invalid`) und nutzt den gemeinsamen Manifestleser; ZIP64 bleibt erlaubt.
- Oberfläche: neue Seite „Sicherung & Wiederherstellung“ in `ShellViewModel`/`MainWindow.xaml` mit Erstellen, Archiv prüfen, Trockenlauf, Wiederherstellen, Abbrechen, Umfangs- und Konfliktanzeige, Bestätigungsdialog und Live-Statusfeld (jetzt sieben Statusfelder).
- Live-Harness `--live-backup` in `tests/Kodimans.App.Tests/LiveBackup.cs`.

### Nachweise

- `tests/Kodimans.Backup.Tests`: 27 Prüfungen (vorher 22), alle `PASS`; neu: Vorprüfung mit injizierter Prozesserkennung und gesperrter Quelle, Restore-Trockenlauf/-Konfliktbestätigung/-Abbruch, manipuliertes Archiv, gesperrte Zieldatei, ZIP64 mit 65 600 Einträgen.
- Live (`--live-backup`, `EXIT=0`): Wegwerfkopie der portablen Testinstallation, 13 Dateien/2 818 325 Bytes, Sicherung `Completed`, Verifier `Verified`, Trockenlauf `Ready`, Wiederherstellung `Completed` (13 geschrieben), zweiter Lauf 0 geschrieben/13 identisch, SHA-256-Aggregat gleich, Quelle unverändert, keine `*.tmp`-Reste; Journal `UserDataBackupStarted → UserDataBackupCompleted → UserDataRestoreStarted → UserDataRestoreCompleted`.
- `scripts/test.ps1`: Exit 0, **271 `PASS`/0 `FAIL`** (vorher 266); Live-Region-Quelltextprüfung auf sieben Statusfelder erweitert; `dotnet format --verify-no-changes` ohne Befund; Release-Build 0 Warnungen.

### Grenzen und offene Punkte

- M6 ist **nicht abgenommen**; die Abnahme-Prüfung steht aus.
- Ein reales ZIP64-Archiv über 4 GiB wurde nicht erzeugt; der ZIP64-Lesepfad ist nur über 65 600 Einträge belegt.
- Fehlender Speicherplatz ist nicht simuliert; ein fehlendes Archiv auf Dateisystemebene meldet der Aufrufer (der Dienst erhält einen Stream).
- Die Zielprüfung auf Reparse Points bleibt best effort und ist nicht atomar; Reparse-Point-Ziele sind im Test nicht erzeugbar.
- Die neue Seite ist nicht interaktiv bedient (nur Logik- und Quelltexttests); produktive Kodi-Daten wurden bewusst nicht berührt.
- Nächste Schritte: M6-Abnahme vorbereiten (Nachweise oben), danach M7 Live Control auf Basis der vorhandenen Fernbedienungskern-Tests.

## M6 Abnahme-Vorbereitung (07.12.2026)

Aufgabe: die Abnahme von M6 aus den vorhandenen Nachweisen vorbereiten (keine Code-Änderung, keine neuen Tests).

### Neu

- `docs/meilensteine/M6-ABNAHME.md` – Nachweis-Checkliste im Format von `M4-ABNAHME.md`/`M5-ABNAHME.md`: je Kriterium M6-1 … M6-8 der konkrete Nachweis (Testname in `tests/Kodimans.Backup.Tests` bzw. Live-Lauf `--live-backup`), Messstand, ehrlich benannte, nicht blockierende Lücken, Umfangsgrenzen und Sign-off-Feld. Die Spalte „Nutzer bestätigt“ ist offen; **abgenommen ist M6 damit nicht**.
- `docs/meilensteine/README.md`: Statuszeile M6 angeglichen (Nachweise vollständig, Checkliste vorhanden, förmliche Nutzerabnahme offen, Grenzen benannt).
- `docs/meilensteine/M6-Backup-Recovery.md`: Abnahme-Bullet verweist auf die Checkliste.
- `docs/reports/TEST-REPORT.md`: Abschnitt „M6 Abnahme-Vorbereitung“ ergänzt.

### Messstand (07.12.2026 erneut ausgeführt)

Release-Build 0 Warnungen/0 Fehler; `dotnet test` 273 Unit-Tests + 1 UI-Starttest, 0 Fehler; `scripts/test.ps1` → `EXIT=0`, **271 `PASS`/0 `FAIL`** (davon `Kodimans.Backup.Tests` 27 `PASS`); `dotnet format --verify-no-changes` ohne Befund.

### Grenzen und offene Punkte

- M6 ist **nicht abgenommen**; es fehlt allein die förmliche Nutzerbestätigung auf der Checkliste.
- Weiterhin offen und im Dokument benannt: kein reales ZIP64-Archiv über 4 GiB, fehlender Speicherplatz nicht simuliert, Reparse-Zielprüfung best effort, Seite nicht interaktiv bedient, produktive Kodi-Daten unberührt.
- Nächster Schritt: **M7 Live Control** (Kriterien in `docs/meilensteine/M7-Live-Control.md`, Umsetzung offen).


## M7 Live Control – Kern (07.12.2026)

Aufgabe: M7 beginnen. Umgesetzt ist der Live-Control-Kern; HTTP-Transport, Oberfläche und Live-Nachweis bleiben offen.

### Neu

- `src/Kodimans.Core/RemoteControl/KodiLiveControl.cs`: `KodiLiveControl` (Fassade), `KodiLiveControlCommand` (13 Kommandos), `KodiLiveControlState`, `KodiVolumeArgument`, `IKodiLiveControlTransport`, `KodiLiveControlResult` mit festen Anzeigetexten.
- `tests/Kodimans.RemoteControl.Tests/Program.cs`: 7 neue Tests (M7-1/2/3/4/5/6/7 sowie Abbruch/Fehler) und `FakeLiveTransport`.
- `docs/meilensteine/M7-Live-Control.md` (Umsetzungsstand), `docs/meilensteine/README.md` (Status M7), `docs/reports/TEST-REPORT.md` (Messung).

### Verifikation

Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → `EXIT=0`, **278 `PASS`/0 `FAIL`** (Fernbedienungskern 25, davon 7 neu); `dotnet format --verify-no-changes` ohne Befund.

### Offen (nächste Schritte)

- ~~Konkreter HTTP-Transport~~, ~~Sitzungs-Anbindung~~, ~~Live-Nachweis M7-8~~: im zweiten Increment erledigt (siehe unten).
- Offen bleiben: interaktive Abnahme der Steuerknöpfe gegen Kodi und der Nachweis einer Geräteidentität nach einem Wiederaufbau; M7 ist **umgesetzt, aber nicht vollständig abgenommen**.


## M7 zweiter Increment: HTTP-Transport, Sitzungsbindung, Oberfläche und Live-Nachweis (07.12.2026)

Aufgabe: M7 abschließen — die dreizehn Kommandos tatsächlich senden, an die Sitzung binden, in der Oberfläche anbieten und live nachweisen (M7-8).

### Neu

- `src/Kodimans.Core/RemoteControl/KodiLiveControlHttpTransport.cs`: bildet jedes der dreizehn Kommandos auf genau einen vorhandenen Client ab — `KodiNavigationHttpTransport` für `Input.*`, `KodiPlaybackControlClient` für `Player.PlayPause`/`Player.Stop`, `KodiPlaybackStatusClient` für `Player.GetActivePlayers`, `KodiVolumeControlClient` für `Application.GetVolume`/`Application.SetVolume`. Wiedergabebefehle lesen zuerst die aktiven Player und senden nur bei genau einem; kein Autorepeat, keine Wiederholung, keine Zugangsdaten.
- `src/Kodimans.Core/RemoteControl/KodiVolumeControlClient.cs`: `Application.SetVolume` (0–100 oder `increment`/`decrement`) und `Application.GetVolume` mit Methoden- und Berechtigungsprüfung wie der Playback-Client.
- `src/Kodimans.App/NetworkViewModel.cs`: `LiveCommand`, `ExecuteLiveAsync` (Einzelablauf über `SemaphoreSlim.Wait(0)`), `LiveSetVolumeFromInputAsync` (nur 0–100, sonst fester Hinweis ohne Anfrage), `IsLiveControlBusy`, `LiveControlAvailable`, `LiveVolumeValue`, `LiveControlStatus`; Bindung nach `NetworkSessionConnected`/`NetworkSessionReconnectSucceeded`, Lösung bei jedem Sitzungsende; Steueradresse aus dem Sitzungsziel (Port 8080, `wss` → `https`).
- `src/Kodimans.App/MainWindow.xaml`: Steuerblock (acht Navigationsknöpfe, Play/Pause, Stopp, aktive Player, Lautstärke abfragen, lauter/leiser, Feld 0–100 mit Setzen) und achtes Live-Feld `Network.LiveControlStatus`.
- Tests: sechs neue `M7-8`-Tests in `tests/Kodimans.RemoteControl.Tests/Program.cs` (Zuordnung je Navigationskommando, Playerprüfung vor Wiedergabebefehlen, Lautstärke nur für `Application.SetVolume`, fehlende Berechtigung, `KodiVolumeControlClient` lesen/schreiben); zwei neue App-Diensttests („Live-Steuerung ist ohne Sitzung gesperrt …“, „Live-Steuerung sendet nie zwei Aktionen gleichzeitig“); `tests/Kodimans.LiveRegion.Tests/Program.cs` erwartet jetzt acht Statusfelder inklusive Steuerungsstatus.
- `tests/Kodimans.App.Tests/LiveControl.cs` und `--live-control` in `tests/Kodimans.App.Tests/Program.cs`: Live-Nachweis gegen die portable Installation; sichert `guisettings.xml`, aktiviert den lokalen Webserver ohne Anmeldung, baut genau eine Sitzung auf, prüft feste Texte und stellt die Datei bytegenau wieder her.

### Nachweise

- Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` → `EXIT=0`, **286 `PASS`/0 `FAIL`, 5 `SKIP`** (Fernbedienungskern 32 `PASS`, davon 6 neu; App-Dienste mit 2 neuen Tests). Die vorher erwartete Zahl von sieben Statusfeldern war nach dem neuen Steuerungsfeld veraltet und wurde auf acht korrigiert.
- Live-Lauf `--live-control` (Kodi 21.3, JSON-RPC 13.5.0): acht Navigationskommandos „Aktion bestätigt.“, `Player.GetActivePlayers` „Antwort erhalten.“, `Player.PlayPause` (Pause und Weiter) und `Player.Stop` bestätigt, danach kein aktiver Player; `Application.SetVolume` 50 sowie `increment`/`decrement` bestätigt, Wirkung über `Application.GetProperties` gegengeprüft; Eingabe 101 ohne Anfrage abgewiesen; nach dem Trennen war die Steuerung gesperrt; `guisettings.xml` bytegenau wiederhergestellt.

### Grenzen und offene Punkte

- Kodi 21.3 kennt `Application.GetVolume` nicht mehr (`-32601 Method not found`, nicht in `JSONRPC.Introspect`); die Abfrage meldet deshalb „keine Antwort.“ — ein Lautstärkewert wird nie angezeigt (M7-6 eingehalten).
- Wiedergabequelle im Live-Lauf stammte aus `Player.Open` der Testvorbereitung (nicht Teil der Fassade); die Steuerknöpfe sind automatisiert über das ViewModel, nicht interaktiv in der laufenden Anwendung geprüft.
- Ein Wiederaufbau belegt weiterhin keine Geräteidentität; M8 bleibt blockiert, bis M1–M7 abgenommen sind.


## M7 Live Control: unabhängige Reproduktion des Arbeitspakets (07.12.2026)

Der Stand von Commit `4fb6460` wurde erneut vollständig geprüft, **ohne Codeänderung**. Damit ist belegt, dass HTTP-Transport, Sitzungsbindung, Steuerleiste und Live-Nachweis reproduzierbar tragen.

Messstand (07.12.2026, erneut ausgeführt):
- `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler.
- `dotnet test KodimansAllInOne.sln -c Release` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler.
- `scripts/test.ps1` → Exit 0, alle `PASS`, 5 `SKIP` (Reparse-Links mangels Recht), 0 `FAIL`; die M7-/M7-8-Prüfungen des Fernbedienungskerns laufen mit und bestehen.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes` → Exit 0.

Live-Nachweis M7-8 erneut ausgeführt (`dotnet run --project tests\Kodimans.App.Tests -c Debug -- --live-control`, Kodi 21.3 portabel): Kodi nach 2,1 s bereit, Sitzungsadresse `ws://127.0.0.1:9090/jsonrpc`, Live-Steuerung an die Sitzung gebunden; acht Navigationskommandos „Aktion bestätigt.“, `Player.GetActivePlayers` „Antwort erhalten.“, `Player.PlayPause` (Pause und Weiter) und `Player.Stop` bestätigt, danach meldet die Testinstallation keinen aktiven Player mehr; `Application.SetVolume` 50 sowie `increment`/`decrement` bestätigt, Wirkung der 50 über `Application.GetProperties` gegengeprüft; Eingabe 101 ohne Anfrage abgewiesen; nach dem Trennen „Sitzung beendet. Live-Steuerung gesperrt.“; 16 Kommandos, `guisettings.xml` bytegenau wiederhergestellt, `EXIT=0`. Kein `kodi.exe` blieb aktiv, Ports 8080/9090 danach frei.

Offen bleibt unverändert: die interaktive Abnahme der Steuerknöpfe in der laufenden Anwendung (bisher automatisiert über das ViewModel geprüft), der Nachweis einer Geräteidentität nach einem Wiederaufbau sowie die förmliche M7-Abnahme. M1–M8 bleiben unvollständig; kein Release.

## M7 interaktive Abnahme der Steuerknöpfe in der laufenden Anwendung (07.12.2026)

Damit ist die letzte offene Nachweislücke aus M7-8 geschlossen: Die dreizehn Steuerknöpfe wurden erstmals **interaktiv in der laufenden Anwendung** betätigt, nicht nur über das ViewModel.

### Neu im Code

- `tests/Kodimans.App.Tests/Program.cs`: neuer Schalter `--live-ui`, der `LiveUiAcceptance.RunAsync` startet (Rückgabe 0 nur bei vollständig bestandenem Lauf).
- `tests/Kodimans.App.Tests/LiveUiAcceptance.cs`: startet `Kodimans.App.exe` selbst, sucht das Hauptfenster über UI Automation, betätigt jeden Knopf über das `Invoke`-Muster und belegt die Rückmeldung über das `LiveRegionChanged`-Ereignis des Statusfelds `NetworkLiveControlStatus` (STA-Thread mit Nachrichtenschleife). Ohne Ereignis wird der feste Text nach einer Beruhigungszeit verglichen und im Bericht als Textabgleich gezählt. `EnsurePlayer` öffnet die Bildquelle vor jedem Wiedergabeschritt neu und prüft, dass die Anwendung genau einen aktiven Player sieht; `CheckVolume` prüft Lautstärkewirkungen als Prädikat über `Application.GetProperties`; `ReconnectSession` trennt und verbindet über die Oberfläche, vergleicht HTTP-Adresse und Instanzantwort vor/nach dem Wiederaufbau und steuert danach erneut.
- `tests/Kodimans.App.Tests/LiveKodiRpc.cs`: `PlaybackSpeedAsync` (0 = pausiert, 1 = läuft, `null` wenn nicht abfragbar) und `IdentityAsync` (Instanzantwort aus `Application.GetProperties` + `JSONRPC.Version`; fällt auf die Protokollantwort zurück, wenn die Installation einzelne Eigenschaften ablehnt).
- `tests/Kodimans.App.Tests/README.md`, `TESTPLAN.md`: `--live-ui` beschrieben (Ablauf, Beweislinie, Grenzen).

### Nachweise (07.12.2026, Kodi 21.3 / JSON-RPC 13.5.0, portabel)

- `dotnet build KodimansAllInOne.slnx -c Release` → 0 Warnungen, 0 Fehler.
- `dotnet test KodimansAllInOne.slnx -c Release` → 273 Unit-Tests und 1 UI-Starttest bestanden, 0 Fehler.
- `scripts/test.ps1` → `EXIT=0`, **286 `PASS` / 0 `FAIL` / 5 `SKIP`** (Reparse-Links mangels Recht).
- `dotnet format KodimansAllInOne.slnx --verify-no-changes` → `EXIT=0`.
- `--live-control` (Regression, `EXIT=0`): 16 Kommandos, identische feste Ergebnisse wie zuvor, `guisettings.xml` bytegenau wiederhergestellt, keine `kodi.exe` aktiv.
- `--live-ui` (`EXIT=0`, Bericht `artifacts/live-ui/acceptance.txt`): 20 Ereignisbelege über `LiveRegionChanged`, **0 Textabgleiche**. Alle dreizehn Knöpfe meldeten ihren festen Text („Aktion bestätigt.“/„Antwort erhalten.“/„keine Antwort.“). `Wiedergabe stoppen` ließ keinen aktiven Player zurück. Lautstärke auf 37 gesetzt (über `Application.GetProperties` bestätigt), `Lauter` → 38, `Leiser` → 37, Eingabe 101 ohne Anfrage abgewiesen mit „Lautstärke muss eine ganze Zahl von 0 bis 100 sein.“ und ohne Wirkung. Nach `WebSocket-Sitzung trennen`/`WebSocket-Sitzung verbinden` über die Oberfläche blieben HTTP-Adresse `http://127.0.0.1:8080` und Instanzantwort identisch (`Kodi 21.3, revision 20251031-a3a448d26b`; JSON-RPC 13.5.0); derselbe Knopf „Hoch“ meldete danach erneut „Aktion bestätigt.“; nach dem abschließenden Trennen blieb die Steuerung gesperrt; die Anwendung wurde regulär beendet (Exitcode 0); `guisettings.xml` bytegenau wiederhergestellt.

### Grenzen und offene Punkte

- Der Wiederaufbau belegt die Antwort **derselben Instanz am selben Endpunkt** — keine kryptografische Gerätekennung, kein Zertifikat. Im Bericht ausgewiesen.
- Der Bild-Player der Testvorbereitung meldete nach den beiden Klicks auf „Wiedergabe oder Pause“ die Geschwindigkeiten 1 bzw. 0; daraus wird **kein** Pause-/Weiterlauf-Schluss gezogen. Ein pausierbarer Player steht im Testbestand nicht bereit.
- Befund und Korrektur: `Application.GetProperties` antwortet mit `-32602`, sobald eine nicht vorhandene Eigenschaft angefragt wird — der Harness fragt deshalb nur `name`/`version` an und weicht sonst auf `JSONRPC.Version` aus.
- `Application.GetVolume` fehlt in Kodi 21.3 (`-32601`); die Abfrage bleibt bei „keine Antwort.“, die Wirkung wird über `Application.GetProperties` gegengeprüft.
- Förmliche M7-Abnahme offen: Checkliste `docs/meilensteine/M7-ABNAHME.md` liegt vor. M8 bleibt blockiert; kein Release.


## M7-Abnahme und M8-Start (07.12.2026)

**Förmliche M7-Abnahme erledigt:** Die zuletzt offene M7-Abnahme ist eingetragen. `docs/meilensteine/M7-ABNAHME.md` führt alle Kriterien M7-1 … M7-8 auf „belegt / ja“, der Sign-off ist am 07.12.2026 durch `Kodiman_Himself` bestätigt. Die dokumentierten Grenzen bleiben bestehen (Geräteidentität nur als Instanzantwort, Kodi 21.3 ohne `Application.GetVolume`, Pause-/Weiterlauf nicht bewiesen).

**M8 begonnen:** Neue Release-Checkliste `docs/meilensteine/M8-ABNAHME.md` (M8-1 … M8-9 mit Nachweis, Status und Datum). M8 ist **in Bearbeitung und nicht abnehmbar**, weil M8-1 die förmliche Abnahme von M1–M7 verlangt; abgenommen sind bislang nur M5 und M7, M1–M4 und M6 sind vorbereitet, aber offen. Ausgewiesene offene Punkte: leeres `tests/Kodimans.SecurityTests` (keine Testquelldateien), fehlender Test „keine ausgehende Verbindung ohne Benutzeraktion“, Auslieferungsentscheidung (Signatur/Installer/Update, Rollback) sowie README-Abschnitt Systemvoraussetzungen/Deinstallation.

**Neues Platzhalter-Prüfskript:** `scripts/checks/check-placeholders.ps1` (`#requires -Version 7.0`, optionaler `-Root`) prüft `src/**/*.cs,*.xaml` ohne `obj/bin` auf `TODO|FIXME|HACK|NotImplementedException|Platzhalter|stub`; Exit 1 bei Treffern, 2 bei fehlendem `src`, 0 sauber. Lauf: OK, 72 Dateien, 0 Treffer.

**Qualitäts-Gate (07.12.2026):** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 273 Unit-Tests + 1 UI-Starttest bestanden, 0 Fehler; `scripts/test.ps1` 286 `PASS`/0 `FAIL`/5 `SKIP`; `dotnet format --verify-no-changes` ohne Befund. Mitgezogene Dokumente: `README.md` (Statuszeile), `SECURITY.md` (Restore-Stand), `CHANGELOG.md`, `docs/reports/TEST-REPORT.md`, `docs/meilensteine/README.md`. Kein Produktionscode geändert, kein Release.

## Diagnose „mittlere Buttons reagieren nicht“ und Fix (07.12.2026)

**Befund:** Auf Meldung „fast keiner der mittleren Buttons funktioniert“ wurde die Local-Explorer-Ansicht per UI Automation am Release-Build untersucht. Ergebnis: Die Analyse-Buttons (`Größen analysieren`, `Profile anzeigen`, `XML-Syntax prüfen`, `Quellenstruktur anzeigen`, `Logübersicht anzeigen`, `Kodi-Log diagnostizieren`, `Add-ons inventarisieren`) waren bisher **erst nach** „Bekannte Orte und Auswahl prüfen“ aktiv und davor `Enabled=False`. Das ist die einzige Ursache des Symptoms. Die Funktionen selbst waren nie defekt: Nach dem Scan lieferten alle gegen die reale Kodi-Installation echte Ergebnisse (Profil „0: Master user“; `guisettings.xml` Syntax gültig; `sources.xml` gelesen; `kodi.log` gelesen; Diagnose „Zeilen: 552; erkannte Marker: 547; Befund Warnungsmarker: 4“; 2 Add-ons, 2 ausgelassen). Ein UI-Freeze lag nicht vor (`Process.Responding=True`, Button-Anzahl konstant 26 über 15 s).

**Fix (minimal, designkonform):** `ShellViewModel.ShowExplorerCommand` ruft jetzt `ShowExplorer` → `TryAutoScanKnownLocations`. Beim ersten Öffnen des Explorers – und nur dann, wenn noch keine Installation erkannt, keine Ordnerauswahl gesetzt und kein Scan aktiv ist – werden die bekannten Standardorte **automatisch rein lesend** geprüft (höchstens einmal je Sitzung). Das ist keine Laufwerkssuche, ändert keine `CanExecute`-Bedingung und berührt keine Kodi-Daten; manuelle Ordnerauswahl und manueller Scan bleiben unverändert. Real verifiziert: Nach dem Öffnen des Explorers sind alle sieben Analyse-Buttons innerhalb ~1 s `Enabled=True`, ohne Klick auf „Bekannte Orte“.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **288 `PASS`/0 `FAIL`/5 `SKIP`** (vorher 286; +2 neue Tests „Explorer-Öffnen prüft bekannte Standardorte automatisch“ und „Explorer-Auto-Scan läuft nur einmal und überschreibt keine Auswahl“); `dotnet format --verify-no-changes` ohne Befund.

## Diagnose „Endpunkt nicht erreichbar“ im Verbindungstest (07.12.2026)

**Befund:** Auf Meldung eines Verbindungstests mit „Endpunkt nicht erreichbar.“ wurde die Ursache belegt. Die Meldung stammt aus `NetworkViewModel.TestAsync` und entspricht exakt `KodiProbeState.Unreachable` (Transportfehler: `HttpRequestException`/`IOException`, also kein erreichbarer HTTP-Dienst). Sie ist technisch korrekt, war aber nicht handlungsleitend. Ursache im konkreten Fall: Die Netzwerksuche meldet zwei Dienste desselben Hosts – `_xbmc-jsonrpc._tcp` auf Port 9090 (Kodis roher TCP-/WebSocket-JSON-RPC, kein HTTP) und `_xbmc-jsonrpc-h._tcp` auf Port 8080 (HTTP-Webserver mit Basic-Anmeldung, in der Trefferliste mit „· Diensttyp kennzeichnet Anmeldung“ markiert). Der HTTP-Verbindungstest kann nur den HTTP-Dienst (8080) erreichen; ein HTTP-POST an Port 9090 scheitert und meldet „nicht erreichbar“.

**Fix (minimal):** Der Fallback-Text des HTTP-Verbindungstests für `Unreachable` nennt jetzt die nächsten Schritte und den Portunterschied: „Endpunkt nicht erreichbar. Adresse und Port prüfen: Der HTTP-Verbindungstest spricht nur den Kodi-Webserver an (meist Port 8080), nicht den JSON-RPC-/WebSocket-Port 9090.“ Verhalten, `CanExecute`-Logik und die getrennte WebSocket-Meldung („Sitzung nicht aufgebaut: …“) bleiben unverändert.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; neuer App-Diensttest „Unerreichbarer Endpunkt im Verbindungstest wird benannt und eingeordnet“ (prüft Meldung, Port-Hinweis 8080/9090 und gesperrte Verbindung); `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **289 `PASS`/0 `FAIL`/5 `SKIP`** (vorher 288, +1); `dotnet format --verify-no-changes` ohne Befund.

## Netzwerksuche kennzeichnet HTTP-Webserver und TCP-/WebSocket-Dienst getrennt (07.12.2026)

**Befund/Erweiterung:** Nach der Diagnose „Endpunkt nicht erreichbar“ (siehe oben) wurde die Trefferliste der Netzwerksuche selbst nachgeschärft, damit der falsche 9090-Treffer gar nicht erst als HTTP-Adresse erscheint. Kodi meldet je Host oft zwei Dienste: den HTTP-Webserver (`_xbmc-jsonrpc-h`, meist Port 8080, Anmeldung möglich) und den reinen TCP-/WebSocket-JSON-RPC (`_xbmc-jsonrpc`, Standardport 9090 gemäß `KodiWebSocketEndpoint.DefaultPort`, kein HTTP). Nur der Webserver beantwortet die HTTP-Anfrage des Verbindungstests.

**Umsetzung:** `NetworkDiscoveredDevice` hat jetzt `IsHttpService`. `FromService` setzt es über den Diensttyp und Port: wahr bei `-h` (Anmeldung) oder bei einem Nicht-Ereignisdienst, dessen Port nicht der TCP-/WebSocket-Standardport 9090 ist; falsch beim reinen JSON-RPC-Dienst auf 9090 und beim Ereignisdienst (UDP). Der Anzeigetext nennt die Einordnung (`kein HTTP-Dienst (Kodi TCP-/WebSocket-JSON-RPC …)` bzw. `(Kodi-Ereignisdienst …)`, bei `-h` zusätzlich `HTTP-Webserver, meist Port 8080`). Wird ein Nicht-HTTP-Treffer übernommen, erklärt `Status`, dass der HTTP-Test so nicht gelingen kann, dass der Eintrag mit „Anmeldung“ (Webserver, meist 8080) zu wählen ist und dass sich die WebSocket-Sitzung aus einer gültigen HTTP-Adresse dieses Hosts ableiten lässt. Der Erklärtext der Seite beschreibt die beiden Dienstarten. Verhalten von Suche, Adressableitung, `CanExecute` und WebSocket-Pfad bleibt unverändert.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; neuer App-Diensttest „JSON-RPC-Treffer am TCP-Port wird als kein HTTP-Dienst gekennzeichnet“ (prüft `IsHttpService`, Anzeigetext für 9090 und `-h`/8080 sowie den Übernahme-Hinweis auf Webserver-Eintrag und WebSocket-Ableitung); `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **290 `PASS`/0 `FAIL`/5 `SKIP`** (vorher 289, +1); `dotnet format --verify-no-changes` ohne Befund.

## Diagnose „egal welche Schaltfläche, gleiche Ausgabe“ im Local Explorer (07.12.2026)

**Befund:** Auf Meldung „egal was ich drücke, es wird immer dasselbe angezeigt“ wurde die Ergebnisanzeige im Local Kodi Explorer untersucht. Ursache war nicht ein Funktionsfehler, sondern die Reihenfolge der Ausgabe: Jeder Analysebefehl setzte die Anzeige bisher als `_scanBaseResults` (Erkennung + Fähigkeiten; je Lauf wörtlich identisch) **vor** das eigentliche Ergebnis. Das Ergebnis-Feld ist fest auf `MaxHeight=320` begrenzt; der sichtbare Ausschnitt zeigte daher bei jedem Befehl zuerst denselben Erkennungskopf, während der jeweils neue Befund darunter außerhalb des sichtbaren Bereichs lag. Die Funktionen selbst lieferten weiterhin echte, unterschiedliche Ergebnisse (durch die App-Tests belegt).

**Fix:** Neuer Helfer `ShellViewModel.ComposeWithBase` stellt das Analyse-Ergebnis bewusst **vor** die unveränderte Prüfbasis und trennt beides sichtbar („— Prüfbasis (Erkennung und Fähigkeiten, unverändert) —“). Alle sieben Analysebefehle (`Größen`, `Profile`, `XML-Syntax`, `Quellenstruktur`, `Logübersicht`, `Kodi-Log-Diagnose`, `Add-ons`) nutzen ihn. Das Ergebnis-Feld (`ScanResultsBox`) scrollt per `TextChanged`-Handler (`ScrollToHome`) automatisch an den Anfang, und eine kurze Erklärzeile über dem Feld benennt die Reihenfolge. Abbruch- und Fehlerpfade (die weiterhin nur `_scanBaseResults` zeigen), alle Berechnungen und die `CanExecute`-Logik bleiben unverändert.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; neuer App-Test „Analyse-Ergebnis steht sichtbar vor der unveränderten Prüfbasis“ (prüft, dass der Befund vor dem Basis-Kopf steht und die Prüfbasis erhalten bleibt); `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **291 `PASS`/0 `FAIL`/5 `SKIP`** (vorher 290, +1); `dotnet format --verify-no-changes` ohne Befund. Hinweis: Der zeitabhängige Netzwerk-/Sitzungstest „Genau eine Sitzung je Fenster“ schlug im ersten Volllastlauf einmal fehl und lief danach einzeln sowie im Wiederholungslauf stabil grün – vorbestehende Flakiness, nicht durch diese Änderung verursacht.
## Offene Entscheidungen verbindlich entschieden und Reparse-Tests aktiviert (07.12.2026)

**Entscheidungen (alle vier geschlossen):** `docs/meilensteine/OFFENE-ENTSCHEIDUNGEN.md` führt die vier Punkte jetzt mit Datum und Begründung als **entschieden**: (1) Plattform bleibt **Windows 11 x64** (Variante b; kein Linux-Host/WSL/Docker in der Nachweisumgebung), (2) **genau eine Sitzung je Fenster** bleibt bewusste Design-Grenze (Variante a; zweites Gerät über zweites Fenster), (3) technischer Live-Region-Nachweis gilt als erbracht (Variante b), akustischer Screenreader-Hörtest bleibt als benannte Release-Einschränkung offen (nur durch einen Menschen möglich), (4) Auslieferung unverändert (unsignierter MSI, keine Codesignatur, kein Auto-Update). README (neuer Abschnitt „Bewusste Design-Grenzen“) und ARCHITECTURE (Abschluss-Absatz) führen die Grenzen konsistent.

**Reparse-Tests jetzt echt statt übersprungen:** Die fünf `SKIP`-Fälle in `tests/Kodimans.LocalAccess.Tests` entstanden, weil `Directory.CreateSymbolicLink`/`File.CreateSymbolicLink` ohne `SeCreateSymbolicLinkPrivilege`/Entwicklermodus scheitern. Neuer Helfer `TryCreateDirectoryReparseLink` versucht zuerst einen echten symbolischen Link und fällt sonst auf eine **Junction** (`mklink /J`) zurück — ebenfalls `FileAttributes.ReparsePoint`, aber ohne Privileg. Vier der fünf Fälle (Reparse-Programm-/Datenwurzel, Profil-/XML-Vorfahre, übersprungenes Reparse-Kind, Reparse-Wurzel/-Vorfahre bei der Größenanalyse) laufen dadurch real; nur der **Datei-Symlink**-Fall (`Profil- und XML-Prüfung verweigern Reparse-Dateien`) bleibt mangels Recht `SKIP`, weil es für Dateien keinen Junction-Ersatz gibt. Der Produktionscode blieb unverändert (er prüft generisch `FileAttributes.ReparsePoint`); das Aufräumen löscht Junctions ohne Berührung des Ziels (geprüft).

**Messstand:** Release-Build 0 Warnungen/0 Fehler; LocalAccess-Harness **70 `PASS`/1 `SKIP`** (vorher 66/5); `dotnet test` 273 Unit + 29 Security + 1 UI = 303 bestanden, 0 Fehler; `scripts/test.ps1` **295 `PASS`/0 `FAIL`/1 `SKIP`** (vorher 291/0/5); `dotnet format --verify-no-changes` ohne Befund; Platzhalter-Check OK. Nur Test-Harness und Dokumente geändert, kein Produktionscode.

**Verbleibend, ausdrücklich nicht automatisierbar:** akustischer Screenreader-Hörtest (Hören durch einen Menschen), Linux-/macOS-Live-Lauf (kein Host), reales Backup über 4 GiB bzw. volles Laufwerk, interaktive `OpenFolderDialog`-Abnahme unter UI-Automation, ein im laufenden Prozess provozierter unbehandelter UI-Ausnahmefall sowie ein RPC-gestützter Fähigkeitsnachweis. Diese bleiben als benannte Grenzen bestehen und werden nicht als erledigt dargestellt.




## Live-Steuerung sendet die Anmeldung jetzt mit (08.12.2026, neunter Teil)

**Anlass und Befund:** Meldung „Keiner der Button funktioniert … die Navigation im Kodi ist auch nicht fernbedienbar“ zum MacBook (`http://192.0.2.121`, Kodi 21.3). Live und ohne Änderung an Kodi geprüft: Port **8080** verlangt `Basic realm="Kodi"` (401 ohne Kopfzeile), Port **9090** beantwortet `JSONRPC.Ping` ohne Anmeldung. Über Port 9090 gelesen: `services.webserverauthentication = true`, `services.webserverusername = kodi`; das in Kodi hinterlegte Passwort wich von der Eingabe ab, und die eingegebene Adresse enthielt keinen Port. Mit den richtigen Werten antwortete Port 8080 auf `JSONRPC.Ping` mit **200 `pong`**, auf `JSONRPC.Permission` mit `"Navigate": true`, auf `JSONRPC.Introspect` (`Input.Up`) mit `type: method`/`permission: Navigate` und auf `Input.Up` mit **200 `OK`** — Verbindungstest, Wiedergabeabfrage und die acht Navigationsknöpfe sind damit für diese Umgebung live belegt; ein einzelner `Input.Up` bewegt nur den Cursor, Kodi-Daten wurden nicht verändert.

**Programmfehler und Fix:** `KodiLiveControlHttpTransport` gab bei allen dreizehn Live-Kommandos `credentials = null` weiter; bei aktivierter Kodi-Anmeldung endete jeder Klick als 401 („keine Antwort.“/„Ergebnis ungewiss.“). Der Transport nimmt jetzt optionale `KodiBasicCredentials` und reicht sie an Navigation, Wiedergabe-Status, Wiedergabe-Steuerung und Lautstärke weiter. `NetworkViewModel.ExecuteLiveAsync` liest Benutzername und Passwort bei angehaktem Kästchen je Aktion aus den Feldern, baut dafür einen eigenen Transport und verwirft ihn danach (keine Speicherung, kein Protokolleintrag); das Passwortfeld bleibt im Live-Block gefüllt, sonst wäre keine aufeinanderfolgende Fernbedienung möglich, und die 15 Live-Knöpfe übergeben es als `CommandParameter`. Ein ungültiger Benutzername meldet „Anmeldung unvollständig: Benutzername fehlt oder ist ungültig.“ Der Erklärtext im Fenster wurde ersetzt; vorher stand dort ausdrücklich, dass Befehle bei aktivierter Anmeldung abgelehnt werden.

**Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet format --verify-no-changes` ohne Befund; `dotnet test` 303 (273 Unit, 29 Security, 1 UI); `scripts/test.ps1` ohne `FAIL`, mit dem neuen App-Diensttest „Live-Steuerung überträgt bei aktivierter Anmeldung je Aktion eigene Zugangsdaten“. **Version 0.3.2** (`Directory.Build.props`, `docs/releases/0.3.2.md`), MSI `artifacts/installer/Kodimans.Kodi.Tool-0.3.2-x64.msi` (49,19 MB), `wix msi validate` ohne Fehler, Installation **Exit 0** (`install-0.3.2.log`): 0.3.1 per `MajorUpgrade` entfernt, nur „Kodimans Kodi Tool 0.3.2“ (`{17F997E9-6C54-4946-9626-4B3FAEC18DDF}`), **258** Dateien, `FileVersion 0.3.2.0`, `ProductVersion 0.3.2+f7052f9`; in der installierten `Kodimans.App.dll` sind `Benutzername fehlt` (UTF-16) und `Klick erneut mitgesendet` (UTF-8/BAML) vorhanden, die alte Formulierung fehlt.

**Offen:** Die Ende-zu-Ende-Bedienung des Live-Blocks im installierten Fenster mit echten Zugangsdaten bleibt Nutzerabnahme (interaktive Passworteingabe, kein automatisierter Nachweis). M9, M10-7 und M11-10 (Fire-TV-Hardware) bleiben ohne Gerät offen.


## Alle 15 Live-Befehle abgenommen, Lautstärkeabfrage repariert (08.12.2026, vierzehnter Teil)

**Anlass.** Die nach der 0.3.5 benannten offenen Punkte wurden abgearbeitet: Live-Prüfung aller 15 Befehle, Verhalten bei mehreren Profilen, Fire-TV-Bereitschaft und Screenreader-Lage.

**Befund 1 – echter Fehler in der installierten 0.3.5.** Beim Durchklicken **aller 15** Live-Knöpfe (UI Automation gegen Kodi 21.3, `http://192.0.2.121:8080`) war genau ein Knopf reproduzierbar wirkungslos: „Lautstärke abfragen“ meldete „keine Antwort.“. Ursache am Gerät belegt: `KodiVolumeControlClient.ReadAsync` fragte `Application.GetVolume` ab, diese Methode antwortet in Kodi 21 mit `-32601 Method not found`; dieselbe Instanz liefert über `Application.GetProperties` mit `{"properties":["volume"]}` das erwartete `{"volume":99}`. Der Knopf war damit grundsätzlich nicht benutzbar — der Umstand war in einem Live-Test sogar als „bekannte Grenze“ dokumentiert, wurde aber nie als Fehler behandelt.

**Fix.** `ReadAsync` prüft und liest jetzt `Application.GetProperties` mit dem festen Feld `volume` (kein Nutzereinfluss auf die Feldliste), wertet ausschließlich `result.volume` als ganze Zahl 0–100 aus und lässt sonst den Wert unbekannt. Anzeige unverändert nur „Antwort erhalten.“/„keine Antwort.“, keine Wiederholung, keine Zugangsdaten im Transport. Test „M7-8 VolumeClient liest nur bestätigte Werte zwischen 0 und 100“ prüft jetzt den Methodennamen, das angeforderte Feld `["volume"]` und dass `Application.GetVolume` nie gesendet wird.

**Live-Abnahme der installierten 0.3.6** (`FileVersion 0.3.6.0`, Status über `AutomationId=NetworkLiveControlStatus` exakt gelesen, `artifacts/live-check/abnahme-0.3.6-installiert.txt`): 8 Navigationsknöpfe „Aktion bestätigt.“, „aktive Player abfragen“ und **„Lautstärke abfragen“ „Antwort erhalten.“**, „Wiedergabe oder Pause“/„Wiedergabe stoppen“ „Kein aktiver Player.“ (kein Player geöffnet), „Lauter“/„Leiser“/„Lautstärke auf Zielwert setzen (40)“ „Aktion bestätigt.“. Wirkungsgegenprobe per rohem JSON-RPC: Kodi meldete nach dem Setzen real `{"volume":40}`, anschließend wurde der Ausgangswert 99 zurückgeschrieben und bestätigt.

**Befund 2 – mehrere Profile (vorher offen, kein Fehler).** Zweites Profil mit eigener Adresse angelegt (`http://192.0.2.99:8080`), beide Listeneinträge gezielt über `SelectionItemPattern` ausgewählt und mit „Profil übernehmen“ übernommen: Profilname-Feld und Adressfeld wechseln jeweils korrekt mit (`Abnahme-Testprofil` ↔ `Kodi (kodi-beispiel.invalid)`, Adressen `…99:8080/jsonrpc` ↔ `…121:8080/jsonrpc`), der Verbindungstest danach ist grün, „Profil entfernen“ räumt auf. `devices.json` ist danach bytegleich zur Sicherung (`Get-FileHash`), im Zugangsdaten-Ordner bleibt genau ein Eintrag. Damit ist belegt: die Auswahl ist keine Verbindung und das erste Profil wird nur als Startauswahl gesetzt.

**Messstand.** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 (273 Unit, 29 Sicherheit, 1 UI); Geräteprofiltests 18/18; `scripts/test.ps1` Exit 0 mit **319 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format whitespace --verify-no-changes` Exit 0; MSI 0.3.6 gebaut (`wix msi validate` nur bekannte ICE61-Warnung) und mit Erhöhung installiert (Exit 0, `ProductVersion 0.3.6+…`, Eintrag „Kodimans Kodi Tool 0.3.6“). Version 0.3.6 in `Directory.Build.props`, Release-Notiz `docs/releases/0.3.6.md`, Doku-Nachträge in `M7-Live-Control.md`, `M7-ABNAHME.md`, `ARCHITECTURE.md`, `TESTPLAN.md`.

**Offen und nicht vorgetäuscht.** (1) **Fire TV:** `adb devices` (adb 1.0.41 aus den Android Platform-Tools) meldet kein Gerät; M9, M10-7 und M11-10 bleiben blockiert. (2) **Akustischer Screenreader-Hörtest:** auf diesem Arbeitsplatz ist kein Screenreader installiert (NVDA nicht vorhanden); belegt sind nur die automatisch gelesenen zugänglichen Namen. Die beiden übrigen Punkte (Wiedergabewirkung, Kodi-Passwort) sind im fünfzehnten Teil erledigt.

**Nachtrag 08.12.2026 (fünfzehnter Teil): die beiden restlichen Punkte sind erledigt.**

**A – Wiedergabewirkung ist real belegt, nicht nur der Text.** Bisher war nur „Kein aktiver Player.“ geprüft. Jetzt wurde über `Player.Open` eine Datei der Videoquelle gestartet (`/Users/<Benutzer>/Movies/…mp4`), die Lautstärke vorher von 99 auf 20 gesenkt (niemand soll erschrecken), und der Gerätezustand zwischen den Klicks **unabhängig** über `Player.GetProperties` → `speed` gelesen: Ausgangslage `video#1 speed=1` → Klick „Wiedergabe oder Pause“ → App „Aktion bestätigt.“, Gerät `speed=0` (Pause) → zweiter Klick → „Aktion bestätigt.“, Gerät `speed=1` (läuft weiter) → „Wiedergabe stoppen“ → „Aktion bestätigt.“, Gerät „kein aktiver Player“. Anschließend Lautstärke wieder auf 99 (`Application.SetVolume` bestätigt `{"volume":99}`). Ohne laufenden Player bleibt es beim festen Text „Kein aktiver Player.“ — das ist der vorgesehene Zustand, kein Fehler.

**B – Kodi-Webserver-Passwort rotiert.** Der HTTP-Dienst verlangt Anmeldung (`services.webserverauthentication = true`, anonym `HTTP 401`, Benutzername `kodi`). Das exponierte Passwort wurde über `Settings.SetSettingValue` für `services.webserverpassword` durch ein zufällig erzeugtes Passwort ersetzt (24 Zeichen aus Buchstaben und Ziffern, damit es sich ohne Sonderzeichen tippen lässt). Belegt: `result=True`, anonym vorher/nachher `HTTP 401`, mit dem neuen Passwort `HTTP 200`, **kein Kodi-Neustart nötig**. Danach in der App: Passwortfeld geleert und neu getippt, „Passwort im Profil speichern“ an, Profil `Kodi (kodi-beispiel.invalid)` gespeichert; nach **Neustart der App** hat „Profil übernehmen“ die Anmeldung aus dem DPAPI-Speicher geholt, „Verbindung testen“ meldete „JSON-RPC-Antwort entspricht Ping.“ und „Lautstärke abfragen“ „Antwort erhalten.“; die Profilliste enthält genau einen Eintrag. Gegenprobe auf der Platte: keine Datei in `%LOCALAPPDATA%\Kodimans Kodi Tool` enthält das Passwort im Klartext (`devices.json`, `settings.json`, `cred-4c9f….cred` 278 Bytes, `diagnostics.log` geprüft) — es liegt nur als DPAPI-Blob vor. Das Passwort selbst steht bewusst in keiner Datei des Repos und in keiner Doku; es wurde dem Nutzer im Chat genannt und lag zusätzlich in der Zwischenablage.

**Werkzeuge dafür.** `artifacts/live-check/uia-check.ps1` hat die Schritte `playback` (drei Knöpfe mit Gerätezustand dazwischen), `rpctest` (Selbsttest der Geräteabfrage) und die Helfer `Invoke-KodiRpc`/`Get-PlayerSummary`/`Invoke-LiveAndReport`; `Type-Secret` leert das Passwortfeld jetzt vor dem Tippen (`^a`, `{DEL}`), weil ein Passwortfeld kein `ValuePattern` bietet. Neu: `artifacts/live-check/rotate-webserver-password.ps1` erzeugt und setzt das Passwort und prüft anonym/authentifiziert gegen Port 8080.

**Lehre.** Ein `StreamReader.ReadLine` auf dem JSON-RPC-Socket wirft nach dem Empfangs-Zeitlimit und liefert dann „keine Antwort“, obwohl das Gerät antwortet — die `DataAvailable`-Schleife mit Ruhe-Erkennung (wie in `kodi-rpc.ps1`) ist die verlässliche Variante. Und: „Aktion bestätigt.“ der App ist nur dann ein Wirkungsnachweis, wenn der Gerätezustand separat gelesen wird.


**Nachtrag 08.12.2026 (sechzehnter Teil): Doku-Konsistenz – zwei Dateien widersprachen dem Stand.**

**Anlass.** Nach der Bestandsaufnahme der offenen Punkte fielen zwei Doku-Stellen auf, die den erreichten Stand falsch darstellten, obwohl Code und Release-Notes korrekt waren:

1. `ROADMAP.md` endete mit der Ergänzung zu **Version 0.3.0**; die Versionen 0.3.1 bis 0.3.6 mit ihren Fehlerbehebungen fehlten. Wer nur die Roadmap las, arbeitete auf einem Stand von fünf Releases zuvor.
2. `docs/reports/TEST-REPORT.md` beginnt mit dem Messstand vom 05.12.2026 („keine Kodi-Version getestet … Release-Bewertung: blockiert“) und enthält im Abschnitt „M6 Abnahme-Vorbereitung (07.12.2026)“ den Zwischenstand „abgenommen ist M6 noch nicht“. Beides war zum Zeitpunkt der Niederschrift wahr, ohne Standhinweis aber irreführend — zumal M4/M5/M6/M7/M8-ABNAHME den Bericht ausdrücklich als Nachweisquelle zitieren.

**Änderung (nur Dokumente, kein Code).**

- `ROADMAP.md`: neuer Standhinweis am Anfang („Aktueller Stand (08.12.2026): Version 0.3.6“, Verweis auf die letzte Ergänzung als maßgeblich, Benennung der verbliebenen offenen Punkte). Sechs neue Ergänzungen zu 0.3.1 (Ursache statt Sammelmeldung, Installer-Reparatur), 0.3.2 (Live-Steuerung sendet die Anmeldung mit), 0.3.3 (Passwort bleibt erhalten, Live-Steuerung ohne Sitzung), 0.3.4 („Profil laden“ wählt aus), 0.3.5 (Profilname statt Datensatz), 0.3.6 (Lautstärkeabfrage über `Application.GetProperties`, Wiedergabe gegen laufenden Player, Passwortrotation, Grenze Port 9090) sowie ein Absatz „Offene Punkte nach 0.3.6“.
- `docs/reports/TEST-REPORT.md`: Standhinweis im Kopf (der Bericht wird fortgeschrieben, die Zeilen darunter sind der Erststand vom 05.12.2026, aktueller Messstand 0.3.6); der M6-Zwischenstand ist als **überholt** markiert (M6 wurde am 07.12.2026 abgenommen); neuer Abschnitt „Messstand 08.12.2026 (zehnter Teil) – Versionen 0.3.3 bis 0.3.6“ mit Tabelle (Befund/Änderung/Nachweis je Version), Wiedergabe- und Rotationsnachtrag, Messstand und einer Liste der nicht geprüften Punkte inklusive des Hinweises, dass die Prüfwerkzeuge unter `artifacts/live-check/` **nicht versioniert** sind.

**Bewusst nicht geändert.** Die historischen Abschnitte der Roadmap bleiben im Wortlaut stehen (sie sind datiert und als Zwischenstand erkennbar); die Abnahme-Dokumente M4–M8 wurden nicht angefasst, weil ihre Zitate auf den Testbericht weiterhin zutreffen und die neuen Abschnitte die Kette nur ergänzen. Keine Version erhöht: kein Produktcode betroffen.

**Messstand nach der Änderung.** Release-Build `KodimansAllInOne.slnx` 0 Warnungen/0 Fehler; `dotnet test` 303 bestanden (273 Unit, 29 Sicherheit, 1 UI) — unverändert, da nur Markdown geändert wurde.

**Lehre.** Ein Projekt, das jede Änderung gewissenhaft in Release-Notes protokolliert, braucht trotzdem eine Datei, die den **aktuellen** Stand an einer Stelle führt; sonst entsteht ein Widerspruch zwischen dem, was dokumentiert ist, und dem, was der Leser zuerst sieht.



## Stand 08.12.2026 (siebzehnter Teil): Live-Prüfwerkzeuge versioniert — ohne ein einziges Passwort

- **Auftrag:** „Ja mach das. Achte drauf das in Github keine einziges PW steht" — der offene Punkt aus dem sechzehnten Teil (Werkzeuge lagen nur unter dem ignorierten `artifacts/`).
- **Vorprüfung statt Blindkopie:** Alle drei Skripte vollständig gelesen und auf Geheimnisse geprüft. Befund: **kein Passwortliteral**. `uia-check.ps1` nahm `-Password` nur als (leeren) Parameter, `rotate-webserver-password.ps1` erzeugt den Wert zur Laufzeit. Drei echte Mängel blieben: private Adressen als Vorgabewert (`192.0.2.121`, `192.0.2.99`), die Rotation **druckte** das neue Passwort auf die Konsole (so landete es im Transkript), und die Kennzeichnung als reines Prüfwerkzeug fehlte.
- **Änderungen an den Skripten:** `scripts/live/kodi-rpc.ps1` und `scripts/live/rotate-webserver-password.ps1` verlangen `-HostName` jetzt als Pflichtparameter; `uia-check.ps1` hat keine Adressvorgabe mehr (`-Address` ist Pflicht für die Schritte, die sie brauchen, `-SecondAddress` für `multiprofile`) und leitet das RPC-Ziel aus `-Address` ab. Die Rotation gibt das Passwort **nicht** mehr aus und legt es nur in die Zwischenablage (`-NoClipboard` schaltet auch das ab). Jedes Skript trägt einen Sicherheitskopf.
- **Neu:** `scripts/live/README.md` mit Zweck, Sicherheitsregeln, Aufrufbeispielen (RFC-1918-Platzhalter) und Abgrenzung zu den Protokollen.
- **Gegenprüfung:** Der PowerShell-Parser meldet für alle drei Dateien „Syntax OK". Mustersuche in `scripts/live/` nach `password|passwort|pwd = '…'`, `['"]Kodi[A-Za-z0-9]{18,}['"]` (das Muster der Rotation) und `Basic <base64>`: keine Zugangsdaten. Einziger Rest war der Tippbarkeits-Präfix `'Kodi'` in der Rotation; er ist jetzt der Parameter `-Prefix`, damit kein Scanner dort ein Passwort-Literal sieht. Private Adressen: nur die vier deklarierten Platzhalter `192.0.2.10` im README.
- **Kopien angeglichen:** `artifacts/live-check/*.ps1` wurde durch die bereinigten Fassungen ersetzt (gleicher SHA-256), damit keine zweite, unbereinigte Wahrheit entsteht. Aufrufe brauchen ab jetzt die Adresse als Parameter.
- **Dokumente nachgezogen:** `TESTPLAN.md` und `docs/reports/TEST-REPORT.md` (die Aussage „nicht versioniert" war jetzt falsch), `SECURITY.md` (Werkzeuge versioniert, Rotation ohne Konsolenausgabe).
- **Messstand:** Release-Build 0 Warnungen/0 Fehler; `dotnet test` 303 bestanden (273 Unit, 29 Sicherheit, 1 UI) — unverändert, weil kein Produktcode berührt wurde.
- **Lehre:** Ein öffentliches Repository verrät mehr über ein Werkzeug als das Passwort: Adressen, Benutzernamen und Abläufe. Deshalb sind Ziele Pflichtparameter — und ein Skript darf ein Geheimnis niemals in ein Protokoll schreiben, auch nicht „nur zur Kontrolle".


## Stand 08.12.2026 (achtzehnter Teil): Öffentlichkeits-Gate statt Merkzettel

- **Entscheidung des Nutzers:** Die echten Geräteangaben (private Adresse, Rechnername) bleiben im Repository, solange es **privat** ist — sie belegen die Messungen. Entfernt werden sie erst zur Veröffentlichung.
- **Neu `scripts/check-publication.ps1`:** findet die Angaben in allen versionierten Dateien (Vorkommen je Muster gezählt, Zeilennummern dedupliziert), optional auch in der **Historie** (`-IncludeHistory` → `git log --all -G`). Exitcode 0 nur ohne Treffer, `-WarnOnly` für Zwischenstände mit Exitcode 0. Das Skript ändert **keine** Datei; es prüft nur.
- **Neu `docs/VOR-VEROEFFENTLICHUNG.md`:** Checkliste mit Gate-Befehl, allen 15 betroffenen Dateien (80 Vorkommen, Stand 08.12.2026), Ersetzungsplan nach RFC 5737/2606 (`192.0.2.x`, `kodi-beispiel.invalid`) und dem entscheidenden Punkt: **Dateien bereinigen genügt nicht** — 14 Commits enthalten die Angaben und bleiben über ihre SHA abrufbar. Vorgehen A (`git filter-repo` + Force-Push) und B (neues Repository) sind beschrieben, einschließlich des Falls „war schon öffentlich" (GitHub-Cache, Support-Anfrage).
- **Selbstschutz der Doku:** Die Checkliste nannte Adressen nur in `[.]`-Notation und den Rechnernamen verkürzt; das Skript suchte dieselben Werte in geteilter Schreibweise. Damit meldete sich das neue Dateipaar nicht selbst — ein erster Entwurf tat genau das und wurde korrigiert.
- **Selbsttest:** Lauf meldet **80 Vorkommen in 15 Dateien**, Exitcode **1**; `-WarnOnly` → Exitcode **0**; `-IncludeHistory` nennt **16 Commits**. Parser: Syntax OK.
- **Zwei Werkzeugfallen, beide belegt:** (1) `git log -G` versteht kein `\d`: das Adressmuster fand **0** Commits, `[0-9]` an derselben Stelle **14** — die Historie wäre stillschweigend „sauber" gewesen. Jetzt engine-neutrale Muster **und** Prüfung des git-Exitcodes, damit ein Fehlschlag nicht als „0 Commits" durchgeht. (2) Ein Prüfskript, das seine Muster im Klartext enthält, findet sich selbst; deshalb geteilte String-Konstruktion und `[.]`-Notation in der Doku.
- **Unverändert:** kein Produktcode, Version bleibt 0.3.6, Release-Build 0 Warnungen/0 Fehler, 303 Tests grün.
- **Lehre:** „Merk ich mir" ist kein Mechanismus. Ein Prüfskript mit Exitcode ist einer — und es zeigt sofort, dass die Historie das eigentliche Problem ist, nicht die Datei.


## Stand 09.12.2026 (neunzehnter Teil): Repository veröffentlicht, ohne Geräteangaben

- **Entscheidung:** `Kodiman_Himself` hat das Repository öffentlich gemacht (`Kodiman1402/kodimans-kodi-tool`). Vorher wurden alle echten Geräteangaben aus Arbeitsstand **und** Historie entfernt.
- **Befund vor der Bereinigung:** 122 private IPv4-Vorkommen in Doku, Release-Notes und Tests; 15 Vorkommen des Rechnernamens mit lokaler Domain und 14 Nennungen des Kurznamens; zwei echte Benutzerpfade (`C:/Users/…`, `/Users/…`); 164 Commit-Metadaten mit privater E-Mail-Adresse. Das alte Gate fand nur die Adressen und den Rechnernamen — Benutzername, Pfade und Commit-Metadaten nicht.
- **Arbeitsstand:** Adressen auf den reservierten Bereich `192.0.2.0/24` umgestellt, letztes Oktett bleibt erhalten, damit Testfälle unterscheidbar bleiben. Die Prüfung auf führende Null nutzt weiterhin `192.0.2.050` und bleibt damit ungültig, der Test verliert seine Aussage nicht. Rechnername und Domain → `kodi-beispiel.invalid`, Benutzerpfade → `<Benutzer>`, `VegaDiagnosisService` nennt als Beispiel jetzt `192.0.2.50`.
- **Gate erneuert:** `scripts/check-publication.ps1` prüft generisch die RFC-1918-Bereiche, typische Router-Standarddomains und `Users`-Pfade; eigene Werte übergibt man lokal per `-Muster`. Die früheren projektspezifischen Muster nannten den Rechnernamen und wären in einem öffentlichen Repository selbst ein Fund gewesen.
- **Historie:** `git filter-repo` mit `--replace-text` (Dateiinhalte), `--replace-message` (Commit-Nachrichten) und `--mailmap` (Autor/Committer). Alle Commits haben neue Hashes; Sicherung als Bundle unter `artifacts/backup/` (nicht versioniert).
- **Zwei-Stufen-Veröffentlichung, weil Force-Push nicht reicht:** Nach dem Force-Push lieferte die GitHub-API den alten Commit weiterhin aus (`200`, mit privater Mailadresse in den Metadaten). Deshalb wurde das bisherige Repository in `kodimans-kodi-tool-archiv` umbenannt und **privat** gestellt; das öffentliche `kodimans-kodi-tool` wurde **neu angelegt**. Dabei passierte der nächste Fehler: Der Doku-Commit entstand mit der **lokalen Git-Konfiguration**, die noch die private Adresse trug — der Commit war sauber im Inhalt, aber nicht in den Metadaten. Korrektur: `git config user.email` auf die noreply-Adresse gesetzt, `git filter-repo --mailmap` erneut ausgeführt, das Zwischen-Repository in `kodimans-kodi-tool-zwischenstand` umbenannt und **privat** gestellt, das öffentliche Repository ein zweites Mal neu angelegt. Prüfung danach: alte Commits im öffentlichen Repository `422 No commit found`, beide Archive ohne Anmeldung `404`, alle Autoren/Committer `noreply` oder lokale Platzhalter.
- **Nachweis:** `check-publication.ps1 -IncludeHistory` → Exitcode 0; `git log --format='%ae'` nennt nur noch `cline@local`, `kodiman@local`, `kodiman@localhost` und die GitHub-noreply-Adresse; Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **332 `PASS`/0 `FAIL`/1 `SKIP`**. GitHub: öffentlich, Secret Scanning und Push Protection aktiviert, Themen gesetzt, 0 Secret-Scanning-Warnungen.
- **Offen daraus:** Das MSI `Kodimans.Kodi.Tool-0.3.7-x64.msi` wurde **vor** der Textbereinigung gebaut und nennt im Beispielfall noch die alte Adresse; vor der Abnahme neu bauen. Die beiden privaten Archive (`kodimans-kodi-tool-archiv`, `kodimans-kodi-tool-zwischenstand`) enthalten weiterhin die alte Historie und können nach Sichtprüfung gelöscht werden (dafür fehlt dem Token der `delete_repo`-Berechtigungsumfang).
- **Grenzen:** GitHub kann alte Objekte zwischenspeichern — sie sind nicht über die Oberfläche erreichbar, aber über eine bekannte SHA. Vollständig beseitigen lässt sich das nur über den Support oder ein neu angelegtes Repository. Fremde Klone sind nach dem Force-Push veraltet. Das Gate bleibt musterbasiert; die Sichtprüfung neuer Messprotokolle ersetzt es nicht.
- **Lehre:** Ein Gate, das nur die Werte kennt, die man schon kennt, findet keine neuen. Generische Muster plus Sichtprüfung sind ehrlicher als eine Liste echter Adressen im Prüfskript — die wäre selbst die Veröffentlichung gewesen.

## Stand 09.12.2026 (zwanzigster Teil): EXE veröffentlicht, Installer bringt die Laufzeit mit

- **Ausgangsfrage:** „Ist die EXE auch gepusht?“ Antwort: **nein.** `artifacts/` ist per `.gitignore` ausgeschlossen, und `gh release list` war leer — es gab nur den Quellcode. Zweite Anforderung: „Wenn die EXE installiert wird, sollen alle Abhängigkeiten auf dem PC installiert werden.“ Dabei fiel ein Widerspruch in der Doku auf: README nannte unter Systemvoraussetzungen „.NET Desktop Runtime 10“, während der Installer-Abschnitt „self-contained“ behauptete.
- **Befund:** Der Publish ist tatsächlich self-contained (`includedFrameworks`: `Microsoft.NETCore.App` und `Microsoft.WindowsDesktop.App` **10.0.15**; `hostfxr.dll`, `coreclr.dll`, `PresentationFramework.dll` vorhanden; administrative Extraktion der MSI: **259 Dateien**). Es fehlte also nicht die Laufzeit, sondern (a) die Veröffentlichung der Pakete, (b) eine Zusicherung im Build, (c) eine Betriebssystem-Prüfung und (d) eine Aussage zu ADB.
- **Build gehärtet (`scripts/build-installer.ps1`):** Prüfung von `Kodimans.App.runtimeconfig.json` auf `includedFrameworks` plus vier Pflichtdateien; bei Verstoß Abbruch mit klarer Meldung. Ausgabe zusätzlich `Kodimans.Kodi.Tool-<Version>-x64-portable.zip` aus demselben Publish. Neuer Parameter `-AdbDirectory <Ordner>`: kopiert `adb.exe`, `AdbWinApi.dll`, `AdbWinUsbApi.dll` (und `NOTICE.txt`/`source.properties`, falls vorhanden) als `platform-tools` neben die EXE; ohne Angabe bleibt die MSI frei von Fremddateien.
- **Installer-Gatter (`installer/Kodimans.Kodi.Tool.wxs`):** `Launch Condition="Installed OR (VersionNT64 >= 603 AND WindowsBuild >= 14393)"`. `VersionNT64` allein hätte Windows 8.1 durchgelassen (meldet ebenfalls 6.3 = 603); `WindowsBuild` gibt es erst ab Windows 10. Ältere Systeme sehen jetzt eine deutsche Meldung statt einer installierten, nicht startfähigen Anwendung. Kein VC++-Redistributable nötig: .NET 10 nutzt die UCRT des Betriebssystems.
- **App-Suche erweitert (`AdbToolLocator`):** neuer optionaler Parameter `applicationDirectory`; `CandidateDirectories` stellt `<Programmverzeichnis>\platform-tools` **vor** Android-SDK und `PATH`. `FireTvViewModel` übergibt `AppContext.BaseDirectory`. Damit funktioniert ein mitgeliefertes ADB auch ohne `PATH`-Eintrag. Test erweitert: mitgeliefertes ADB wird gefunden, ohne diesen Ordner greift weiterhin das SDK.
- **ADB bleibt optional und lizenzkonform:** Google-Platform-Tools werden **nicht** heruntergeladen und in der veröffentlichten MSI **nicht** mitgeliefert (Android-SDK-Lizenz verbietet die Weitergabe); `SECURITY.md` sagt das jetzt präzise. Wer ADB mitinstallieren will, bettet seine eigene lokale Kopie beim Bau ein.
- **Veröffentlicht:** Release `v0.3.7` mit MSI (**49,17 MB**), portablem ZIP (**59,41 MB**) und `SHA256SUMS.txt` (`8F2D4248…` / `4F526C35…`). Neuer Workflow `.github/workflows/release.yml`: baut bei Tag `v*` (oder manuell mit Tag-Eingabe) MSI + ZIP auf `windows-latest` und hängt sie an das Release.
- **Workflow erstmals gelaufen:** Der Tag-Push startete `Release bauen`; der Lauf war **grün** (2 min 14 s) und lud erneut gebaute Pakete hoch — andere Bytes als der lokale Bau (MSI trägt Build-Zeitstempel), Inhalt gleich. Deshalb wurden anschließend die **lokal geprüften** Pakete mit `--clobber` hochgeladen und die Prüfsumme des heruntergeladenen Release-Assets gegengeprüft: `8F2D4248…` = lokal. `SHA256SUMS.txt` im Release ist maßgeblich; ein erneuter Workflow-Lauf erzeugt neue Bytes.
- **Fremde Änderung erhalten:** Auf GitHub war währenddessen die Vorlage `.github/workflows/dotnet-desktop.yml` („Add GitHub Actions workflow for .NET Core Desktop“) hinzugekommen — unverändert, mit Platzhaltern (`your-solution-name`) und .NET 8, daher bei jedem Push rot. Sie wurde durch eine **Bauprüfung** ersetzt (SDK 10, Debug + Release, `dotnet format whitespace --verify-no-changes`); Lauf auf `master`: **grün** (1 min 30 s). Der vollständige Prüflauf bleibt lokal, weil er eine Desktop-Sitzung braucht.
- **Nachweis:** MSI **nach** der Textbereinigung neu gebaut; administrative Extraktion (`msiexec /a`, Exit 0) → 259 Dateien, darin `Kodimans.App.exe`, `hostfxr.dll`, `coreclr.dll`, `PresentationFramework.dll`, `Kodimans.App.dll`; Suche in allen DLL/EXE/JSON nach den alten Beispielwerten → **0 Treffer**; `Kodimans.Core.dll` enthält `platform-tools`. `wix msi validate` Exit 0 (bekannter `ICE61`). Release-Build 0 Warnungen/0 Fehler; `scripts/test.ps1` Exit 0 mit **332 `PASS`/0 `FAIL`/1 `SKIP`**.

## Stand 09.12.2026 (einundzwanzigster Teil): Alpha-Kennzeichnung, Spendenlink zuerst

- **Anforderung:** „Bitte als erstes in der GitHub-Beschreibung meinen Spendenlink für einen Kaffee … ‚Unterstützt meine Arbeit: ko-fi.com/kodimanhimself‘. Es soll gut sichtbar sein! Diese APP ist noch ein Alpha Release und soll so auch gekennzeichnet werden. TelegramChannel soll auch unter dem Spendenlink sein: t.me/Kodiman und die Webseite: website.kodiman.uk.“
- **GitHub-Metadaten:** Repository-Beschreibung neu geschrieben — beginnt mit „Alpha (frühe Entwicklungsfassung)“ und nennt danach die drei Adressen (Ko-fi, Telegram, Webseite); die **Homepage** des Repositories zeigt auf `https://ko-fi.com/kodimanhimself` (klickbar in der Seitenleiste), Thema `alpha` ergänzt. **Lehre aus dem ersten Versuch:** `gh repo edit --description '…'` habe ich zuerst nur mit ASCII geschrieben, weil Umlaute als Kommandozeilenargument leicht falsch kodiert ankommen. Sauberer Weg: JSON-Datei in UTF-8 und `gh api -X PATCH repos/… --input datei.json`; die Antwort zeigt die Umlaute korrekt, die Konsole stellt sie nur falsch dar.
- **Release `v0.3.7`:** Titel jetzt „v0.3.7 – Alpha: Vega-Diagnose, Installer mit allen Laufzeitabhängigkeiten“, Kennzeichen **Pre-Release** (GitHub vergibt damit kein „Latest“), Release-Notes beginnen mit dem Spendenblock (Ko-fi zuerst, darunter Telegram und Webseite) und erklären die Alpha-Einstufung.
- **README:** Unter der Überschrift steht als erstes Element ein Blockquote „☕ Unterstützt meine Arbeit“ mit Ko-fi-Badge, dem Spendenlink in Fettschrift und darunter Telegram und Webseite; danach die Alpha-Erklärung. Der alte Statusabsatz heißt jetzt „**Status: Alpha, Version 0.3.7**“.
- **Im Programm:** `MainWindow.xaml` Fenstertitel „Kodimans Kodi Tool – Alpha“; `ShellViewModel.VersionLabel` „**ALPHA · 0.3.7**“ (vorher `DEVELOPMENT · …`), `SectionTitle` der Über-Seite „Alpha-Build · Version 0.3.7“; die Über-Seite nennt Alpha-Einstufung und die drei Adressen (als Text, es wird kein Browser gestartet — das Programm öffnet weiterhin keine externen Ziele). Kein Test hing an den alten Texten; `Kodimans.AppPaths.Tests` prüft weiterhin nur den Namensanfang `Title="Kodimans Kodi Tool`, `Kodimans.UITests` sucht „Kodimans Kodi Tool“ im Fenstertitel.
- **Pakete ersetzt (Version bleibt 0.3.7):** MSI **49,18 MB**, portables ZIP **59,41 MB**, administrative Extraktion (`msiexec /a`, Exit 0) → **259 Dateien**. Neue Prüfsummen `DCEF41D6…` (MSI) und `D1FFD2C3…` (ZIP); `SHA256SUMS.txt` neu geschrieben (das Skript erzeugt sie nicht selbst — das macht der Release-Workflow) und mit hochgeladen; das **anonym heruntergeladene** MSI hat exakt `DCEF41D6…`. Die Version bleibt bewusst 0.3.7: Das Paket war zum Zeitpunkt des Austauschs noch nicht installiert, ein MajorUpgrade-Konflikt entsteht also nicht; wer die erste Fassung schon geladen hatte, erkennt den Unterschied an der Prüfsumme.
- **Nachweis im Paket:** `Kodimans.App.dll` aus der MSI enthält die neuen Zeichenketten — UTF-8 (BAML): „Kodimans Kodi Tool – Alpha“; UTF-16 (`#US`-Heap): „ALPHA · “, `ko-fi.com/kodimanhimself`, `t.me/Kodiman`, `website.kodiman.uk`; „DEVELOPMENT · “ ist **nicht** mehr enthalten. Ein Suchen nach UTF-16-Mustern muss beide Byte-Ausrichtungen prüfen (Offset 0 und 1), sonst entstehen falsche Negative — der erste Prüflauf meldete genau deshalb `False`.
- **Messstand:** Release-Build 0 Warnungen/0 Fehler, `dotnet format whitespace --verify-no-changes` Exit 0, `scripts/test.ps1` Exit 0 mit **332 `PASS`/0 `FAIL`/1 `SKIP`**, `check-publication.ps1 -IncludeHistory` Exit 0.
- **Stolperstein im Ablauf:** Der Aufruf `gh release edit … ; gh release upload …` verlor die Shell-Anbindung; die Release-Bearbeitung war nachweislich erfolgreich (URL), der Upload wurde danach getrennt geprüft und war ebenfalls erfolgreich. Längere `gh`-Ketten also einzeln ausführen und das Ergebnis über die API gegenprüfen statt der Terminalausgabe zu glauben.
- **Tag nachgezogen:** Der Tag `v0.3.7` zeigte noch auf den Commit **vor** dieser Änderung. Er wurde auf `b8b4bb5` verschoben (`git tag -f`, `git push --force origin refs/tags/v0.3.7`), damit Quellstand und Paket zusammenpassen. Der dadurch erneut gestartete Lauf `Release bauen` (48259596354) wurde nach 4 s **abgebrochen** (`gh run cancel`) — er hätte die geprüften Pakete durch neu gebaute Bytes ersetzt. Kontrolle danach: Release-Assets sind **byte-gleich** zum lokalen Bau (MSI **51 568 640 B**, ZIP **62 292 822 B**, `SHA256SUMS.txt` 209 B), Build-Workflow auf `master` **grün** (1 min 53 s).
- **Grenzen:** Das Pre-Release-Kennzeichen ist Absicht, solange M9–M12 ohne Live-Nachweis sind. Das README lädt das Ko-fi-Badge von `shields.io` — das ist ein Bildabruf des Browsers, das Programm selbst überträgt weiterhin nichts. Historische Nachweise unter `artifacts/live-*` und ältere Abnahmeprotokolle nennen weiterhin den Fenstertitel „… – Development“; sie wurden **nicht** umgeschrieben.
- **Offen:** Abnahme am installierten Paket (Vega-Seite, Live-Region-Feld), Hörtest mit realer Sprachausgabe.

- **Grenzen:** Das Release ist **unsigniert** (unverändert seit 0.1.0) — SmartScreen warnt, die Prüfsummen helfen nur gegen Übertragungsfehler, nicht gegen Manipulation. Ein automatisches Update gibt es weiterhin nicht. Die MSI ist **nicht installiert** worden; die Abnahme am installierten Paket (Vega-Seite, Live-Region-Feld) steht aus. Der Workflow ist noch nicht gelaufen (er wird erst beim nächsten Tag aktiv).
- **Lehre:** „Self-contained“ ist eine Behauptung, bis ein Test sie prüft. Drei Zeilen Prüfung im Build verhindern, dass eine MSI entsteht, die eine separate .NET-Installation verlangt.


## Stand 10.12.2026 (zweiundzwanzigster Teil): macOS-Fassung begonnen (Avalonia), Windows bleibt WPF

- **Auftrag:** Der Vega-Entwicklermodus läuft nur über das Vega SDK, das Amazon für **macOS 10.15+ und Ubuntu 20.4+** anbietet (`M12`); der Nutzer hat das auf seinem MacBook gefunden. Auftrag: Werkzeug zusätzlich für macOS, **Windows-Fassung bleibt**.
- **Entscheidung:** Weg 2 aus der Vorlage — **Vollportierung der Oberfläche** mit **Avalonia 12.2.1** (MIT). WPF läuft nur unter Windows; ein „Port" der XAML-Dateien ist unmöglich, deshalb zweite Oberfläche statt Umbau der Windows-Fassung.
- **Gemessene Kopplung:** `Kodimans.Core` 7 801 Zeilen `net10.0` (wiederverwendbar), `LocalAccess` 1 045 Zeilen `net10.0`, `App` 4 850 Zeilen `net10.0-windows` (nicht portierbar), `Infrastructure` 365 Zeilen DPAPI, 22 von 27 Testprojekten `net10.0`. ADB ist fast portabel: `AdbProcessRunner` startet mit Argumentliste ohne Shell; `AdbToolLocator` ist hart auf `adb.exe`/`Program Files`/`LocalApplicationData`.
- **Phase 1 umgesetzt:** `src/Kodimans.App.Cross` (`net10.0`, Avalonia 12.2.1, eigenes `RelayCommand` ohne `CommandManager`) mit Vega-Diagnose, Fähigkeitsliste, Plattformanzeige und Abgrenzungstext; `App.axaml`, `MainWindow.axaml`, `VegaPreviewViewModel`.
- **Nachweise:** Release-Build 0 Warnungen/0 Fehler (`Watermark` → `PlaceholderText` war die einzige Warnung); Start unter Windows, 22 Textknoten über UI Automation lesbar; Diagnose gegen `127.0.0.1:9` → „Verbindung abgelehnt …"; Diagnose gegen das echte Vega-Gerät `192.168.178.124:5555` → „Der Port antwortet, sendet aber nichts … Auch das ist kein Beweis."; neuer Harness `tests/Kodimans.Cross.Tests` 7 `PASS`; `scripts/test.ps1` Exit 0 mit **348 `PASS`/0 `FAIL`/1 `SKIP`**; `dotnet format whitespace --verify-no-changes` Exit 0.
- **Grenzen (nicht behauptet):** kein macOS-Lauf in dieser Umgebung, kein `osx-arm64`-Publish (Cache hat nur `win-x64`; die RID-lose Ausgabe enthält aber `runtimes/osx/native` mit `libAvaloniaNative`/`libSkiaSharp`/`libHarfBuzzSharp` als Universal-Binaries — Mach-O-Kopf `CAFEBABE`, also x64 **und** arm64; auf dem Mac genügt eine .NET-10-Runtime, Aufruf `dotnet Kodimans.App.Cross.dll`), kein `.app`-Bundle, keine Signatur/Notarisierung, Barrierefreiheit nach macOS-Regeln ungeprüft. Phase 1 enthält Netzwerk, Sicherung, Add-ons, Diagnose und Fire-TV-ADB **nicht**.
- **Nächste Schritte:** (1) `AdbToolLocator` plattformfähig machen (macOS: `/opt/homebrew/bin`, `/usr/local/bin`, `~/Library/Android/sdk/platform-tools`, Name `adb`) mit Tests für beide Zweige; (2) ADB-Ansicht samt `ShellCommandMissing`-Ursache; (3) Geräteablage/Sicherung mit macOS-Pfaden; (4) Kodi-Sitzung; (5) `.app`-Bundle; (6) Lauf auf dem MacBook — dort `dotnet build src\Kodimans.App.Cross -c Release` nicht nötig, es genügt der vorhandene RID-lose Build.
- **Offene Entscheidung:** Soll die Windows-Fassung mittelfristig ebenfalls auf Avalonia (eine Oberfläche, ein Testpfad) oder dauerhaft WPF bleiben? Nicht vorweggenommen.

