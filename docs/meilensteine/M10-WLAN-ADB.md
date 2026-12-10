# M10 – Kabelloses Fire TV über WLAN (ADB over TCP)

Stand 08.12.2026. Umsetzung: `src/Kodimans.Core/FireTv/` (`AdbCommands.TcpIp`,
`AdbSession.EnableTcpIpAsync`, `ConnectAsync`, `PairAsync`, `DisconnectAsync`) und
`src/Kodimans.App/FireTvViewModel.cs` mit dem XAML-Abschnitt „Kabelloses ADB über WLAN“.
Nicht unterstützt und ausdrücklich abgelehnt: **Vega OS** (kein Android; ADB über Netz ist möglich,
aber ohne `pm`, `input` und `getprop` nutzlos – Belege im Nachtrag 10.12.2026 von
`M13-Netz-Erkundung.md`).

## Ausgangslage

Fire-TV-Geräte hängen am Fernseher; ein USB-Kabel bis zum Windows-Rechner ist im Alltag oft nicht
möglich. M9 konnte ADB nur über USB nutzen. ADB selbst kann eine Verbindung über TCP; das Werkzeug
nutzt diese Möglichkeit, ohne etwas zu bündeln oder herunterzuladen.

## Zwei Wege, klar getrennt

1. **USB einmal, dann WLAN (`adb tcpip`)** – Weg für Fire OS 7 (Android 9):
   Gerät über Kabel autorisieren, auswählen, „Auf WLAN umstellen (USB nötig)“ wählen. ADB bestätigt
   `restarting in TCP mode port: <port>`. Danach Kabel abziehen, IP-Adresse und Port eintragen und
   verbinden. Nach einem Neustart des Geräts ist die Umstellung in der Regel wieder aus.
2. **Koppeln mit Code (`adb pair`)** – nur Android 11 oder neuer (Fire OS 8):
   am Gerät „Über WLAN koppeln“ öffnen; Kopplungsport und sechsstelligen Code eintragen; koppeln;
   danach mit dem Kopplungsport verbinden. Der Code gilt einmal und nur für den angezeigten Port.

Beide Wege sind getrennte Schaltflächen. Es gibt kein automatisches Koppeln, Verbinden oder
Wiederverbinden: jede Stufe ist eine ausdrückliche Nutzeraktion.

## Kriterien

| Nr. | Kriterium | Stand |
| --- | --- | --- |
| M10-1 | `tcpip` wird nur für eine gültige Seriennummer und einen Port 1–65535 gebildet; ungültige Eingaben werfen, statt übergeben zu werden. | erfüllt (`AdbCommands.TcpIp`, Test „Befehlslisten sind fest, validiert und ohne Shell“) |
| M10-2 | Ein Erfolg wird nur bei der festen Bestätigung `restarting in TCP mode` angenommen; ein Zeitlimit ergibt `TimedOut`, sonst `Failed`. | erfüllt (`AdbTcpIpStatus`, Test „Kabelloses ADB wird über feste Befehle mit festen Zuständen abgewickelt“) |
| M10-3 | Koppeln akzeptiert nur sechs Ziffern; der Code wird als eigenes Argument übergeben, nach dem Versuch aus dem Feld entfernt und nie gespeichert oder journalisiert. | erfüllt (`AdbCommands.Pair`, `PairWirelessAsync`, Argumentprüfung im Test) |
| M10-4 | Verbinden und Trennen melden ausschließlich feste Zustände (`Connected`/`Failed`/`TimedOut`, „getrennt“); Fehlerursachen kommen aus `AdbFailureClassifier`. | erfüllt |
| M10-5 | Adresse, Port und Code erscheinen in keinem Journalcode und in keiner Datei; `WirelessStatus` ist Live-Region-Feld (17 Statusfelder). | erfüllt (`Kodimans.LiveRegion.Tests`) |
| M10-6 | Ohne gefundenes `adb.exe` und ohne vollständige Eingabe sind die kabellosen Befehle gesperrt. | erfüllt (App-Test „Fire-TV-Seite ist ohne Werkzeug gesperrt …“) |
| M10-7 | Live-Nachweis gegen echte Hardware (Fire OS 7 und Fire OS 8). | **offen** – kein Gerät angeschlossen; am 08.12.2026 auf Wunsch von `Kodiman_Himself` **zurückgestellt, nicht gestrichen** (Ablauf gemerkt in `FORTSETZUNG.md`) |

## Sicherheitsplan

- **Klartext im lokalen Netz:** ADB über TCP ist nicht verschlüsselt und nicht authentifiziert; wer
  im selben Netz mitschneiden oder den Port erreichen kann, kann ADB-Befehle absetzen. Das Werkzeug
  sagt das vor der Eingabe, verlangt eine ausdrückliche Aktion je Stufe und verbindet nie selbst.
- **Keine Zugangsdaten, keine Adressen in Dateien:** IP-Adresse, Port und Kopplungscode werden weder
  gespeichert noch journalisiert; sie stehen nur im Arbeitsspeicher des Fensters.
- **Keine Reichweite über den Rechner hinaus:** keine Portfreigabe, kein Broadcast, keine Suche im
  Netz; das Werkzeug spricht nur das eingegebene Ziel an.
- **Begrenzte Ausführung:** jede Stufe läuft genau einmal, mit dem Zeitlimit für Einzelbefehle
  (30 s), ohne Shell, mit begrenzter Ausgabe und ohne Wiederholung.
- **Grenze der Aussage:** eine bestätigte Verbindung belegt nur die Antwort des ADB-Dienstes, nicht
  Identität oder Echtheit des Geräts. Wer den Port im Netz kontrolliert, kann die Antwort erzeugen.
- **Vega OS bleibt ausgeschlossen:** die Klassifizierung lehnt es vor jeder Übertragung ab, auch
  wenn es sich über Eigenschaften wie ein Android-Gerät meldet.
