# Vor der Veröffentlichung: Geräteangaben entfernen

**Entscheidung (Kodiman_Himself, 08.12.2026):** Die echten Geräteangaben bleiben im Repository,
**solange es privat ist**. Sie belegen die Messungen in Release-Notes und Testbericht. Vor einer
Veröffentlichung (öffentliches GitHub-Repository, ZIP-Weitergabe, Vorlage bei Dritten) müssen sie
entfernt werden. Diese Datei ist die Checkliste dafür.

## Gate: ein Befehl entscheidet

```powershell
pwsh -File scripts/check-publication.ps1 -IncludeHistory
```

- **Exitcode 0** = keine Treffer im Arbeitsstand **und** in der Historie → veröffentlichungsreif.
- **Exitcode 1** = Treffer; die Ausgabe nennt Datei, Anzahl und Zeilen.
- **Exitcode 2** = kein Git-Repository gefunden.
- `-WarnOnly` liefert nur einen Bericht mit Exitcode 0 (für Zwischenstände).

## Stand 08.12.2026: 81 Vorkommen in 15 Dateien

| Datei | Vorkommen | Datei | Vorkommen |
| --- | --- | --- | --- |
| `FORTSETZUNG.md` | 19 | `docs/releases/0.3.4.md` | 1 |
| `docs/releases/0.3.3-abnahme.md` | 9 | `docs/releases/0.3.5.md` | 8 |
| `docs/releases/0.3.6.md` | 9 | `docs/reports/TEST-REPORT.md` | 8 |
| `CHANGELOG.md` | 7 | `docs/releases/0.3.2.md` | 3 |
| `docs/releases/0.3.3.md` | 1 | `docs/meilensteine/M7-ABNAHME.md` | 1 |
| `ROADMAP.md` | 2 | `tests/Kodimans.UnitTests/DeviceStoreTests.cs` | 2 |
| `tests/Kodimans.UnitTests/KodiDeviceTests.cs` | 5 | `tests/Kodimans.UnitTests/KodiMdnsDiscoveryTests.cs` | 2 |
| `tests/Kodimans.UnitTests/MdnsMessageReaderTests.cs` | 3 | | |

Betroffen sind drei Angaben: die private Geräteadresse `192.0.2.121`, die Adresse des
Testprofils `192.0.2.99` und der Rechnername des Testrechners (Kurzname `kodi-beispiel`,
Domain `invalid`). Die Unit-Tests nutzen `192.0.2.20` — fiktiv, aber aus demselben
Subnetz und damit derselben Zuordnung fähig. Adressen stehen hier in `[.]`-Notation, der Rechnername
verkürzt; den vollständigen Namen nennt die Trefferausgabe des Prüfskripts. So zählt diese Datei
nicht selbst als Treffer und bleibt als Anleitung brauchbar.

## Ersetzungsplan (reservierte Platzhalter)

| bisher | künftig | Begründung |
| --- | --- | --- |
| `192.0.2.121` | `192.0.2.10` | RFC 5737 (TEST-NET-1), für Dokumentation reserviert |
| `192.0.2.99` | `192.0.2.11` | dito |
| `192.0.2.20` (Tests) | `192.0.2.20` | dito |
| Rechnername `kodi-beispiel`, Domain `invalid` | `kodi-beispiel.invalid` | RFC 2606, garantiert nicht auflösbar |
| Benutzername `kodi` | bleibt | Kodi-Standardname, kein Personenbezug |

## Der Punkt, den man leicht übersieht: die Historie

**Dateien zu bereinigen genügt nicht.** Jeder alte Commit bleibt über seine SHA abrufbar
(`https://github.com/<owner>/<repo>/commit/<sha>`), solange er im Repository existiert. Nach dem
Bereinigen im Arbeitsstand meldet `check-publication.ps1 -IncludeHistory` deshalb weiterhin Treffer:
am 08.12.2026 mehr als ein Dutzend Commits (die Ausgabe nennt die aktuelle Zahl). Die Zahl wächst mit
jedem Commit, der die Muster selbst enthält — auch mit Änderungen am Prüfskript, das die Muster
zwangsläufig nennt. Maßgeblich ist deshalb nicht eine Zahl, sondern der Exitcode der Ausgabe.

Vorgehen, Variante A (Historie umschreiben, Historie bleibt erhalten):

1. Arbeitsstand bereinigen (Ersetzungen oben) und committen.
2. `git filter-repo --replace-text replacements.txt` mit den Paaren `alt==>neu`; Werkzeug:
   <https://github.com/newren/git-filter-repo>.
3. `git remote add origin <url>` und `git push --force --all` sowie `--force --tags`.
4. Alle Klone/Forken anderer Personen sind danach unbrauchbar und müssen neu geklont werden.

Vorgehen, Variante B (neues Repository, einfachster Weg bei Erstveröffentlichung):

1. Bereinigten Arbeitsstand als **neues** Repository initialisieren (`git init`, ein Commit).
2. Neues, leeres GitHub-Repository anlegen und pushen. Die alte Historie bleibt ausschließlich lokal.

**Wichtig, falls das Repository zu irgendeinem Zeitpunkt schon öffentlich war:** Ein Force-Push
entfernt alte Commits nicht aus den Caches von GitHub; die alten SHAs können weiter abrufbar sein.
Dann zusätzlich den GitHub-Support um Löschung bitten und den Vorfall wie einen Datenabfluss
behandeln (die Adresse ist privat, aber nicht geheim — ein Passwort war nie betroffen, siehe unten).

## Nachweis: es ist kein Passwort betroffen

Stand 08.12.2026 geprüft und belegt: kein Passwortliteral in versionierten Dateien, keine
`Basic`-Authentifizierungs-Header, keine Zugangsdaten in der Historie. Die Prüfwerkzeuge unter
`scripts/live/` enthalten weder Adressen noch Passwörter (Ziele sind Pflichtparameter, siehe
`scripts/live/README.md`). Das zu Entfernende sind **Adressen und Rechnernamen**, keine Geheimnisse —
die Rotation des Webserver-Passworts ist davon unabhängig (siehe `SECURITY.md`).

## Ablauf vor der Freigabe

- [ ] `pwsh -File scripts/check-publication.ps1 -IncludeHistory` → Trefferliste gesichtet
- [ ] Ersetzungen nach der Tabelle oben im Arbeitsstand durchgeführt
- [ ] Messprotokolle inhaltlich unverändert gültig (nur Adressen ersetzt, Ergebnisse gleich)
- [ ] Historie nach Variante A oder B bereinigt
- [ ] `pwsh -File scripts/check-publication.ps1 -IncludeHistory` → **Exitcode 0**
- [ ] `dotnet build` und `dotnet test` grün (Ersetzungen in Tests dürfen nichts brechen)
- [ ] GitHub: Secret Scanning und „Push protection" aktiviert
- [ ] Entscheidung dokumentiert (wer, wann) — diese Datei fortschreiben, nicht löschen
