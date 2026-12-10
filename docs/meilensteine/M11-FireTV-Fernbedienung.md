# M11 – Fire-TV-Fernbedienung über ADB

Stand 08.12.2026. **Umgesetzt** (M11-1 … M11-9 erfüllt); offen ist ausschließlich der Live-Nachweis
gegen echte Hardware (M11-10). Gebaut in `src/Kodimans.Core/FireTv/` (`AdbKey`, `AdbKeys.ToKeyCode`,
`AdbCommands.KeyEvent`/`TextInput`, `AdbSession.SendKeyAsync`/`SendTextAsync`, `AdbRemoteResult`) und
`src/Kodimans.App/FireTvViewModel.cs`/`FireTvRemoteKey.cs` mit dem XAML-Abschnitt „Fernbedienung“.
Nicht Teil: Vega OS (kein Android; ADB erreicht das Gerät, aber `input` fehlt).

## Ausgangslage

M7 steuert Kodi über die JSON-RPC-Sitzung. Das setzt voraus, dass Kodi läuft, die Sitzung steht und
der Dienst erreichbar ist. Auf einem Fire TV braucht man dagegen oft die Geräteebene: den Launcher
verlassen, Kodi starten, aus einem Dialog herauskommen, in einem Suchfeld tippen. Genau das kann
ADB mit `shell input keyevent` und `shell input text` — ohne zusätzliche App auf dem Gerät und ohne
Netzwerkdienst, den das Werkzeug selbst öffnen müsste.

Abgrenzung zu M7: M11 sendet **Tastendrücke an das Gerät**, nicht JSON-RPC an Kodi. Es gibt keine
Rückmeldung über den Gerätezustand, keinen Bildschirminhalt und keine Bestätigung, dass eine
Anwendung reagiert hat.

## Kriterien

| Nr. | Kriterium | Stand |
| --- | --- | --- |
| M11-1 | Tasten sind eine **geschlossene Aufzählung** (`AdbKey`) mit fest hinterlegtem Android-Keycode. Es gibt keine freie Zahleneingabe, keinen durchgereichten Text und keine Tastenfolge in einem Aufruf. | **erfüllt** (`AdbKey`, `AdbKeys.ToKeyCode`, `AdbCommands.KeyEvent`; Test „Fernbedienung sendet nur feste Tasten mit festen Keycodes“, `(AdbKey)26` wirft) |
| M11-2 | Die Aufzählung umfasst genau: `Back`, `Home`, `Up`, `Down`, `Left`, `Right`, `Center` (OK), `Menu`, `PlayPause`, `MediaNext`, `MediaPrevious`, `VolumeUp`, `VolumeDown`, `VolumeMute`. **Nicht enthalten:** `Power` (beendet die Verbindung und schaltet das Gerät aus), Zurücksetzen, Werkszustand, Entsperren, Wischen/Tippen auf Koordinaten. | **erfüllt** (14 Einträge, App-Test prüft 14 eindeutige Beschriftungen; kein `Power`, kein `swipe`/`tap`) |
| M11-3 | Texteingabe akzeptiert nur druckbare ASCII-Zeichen (0x20–0x7E) **außer** `%`, Länge 1–64 Zeichen; Leerzeichen wird als `%s` übergeben, weil `adb shell input text` es so erwartet. Alles andere wird abgelehnt, nicht bereinigt. | **erfüllt** (`AdbCommands.IsValidInputText`/`EncodeInputText`; Test lehnt leer, `100%`, Zeilenumbruch, Umlaut und 65 Zeichen ab, `"Kodi 21"` → `Kodi%s21`) |
| M11-4 | Ein Aufruf ist genau ein Prozessstart mit dem Zeitlimit für Einzelbefehle (30 s), ohne Shell, ohne Wiederholung, ohne Halten oder Makro. Erfolg gilt nur bei Rückgabewert 0 **und** ohne Fehlermarker in der Ausgabe; sonst greift `AdbFailureClassifier`. | **erfüllt** (`AdbSession.SendRemoteAsync`, `_timeouts.Command`; Test: genau ein Aufruf, `Error: closed` bei Rückgabewert 0 wird als Fehlschlag gewertet) |
| M11-5 | Ergebnis ist ein fester Zustand (`Sent`, `Failed`, `TimedOut`) mit optionaler fester Ursache (`AdbFailureReason`). Es wird nie Rohausgabe angezeigt oder gespeichert. | **erfüllt** (`AdbRemoteResult`; Test: `device offline` → `Failed`/`DeviceOffline`, Zeitlimit → `TimedOut`/`TimedOut`) |
| M11-6 | Der gesendete **Text wird weder gespeichert noch journalisiert noch in der Oberfläche wiederholt**; das Eingabefeld wird nach dem Senden geleert. Der Status nennt nur „Text gesendet“ ohne Inhalt und ohne Länge. | **erfüllt** (`RemoteText` wird nach dem Versuch geleert, `AdbRemoteResult` trägt keinen Text; Test prüft, dass der Text nicht im Ergebnis erscheint) |
| M11-7 | Die Befehle sind nur bei gefundenem `adb.exe` und ausgewähltem, autorisiertem Gerät möglich; ohne Gerät sind sie gesperrt. | **erfüllt** (`CanSendRemote`; App-Test „Fire-TV-Seite ist ohne Werkzeug gesperrt …“ prüft alle 14 Tasten und die Texteingabe) |
| M11-8 | `RemoteStatus` ist Live-Region-Feld (dann **18** Statusfelder); jeder Knopf hat einen eigenen zugänglichen Namen, ist per Tastatur erreichbar und meldet das Ergebnis über dieselbe Live-Region. | **erfüllt** (`FireTvRemoteKey.AccessibleName`, `AutomationProperties.Name` je Knopf, `FireTvRemoteStatus`; `Kodimans.LiveRegion.Tests` prüft 18 Felder). **Im laufenden Fenster geprüft** (UI Automation, 08.12.2026): 14 Schaltflächen mit eigenem Namen, alle `IsEnabled = false` ohne Gerät. Dabei ein Befund behoben: Die `ItemsControl`-Container trugen den technischen Datensatz als Namen (`FireTvRemoteKey { Key = … }`), den eine Sprachausgabe vorgelesen hätte; `FireTvRemoteKey.ToString()` liefert jetzt die Beschriftung, im Fenster mit „Zurück“ … „Stumm“ bestätigt und durch einen App-Test gesichert. |
| M11-9 | Tests decken ab: feste Befehlslisten und Keycodes, Ablehnung ungültiger Tasten/Zeichen/Längen, Erfolgs- und Fehlerpfad inklusive Zeitlimit, kein Text in Zustand oder Ausgabe, Sperre ohne Gerät. | **erfüllt** (`Kodimans.FireTv.Tests` 18/18, davon zwei neue Tests; App-Test erweitert) |
| M11-10 | Live-Nachweis gegen echte Hardware (Fire OS 7 und Fire OS 8): jede Taste erreicht den Launcher, Text erscheint in einem Suchfeld. | **offen** – kein Gerät angeschlossen; wie M9/M10 zurückgestellt, nicht gestrichen (`FORTSETZUNG.md`) |

