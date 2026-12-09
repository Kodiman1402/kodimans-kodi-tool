#requires -Version 7.0
<#
.SYNOPSIS
    Erzeugt die Release-Pruefsummendatei fuer MSI und portables ZIP.

.DESCRIPTION
    Kette fuer ein Release (Schritt 3 in CONTRIBUTING.md):
      1. Pakete bauen ueber scripts/build-installer.ps1 (MSI + portables ZIP).
      2. SHA256 beider Dateien berechnen und nach artifacts/installer/SHA256SUMS.txt schreiben.
      3. Auf fehlende Release-Notiz docs/releases/<Version>.md hinweisen.

    Das Pruefsummenformat ist fest und maschinenlesbar:
        <64 Hexziffern gross>  <Dateiname>   (zwei Leerzeichen, CRLF, kein Kopf, keine Leerzeile)
    Reihenfolge: MSI, dann portables ZIP (fest, nicht sortiert). Damit ist die Datei bei jedem
    Lauf bytegleich und mit "sha256sum -c" (Linux) wie mit Get-FileHash pruefbar.

    Nichts anderes wird angefasst: keine Tags, keine Releases, kein Push.

.PARAMETER Configuration
    Build-Konfiguration fuer den Paketbau (Standard: Release).

.PARAMETER AdbDirectory
    Wird unveraendert an scripts/build-installer.ps1 durchgereicht (Platform-Tools einbetten).

.PARAMETER SkipBuild
    Baut nichts, sondern berechnet die Pruefsummen aus den vorhandenen Paketen. Gedacht fuer
    Kontrollen und fuer Umgebungen ohne WiX Toolset.

.PARAMETER Verify
    Schreibt nichts, sondern vergleicht die vorhandenen Pakete mit der vorhandenen
    Pruefsummendatei. Exitcode 1 bei Abweichung, fehlender Datei oder unlesbarem Eintrag.

.EXAMPLE
    pwsh -File scripts/build-release.ps1

.EXAMPLE
    pwsh -File scripts/build-release.ps1 -SkipBuild -Verify
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$AdbDirectory,
    [switch]$SkipBuild,
    [switch]$Verify
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'artifacts\installer'
$sumsPath = Join-Path $outDir 'SHA256SUMS.txt'

# Version wie in build-installer.ps1 aus Directory.Build.props, damit Paketnamen und Pruefsummen
# denselben Stand nennen.
$version = '0.1.0'
$propsPath = Join-Path $root 'Directory.Build.props'
if (Test-Path -LiteralPath $propsPath) {
    $match = Select-String -LiteralPath $propsPath -Pattern '<Version>([^<]+)</Version>'
    if ($match) { $version = $match.Matches[0].Groups[1].Value }
}

# Feste Reihenfolge: MSI, dann portables ZIP. Bewusst keine Sortierung - ein Ordinalvergleich
# stellt "x64-portable" vor "x64.msi" (Bindestrich vor Punkt), ein kulturabhaengiger Vergleich
# haengt an der Systemsprache. Die Reihenfolge ist Teil des Formats, damit dieselbe Datei bei
# jedem Lauf bytegleich entsteht.
$packages = [System.Collections.Generic.List[string]]::new()
$packages.Add((Join-Path $outDir ('Kodimans.Kodi.Tool-{0}-x64.msi' -f $version)))
$packages.Add((Join-Path $outDir ('Kodimans.Kodi.Tool-{0}-x64-portable.zip' -f $version)))

if (-not $SkipBuild -and -not $Verify) {
    $buildScript = Join-Path $PSScriptRoot 'build-installer.ps1'
    $buildArgs = @{ Configuration = $Configuration }
    if ($AdbDirectory) { $buildArgs.AdbDirectory = $AdbDirectory }
    Write-Output 'Pakete bauen (scripts/build-installer.ps1) ...'
    try {
        & $buildScript @buildArgs | ForEach-Object { Write-Output "  $_" }
    }
    catch {
        Write-Output "FEHLER im Paketbau: $($_.Exception.Message)"
        exit 1
    }
}

