# Prüft, ob das Repository Angaben enthält, die vor einer Veröffentlichung entfernt werden müssen.
#
# Hintergrund: Solange das Projekt privat bleibt, sind die echten Geräteangaben (private IP,
# Rechnername) bewusst in Messprotokollen und Release-Notes dokumentiert — sie belegen die Läufe.
# Vor einer Veröffentlichung müssen sie verschwinden, und zwar NICHT nur im Arbeitsstand,
# sondern auch in der Historie (siehe docs/VOR-VEROEFFENTLICHUNG.md).
#
# Aufruf: check-publication.ps1 [-Muster <regex>,...] [-IncludeHistory] [-WarnOnly]
#   -IncludeHistory  durchsucht zusätzlich alle Commits (git log --all -G)
#   -WarnOnly        meldet Treffer, gibt aber Exitcode 0 zurück (für Zwischenstände)
#
# Die Dokumentation nennt die Werte absichtlich in [.]-Notation (z. B. 192.0.2.121),
# damit sie die Ersetzung anleiten kann, ohne selbst als Treffer zu gelten.
#
# Rückgabe: 0 = keine Treffer (veröffentlichungsreif), 1 = Treffer, 2 = kein Git-Repository.
param(
    [string[]]$Muster = @('192\.168\.178\.\d{1,3}', 'kodi-beispiel\.fritz\.box', 'fritz\.box'),
    [switch]$IncludeHistory,
    [switch]$WarnOnly
)

$ErrorActionPreference = 'Stop'

$root = git rev-parse --show-toplevel 2>$null
if (-not $root) { 'Kein Git-Repository gefunden.'; exit 2 }
Push-Location $root
try {
    $skipPattern = '\.(png|jpg|jpeg|gif|ico|bmp|dll|exe|msi|zip|7z|gz|pfx|snk|woff2?|ttf|eot|pdf)$'
    $files = @(git ls-files)
    $treffer = 0
    $dateien = 0

    "Öffentlichkeits-Prüfung: $($files.Count) versionierte Dateien, $($Muster.Count) Muster"
    foreach ($f in $files) {
        if ($f -match $skipPattern) { continue }
        if (-not (Test-Path -LiteralPath $f)) { continue }
        # Je Muster getrennt zählen (eindeutig und reproduzierbar), Zeilennummern deduplizieren.
        $lines = @()
        $anzahl = 0
        foreach ($m in $Muster) {
            $proMuster = @(Select-String -LiteralPath $f -Pattern $m -AllMatches -ErrorAction SilentlyContinue)
            if ($proMuster.Count -eq 0) { continue }
            $lines += $proMuster
            foreach ($t in $proMuster) { $anzahl += $t.Matches.Count }
        }
        if ($anzahl -eq 0) { continue }
        $nummern = (($lines | ForEach-Object { $_.LineNumber } | Sort-Object -Unique) -join ', ')
        $dateien++
        $treffer += $anzahl
        "TREFFER  $f  ($anzahl, Zeile $nummern)"
    }

    if ($IncludeHistory) {
        $regex = $Muster -join '|'
        $commits = @(git log --all --pretty=format:'%h %s' -G $regex 2>$null)
        "Historie: $($commits.Count) Commit(s) mit einem der Muster"
        foreach ($c in $commits) { "  $c" }
        if ($commits.Count -gt 0) {
            'Hinweis: Ein Bereinigen der Dateien beseitigt diese Treffer NICHT — die Commits bleiben abrufbar.'
        }
        $treffer += $commits.Count
    }

    if ($treffer -eq 0) {
        'Ergebnis: keine Treffer — veröffentlichungsreif.'
        exit 0
    }

    "Ergebnis: $treffer Treffer in $dateien Datei(en) — NICHT veröffentlichungsreif."
    'Vorgehen: docs/VOR-VEROEFFENTLICHUNG.md'
    if ($WarnOnly) { '(-WarnOnly gesetzt: Exitcode 0)' ; exit 0 }
    exit 1
}
finally {
    Pop-Location
}
