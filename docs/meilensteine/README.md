# Abnahmekriterien M4–M8

Diese Dateien legen fest, wann ein Meilenstein als abgenommen gilt. Sie schließen die Lücke, die `ROADMAP.md` benennt: Die vollständigen Kriterien standen nur im ursprünglichen Master-Prompt und lagen im Repository nicht vor.

**Herkunft und Vorbehalt:** Die Kriterien sind aus den vorhandenen verbindlichen Dokumenten abgeleitet (Meilensteinbenennung in `ROADMAP.md`, getroffene Entscheidungen und Grenzen in `ARCHITECTURE.md`, Sicherheitsregeln in `SECURITY.md`, Richtlinien in `.clinerules` und `AGENTS.md`) sowie aus dem tatsächlich vorhandenen Code. Sie sind **nicht** wörtlich der Master-Prompt. Weicht der Master-Prompt ab, gilt der Master-Prompt; die Abweichung ist dann hier zu korrigieren, bevor ein Meilenstein abgenommen wird.

## Regeln für jede Abnahme

1. Ein Meilenstein gilt nur als abgenommen, wenn **jedes** Kriterium mit einem Nachweis belegt ist: Testname oder Live-Lauf plus Datum in `docs/reports/TEST-REPORT.md`.
2. Ein Gerüst, ein Platzhalter, ein `// TODO` oder eine nicht ausgeführte Prüfung ist kein Nachweis. Nicht durchgeführte Prüfungen werden ausdrücklich als „nicht geprüft“ benannt.
3. Synthetische Tests (Testdoubles) belegen Verhalten, nicht die Wirkung an einem echten Kodi. Wo ein Live-Nachweis gefordert ist, muss er gegen eine portable Testinstallation laufen; produktive Kodi-Daten dürfen nur mit ausdrücklicher Autorisierung berührt werden.
4. Sicherheitsrelevante Kriterien (Pfadgrenzen, Geheimnisse, nicht vertrauenswürdige Eingaben) brauchen Fehlfall-Tests, nicht nur den Erfolgsfall.
5. Nach jedem Arbeitspaket: Build ohne Warnungen, `dotnet test`, `scripts/test.ps1`, `dotnet format --verify-no-changes`, `FORTSETZUNG.md` und `TEST-REPORT.md` aktualisiert, Commit.
6. Was ein Meilenstein ausdrücklich **nicht** umfasst, steht in der jeweiligen Datei unter „Nicht Teil dieses Meilensteins“. Diese Grenzen dürfen nicht stillschweigend überschritten werden.

## Stand der Kriterien

| Meilenstein | Kriterien | Status |
| --- | --- | --- |
| M4 Diagnose | `M4-Diagnose.md` | nachgewiesen (M4-1 … M4-8): Tests in `Kodimans.Health.Tests`/`Kodimans.App.Tests`, Live-Lauf 07.12.2026 in `docs/reports/TEST-REPORT.md`; Rotation/Dauerlast nachgetestet; förmliche Nutzerabnahme über `M4-ABNAHME.md` offen |
| M5 Add-ons | `M5-Addons.md` | **abgenommen 07.12.2026** (M5-1 … M5-8); frühere Abweichungen angeglichen (Anzeigename, Kodi-Versions-Suffixe, Grenzwerte Manifest 256 KiB / Graph 2 000/10 000); Live-Nachweis 07.12.2026; Checkliste `M5-ABNAHME.md` |
| M6 Backup & Recovery | `M6-Backup-Recovery.md` | **Nachweise vollständig** (M6-1 … M6-8): `UserDataBackupWriter`/`UserDataBackupVerifier`/`UserDataRestoreService`/`KodiBackupPreflight` und Oberfläche „Sicherung & Wiederherstellung“; Grenzen 50 000/2 GiB/20 GiB, ZIP64-Lesepfad; 27 Backup-Tests; Live-Lauf `--live-backup` 07.12.2026. Checkliste `M6-ABNAHME.md` liegt vor, **förmliche Nutzerabnahme offen**. Grenzen: kein reales >4 GiB-Archiv, kein Speicherplatz-Fehlerfall, Reparse best effort |
| M7 Live Control | `M7-Live-Control.md` | **abgenommen 07.12.2026 (M7-1 … M7-8)**: Kern `KodiLiveControl` (13 Kommandos, 7 Tests) + `KodiLiveControlHttpTransport`/`KodiVolumeControlClient` + Bindung in `NetworkViewModel` + Steuerblock in `MainWindow.xaml`; 6 weitere Tests; Live-Nachweis `--live-control` 07.12.2026 (16 Kommandos, `guisettings.xml` bytegenau); interaktive Abnahme `--live-ui` 07.12.2026 in der laufenden Anwendung (13 Knöpfe, alle Rückmeldungen über `LiveRegionChanged` belegt, Wiederaufbau mit identischer Instanzantwort, `EXIT=0`). Checkliste `M7-ABNAHME.md` liegt vor, **Sign-off 07.12.2026 durch `Kodiman_Himself`**; Identität nach Wiederaufbau nur als Instanzantwort. Grenze: Kodi 21.3 kennt `Application.GetVolume` nicht |
| M8 Release | `M8-Release.md` | in Bearbeitung seit 07.12.2026: Checkliste `M8-ABNAHME.md` und Platzhalter-Prüfskript `scripts/checks/check-placeholders.ps1` liegen vor; **blockiert durch M8-1** (M1–M4 und M6 noch nicht förmlich abgenommen) |

M1–M3 haben ihre Kriterien nicht in diesem Ordner; sie gelten weiterhin nach Master-Prompt und den dokumentierten Einschränkungen in `ARCHITECTURE.md`. Für sie ist vor einer Abnahme derselbe Nachweisstandard anzuwenden.
