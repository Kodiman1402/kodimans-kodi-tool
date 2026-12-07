# M3 Netzwerk – Abnahme-Checkliste

Diese Checkliste führt je Kriterium den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; M3 gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`). Die Kriterien sind am 07.12.2026 aus `ROADMAP.md`, `ARCHITECTURE.md`, `SECURITY.md` und dem vorhandenen Code abgeleitet; der Master-Prompt geht bei Abweichung vor.

Stand: 07.12.2026. **Abnahme: abgenommen 07.12.2026** (M3-1 … M3-5 bestätigt; benannte Grenzen unverändert).

## Messstand (07.12.2026, erneut ausgeführt)

- Release-Build: 0 Warnungen, 0 Fehler.
- `dotnet test`: 273 Unit-Tests + 29 Sicherheitstests + 1 UI-Starttest, 0 Fehler.
- `scripts/test.ps1`: 286 `PASS` / 0 `FAIL` / 5 `SKIP`, `EXIT=0` (davon `Kodimans.Network.Tests`, `Kodimans.RemoteControl.Tests`, `Kodimans.App.Tests`).
- `dotnet format --verify-no-changes`: ohne Befund.

## Kriterien und Nachweise

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M3-1 Geräte- und Zugangsdatenablage** – Geräteprofil in `devices.json` ohne jeden Geheimtext; Zugangsdaten nur als DPAPI-Chiffrat; unvollständige Einträge werden ignoriert | `DeviceStoreTests`, `DpapiCredentialStoreTests` (UnitTests); neuer `SecretNonLeakTests` (Klartext nicht in der Datei, unbekanntes Geheimfeld abgewiesen, Schlüsselpfad-Segmente abgewiesen) | ja | ☑ |
| **M3-2 mDNS-Discovery** – nur nach ausdrücklicher Aktion; genau eine Abfrage; Anzeige ohne Verbindungsaufbau; Grenzen (Zeitfenster, Höchstzahl) und feste Zustände | `KodiMdnsDiscoveryTests`, `MdnsMessageReaderTests`, `MdnsQueryBuilderTests`; neuer `NoOutgoingConnectionTests` (kein Paket vor dem Aufruf, genau eines danach, kein Wiederholungspaket) | ja | ☑ |
| **M3-3 HTTP-/WebSocket-Sitzung** – Endpunktprüfung vor Verbindungsaufbau; strenger Antwort-Parser; Benachrichtigungen nur fester Typen; feste Rückgabezustände, keine Freitexte | `KodiWebSocketNotificationClientTests`, `KodiJsonRpcResponseParserTests`, `KodiNotificationParserTests`, `KodiJsonRpcCallTests` (UnitTests) | ja | ☑ |
| **M3-4 Verbindung aus der Oberfläche** – Verbindung wird nur über Knopf aufgebaut; genau eine Sitzung je Fenster (Sperre über `CanEdit`); Wiederaufbau begrenzt; Trennung durch den Nutzer | `Kodimans.App.Tests` (`NetworkViewModel`-Fälle); Live-Harness `--live-reconnect` / `--live-auth` (`artifacts/`) | ja | ☑ |
| **M3-5 Live gegen portable Installation** – gegen Kodi 21.3 (JSON-RPC 13.5.0) und Kodi 20.5 belegt: Ping, Benachrichtigungen, Wiederaufbau; ohne gültige Zugangsdaten gesperrt | Live-Protokolle `artifacts/` (07.12.2026); Grenzen in `ARCHITECTURE.md` | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, ehrlich benannt)

- **mDNS-Ankündigung durch Kodi**: auf Windows nicht beobachtbar; die Discovery wurde gegen einen Loopback-Testserver belegt, nicht gegen eine von Kodi gesendete Ankündigung.
- **Authentifizierte WebSocket-Sitzung**: generische Wiedergabe der Zugangsdaten ist im Code vorhanden, eine erfolgreiche authentifizierte Sitzung gegen ein passwortgeschütztes Kodi ist nicht bewiesen.
- **RPC-basierte Fähigkeitsprüfung**: nur als Probe (`KodiJsonRpcProbe`) vorhanden, keine umfassende RPC-Fähigkeitsfeststellung; Fähigkeiten werden nicht aus einem Fund abgeleitet.
- **Mehrere gleichzeitige Sitzungen je Fenster**: bewusst eine Sitzung je Fenster (Entscheidung offen, siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 2).
- **Linux/macOS**: nicht unterstützt, nicht als unterstützt dargestellt (siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 1).

## Was M3 nicht umfasst

Steuerung von Wiedergabe (M7, separat abgenommen), Diagnose, Add-ons und Backup.

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M3-1 bis M3-5 anhand der obigen Nachweise (Abnahme am 07.12.2026 autorisiert).
- [x] Datum / Anmerkungen: 07.12.2026 – Abnahme mit den oben benannten Grenzen (keine bewiesene mDNS-Ankündigung, keine bewiesene authentifizierte Sitzung, keine umfassende RPC-Fähigkeitsprüfung).
