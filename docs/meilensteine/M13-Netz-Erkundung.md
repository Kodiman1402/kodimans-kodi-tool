# M13 – Gerätesuche im lokalen Netz (SSDP)

**Stand:** 10.12.2026 · **Branch:** `alpha` · **Version:** 0.4.0 · **Art:** neue Fähigkeit (Netz-Erkundung)

## Anlass und Entscheidung

Wunsch von `Kodiman_Himself`: „Kann man eine automatische Suche für FireSticks einrichten und auch
eine Vega OS Erkennung?“ Bisher galt an drei Stellen ausdrücklich „keine Suche im Netz“
(`SECURITY.md`, M10, M12) und **E2** der Vega-Vorstudie verlangte für jede Erkundung eine
ausdrückliche Genehmigung.

Am 10.12.2026 hat `Kodiman_Himself` die Entscheidung an die Empfehlung delegiert („Was du für
besser hältst“). Gewählt wurde **E2 = (b1)**:

- **eine** SSDP-Anfrage im **eigenen** Subnetz (Multicast, keine Adressspanne),
- Ergebnis ist eine **Kandidatenliste**, die nichts verbindet und nichts speichert,
- „Adresse übernehmen“ ist ein eigener Klick; der Port bleibt, was im Feld steht,
- **kein Portscan**, keine Wiederholung, kein automatisches Verbinden.

## Was gebaut ist

| Datei | Aufgabe |
|---|---|
| `src/Kodimans.Core/Networking/MediaDeviceCandidate.cs` | Kandidat, Einordnung (`FireOs`, `VegaSuspected`, `Unknown`), Suchzustand |
| `src/Kodimans.Core/Networking/SsdpResponseParser.cs` | strenges Lesen einer SSDP-Antwort (2048 B, 32 Kopfzeilen, keine Steuerzeichen) |
| `src/Kodimans.Core/Networking/MediaDeviceDiscovery.cs` | genau eine `M-SEARCH`-Anfrage nach DIAL, 3 s Sammelfenster, höchstens 32 Kandidaten |
| `src/Kodimans.Core/Networking/MediaDeviceDescriptionReader.cs` | liest **auf Klick** die gemeldete Gerätebeschreibung (nur HTTP/IP/Port, 64 KiB, 4 s) |
| `src/Kodimans.Core/Networking/MediaDeviceClassifier.cs` | ordnet belegte Vega-Modellcodes (`AFTCR…`) → Vega-Verdacht, sonst `AFT…` → Fire OS, Amazon ohne `AFT…` → Vega-Verdacht, sonst unbekannt |
| `src/Kodimans.App/DeviceDiscoveryViewModel.cs` | Suche, Auswahl, „Details laden“, feste Statustexte, Abbrechpunkt |
| `src/Kodimans.App/MainWindow.xaml` | Abschnitt „Geräte im Netz suchen (SSDP)“ im Fire-TV-Bereich; Übernahme-Knopf im Vega-Bereich |
| `src/Kodimans.Core/Diagnostics/DiagnosticEventLog.cs` | sechs feste Codes `DeviceDiscovery*`/`DeviceDescription*` mit fester Schweregradzuordnung |
| `tests/Kodimans.Network.Tests/Program.cs` | acht neue Prüfungen, offline gegen lokalen UDP-Antwortgeber und `HttpMessageHandler` |

## Wie erkannt wird

1. **Suche:** ein UDP-Datagramm `M-SEARCH` an `239.255.255.250:1900` mit
   `ST: urn:dial-multiscreen-org:service:dial:1`, danach 3 Sekunden Sammelzeit. Multicast bleibt im
   eigenen Subnetz; es wird keine Adresse ausprobiert.
2. **Liste:** je Absenderadresse ein Eintrag (doppelte Antworten werden zusammengefasst). Angezeigt
   werden Adresse, Diensttyp und ein Typ-Verdacht; ohne Beschreibung bleibt der Typ „unbekannt“.
