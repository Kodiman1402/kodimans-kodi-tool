#requires -Version 7.0
<#
.SYNOPSIS
    Erzeugt das Anwendungssymbol assets/Icons/Kodimans.Kodi.Tool.ico.

.DESCRIPTION
    Das Symbol wird gezeichnet, nicht aus einer fremden Datei uebernommen. Damit ist es
    nachvollziehbar, lizenzfrei und jederzeit reproduzierbar: dasselbe Skript erzeugt bei
    jedem Lauf bytegleiche Dateien (keine Zeitstempel, keine Zufallswerte, keine Schrift).

    Aufbau: abgerundetes Quadrat mit blauem Verlauf, darin ein weisses Abspiel-Dreieck.
    Das Dreieck ist die einzige Form, die bei 16 x 16 Pixeln noch erkennbar bleibt; alles
    Weitere (Ring, Zahnrad, Schrift) waere dort nur Rauschen.

    Groessen im ICO (Windows-Standardsatz): 16, 20, 24, 32, 40, 48, 64, 96, 128, 256.
    Kleine Groessen werden als unkomprimiertes DIB (32 Bit, Alphakanal, AND-Maske) abgelegt,
    128 und 256 als PNG - so halten es die ueblichen Symboleditoren, und beides wird von
    Windows Installer, Explorer und WPF gelesen.

.PARAMETER OutputPath
    Zielpfad der .ico. Standard: assets/Icons/Kodimans.Kodi.Tool.ico im Projektordner.

.PARAMETER PreviewPath
    Optionaler Pfad einer 256er-PNG-Vorschau (z. B. fuer die Sichtpruefung). Wird nur
    geschrieben, wenn der Schalter angegeben ist.

.EXAMPLE
    pwsh -File scripts/make-icon.ps1

.EXAMPLE
    pwsh -File scripts/make-icon.ps1 -PreviewPath artifacts/icons/preview-256.png
#>
[CmdletBinding()]
param(
    [string]$OutputPath,
    [string]$PreviewPath
)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing.Common

$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputPath) {
    $OutputPath = Join-Path $root 'assets\Icons\Kodimans.Kodi.Tool.ico'
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$pngFrom = 128   # ab dieser Groesse PNG im ICO, darunter DIB

# Farben des Symbols (ARGB). Verlauf oben links hell, unten rechts dunkel.
$colorLight = [System.Drawing.Color]::FromArgb(255, 0x2C, 0x7C, 0xE0)
$colorDark = [System.Drawing.Color]::FromArgb(255, 0x0B, 0x27, 0x45)
$colorGlyph = [System.Drawing.Color]::FromArgb(255, 0xFF, 0xFF, 0xFF)

function New-IconBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new(
        $Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.Clear([System.Drawing.Color]::Transparent)

        # Abgerundetes Quadrat ueber die volle Flaeche (kein Rand: bei 16 px zaehlt jedes Pixel).
        $rect = [System.Drawing.RectangleF]::new(0, 0, [single]$Size, [single]$Size)
        $radius = [single]($Size * 0.18)
        $corner = [single]($radius * 2)

        $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
        try {
            $path.AddArc($rect.X, $rect.Y, $corner, $corner, 180, 90)
            $path.AddArc($rect.Right - $corner, $rect.Y, $corner, $corner, 270, 90)
            $path.AddArc($rect.Right - $corner, $rect.Bottom - $corner, $corner, $corner, 0, 90)
            $path.AddArc($rect.X, $rect.Bottom - $corner, $corner, $corner, 90, 90)
            $path.CloseFigure()

            $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
                $rect, $colorLight, $colorDark, [single]45)
            try {
                $graphics.FillPath($brush, $path)
            }
            finally {
                $brush.Dispose()
            }
        }
        finally {
            $path.Dispose()
        }

        # Abspiel-Dreieck, leicht nach rechts versetzt (optischer Ausgleich).
        $points = [System.Drawing.PointF[]]@(
            [System.Drawing.PointF]::new([single]($Size * 0.36), [single]($Size * 0.27)),
            [System.Drawing.PointF]::new([single]($Size * 0.36), [single]($Size * 0.73)),
            [System.Drawing.PointF]::new([single]($Size * 0.76), [single]($Size * 0.50))
        )

        $glyphBrush = [System.Drawing.SolidBrush]::new($colorGlyph)
        try {
            $graphics.FillPolygon($glyphBrush, $points)
        }
        finally {
            $glyphBrush.Dispose()
        }
    }
    finally {
        $graphics.Dispose()
    }

    return $bitmap
}

