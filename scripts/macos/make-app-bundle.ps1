#requires -Version 7.0
<#
.SYNOPSIS
    Packt die plattformübergreifende Fassung (Avalonia) in ein startbares .app-Bündel für macOS.

.DESCRIPTION
    Das Skript publiziert Kodimans.App.Cross und legt daraus ein Bündel mit dieser Struktur an:

        Kodimans Kodi Tool.app/
          Contents/
            Info.plist          Name, Kennung, Version, Mindestsystem
            MacOS/launcher      Startskript (CFBundleExecutable)
            MacOS/app/          der veröffentlichte Programmordner
            Resources/          frei für Symbole

    Der Launcher berechnet seinen Ort selbst: Ein Start aus dem Finder hat nicht das Bündel als
    Arbeitsverzeichnis. Er bevorzugt ein eigenständiges Programm (apphost oder self-contained) und
    startet sonst die verwaltete Programmdatei über die installierte .NET-Laufzeit.

    Es wird nichts installiert, nichts signiert (außer mit -AdHocSign) und nichts heruntergeladen,
    was nicht zum Publish gehört.

.PARAMETER Configuration
    Buildkonfiguration des Publish; Vorgabe Release.

.PARAMETER OutputDirectory
    Zielordner; Vorgabe artifacts/macos unter dem Projektordner.

.PARAMETER BundleName
    Name des Bündels ohne .app; Vorgabe "Kodimans Kodi Tool".

.PARAMETER BundleIdentifier
    CFBundleIdentifier; Vorgabe de.kodiman.kodimans-kodi-tool.

.PARAMETER MinimumSystemVersion
    LSMinimumSystemVersion; Vorgabe 12.0.

.PARAMETER Runtime
    Optionale Laufzeitkennung (z. B. osx-arm64). Ohne Angabe wird framework-dependent publiziert;
    auf dem Zielrechner muss dann die .NET-Laufzeit installiert sein.

.PARAMETER SkipPublish
    Verwendet den vorhandenen Publish-Ordner, statt neu zu publizieren.

.PARAMETER AdHocSign
    Signiert das Bündel auf macOS ad hoc (codesign --sign -), damit der Gatekeeper es startet.

.EXAMPLE
    pwsh -File scripts/macos/make-app-bundle.ps1

.EXAMPLE
    pwsh -File scripts/macos/make-app-bundle.ps1 -Runtime osx-arm64 -AdHocSign
#>
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$OutputDirectory = '',
    [string]$BundleName = 'Kodimans Kodi Tool',
    [string]$BundleIdentifier = 'de.kodiman.kodimans-kodi-tool',
    [string]$MinimumSystemVersion = '12.0',
    [string]$Runtime = '',
    [switch]$SkipPublish,
    [switch]$AdHocSign
)

$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $root 'src/Kodimans.App.Cross/Kodimans.App.Cross.csproj'
if (-not (Test-Path -LiteralPath $project)) {
    throw "Das Projekt fehlt: $project"
}

$output = if ($OutputDirectory) { $OutputDirectory } else { Join-Path $root 'artifacts/macos' }
# Absolute Pfade: Copy-Item legt bei relativen Zielen sonst einen gleichnamigen Unterordner an.
$output = [System.IO.Path]::GetFullPath($output)
$publish = Join-Path $output 'publish'
$app = Join-Path $output "$BundleName.app"

$properties = Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw
$version = [regex]::Match($properties, '<Version>([^<]+)</Version>').Groups[1].Value
if (-not $version) { $version = '0.0.0' }

if (-not $SkipPublish) {
    if (Test-Path -LiteralPath $publish) {
        Remove-Item -LiteralPath $publish -Recurse -Force
    }

    $arguments = @('publish', $project, '--configuration', $Configuration, '--output', $publish, '--nologo')
    if ($Runtime) {
        $arguments += @('--runtime', $Runtime, '--self-contained', 'true')
    }

    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish endete mit $LASTEXITCODE."
    }
}

if (-not (Test-Path -LiteralPath $publish)) {
    throw "Der Publish-Ordner fehlt: $publish"
}

if (Test-Path -LiteralPath $app) {
    Remove-Item -LiteralPath $app -Recurse -Force
}

