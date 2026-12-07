#requires -Version 7.0
<#
.SYNOPSIS
    Prüft den Produktcode unter src/ auf Platzhalterstellen (Release-Kriterium M8-2).

.DESCRIPTION
    M8-2 (docs/meilensteine/M8-Release.md) verlangt, dass keine TODO-,
    NotImplementedException- oder sonstigen Platzhalterstellen im ausgelieferten
    Code stehen. Dieses Skript durchsucht alle *.cs- und *.xaml-Dateien unter src/
    (ohne generierte obj/- und bin/-Ordner) nach entsprechenden Markern und endet
    mit Exit 1, sobald ein Treffer vorliegt; sonst mit Exit 0.

    Bewusst NICHT gesucht werden NotSupportedException/PlatformNotSupportedException:
    Sie treten im Code legitim in Ausnahmefiltern auf und sind keine Platzhalter.

.PARAMETER Root
    Optionaler Repository-Wurzelpfad. Ohne Angabe wird der Ordner zwei Ebenen über
    diesem Skript verwendet.

.NOTES
    Teil der Release-Kriterien M8. Der Skriptpfad wird in M8-ABNAHME.md und
    M8-Release.md (M8-2) genannt.
#>
[CmdletBinding()]
param(
    [string]$Root
)

$ErrorActionPreference = 'Stop'

if (-not $Root) {
    $Root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

$sourceDir = Join-Path $Root 'src'
if (-not (Test-Path -LiteralPath $sourceDir -PathType Container)) {
    Write-Error "Quellverzeichnis nicht gefunden: $sourceDir"
    exit 2
}

# Platzhalter-Marker. NotImplementedException ja, NotSupportedException nein
# (letzteres ist ein legitimer Ausnahmetyp in Filtern und kein Platzhalter).
$pattern = 'TODO|FIXME|HACK|NotImplementedException|Platzhalter|\bstub\b'

$files = @(
    Get-ChildItem -LiteralPath $sourceDir -Recurse -File -Include *.cs, *.xaml |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
)

$hits = @(
    $files | Select-String -Pattern $pattern -ErrorAction SilentlyContinue
)

if ($hits.Count -gt 0) {
    Write-Host ("Platzhalter-Check: {0} Treffer in {1} Dateien unter src/ (M8-2 NICHT erfuellt)." -f $hits.Count, $files.Count) -ForegroundColor Red
    foreach ($hit in $hits) {
        $relative = [System.IO.Path]::GetRelativePath($Root, $hit.Path)
        Write-Host ("  {0}:{1}: {2}" -f $relative, $hit.LineNumber, $hit.Line.Trim())
    }
    exit 1
}

Write-Host ("Platzhalter-Check: OK - keine TODO-/NotImplementedException-/Platzhalterstellen in {0} Dateien unter src/ (M8-2 erfuellt)." -f $files.Count) -ForegroundColor Green
exit 0
