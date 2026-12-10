# Mitmachen und Arbeitsweise

Verbindlich für dieses Repository ab 09.12.2026 (festgelegt mit `Kodiman_Himself`). Die Regeln
ergänzen `AGENTS.md` (Projektregeln) und `SECURITY.md`; bei Widerspruch gilt die strengere Regel.

## Branches

- **`master`** ist der **Auslieferungsstand**: genau der Stand, der als Release veröffentlicht ist
  (derzeit 0.3.8, Pre-Release `v0.3.8`). Release-Pakete und Tags hängen an diesem Stand.
- **`alpha`** ist der **Arbeitsbranch** für die nächste Version.
- **Themen-Branches** (`thema/<kurzname>`) für größere Arbeitspakete; sie gehen per Pull-Request
  nach `alpha`, nicht direkt nach `master`.
- Details und Begründung: `README.md`, Abschnitt „Branches“.

## Der Arbeitszyklus

### 1. Arbeiten auf `alpha`

```powershell
git switch alpha
git pull --ff-only
git switch -c thema/venn-diagramm     # nur bei größeren Paketen
# ... Arbeit, Tests, Doku ...
git add -A
git commit -m "Bereich: Kurzfassung der Aenderung"
git push -u origin thema/venn-diagramm
gh pr create --base alpha --title "..." --body "..."
```

Kleinere, klar abgegrenzte Änderungen dürfen direkt auf `alpha` committet werden. **Nie direkt auf
`master`** – dort kommt nur ein geprüfter Stand aus `alpha` an.

### 2. `scripts/test.ps1` grün → `alpha` nach `master` mergen

```powershell
git switch alpha
git pull --ff-only
pwsh -File scripts/test.ps1          # muss mit Exit 0 enden
git push origin alpha

git switch master
git pull --ff-only origin master
git merge --ff-only alpha            # oder --no-ff, wenn ein Sammel-Commit gewuenscht ist
git push origin master
```

**„Grün“ heißt:** `pwsh -File scripts/test.ps1` endet mit Exit 0 und meldet **0 `FAIL`** (aktueller
Stand: 341 `PASS` / 0 `FAIL` / 1 `SKIP`). Zusätzlich grün sein muss der Build-Workflow
`.github/workflows/dotnet-desktop.yml` für den Branch. Ein `SKIP` ist nur zulässig, wenn im
`FORTSETZUNG.md` steht, warum er übersprungen wurde. Der Merge nach `master` erfolgt erst, wenn die
Doku (`CHANGELOG.md`, `FORTSETZUNG.md`, betroffene Meilenstein-/Report-Dateien) den neuen Stand
wiedergibt.

### 3. Auf `master`: Version, Paket, Tag, Release

```powershell
# 3a) Version erhoehen (Directory.Build.props) und committen
git switch master
# <Version>0.3.9</Version> in Directory.Build.props aendern
git commit -am "Version 0.3.9"
git push origin master

# 3b) Pakete bauen, Pruefsummen schreiben (ein Schritt)
pwsh -File scripts/build-release.ps1
# Ergebnis: artifacts/installer/Kodimans.Kodi.Tool-0.3.9-x64.msi
#           artifacts/installer/Kodimans.Kodi.Tool-0.3.9-x64-portable.zip
#           artifacts/installer/SHA256SUMS.txt   (MSI zuerst, dann ZIP; CRLF)

# 3c) Pruefsummen gegen die vorhandenen Pakete pruefen (schreibt nichts):
pwsh -File scripts/build-release.ps1 -SkipBuild -Verify
# Exitcode 0 = alles passt, 1 = Abweichung, fehlendes Paket oder unlesbarer Eintrag

# 3d) Release-Notiz docs/releases/0.3.9.md anlegen (Aufbau wie 0.3.8.md) und committen

# 3e) Tag und Release
gh release create v0.3.9 --target master `
  --title "0.3.9 - Alpha: <Kurzfassung>" `
  --notes-file docs/releases/0.3.9.md --prerelease `
  artifacts/installer/Kodimans.Kodi.Tool-0.3.9-x64.msi `
  artifacts/installer/Kodimans.Kodi.Tool-0.3.9-x64-portable.zip `
  artifacts/installer/SHA256SUMS.txt

# 3f) Versionsstand zurueck nach alpha, damit die Branches nicht auseinanderlaufen
git switch alpha
git merge master
git push origin alpha
```

Schritt 3f ist **Pflicht**: Der Versions-Commit aus 3a liegt nur auf `master`. Ohne Rückfluss
arbeitet `alpha` mit einer alten Version weiter, und der nächste Merge kollidiert.

## Rückfluss nach Hotfixes

Ein dringender Fix darf ausnahmsweise direkt auf `master` gehen (Version erhöhen, Tag, Release).
Danach sofort **`master` nach `alpha` mergen** (`git switch alpha; git merge master`), sonst fehlt der
Fix in der nächsten Version oder wird doppelt gebaut.

## Commit-Nachrichten

- Deutsch, ein Thema pro Commit, erste Zeile als `Bereich: Kurzfassung` (z. B. `Installer:`,
  `Doku:`, `Vega:`, `Live-Pruefung:`).
- **ASCII-Umschrift in der ersten Zeile** (`ae`, `oe`, `ue`, `ss`) – so halten es die bisherigen
  Commits; Umlaute sind in `git log` sonst je nach Terminal unlesbar.
- Kein „WIP“, kein leerer Aussagetext: Was geändert wurde und warum, gehört in den Commit oder in
  `FORTSETZUNG.md`.

## Was nie behauptet wird

- Keine Funktion, keinen Test und keine Release-Reife vortäuschen.
- Live-Nachweise (Fire-TV-Hardware, Vega-Hardware, Screenreader-Hörtest) gelten nur mit tatsächlich
  erhobenem Beleg; fehlt er, bleibt der Punkt **offen** und wird so benannt.
- Produktive Kodi-Daten werden ohne ausdrückliche Bestätigung nicht verändert.

## Rechte und offene Punkte

- Branch-Schutz für `master` ist **nicht** eingerichtet; die Trennung beruht auf dieser Anleitung.
- Nur der Repository-Inhaber (`Kodiman_Himself`) veröffentlicht Releases und entscheidet über
  Versionssprünge.
