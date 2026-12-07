#requires -Version 7.0
<#
.SYNOPSIS
    Installiert Kodimans Kodi Tool aus der zuletzt gebauten MSI.

.DESCRIPTION
    Loest den MSI-Pfad absolut auf (der relative Pfad ist die haeufigste Fehlerquelle
    bei "Dieses Installationspaket konnte nicht geoeffnet werden") und startet den
    Windows-Installer mit Admin-Abfrage (per-machine-Installation nach Program Files).

.PARAMETER MsiPath
    Optionaler Pfad zu einer bestimmten MSI. Ohne Angabe wird die neueste MSI unter
    artifacts/installer verwendet.

.EXAMPLE
    pwsh -File scripts/install.ps1 -WhatIf

.EXAMPLE
    pwsh -File scripts/install.ps1
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string]$MsiPath
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

if (-not $MsiPath) {
    $dir = Join-Path $root 'artifacts\installer'
    $candidate = Get-ChildItem -Path $dir -Filter '*.msi' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1
    if (-not $candidate) {
        throw "Keine MSI gefunden unter '$dir'. Zuerst 'pwsh -File scripts/build-installer.ps1' ausfuehren."
    }
    $MsiPath = $candidate.FullName
}

if (-not (Test-Path -LiteralPath $MsiPath)) {
    throw "MSI nicht gefunden: $MsiPath"
}

$full = (Resolve-Path -LiteralPath $MsiPath).Path
Write-Output "Installiere: $full"

if ($PSCmdlet.ShouldProcess($full, 'MSI installieren (msiexec /i)')) {
    Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', ('"{0}"' -f $full)) -Verb RunAs -Wait
    Write-Output 'msiexec beendet.'
}
