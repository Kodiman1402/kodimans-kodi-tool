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
| `src/Kodimans.Core/Networking/MediaDeviceClassifier.cs` | ordnet `AFT…` → Fire OS, Amazon ohne `AFT…` → Vega-Verdacht, sonst unbekannt |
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
4. **Einordnung:** Modellcode `AFT…` → „Fire OS vermutet“; Hersteller Amazon ohne `AFT…` →
   „möglicherweise Vega OS – nicht bestätigt“; alles andere → „Typ unbekannt“.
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
| M13-8 | Live-Nachweis gegen echte Fire-TV-/Vega-Hardware | **teilweise** – am 10.12.2026 wurden im Netz des Nutzers vier DIAL-Geräte gefunden, darunter zwei Fire-TV (Modellcodes `AFTCR001`, `AFTR`); ein Vega-OS-Gerät war nicht dabei |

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
  (E1 = a, E5).
- **ADB muss am Gerät aktiviert sein.** Gefunden wird auch ein Gerät ohne ADB-Debugging; das
  Verbinden scheitert dann mit dem bekannten festen Fehlertext.
- **Live-Nachweis nur für Fire OS:** Am 10.12.2026 wurden im Netz des Nutzers zwei Fire-TV-Geräte
  erkannt (`AFTCR001`, `AFTR`) und je ein Samsung-Fernseher und eine MagentaTV-Box als „Typ
  unbekannt“ gemeldet. Ein **Vega-OS-Gerät war nicht dabei**; die Vega-Erkennung ist deshalb nur
  gegen Testantwortgeber belegt und bleibt ein Verdacht.
