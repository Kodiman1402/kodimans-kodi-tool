#requires -version 7.0
<#
.SYNOPSIS
    Deterministisches Scaffolding fuer "Kodimans All In One Tool" (Meilenstein M0).

.DESCRIPTION
    Erzeugt Solution und alle Projektdateien selbst (keine dotnet-Templates,
    kein Netzwerkzwang), ermittelt das hoechste installierte .NET-SDK, leitet
    daraus den TargetFramework ab und loest Paketversionen ausschliesslich aus
    dem lokalen NuGet-Global-Cache (Offline-Faehigkeit).

    Ergebnis-Fakten werden nach docs\env-report.md geschrieben, damit sie
    unabhaengig von der Konsole nachvollziehbar bleiben.

.PARAMETER SkipRestore
    Ueberspringt "dotnet restore".

.PARAMETER SkipBuild
    Ueberspringt den Validierungs-Build der Bibliotheksprojekte.
#>
[CmdletBinding()]
param(
    [switch]$SkipRestore,
    [switch]$SkipBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Get-Location).Path
$log = [System.Collections.Generic.List[string]]::new()
function L([string]$message) { $log.Add([string]$message) }

Write-Host "[1/6] Umgebung erfassen ..."

# ---------------------------------------------------------------- SDK / TFM ---
$sdkVer = ((& dotnet --version 2>&1) | Out-String).Trim()
$major = 0
if ($sdkVer -match '^(\d+)\.') { $major = [int]$Matches[1] }
if ($major -lt 6) { throw "Kein unterstuetztes .NET-SDK gefunden (erkannt: '$sdkVer')." }

$tfm = "net$major.0"
$winTfm = "$tfm-windows"
L "SDK-Version: $sdkVer"
L "Erkanntes Major: $major"
L "TFM (Bibliotheken): $tfm"
L "TFM (WPF/UI): $winTfm"

$sdkDirs = @(& dotnet --list-sdks 2>&1)
L "Installierte SDKs: $($sdkDirs.Count)"
foreach ($s in $sdkDirs) { L "  - $s" }

# ----------------------------------------------------- Pakete (Offline-Cache) --
$pkgRoot = Join-Path $env:USERPROFILE '.nuget\packages'
L "NuGet-Global-Cache: $pkgRoot (vorhanden: $(Test-Path -LiteralPath $pkgRoot))"

function Get-CachedPackageVersion {
    param([Parameter(Mandatory)][string]$Id)
    $dir = Join-Path $pkgRoot $Id.ToLowerInvariant()
    if (-not (Test-Path -LiteralPath $dir)) { return $null }
    $names = @(Get-ChildItem -LiteralPath $dir -Directory -ErrorAction SilentlyContinue |
               Select-Object -ExpandProperty Name)
    if ($names.Count -eq 0) { return $null }
    $stable = @($names | Where-Object { $_ -match '^\d+(\.\d+){1,3}$' })
    if ($stable.Count -eq 0) { $stable = $names }
    $best = $stable | Sort-Object -Property @{ Expression = {
                 try { [version]$_ } catch { [version]'0.0.0' }
             } } -Descending | Select-Object -First 1
    return $best
}

$packageIds = @(
    'CommunityToolkit.Mvvm'
    'Microsoft.Extensions.DependencyInjection'
    'Microsoft.Extensions.DependencyInjection.Abstractions'
    'Microsoft.Extensions.Hosting'
    'Microsoft.Extensions.Logging'
    'Microsoft.Extensions.Logging.Abstractions'
    'Microsoft.Extensions.Logging.Console'
    'Microsoft.Extensions.Logging.Debug'
    'Microsoft.Data.Sqlite'
    'System.Security.Cryptography.ProtectedData'
    'xunit'
    'xunit.runner.visualstudio'
    'Microsoft.NET.Test.Sdk'
)

$resolved = @{}
foreach ($id in $packageIds) {
    $v = Get-CachedPackageVersion -Id $id
    $resolved[$id] = $v
    if ($null -eq $v) { L "PAKET-FEHLT: $id" } else { L "Paket ok: $id $v" }
}

function Get-PackageBlock {
    param([string[]]$Ids, [string]$Indent = '    ')
    $lines = @()
    foreach ($id in $Ids) {
        $v = $resolved[$id]
        if ($null -eq $v) { continue }
        $lines += "$Indent<PackageReference Include=`"$id`" Version=`"$v`" />"
    }
    return $lines
}
