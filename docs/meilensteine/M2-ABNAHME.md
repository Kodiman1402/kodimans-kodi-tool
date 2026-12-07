# M2 Local Explorer – Abnahme-Checkliste

Diese Checkliste führt je Kriterium den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; M2 gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`). Die Kriterien sind am 07.12.2026 aus `ROADMAP.md`, `ARCHITECTURE.md`, `SECURITY.md` und dem vorhandenen Code abgeleitet; der Master-Prompt geht bei Abweichung vor.

Stand: 07.12.2026. **Abnahme: abgenommen 07.12.2026** (M2-1 … M2-5 bestätigt; benannte Grenzen unverändert).

## Messstand (07.12.2026, erneut ausgeführt)

- Release-Build: 0 Warnungen, 0 Fehler.
- `scripts/test.ps1`: 286 `PASS` / 0 `FAIL` / 5 `SKIP`, `EXIT=0` (davon `Kodimans.LocalAccess.Tests`, `Kodimans.DeviceProfiles.Tests`, `Kodimans.App.Tests`).
- `dotnet test`: 273 + 29 + 1, 0 Fehler; `dotnet format` ohne Befund.

## Kriterien und Nachweise

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M2-1 Ordnerauswahl und Installationserkennung** – ausdrücklich gewählter Ordner; Store-Erkennung liest nur den bekannten Datenpfad; „InstallationOnly“ ohne belegtes Profil; konservativ | `Kodimans.LocalAccess.Tests` (Erkennung, Unterprofile, konservative Fähigkeitsanzeige); `Kodimans.DeviceProfiles.Tests` | ja | ☑ |
| **M2-2 Ausschließlich lesende Dateisystemoperationen** – Größenanalyse mit Abbruch und Zuständen vollständig/teilweise/nicht verfügbar; keine Schreiboperation | `Kodimans.LocalAccess.Tests` (Größenanalyse, Abbruch, Zustände); Doku `ARCHITECTURE.md` | ja | ☑ |
| **M2-3 Quellen-, Profil- und Add-on-Inventar** – begrenzte XML-Parser ohne DTD und ohne externen Resolver; nur direkte Add-on-Unterordner; höchstens 200 Datensätze in der UI | `Kodimans.LocalAccess.Tests` (Quellen/Syntax/Profil/Add-on-Inventar); neuer Sicherheitstest `XmlDtdProhibitionTests` (DTD/Entity verworfen, gültiges Manifest gelesen) | ja | ☑ |
| **M2-4 Nicht vertrauenswürdige Pfade und Reparse Points** – Pfadprüfungen best effort, nicht atomar; bekannte Reparse Points werden ausgelassen; Grenze dokumentiert | `Kodimans.LocalAccess.Tests`; Grenze in `ARCHITECTURE.md` und `SECURITY.md` benannt; `scripts/test.ps1` führt Reparse-Fälle als `SKIP` (fehlende Link-Rechte) | ja (mit benannter Grenze) | ☑ |
| **M2-5 Keine implizite Fähigkeitsableitung** – ein gefundener Pfad belegt keine umfassende Berechtigung; Netzwerkfähigkeiten bleiben ungeprüft | `Kodimans.DeviceProfiles.Tests`/`CapabilityProfileTests`; Doku `ARCHITECTURE.md` | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, ehrlich benannt)

- **Reparse-Point-Live-Test**: mangels Link-Erstellungsrechten in dieser Umgebung nur als `SKIP` geführt; die Prüfungen sind best effort und nicht atomar.
- **Interaktive Ordnerauswahl**: im laufenden Fenster nicht separat als Durchklick-Protokoll geführt; über App-Test-Harness und UI-Starttest belegt.
- **Kodi-kompatible Versionsregeln**: noch nicht vollständig; als Einschränkung in `ARCHITECTURE.md` ausgewiesen.

## Was M2 nicht umfasst

Netzwerkverbindungen, Diagnose, Änderungen an Kodi-Daten, Backup/Restore und Steuerung.

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M2-1 bis M2-5 anhand der obigen Nachweise (Abnahme am 07.12.2026 autorisiert).
- [x] Datum / Anmerkungen: 07.12.2026 – Abnahme mit den oben benannten Grenzen (Reparse best effort, keine Versionsregeln).