$contents = Join-Path $app 'Contents'
$macOsDirectory = Join-Path $contents 'MacOS'
$resources = Join-Path $contents 'Resources'
$program = Join-Path $macOsDirectory 'app'
New-Item -ItemType Directory -Path $macOsDirectory, $resources, $program -Force | Out-Null
Get-ChildItem -LiteralPath $publish -Force | Copy-Item -Destination $program -Recurse -Force
if ((Get-ChildItem -LiteralPath $program -Force | Measure-Object).Count -eq 0) {
    throw "Der Programmordner blieb leer: $program"
}

$plistPath = Join-Path $contents 'Info.plist'
$plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key><string>de</string>
    <key>CFBundleDisplayName</key><string>$BundleName</string>
    <key>CFBundleExecutable</key><string>launcher</string>
    <key>CFBundleIdentifier</key><string>$BundleIdentifier</string>
    <key>CFBundleInfoDictionaryVersion</key><string>6.0</string>
    <key>CFBundleName</key><string>$BundleName</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>CFBundleShortVersionString</key><string>$version</string>
    <key>CFBundleVersion</key><string>$version</string>
    <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
    <key>LSMinimumSystemVersion</key><string>$MinimumSystemVersion</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
"@
Set-Content -LiteralPath $plistPath -Value $plist -Encoding utf8NoBOM

$launcherPath = Join-Path $macOsDirectory 'launcher'
$launcher = @'
#!/bin/sh
# Startet die plattformübergreifende Fassung aus diesem Bündel.
# Ein Start aus dem Finder hat nicht das Bündel als Arbeitsverzeichnis; der Ort wird deshalb aus
# dem Skriptort berechnet. Bevorzugt wird ein eigenständiges Programm, sonst die verwaltete
# Programmdatei über die auf diesem Rechner installierte .NET-Laufzeit.
set -e
here=$(cd "$(dirname "$0")" && pwd)
if [ -x "$here/app/Kodimans.App.Cross" ]; then
    exec "$here/app/Kodimans.App.Cross" "$@"
fi
exec dotnet "$here/app/Kodimans.App.Cross.dll" "$@"
'@

# Zeilenenden müssen LF sein: Ein Shebang mit CR endet auf macOS als "bad interpreter".
$launcherText = ($launcher -replace "`r`n", "`n") + "`n"
$utf8 = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllText($launcherPath, $launcherText, $utf8)

if (-not $IsWindows) {
    & chmod 755 $launcherPath
    $appHost = Join-Path $program 'Kodimans.App.Cross'
    if (Test-Path -LiteralPath $appHost) { & chmod 755 $appHost }
}

$dll = Join-Path $program 'Kodimans.App.Cross.dll'
foreach ($required in @($plistPath, $launcherPath, $dll)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "Das Bündel ist unvollständig, es fehlt: $required"
    }
}

$plistCheck = Get-Content -LiteralPath $plistPath -Raw
if (-not $plistCheck.Contains('<string>launcher</string>', [StringComparison]::Ordinal)) {
    throw "Info.plist nennt den Launcher nicht als Programm."
}

if ($AdHocSign) {
    if ($IsWindows) {
        Write-Warning 'Ad-hoc-Signieren gibt es nur auf macOS; der Schalter wird hier ignoriert.'
    }
    else {
        & codesign --force --deep --sign - $app
        if ($LASTEXITCODE -ne 0) {
            throw "codesign endete mit $LASTEXITCODE."
        }
    }
}

Write-Host "Bündel:   $app"
Write-Host "Version:  $version"
Write-Host "Programm: $dll"
if ($Runtime) {
    Write-Host "Art:      eigenständig für $Runtime (keine .NET-Installation nötig)"
}
else {
    Write-Host 'Art:      framework-dependent (auf dem Zielrechner muss die .NET-10-Laufzeit installiert sein)'
}

if ($IsWindows) {
    Write-Host 'Hinweis: Gebaut wurde unter Windows; gestartet werden kann das Bündel nur auf macOS.'
    if (-not $Runtime) {
        Write-Host '         Für einen Start ohne .NET-Installation mit -Runtime osx-arm64 neu bauen.'
    }
}
else {
    Write-Host "Start:    open `"$app`""
}

exit 0
