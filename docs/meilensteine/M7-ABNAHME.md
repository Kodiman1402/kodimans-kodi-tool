# M7 Live Control – Abnahme-Checkliste

Diese Checkliste führt je Kriterium aus `M7-Live-Control.md` den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; der Meilenstein gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`).

Stand: 07.12.2026. Die Nachweise sind in `docs/reports/TEST-REPORT.md` dokumentiert. **Abnahme: am 07.12.2026 durch Kodiman_Himself bestätigt (Sign-off gesetzt).**

## Messstand (07.12.2026)

- Release-Build der Projektmappe: 0 Warnungen, 0 Fehler.
- `dotnet test KodimansAllInOne.slnx -c Release`: 273 Unit-Tests und 1 UI-Starttest, 0 Fehler.
- `scripts/test.ps1`: **286 `PASS` / 0 `FAIL` / 5 `SKIP`** (Reparse-Links mangels Recht), `EXIT=0`.
- `dotnet format KodimansAllInOne.slnx --verify-no-changes`: ohne Befund (`EXIT=0`).
- Live `--live-control` (`tests/Kodimans.App.Tests/LiveControl.cs`): `EXIT=0`, 16 Kommandos, `guisettings.xml` bytegenau wiederhergestellt.
- Live `--live-ui` (`tests/Kodimans.App.Tests/LiveUiAcceptance.cs`): `EXIT=0`, 20 Ereignisbelege über `LiveRegionChanged`, 0 Textabgleiche, Bericht `artifacts/live-ui/acceptance.txt`.

## Kriterien und Nachweise

Unit-Nachweise in `tests/Kodimans.RemoteControl.Tests` und `tests/Kodimans.App.Tests`; Live-Nachweise über `--live-control` und `--live-ui` gegen die portable Testinstallation (Kodi 21.3, JSON-RPC 13.5.0).

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M7-1 Freigegebene Methoden** – nur die dreizehn genannten Methoden erreichbar, kein frei wählbarer Methodenname, kein Parameterobjekt aus der Oberfläche | Test „M7-1 Live Control sendet nur freigegebene Kommandos“ (dreizehn `KodiLiveControlCommand`, `ArgumentOutOfRangeException` bei beliebigem Zahlenwert, `InvalidParameter` bei fremdem Volume-Objekt); Live: `--live-control` mit acht Navigationskommandos und `GetActivePlayers`, `--live-ui` mit denselben dreizehn Knöpfen über UI Automation | ja | ☑ |
| **M7-2 Parameter** – `Application.SetVolume` nur 0–100 ganzzahlig oder `increment`/`decrement` | Test „M7-2 Volume akzeptiert nur 0–100 oder Schritt“; App-Test „Live-Steuerung ist ohne Sitzung gesperrt und wird mit festen Ergebnissen an sie gebunden“ (Eingabe 101 ohne Transportaufruf); Live: `--live-ui` meldet für 101 „Lautstärke muss eine ganze Zahl von 0 bis 100 sein.“, die Lautstärke bleibt 37 | ja | ☑ |
| **M7-3 Eine Aktion je Auslösung** – kein Autorepeat, keine Wiederholung, eine offene Anfrage, Sperre während der Aktion | Tests „M7-3 Live Control führt nur eine Aktion zur Zeit aus“ (`Busy` statt Warteschlange), „M7 Live Control wiederholt Fehler nicht und verrät keine Einzelheiten“; App-Test „Live-Steuerung sendet nie zwei Aktionen gleichzeitig“; Live: `--live-ui` belegt je Knopfdruck genau ein Ereignis (20 Belege für 20 Klicks) | ja | ☑ |
| **M7-4 Antworten und Fehler** – Parser aus A13, nur feste Texte, kein Servertext im Journal | Tests „M7-4/M7-6 Live Control meldet feste Texte und keine Serverantwort“, „M7 Live Control meldet Abbruch vor Versand und Verlust nach Versand getrennt“; Live: alle Ergebnisse in `artifacts/live-ui/acceptance.txt` sind feste Texte („Aktion bestätigt.“, „Antwort erhalten.“, „keine Antwort.“, Lautstärkegrenze) | ja | ☑ |
| **M7-5 Zustand** – nur bei aktiver Sitzung, Sitzungsende/Wiederaufbau beendet die Steuerung, kein Nachholen | Test „M7-5 Live Control verweigert Aktionen ohne aktive Sitzung“; App-Test „Live-Steuerung ist ohne Sitzung gesperrt und wird mit festen Ergebnissen an sie gebunden“ (Bindung nach Aufbau, Lösung bei Sitzungsende, kein automatisches Nachholen); Live: `--live-ui` meldet nach dem Trennen „Sitzung beendet. Live-Steuerung gesperrt.“, die Steuerung bleibt gesperrt | ja | ☑ |
| **M7-6 Grenzen der Aussage** – keine behaupteten Zustände, Abfragen nur „Antwort erhalten.“/„keine Antwort.“ | Test „M7-4/M7-6 Live Control meldet feste Texte und keine Serverantwort“; Live: `--live-control` und `--live-ui` zeigen für `Player.GetActivePlayers` „Antwort erhalten.“ und für `Application.GetVolume` „keine Antwort.“ (Kodi 21.3 kennt die Methode nicht); **in 0.3.6 behoben, die Abfrage läuft über `Application.GetProperties` (Feld `volume`) und meldet live „Antwort erhalten.“** — nie einen Lautstärkewert, eine Player-ID oder einen Titel | ja | ☑ |
| **M7-7 Sicherheit** – keine Datei-, Einstellungs- oder Add-on-Zugriffe, keine Zugangsdaten im Transport | Tests „M7-8 Live-Control überträgt Lautstärke nur für Application.SetVolume“ und „M7-8 Live-Control meldet fehlende Berechtigung ohne Aktion“ (der Transport erhält nur die dreizehn Methoden, keine Kopfzeilen, keine Zugangsdaten); die Live-Läufe berühren ausschließlich die portable Testinstallation und stellen `guisettings.xml` bytegenau wieder her | ja | ☑ |
| **M7-8 Live-Nachweis** – Navigation, Wiedergabe-Start/-Pause, Lautstärke gegen die portable Installation, Wirkung und Grenzen dokumentiert, keine Dateiänderung | `--live-control` (`EXIT=0`): acht Navigationen „Aktion bestätigt.“, `Player.PlayPause`/`Player.Stop` an einem Bild-Player, nach dem Stopp kein aktiver Player, `SetVolume` 50/`increment`/`decrement` mit Gegenprobe über `Application.GetProperties`, Eingabe 101 ohne Anfrage abgewiesen, nach dem Trennen gesperrt. `--live-ui` (`EXIT=0`): dieselben dreizehn Knöpfe interaktiv über UI Automation, jede Rückmeldung über `LiveRegionChanged` belegt (20 Belege, 0 Textabgleiche), Lautstärke 37 → 38 → 37 gegengeprüft, Wiederaufbau über die Oberfläche mit identischer HTTP-Adresse und Instanzantwort, danach erneut „Aktion bestätigt.“ | ja (mit benannten Grenzen) | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, aber ehrlich benannt)

- **Geräteidentität nach dem Wiederaufbau:** Verglichen wird die Instanzantwort derselben Kodi-Instanz am selben Endpunkt (`Application.GetProperties`, `JSONRPC.Version`). Eine kryptografische Gerätekennung, ein Zertifikat oder ein Challenge-Antwort-Verfahren prüft die Anwendung nicht; der Live-Bericht nennt diese Grenze.
- **Pause-/Weiterlauf-Wirkung (erledigt am 08.12.2026):** Gegen die produktive Installation wurde ein echter Video-Player gestartet und der Gerätezustand zwischen den Klicks unabhängig gelesen (`Player.GetProperties` → `speed`): `1` → Klick „Wiedergabe oder Pause“ → `0` (Pause) → Klick → `1` (läuft weiter) → „Wiedergabe stoppen“ → kein aktiver Player; die App meldete jedes Mal „Aktion bestätigt.“ (Lautstärke vorher 20, danach wieder 99). Damit ist die Wirkung belegt, nicht nur der Anzeigetext. Nachweis: `docs/releases/0.3.6.md`, Abschnitt „Grenzen“.
- **`Application.GetVolume`:** Kodi 21.3 kennt die Methode nicht (`-32601`, nicht in `JSONRPC.Introspect`); die Abfrage meldete „keine Antwort.“ ohne Servertext. Die Wirkung des Setzens wird über `Application.GetProperties` gegengeprüft. **Behoben in 0.3.6:** `KodiVolumeControlClient.ReadAsync` nutzt `Application.GetProperties` mit dem festen Feld `volume`; die installierte 0.3.6 meldet „Antwort erhalten.“ (`docs/releases/0.3.6.md`).
- **Andere Plattformen:** Alle Live-Läufe fanden unter Windows gegen eine portable Installation statt; siehe `OFFENE-ENTSCHEIDUNGEN.md`.
- **Produktive Kodi-Daten:** Die Live-Läufe der Meilensteinabnahme berührten ausschließlich die portable Testinstallation. Am 08.12.2026 wurde zusätzlich **ausdrücklich autorisiert** gegen die produktive Installation (`192.0.2.121`) geprüft: Wiedergabe einer Datei gestartet/pausiert/fortgesetzt/gestoppt, Lautstärke 99 → 20 → 40 → 99 gesetzt und zurückgestellt, zweites Profil nur in der Anwendung angelegt und entfernt (`devices.json` danach bytegleich) sowie das exponierte Webserver-Passwort über `Settings.SetSettingValue` rotiert. Alle Änderungen wurden zurückgenommen bzw. dienten der Sicherheit; das neue Passwort steht in keiner Datei im Klartext (`docs/releases/0.3.6.md`).

## Was M7 nicht umfasst

Freie JSON-RPC-Konsole, Dateisystem- oder Einstellungszugriff über die Sitzung, Medienbibliothek-Bearbeitung, Text- oder Spracheingabe, Fernsteuerung mehrerer Geräte gleichzeitig (eine Sitzung je Fenster), Automatisierung oder Makros.

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M7-1 bis M7-8 anhand der obigen Nachweise.
- [x] Datum / Anmerkungen: 07.12.2026 – abgenommen auf ausdrückliche Bestätigung von Kodiman_Himself; die benannten Grenzen (Geräteidentität nur als Instanzantwort, Application.GetVolume in Kodi 21.3 nicht vorhanden, Pause-/Weiterlauf-Wirkung nicht belegt) bleiben bestehen.
