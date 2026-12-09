# Live-Prüfwerkzeuge (nicht Teil des Produkts)

Diese Skripte belegen die Wirkung der Anwendung an einem **echt laufenden** Kodi-Gerät. Sie sind
Prüfwerkzeuge, kein Produktbestandteil: Die Anwendung selbst ruft weder `Settings.SetSettingValue`
für Zugangsdaten auf noch sendet sie Tastatureingaben an fremde Fenster.

| Datei | Zweck |
| --- | --- |
| `uia-check.ps1` | Bedient die installierte Anwendung über UI Automation und liest Gegenproben direkt am Gerät (`playback`, `liveall`, `multiprofile`, `loadcheck`, `rpctest`, …); `vega` prüft die Vega-Seite **ohne** Gerät |
| `kodi-rpc.ps1` | Ein einzelner JSON-RPC-Aufruf an Port 9090, für Gegenproben von Hand |
| `rotate-webserver-password.ps1` | Ersetzt `services.webserverpassword` und prüft anonyme/authentifizierte Antwort auf Port 8080 |

## Sicherheitsregeln dieser Dateien

- **Keine Geheimnisse im Repository.** Kein Skript enthält ein Passwort, einen Benutzernamen mit
  Geheimniswert oder eine Geräteadresse als Vorgabewert. Das Passwort wird ausschließlich über den
  Parameter `-Password` übergeben, nie gespeichert und nie ausgegeben — die Ausgabe nennt nur die
  Länge.
- **Ziele werden beim Aufruf angegeben.** `-HostName` (beide RPC-Skripte) und `-Address`
  (`uia-check.ps1`) sind Pflicht, damit keine private Adresse im Repo landet.
- **Rotierte Passwörter erscheinen nicht im Protokoll.** `rotate-webserver-password.ps1` legt das
  erzeugte Passwort nur in die Zwischenablage (abschaltbar mit `-NoClipboard`) und druckt es nicht.
- **Port 9090 prüft in Kodi 21 keine Anmeldung.** Wer den Port im Netz erreicht, kann JSON-RPC ohne
  Zugangsdaten senden; die Rotation des Webserver-Passworts ändert daran nichts (siehe
  `SECURITY.md`).

## Aufrufbeispiele

```powershell
# Gegenprobe: antwortet das Gerät?
.\kodi-rpc.ps1 -HostName 192.0.2.10 -Method JSONRPC.Ping

# Wiedergabe/Pause wirkt wirklich (App-Text + Gerätezustand)
.\uia-check.ps1 -Step playback -Address http://192.0.2.10:8080

# Alle 15 Live-Knöpfe mit exaktem Status
.\uia-check.ps1 -Step liveall -Address http://192.0.2.10:8080 -VolumeTarget 40

# Vega-Diagnose am installierten Paket – ohne Gerät, Adresse aus dem reservierten TEST-NET-1-Bereich
.\uia-check.ps1 -Step vega

# Webserver-Passwort rotieren (neues Passwort landet in der Zwischenablage)
.\rotate-webserver-password.ps1 -HostName 192.0.2.10
```

Die Beispieladressen sind RFC-1918-Platzhalter und gehören zu keinem realen Gerät.

## Abgrenzung

- Nicht versioniert bleiben die **Protokolle** der Läufe (`artifacts/` ist per `.gitignore`
  ausgeschlossen) — dort stehen Messwerte, keine Zugangsdaten.
- Ein Nachweis gilt nur mit **unabhängig gelesenem Gerätezustand**: Der Text „Aktion bestätigt.“
  allein belegt keine Wirkung, deshalb lesen `playback` und `rpctest` den Zustand über JSON-RPC
  nach.