## Sicherheitsplan

- **Fernsteuerung bleibt Fernsteuerung:** Ein Tastendruck kann auf dem Gerät alles auslösen, was ein
  Mensch am Gerät auslösen könnte — Käufe bestätigen, Einstellungen ändern, Anwendungen starten. Das
  Werkzeug sendet nur, was ausdrücklich angeklickt wurde, und fasst mehrere Tasten nie zu einer Folge
  zusammen.
- **Geschlossene Tastenliste statt freier Codes:** `AdbKey` ist eine Aufzählung mit festen Keycodes.
  Eine freie Zahl, ein Tastenname aus einer Datei oder eine Zeichenkette aus der Oberfläche wird nie
  zu einem Argument. Damit sind `input keyevent 26` (Power) und ähnliche Nebenwirkungen nicht
  erreichbar.
- **Texteingabe eng begrenzt:** nur druckbares ASCII ohne `%`, höchstens 64 Zeichen, Leerzeichen als
  `%s`. Das schließt Steuerzeichen, Zeilenumbrüche, Shell-Metazeichen außerhalb der genannten Menge
  und die `%`-Ersetzung aus. Der Text ist flüchtig: kein Protokoll, keine Datei, kein Verlauf, kein
  Wiederholen.
- **Keine Erweiterung zur Fernwartung:** kein `shell` mit freiem Befehl, kein `input swipe`/`tap`
  (Koordinaten), kein Dateizugriff, kein Screenshot, kein `monkey`. Wer mehr braucht, nutzt bewusst
  die vorhandenen, begrenzten M9-Befehle.
- **Grenze der Aussage:** Ein erfolgreicher Aufruf belegt nur, dass ADB den Befehl angenommen hat.
  Ob eine Anwendung reagiert hat, ist nicht prüfbar und wird nicht behauptet.
- **Unverschlüsselt über WLAN:** bei kabellosem ADB (M10) gilt zusätzlich: Klartext im lokalen Netz,
  jeder Tastendruck ist mitlesbar.

## Nicht Teil dieses Meilensteins

- Vega OS (kein Android, `input` fehlt) — bleibt dauerhaft abgelehnt.
- Bildschirminhalt, Screenshot, Koordinaten-Tippen oder Wischen.
- Textbausteine, Verlauf, Favoriten oder Automatisierung von Tastenfolgen.
- Journalisierung von Tasten oder Text; Anbindung an das Diagnosejournal ist bewusst nicht Teil.
- Steuerung von Kodi selbst — das bleibt M7 (JSON-RPC).
