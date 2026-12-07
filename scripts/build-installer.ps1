#requires -Version 7.0
<#
.SYNOPSIS
    Baut einen Windows-Installer (MSI) fuer Kodimans Kodi Tool.

.DESCRIPTION
    1. Erzeugt einen self-contained Publish (win-x64) der WPF-Anwendung.
    2. Baut daraus mit WiX Toolset v4+ eine per-machine-MSI.
    Ergebnis: artifacts/installer/Kodimans.Kodi.Tool-<Version>-x64.msi

    Voraussetzung: WiX Toolset als dotnet-Tool, z. B.
        dotnet tool install --global wix

.PARAMETER Configuration
    Build-Konfiguration (Standard: Release).
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

# Version aus Directory.Build.props lesen, damit MSI und Anwendung gleich versioniert sind.
$version = '0.1.0'
$propsPath = Join-Path $root 'Directory.Build.props'
if (Test-Path -LiteralPath $propsPath) {
    $match = Select-String -LiteralPath $propsPath -Pattern '<Version>([^<]+)</Version>'
    if ($match) { $version = $match.Matches[0].Groups[1].Value }
}

$publishDir = Join-Path $root 'artifacts\installer\publish'
$outDir = Join-Path $root 'artifacts\installer'
$msiPath = Join-Path $outDir ('Kodimans.Kodi.Tool-{0}-x64.msi' -f $version)
$wxsPath = Join-Path $root 'installer\Kodimans.Kodi.Tool.wxs'

if (-not (Get-Command wix -ErrorAction SilentlyContinue)) {
    throw 'WiX Toolset nicht gefunden. Installation: dotnet tool install --global wix'
}

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}
New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

Write-Output "Publish nach $publishDir ..."
dotnet publish (Join-Path $root 'src\Kodimans.App\Kodimans.App.csproj') `
    -c $Configuration -r win-x64 --self-contained true `
    -p:PublishSingleFile=false -p:DebugType=none -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish fehlgeschlagen (Exitcode $LASTEXITCODE)." }

Write-Output "MSI bauen nach $msiPath ..."
wix build $wxsPath -arch x64 -d "PublishDir=$publishDir" -d "ProductVersion=$version" -o $msiPath --acceptEula wix7
if ($LASTEXITCODE -ne 0) { throw "wix build fehlgeschlagen (Exitcode $LASTEXITCODE)." }

Write-Output "MSI erstellt: $msiPath"