function ConvertTo-IconDib {
    param([System.Drawing.Bitmap]$Bitmap)

    $width = $Bitmap.Width
    $height = $Bitmap.Height

    $locked = $Bitmap.LockBits(
        [System.Drawing.Rectangle]::new(0, 0, $width, $height),
        [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $source = [byte[]]::new($locked.Stride * $height)
        [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $source, 0, $source.Length)
        $stride = $locked.Stride
    }
    finally {
        $Bitmap.UnlockBits($locked)
    }

    # AND-Maske: 1 Bit je Pixel, Zeilen auf 4 Byte aufgefuellt. Alles 0 = Deckung laut
    # Alphakanal; die Transparenz der Ecken kommt aus dem 32-Bit-Alphakanal.
    $maskStride = [int]([Math]::Floor(($width + 31) / 32) * 4)
    $xorSize = $width * $height * 4
    $maskSize = $maskStride * $height
    $dib = [byte[]]::new(40 + $xorSize + $maskSize)

    [BitConverter]::GetBytes([int]40).CopyTo($dib, 0)                      # biSize
    [BitConverter]::GetBytes([int]$width).CopyTo($dib, 4)                  # biWidth
    [BitConverter]::GetBytes([int]($height * 2)).CopyTo($dib, 8)           # biHeight (XOR + AND)
    [BitConverter]::GetBytes([int16]1).CopyTo($dib, 12)                    # biPlanes
    [BitConverter]::GetBytes([int16]32).CopyTo($dib, 14)                   # biBitCount
    [BitConverter]::GetBytes([int]($xorSize + $maskSize)).CopyTo($dib, 20) # biSizeImage

    # Pixel zeilenweise von unten nach oben (DIB-Reihenfolge), BGRA wie im Speicher.
    $offset = 40
    for ($y = $height - 1; $y -ge 0; $y--) {
        [Array]::Copy($source, $y * $stride, $dib, $offset, $width * 4)
        $offset += $width * 4
    }

    return $dib
}

function ConvertTo-IconPng {
    param([System.Drawing.Bitmap]$Bitmap)

    $stream = [System.IO.MemoryStream]::new()
    try {
        $Bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return $stream.ToArray()
    }
    finally {
        $stream.Dispose()
    }
}

$images = [System.Collections.Generic.List[object]]::new()
foreach ($size in $sizes) {
    $bitmap = New-IconBitmap -Size $size
    try {
        # Wichtig: PowerShell wandelt ein zurueckgegebenes byte[] beim Zuweisen in
        # System.Object[] um. Ohne die Rueckwandlung schreibt BinaryWriter.Write danach nur
        # ein einzelnes Byte je Bild - die Datei war deshalb zuerst 176 statt ~80.000 Byte gross.
        if ($size -ge $pngFrom) {
            $data = [byte[]](ConvertTo-IconPng -Bitmap $bitmap)
        }
        else {
            $data = [byte[]](ConvertTo-IconDib -Bitmap $bitmap)
        }

        if ($data -isnot [byte[]]) {
            throw "Bilddaten fuer $size px haben den Typ $($data.GetType().Name) statt Byte[]."
        }

        $images.Add([pscustomobject]@{ Size = $size; Data = $data })
        Write-Verbose ("{0} x {0}: {1} Byte" -f $size, $data.Length)
    }
    finally {
        $bitmap.Dispose()
    }
}

$iconDir = Split-Path -Parent $OutputPath
if ($iconDir -and -not (Test-Path -LiteralPath $iconDir)) {
    New-Item -ItemType Directory -Path $iconDir -Force | Out-Null
}

$stream = [System.IO.MemoryStream]::new()
$writer = [System.IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0)                      # reserviert
    $writer.Write([uint16]1)                      # Typ 1 = Symbol
    $writer.Write([uint16]$images.Count)

    $dataOffset = 6 + 16 * $images.Count
    foreach ($image in $images) {
        # 256 wird als 0 geschrieben (das Feld ist ein Byte).
        $writer.Write([byte]$(if ($image.Size -ge 256) { 0 } else { $image.Size }))
        $writer.Write([byte]$(if ($image.Size -ge 256) { 0 } else { $image.Size }))
        $writer.Write([byte]0)                    # Farbanzahl (0 = unbestimmt)
        $writer.Write([byte]0)                    # reserviert
        $writer.Write([uint16]1)                  # Ebenen
        $writer.Write([uint16]32)                 # Bit je Pixel
        $writer.Write([uint32]$image.Data.Length)
        $writer.Write([uint32]$dataOffset)
        $dataOffset += $image.Data.Length
    }

    foreach ($image in $images) {
        $writer.Write([byte[]]$image.Data)
    }

    $writer.Flush()

    # Selbstpruefung: Kopf (6 Byte) + je Bild 16 Byte Verzeichniseintrag + alle Bilddaten.
    $expectedLength = 6 + 16 * $images.Count +
        (($images | ForEach-Object { ([byte[]]$_.Data).Length } | Measure-Object -Sum).Sum)
    if ($stream.Length -ne $expectedLength) {
        throw "Symbol unvollstaendig: $($stream.Length) statt $expectedLength Byte geschrieben."
    }

    [System.IO.File]::WriteAllBytes($OutputPath, [byte[]]$stream.ToArray())
}
finally {
    $writer.Dispose()
    $stream.Dispose()
}

if ($PreviewPath) {
    $previewDir = Split-Path -Parent $PreviewPath
    if ($previewDir -and -not (Test-Path -LiteralPath $previewDir)) {
        New-Item -ItemType Directory -Path $previewDir -Force | Out-Null
    }

    $preview = New-IconBitmap -Size 256
    try {
        $preview.Save($PreviewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $preview.Dispose()
    }
    Write-Output "Vorschau: $PreviewPath"
}

$icon = Get-Item -LiteralPath $OutputPath
Write-Output ('Symbol erstellt: {0} ({1} Groessen, {2} Byte)' -f $icon.FullName, $images.Count, $icon.Length)