3. **Details (eigener Klick):** genau ein HTTP-GET auf die vom Gerät gemeldete `LOCATION`, nur
   `http`, nur IP-Literal, nur mit ausdrücklichem Port, ohne Weiterleitung, ohne Cookies, ohne
   Proxy, höchstens 64 KiB, 4 s. Übernommen werden ausschließlich `friendlyName`, `modelName` und
   `manufacturer`; DTDs sind verboten.
4. **Einordnung (seit 0.4.1):** belegter Vega-Modellcode (`AFTCR…`, Fire TV Stick 4K 3. Gen) →
   „Vega OS vermutet (Modellcode ist als Vega-Gerät belegt)“; sonst Modellcode `AFT…` → „Fire OS
   vermutet“; Hersteller Amazon ohne `AFT…` → „möglicherweise Vega OS – nicht bestätigt“; alles
   andere → „Typ unbekannt“. **Warum diese Reihenfolge:** Amazon vergibt `AFT…` auch für Vega-OS-
   Geräte — das Präfix allein beweist kein Betriebssystem.
5. **Übernahme:** „Adresse für kabelloses ADB übernehmen“ füllt `FireTv.WirelessHost`, „Adresse aus
   der Gerätesuche übernehmen“ füllt `Vega.Host`. Port und Verbindung bleiben ausdrückliche
   Nutzerentscheidungen.

## Kriterien

| Nr. | Kriterium | Status |
|---|---|---|
| M13-1 | Genau eine Suchanfrage je Klick, fester Text, keine Nutzereingabe im Datagramm | **erfüllt** |
| M13-2 | Kein Portscan, keine Adressspanne, kein Broadcast außer der SSDP-Gruppe, keine Wiederholung | **erfüllt** |
| M13-3 | Antwortgrenzen (2048 B, 32 Kopfzeilen, Steuerzeichen), höchstens 32 Kandidaten | **erfüllt** |
| M13-4 | Beschreibung nur auf Klick, nur HTTP/IP/Port, 64 KiB, 4 s, keine Weiterleitung | **erfüllt** |
| M13-5 | Keine Speicherung von Adressen, Namen oder Modellen; keine Rohantwort im Journal | **erfüllt** |
| M13-6 | Sechs feste Journalcodes mit fester Schweregradzuordnung | **erfüllt** |
| M13-7 | Klare Trennung: Fund ≠ Identität, Vega-Verdacht ≠ Beleg | **erfüllt** |
| M13-8 | Live-Nachweis gegen echte Fire-TV-/Vega-Hardware | **erfüllt** – am 10.12.2026 meldeten sich im Netz des Nutzers vier DIAL-Geräte, darunter `AFTCR001` (Fire TV Stick 4K, 3. Generation, **Vega OS 2.0**) und `AFTR` (Fire TV Cube, Fire OS); die Zuordnung stützt sich auf öffentlich belegte Modellcodes (FTVDB, DeviceAtlas, AFTVnews) und bleibt als Vermutung bezeichnet |

## Grenzen (ehrlich)

- **DIAL ist nicht von Amazon dokumentiert.** Die Suche findet nur Geräte, die
  `urn:dial-multiscreen-org:service:dial:1` ankündigen. Ein Vega-OS-Gerät ohne DIAL bleibt
  **unsichtbar**; dann bleibt nur die manuelle Adresse (M12).
- **SSDP bleibt im eigenen Subnetz.** VLANs, Gästenetze, blockiertes Multicast oder mehrere
  Router hopen nicht. Eine leere Liste ist **kein** Beweis für „kein Gerät“.
- **Jede Angabe ist behauptbar.** Adresse, Name und Modell stammen ungeprüft vom Absender; ein
  fremder Dienst kann `AFT…` oder „Amazon“ mitschicken. Die Liste ist ein Kandidatenfeld, keine
  Inventarisierung.
