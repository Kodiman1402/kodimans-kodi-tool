# M1 Application Foundation – Abnahme-Checkliste

Diese Checkliste führt je Kriterium den konkreten Nachweis auf. Sie ist die Grundlage der **förmlichen Nutzerabnahme**; M1 gilt erst als abgenommen, wenn Kriterium für Kriterium bestätigt ist (Regeln in `README.md`). Die Kriterien sind am 07.12.2026 aus `ROADMAP.md`, `ARCHITECTURE.md`, `SECURITY.md` und dem vorhandenen Code abgeleitet; der Master-Prompt geht bei Abweichung vor.

Stand: 07.12.2026. **Abnahme: abgenommen 07.12.2026** (M1-1 … M1-5 bestätigt; benannte Grenzen unverändert).

## Messstand (07.12.2026, erneut ausgeführt)

- Release-Build: 0 Warnungen, 0 Fehler.
- `dotnet test`: 273 Unit-Tests + 29 Sicherheitstests + 1 UI-Starttest, 0 Fehler.
- `scripts/test.ps1`: 286 `PASS` / 0 `FAIL` / 5 `SKIP`, `EXIT=0`.
- `dotnet format --verify-no-changes`: ohne Befund.

## Kriterien und Nachweise

| Kriterium | Nachweis | Belegt | Nutzer bestätigt |
| --- | --- | --- | --- |
| **M1-1 Oberfläche und Einstellungen** – WPF-Shell unter .NET 10 startet; helles/dunkles Theme; Einstellungen liegen lokal, nicht in Kodi-Daten | UI-Starttest `Kodimans.UITests` (`AppLaunchTests`) 1 bestanden; Theme in `Kodimans.Theme.Tests`; Einstellungsablage über `AppPaths` (`Kodimans.AppPaths.Tests`) | ja | ☑ |
| **M1-2 Globaler Fehlerpfad** – drei Ausnahmequellen (Dispatcher, unbeobachtete Aufgabe, `AppDomain`) auf feste Codes; keine Ausnahmetexte/Pfade; höchstens fünf UI-Fehler je Sitzung | `ApplicationErrorClassifierTests` (UnitTests); Zuordnung `UnhandledUiException`/`UnhandledTaskException`/`UnhandledBackgroundException` | ja | ☑ |
| **M1-3 Diagnosejournal** – nur UTC, Schweregrad und fester Code; Rotation bei 256 KiB auf höchstens drei Dateien; inhaltsarm | `RollingFileDiagnosticJournalTests`, `DiagnosticEventLogTests` (UnitTests); Journalablage `%LOCALAPPDATA%\Kodimans Kodi Tool\logs` | ja | ☑ |
| **M1-4 Ablageorte und Altbestandsübernahme** – Produkt-/Ordnername „Kodimans Kodi Tool“; einmalige Übernahme des Altverzeichnisses, Fehler brechen den Start nicht ab | `Kodimans.AppPaths.Tests` (Verschieben, Kopieren bei gesperrter Datei, Weiterstart) | ja | ☑ |
| **M1-5 Keine Telemetrie/Netzwerk ohne Aktion; DI/MVVM-Entscheidung dokumentiert** – manueller Kompositionspunkt, eigenes MVVM-Gerüst, kein DI-Container | `ARCHITECTURE.md` (Entscheidung zu M1, DI/MVVM); kein ausgehender Verkehr ohne ausdrücklichen Aufruf (siehe `NoOutgoingConnectionTests`, M8-5) | ja | ☑ |

## Ausdrücklich offene Punkte (keine Meilensteinblocker, ehrlich benannt)

- **DI-Container und CommunityToolkit**: bewusst nicht eingeführt; die Entscheidung ist in `ARCHITECTURE.md` begründet und wird bei vernetzten Diensten mit eigener Lebenszeit neu bewertet.
- **Akustische Live-Region-Ansage**: siehe M8-6; UIA-Ereignis belegt, reale Sprachausgabe nicht automatisiert prüfbar.
- **Plattformen außerhalb Windows**: nicht unterstützt und nicht als unterstützt dargestellt (siehe `OFFENE-ENTSCHEIDUNGEN.md`, Abschnitt 1).

## Was M1 nicht umfasst

Netzwerk, Dateisystemanalyse, Diagnose, Add-ons, Backup und Steuerung (M2–M7).

## Sign-off

- [x] Nutzer `Kodiman_Himself` bestätigt M1-1 bis M1-5 anhand der obigen Nachweise (Abnahme am 07.12.2026 autorisiert).
- [x] Datum / Anmerkungen: 07.12.2026 – Abnahme mit den oben benannten Grenzen; keine vorgebliche Sprachausgabe, keine weiteren Plattformen.