$missing = @($packages | Where-Object { -not (Test-Path -LiteralPath $_) })
if ($missing.Count -gt 0) {
    foreach ($path in $missing) { Write-Output "FEHLER: Paket fehlt: $path" }
    Write-Output 'Ohne Pakete keine Pruefsummen. Ohne -SkipBuild bauen lassen (braucht WiX Toolset).'
    exit 1
}

# Ergebnis getrennt von der Konsolenausgabe aufbauen: Write-Output in einer Zuweisung wuerde die
# Pipeline verunreinigen (ein Textobjekt hat kein .Name/.Hash).
$ergebnis = [System.Collections.Generic.List[object]]::new()
foreach ($package in $packages) {
    $hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
    $item = Get-Item -LiteralPath $package
    Write-Output ('  {0}  {1:N2} MB' -f $item.Name, ($item.Length / 1MB))
    $ergebnis.Add([pscustomobject]@{ Name = $item.Name; Hash = $hash })
}

$zeilen = @($ergebnis | ForEach-Object { '{0}  {1}' -f $_.Hash, $_.Name })
$inhalt = ($zeilen -join "`r`n") + "`r`n"

$notiz = Join-Path $root ('docs\releases\{0}.md' -f $version)
if (-not (Test-Path -LiteralPath $notiz)) {
    Write-Warning "Release-Notiz fehlt: docs/releases/$version.md - vor dem Release anlegen (Aufbau wie 0.3.8.md)."
}

if ($Verify) {
    if (-not (Test-Path -LiteralPath $sumsPath)) {
        Write-Output "FEHLER: Pruefsummendatei fehlt: $sumsPath"
        exit 1
    }
    $gespeichert = @{}
    foreach ($line in Get-Content -LiteralPath $sumsPath) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        if ($line -notmatch '^([0-9A-Fa-f]{64})  (.+)$') {
            Write-Output "FEHLER: Eintrag nicht lesbar: '$line'"
            exit 1
        }
        $gespeichert[$Matches[2]] = $Matches[1].ToUpperInvariant()
    }

    $fehler = 0
    foreach ($eintrag in $ergebnis) {
        if (-not $gespeichert.ContainsKey($eintrag.Name)) {
            Write-Output "FEHLER: kein Eintrag fuer $($eintrag.Name)"
            $fehler++
        }
        elseif ($gespeichert[$eintrag.Name] -ne $eintrag.Hash) {
            Write-Output "FEHLER: Pruefsumme weicht ab fuer $($eintrag.Name)"
            Write-Output "        Datei:     $($eintrag.Hash)"
            Write-Output "        Protokoll: $($gespeichert[$eintrag.Name])"
            $fehler++
        }
        else {
            Write-Output "  OK  $($eintrag.Name)"
        }
    }
    foreach ($name in $gespeichert.Keys) {
        if (-not (@($ergebnis.Name) -contains $name)) {
            Write-Output "FEHLER: Eintrag ohne zugehoeriges Paket: $name"
            $fehler++
        }
    }

    if ($fehler -gt 0) {
        Write-Output "Pruefung fehlgeschlagen: $fehler Abweichung(en)."
        exit 1
    }
    Write-Output "Pruefung bestanden: $sumsPath passt zu den vorhandenen Paketen."
    exit 0
}

$utf8OhneBom = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllText($sumsPath, $inhalt, $utf8OhneBom)
Write-Output "Pruefsummen geschrieben: $sumsPath"
$zeilen | ForEach-Object { Write-Output "  $_" }

Write-Output ''
Write-Output 'Naechste Schritte (nichts davon macht dieses Skript):'
Write-Output ('  gh release create v{0} --target master --title "..." --notes-file docs/releases/{0}.md --prerelease `' -f $version)
foreach ($package in $packages) { Write-Output ('    ' + (Split-Path -Leaf $package)) }
Write-Output ('    ' + $sumsPath)
Write-Output 'Danach master zurueck nach alpha mergen (Schritt 3f in CONTRIBUTING.md).'
exit 0


Write-Output "Version: $version"