- **Vega OS ist nicht bestätigbar.** Windows hat keine Werkzeugkette (`vega`, VDA gibt es laut
  Amazon nur für macOS/Ubuntu); der Verdacht bleibt Verdacht, solange kein SDK-Host daneben steht
  (E1 = a, E5). **Nachtrag 10.12.2026:** Über ADB lässt sich immerhin zeigen, dass **kein Android**
  vorliegt (Nachtrag unten); ein Beleg für „Vega OS“ ist das nicht.
- **ADB muss am Gerät aktiviert sein.** Gefunden wird auch ein Gerät ohne ADB-Debugging; das
  Verbinden scheitert dann mit dem bekannten festen Fehlertext.
- **Live-Nachweis erbracht (10.12.2026):** Im Netz des Nutzers meldeten sich vier DIAL-Geräte.
  `AFTCR001` (Fire TV Stick 4K, 3. Generation) läuft laut FTVDB, DeviceAtlas und AFTVnews mit
  **Vega OS 2.0**, `AFTR` (Fire TV Cube) mit Fire OS; ein Samsung-Fernseher und eine MagentaTV-Box
  bleiben „Typ unbekannt“. Der erste Abnahmelauf von 0.4.0 hatte den Vega-Stick noch als „Fire OS
  vermutet“ eingeordnet — dieser Fehler ist in **0.4.1** behoben.
- **Die Vega-Liste ist eine Momentaufnahme.** Belegt ist (Stand 10.12.2026) nur `AFTCR…`. Für den
  *Fire TV Stick 4K Select* und den *Fire TV Stick HD (2. Gen)* sind keine Modellcodes öffentlich
  dokumentiert; sie erscheinen deshalb weiter als „Fire OS vermutet“, bis ein Beleg vorliegt.

## Nachtrag 10.12.2026: Ein Vega-Gerät ist per ADB erreichbar

Gemessen im Netz des Nutzers am Gerät `192.168.178.124` (SSDP-Kandidat `AFTCR001`, „Vega OS
vermutet“), ausschließlich lesende Befehle:

| Prüfung | Ergebnis |
|---|---|
| `adb devices -l` | `192.168.178.124:5555   device   transport_id:5` |
| `adb -s … shell echo ok` | `ok` – die Shell läuft |
| `adb -s … shell getprop` | `/bin/sh: getprop: command not found` |
| `command -v getprop / pm / input / am / dumpsys / logcat` | jeweils nicht vorhanden |
| `ls /system/bin` | `ls: /system/bin: No such file or directory` |
| `echo $PATH` | `/usr/local/sbin:…:/bin:/vendor/bin` – Linux-Pfad, kein Android |
| `uname -a` | `Linux firestick-… 6.1.25-mainline+ … armv7l GNU/Linux` |

Folgen für den Stand:

- **ADB ist vorhanden, Android nicht.** Der Satz „ADB gibt es dort nicht“ (bis 0.4.1 in Gerätesuche
  und Dokumentation) ist **falsch** und wurde ersetzt. APK-Installation, Fernbedienung und
  Kodi-Steuerung bleiben abgelehnt — nicht wegen fehlendem ADB, sondern weil `pm`, `input` und `am`
  fehlen.
- **Die Ursache wird jetzt benannt.** `AdbFailureReason.ShellCommandMissing` (Marker `: command not
  found` und `inaccessible or not found`) sowie `AdbPropertiesResult.Failure` reichen den Grund bis
  in den Bereich „Geräteeigenschaften lesen“; vorher stand dort nur „Ohne sie wird nichts
  installiert oder übertragen“.
- **Der Verdacht wird dadurch nicht zum Beleg.** Fehlende Android-Werkzeuge passen zu Vega OS,
  beweisen aber auch jedes andere Nicht-Android-System; M13-7 gilt unverändert.
- **Nicht geprüft:** ob Vega-Geräte ADB ab Werk anbieten oder ob Developer-Optionen nötig waren (am
  geprüften Gerät war die Verbindung bereits autorisiert), weitere Vega-Bauformen, und ob die
  Kopplung über einen Pairing-Code oder ohne läuft.
