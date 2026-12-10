# macOS: Bündel bauen und starten

Kurzanleitung für den Umzug auf das MacBook. Alle Schritte sind **geplant und unter Windows
vorbereitet**, aber noch **nicht auf einem Mac ausgeführt** – die Reihenfolge folgt der bisherigen
Nachweislage (siehe `docs/meilensteine/M14-macOS-Oberflaeche.md`, Phasen 5 und 6).

## Voraussetzungen

- macOS 12 oder neuer (entspricht `LSMinimumSystemVersion` im Bündel).
- .NET-SDK 10 (das Projekt zielt auf `net10.0`). Prüfen: `dotnet --version`.
- Optional für Schlüsselbund-Tests: nichts weiter, `security` ist Teil von macOS.

## Bauen

```sh
cd "<Projektordner>"
pwsh -File scripts/macos/make-app-bundle.ps1
```

Ergebnis:

```
artifacts/macos/Kodimans Kodi Tool.app/
  Contents/Info.plist
  Contents/MacOS/launcher
  Contents/MacOS/app/          <- dotnet publish
  Contents/Resources/
```

Varianten:

```sh
# eigenständig (keine installierte .NET-Laufzeit nötig, größer)
pwsh -File scripts/macos/make-app-bundle.ps1 -Runtime osx-arm64

# mit Ad-hoc-Signatur, damit der Gatekeeper das Bündel startet
pwsh -File scripts/macos/make-app-bundle.ps1 -Runtime osx-arm64 -AdHocSign

# nur neu packen, ohne erneut zu publizieren
pwsh -File scripts/macos/make-app-bundle.ps1 -SkipPublish
```

Die Bündel liegen unter `artifacts/macos/` und sind bewusst **nicht** im Repository (`artifacts/` ist
ignoriert). Auf dem MacBook wird deshalb neu gebaut. Ein bereits unter Windows mit `-Runtime osx-arm64`
erzeugtes Bündel ist eigenständig (224 Dateien, apphost ARM64) und startbar, wurde aber noch nicht
gestartet.

## Starten

```sh
open "artifacts/macos/Kodimans Kodi Tool.app"
```

Das Skript prüft nach dem Bauen selbst, ob `Info.plist`, Launcher und `Kodimans.App.Cross.dll`
vorhanden sind und die Plist den Launcher als Programm nennt; sonst bricht es ab.

## Tests auf dem Mac

`scripts/test.ps1` baut die **ganze Solution** (`KodimansAllInOne.sln`). Das geht nur unter Windows:
`src/Kodimans.App` und `src/Kodimans.Infrastructure` zielen auf `net10.0-windows` (WPF) und lassen sich
auf macOS nicht kompilieren. Die plattformneutralen Teile werden einzeln gebaut und geprüft:

```sh
dotnet build src/Kodimans.App.Cross/Kodimans.App.Cross.csproj -c Release
dotnet run --project tests/Kodimans.Cross.Tests/Kodimans.Cross.Tests.csproj -c Release
```

Von den 21 Testprojekten zielen 15 auf `net10.0` und laufen auf dem Mac (u. a. `Cross`, `LocalAccess`,
`Network`, `RemoteControl`, `Backup`, `Vega`, `FireTv`); 6 bleiben Windows-only (`App.Tests`,
`LiveRegion.Tests`, `SecurityTests`, `Theme.Tests`, `UITests`, `UnitTests`). Weitere `net10.0`-Projekte
starten mit demselben `dotnet run --project …`-Aufruf.

## Erste Prüfungen auf dem Mac

1. **Fenster:** „Kodi all in One“ öffnet sich, die Abschnitte Vega, Fire TV/ADB, Kodi-Sitzung und
   „Ablage auf diesem Rechner“ sind sichtbar.
2. **Ablage:** Der Abschnitt nennt den macOS-Schlüsselbund, nicht die Klartextprüfung. Ein Eintrag mit
   `cred-test` anlegen, in der Liste prüfen, dann im Schlüsselbund nachsehen:
   ```sh
   security find-generic-password -s "Kodimans Kodi Tool/cred-test"
   ```
   Danach den Eintrag über die Oberfläche löschen und erneut suchen (Rückgabewert 44 = nicht vorhanden).
3. **Kodi-Sitzung:** Adresse eines laufenden Kodi eintragen (`http://<IP>:8080`), „Verbinden“; erwartet
   wird „Verbunden: Kodi antwortet auf JSONRPC.Ping …“. Dann „Status lesen“ und eine Aktion senden.

## Wenn etwas klemmt

- **„bad interpreter“** beim Start: Der Launcher muss LF-Zeilenenden haben. Das Skript schreibt sie so;
  nach einem manuellen Bearbeiten erneut bauen.
- **„Kodimans Kodi Tool.app ist beschädigt“** oder der Gatekeeper blockt: ad hoc signieren
  (`-AdHocSign`) oder einmalig
  `xattr -dr com.apple.quarantine "artifacts/macos/Kodimans Kodi Tool.app"`.
- **„dotnet“ nicht gefunden** beim Start: Ohne `-Runtime` ist das Bündel framework-dependent; entweder
  die .NET-10-Laufzeit installieren oder mit `-Runtime osx-arm64` bauen.
- **Ablage bleibt gesperrt:** Das ist unter Windows und Linux das erwartete Verhalten ohne
  Klartext-Erlaubnis. Auf macOS deutet es auf ein Problem beim Aufruf von `security` hin; die
  Oberfläche zeigt dann einen festen Satz, niemals einen Server- oder Prozessfehler im Klartext.

## Grenzen

- Das Bündel wird nicht notarisiert; Signatur und Notarisierung sind offen (wie bei Windows die
  Signatur).
- Die Kodi-Sitzung ist bisher nur gegen Stubs geprüft; ein Lauf gegen echte Hardware steht aus.
- Die Windows-Fassung (`src/Kodimans.App`, WPF) bleibt unverändert und wird von diesen Skripten nicht
  berührt.
