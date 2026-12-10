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
    [string]$Configuration = 'Release',

    # Optional: Ordner mit den Android SDK Platform-Tools (adb.exe, AdbWinApi.dll,
    # AdbWinUsbApi.dll). Wird er angegeben, wandern die Dateien als "platform-tools" in das
    # Publish-Verzeichnis und damit in die MSI; die Anwendung findet sie dann ohne PATH-Eintrag.
    # Ohne Angabe bleibt die MSI frei von Fremddateien (adb.exe wird dann wie bisher gesucht).
    [string]$AdbDirectory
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
$zipPath = Join-Path $outDir ('Kodimans.Kodi.Tool-{0}-x64-portable.zip' -f $version)
$wxsPath = Join-Path $root 'installer\Kodimans.Kodi.Tool.wxs'
$iconPath = Join-Path $root 'assets\Icons\Kodimans.Kodi.Tool.ico'

if (-not (Test-Path -LiteralPath $iconPath)) {
    throw "Anwendungssymbol fehlt: '$iconPath'. Neu erzeugen mit: pwsh -File scripts/make-icon.ps1"
}

if (-not (Get-Command wix -ErrorAction SilentlyContinue)) {
    throw 'WiX Toolset nicht gefunden. Installation: dotnet tool install --global wix'
}

if ($AdbDirectory) {
    $AdbDirectory = (Resolve-Path -LiteralPath $AdbDirectory).Path
    foreach ($required in @('adb.exe', 'AdbWinApi.dll', 'AdbWinUsbApi.dll')) {
        if (-not (Test-Path -LiteralPath (Join-Path $AdbDirectory $required))) {
            throw "Im Ordner '$AdbDirectory' fehlt '$required'. Erwartet wird ein vollstaendiger Platform-Tools-Ordner."
        }
    }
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

# Selbsttest: Die MSI muss die .NET-Laufzeit enthalten, sonst waere eine separate Installation
# noetig. Geprueft wird die Laufzeitbeschreibung des Publish plus Host-Dateien.
$runtimeConfigPath = Join-Path $publishDir 'Kodimans.App.runtimeconfig.json'
if (-not (Test-Path -LiteralPath $runtimeConfigPath)) {
    throw "Publish unvollstaendig: '$runtimeConfigPath' fehlt."
}
$runtimeConfig = Get-Content -LiteralPath $runtimeConfigPath -Raw | ConvertFrom-Json
if (-not $runtimeConfig.runtimeOptions.includedFrameworks) {
    throw 'Publish ist NICHT self-contained (includedFrameworks fehlt). Die MSI wuerde eine separate .NET-Installation verlangen.'
}
foreach ($file in @('Kodimans.App.exe', 'hostfxr.dll', 'coreclr.dll', 'PresentationFramework.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $publishDir $file))) {
        throw "Publish unvollstaendig: '$file' fehlt im Publish-Ordner."
    }
}
$frameworkVersions = ($runtimeConfig.runtimeOptions.includedFrameworks |
    ForEach-Object { '{0} {1}' -f $_.name, $_.version }) -join ', '
Write-Output "Self-contained bestaetigt: $frameworkVersions"

if ($AdbDirectory) {
    $target = Join-Path $publishDir 'platform-tools'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    foreach ($file in @('adb.exe', 'AdbWinApi.dll', 'AdbWinUsbApi.dll', 'NOTICE.txt', 'source.properties')) {
        $source = Join-Path $AdbDirectory $file
        if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $target -Force }
    }
    Write-Output "Platform-Tools gebuendelt (adb.exe + WinUSB-DLLs) aus '$AdbDirectory'."
}

Write-Output "MSI bauen nach $msiPath ..."
wix build $wxsPath -arch x64 -d "PublishDir=$publishDir" -d "ProductVersion=$version" -d "IconPath=$iconPath" -o $msiPath --acceptEula wix7
if ($LASTEXITCODE -ne 0) { throw "wix build fehlgeschlagen (Exitcode $LASTEXITCODE)." }

Write-Output "MSI erstellt: $msiPath"

# ICE-Pruefung. ICE43/ICE57 sind hier bewusst unterdrueckt: Die Start-Menue-Verknuepfung liegt
# in ProgramMenuFolder und haengt an der Datei-Komponente (KeyPath = Kodimans.App.exe). Bei
# ALLUSERS=1 zeigt ProgramMenuFolder auf das gemeinsame Startmenue, der Shortcut ist damit
# per-machine - so wird er auch installiert und wieder entfernt (live geprueft am 08.12.2026).
# ICE bewertet ProgramMenuFolder statisch als Benutzerprofilordner und meldet deshalb ICE43/ICE57,
# obwohl das Paket ausschliesslich per-machine installiert.
Write-Output "MSI pruefen (wix msi validate) ..."
wix msi validate $msiPath -sice ICE43 -sice ICE57 --acceptEula wix7
if ($LASTEXITCODE -ne 0) { throw "wix msi validate fehlgeschlagen (Exitcode $LASTEXITCODE)." }

# Portables ZIP aus demselben Publish: gleiche Dateien wie die MSI, ohne Installation nutzbar.
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath $zipPath -CompressionLevel Optimal
Write-Output "Portables ZIP erstellt: $zipPath"

$msi = Get-Item -LiteralPath $msiPath
$zip = Get-Item -LiteralPath $zipPath
Write-Output ('Fertig: MSI {0:N2} MB, ZIP {1:N2} MB' -f ($msi.Length / 1MB), ($zip.Length / 1MB))

Write-Output "MSI erstellt: $msiPath"
