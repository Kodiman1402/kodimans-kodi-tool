# Prüft, ob das Repository Angaben enthält, die vor einer Veröffentlichung entfernt werden müssen.
#
# Hintergrund: Messprotokolle, Release-Notes und Tests dürfen in einem öffentlichen Repository keine
# echten Geräteangaben enthalten — weder private IPv4-Adressen noch Rechnernamen oder Benutzerpfade.
# Geprüft wird der Arbeitsstand UND die Historie: Dateien zu bereinigen genügt nicht, alte Commits
# bleiben über ihre SHA abrufbar (siehe docs/VOR-VEROEFFENTLICHUNG.md).
#
# Aufruf: check-publication.ps1 [-Muster <regex>,...] [-IncludeHistory] [-WarnOnly]
#   -IncludeHistory  durchsucht zusätzlich alle Commits (git log --all -G)
#   -WarnOnly        meldet Treffer, gibt aber Exitcode 0 zurück (für Zwischenstände)
#
# Die Vorgabemuster erkennen die reservierten privaten Adressbereiche (RFC 1918), typische
# Router-Namen und Benutzerpfade. Sie nennen bewusst keine Werte dieses Projekts und sind damit
# selbst veröffentlichbar; eigene Angaben (etwa der eigene Rechnername) übergibt man lokal per
# -Muster und schreibt sie nicht in dieses Skript.
#
# Adressmuster mit [0-9] statt \d: git versteht in seinen Suchmustern kein \d (am 08.12.2026 belegt:
# \d fand 0 Commits, [0-9] fand 14) — das Muster muss in .NET und in git dasselbe finden.
#
# Rückgabe: 0 = keine Treffer (veröffentlichungsreif), 1 = Treffer, 2 = kein Git-Repository.
param(
    [string[]]$Muster = @(
        '192\.168\.[0-9]{1,3}\.[0-9]{1,3}',
        '10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}',
        '172\.(1[6-9]|2[0-9]|3[01])\.[0-9]{1,3}\.[0-9]{1,3}',
        'fritz\.box',
        'Users[\\/][A-Za-z0-9._-]+'
    ),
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
    $dateiTreffer = 0
    $commitTreffer = 0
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
        $dateiTreffer += $anzahl
        "TREFFER  $f  ($anzahl, Zeile $nummern)"
    }

    if ($IncludeHistory) {
        # Geprüft werden nur die veröffentlichten Referenzen (Zweige, Tags, Remote-Zweige). Lokale
        # Werkzeug-Refs (etwa Editor-Checkpoints unter refs/cline/…) werden nicht gepusht und sind
        # deshalb kein Bestandteil der Veröffentlichung; sie würden das Gate sonst dauerhaft füllen.
        # Kein --perl-regexp: die Muster sind engine-neutral ([0-9] statt \d). Ein Fehler des
        # git-Aufrufs darf nicht als "0 Commits" durchgehen, deshalb die Rückgabe prüfen.
        $regex = $Muster -join '|'
        $commits = @(git log --branches --tags --remotes --pretty=format:'%h %s' -G $regex 2>$null)
        if ($LASTEXITCODE -ne 0) {
            "WARNUNG: git log ist fehlgeschlagen (Exitcode $LASTEXITCODE) — die Historie wurde NICHT geprüft."
            $commitTreffer = -1
        }
        else {
            $commitTreffer = $commits.Count
            "Historie: $commitTreffer Commit(s) mit einem der Muster"
            foreach ($c in $commits) { "  $c" }
            if ($commitTreffer -gt 0) {
                'Hinweis: Ein Bereinigen der Dateien beseitigt diese Treffer NICHT — die Commits bleiben abrufbar.'
            }
        }
    }

    if ($dateiTreffer -eq 0 -and $commitTreffer -eq 0) {
        'Ergebnis: keine Treffer — veröffentlichungsreif.'
        exit 0
    }

    $historie = if ($commitTreffer -lt 0) { 'Historie NICHT geprüft' } else { "$commitTreffer betroffene Commit(s)" }
    "Ergebnis: $dateiTreffer Vorkommen in $dateien Datei(en), $historie — NICHT veröffentlichungsreif."
    'Vorgehen: docs/VOR-VEROEFFENTLICHUNG.md'
    if ($WarnOnly) { '(-WarnOnly gesetzt: Exitcode 0)' ; exit 0 }
    exit 1
}
finally {
    Pop-Location
}
