#requires -Version 7.0
<#
.SYNOPSIS
    Erzeugt das Anwendungssymbol assets/Icons/Kodimans.Kodi.Tool.ico aus dem Markenbild.

.DESCRIPTION
    Quelle ist das vom Betreiber gelieferte Markenbild (Gecko-Kopf mit Brille und K),
    assets/Icons/Kodiman.Kodi.Tool.png. Es wird nicht veraendert; das Skript liest es nur.

    Ablauf:
    - Weisser Hintergrund wird von den Raendern her geflutet und durchsichtig gesetzt
      (Flood-Fill). Geschlossene weisse Flaechen im Motiv - etwa das K - bleiben erhalten,
      weil sie nicht mit dem Rand zusammenhaengen. Mit -KeepBackground entfaellt dieser Schritt.
    - Das Motiv wird auf seinen sichtbaren Rand beschnitten und quadratisch mittig gesetzt,
      damit die Form bei 16 x 16 Pixeln moeglichst gross bleibt.
    - Groessen im ICO (Windows-Standardsatz): 16, 20, 24, 32, 40, 48, 64, 96, 128, 256.
      Kleine Groessen werden als unkomprimiertes DIB (32 Bit, Alphakanal, AND-Maske) abgelegt,
      128 und 256 als PNG - so halten es die ueblichen Symboleditoren, und beides wird von
      Windows Installer, Explorer und WPF gelesen.

    Das Skript prueft sein Ergebnis selbst (Kopf, Groessentabelle, Bilddaten) und bricht sonst ab.
    Es laeuft nur unter Windows, weil System.Drawing.Common dort der einzige unterstuetzte
    Zeichenweg fuer diesen Ablauf ist.

.PARAMETER SourceImage
    Markenbild (PNG, JPG oder BMP). Standard: assets/Icons/Kodiman.Kodi.Tool.png im Projektordner.

.PARAMETER OutputPath
    Zielpfad der .ico. Standard: assets/Icons/Kodimans.Kodi.Tool.ico im Projektordner.

.PARAMETER PreviewPath
    Zielpfad der 256er-PNG-Fassung des Markenzeichens. Standard:
    assets/Icons/Kodimans.Kodi.Tool-256.png; diese Datei wird von der Anwendung im Fensterinhalt
    eingebettet. Ein abweichender Pfad eignet sich fuer eine reine Sichtpruefung.

.PARAMETER KeepBackground
    Behaelt den Hintergrund des Markenbildes bei, statt ihn durchsichtig zu machen.

.EXAMPLE
    pwsh -File scripts/make-icon.ps1

.EXAMPLE
    pwsh -File scripts/make-icon.ps1 -PreviewPath artifacts/icons/preview-256.png
#>
[CmdletBinding()]
param(
    [string]$SourceImage,
    [string]$OutputPath,
    [string]$PreviewPath,
    [switch]$KeepBackground
)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing.Common

$root = Split-Path -Parent $PSScriptRoot
if (-not $SourceImage) {
    $SourceImage = Join-Path $root 'assets\Icons\Kodiman.Kodi.Tool.png'
}
if (-not $OutputPath) {
    $OutputPath = Join-Path $root 'assets\Icons\Kodimans.Kodi.Tool.ico'
}
if (-not $PreviewPath) {
    $PreviewPath = Join-Path $root 'assets\Icons\Kodimans.Kodi.Tool-256.png'
}
if (-not (Test-Path -LiteralPath $SourceImage)) {
    throw "Markenbild fehlt: '$SourceImage'. Erwartet wird das gelieferte PNG unter assets/Icons."
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$pngFrom = 128   # ab dieser Groesse PNG im ICO, darunter DIB

# ---------------------------------------------------------------------------
# Quelle laden und weissen Randhintergrund entfernen
# ---------------------------------------------------------------------------

$source = [System.Drawing.Bitmap]::FromFile($SourceImage)
try {
    if ($source.Width -lt 16 -or $source.Height -lt 16) {
        throw "Markenbild ist zu klein: $($source.Width) x $($source.Height) Pixel."
    }

    $working = [System.Drawing.Bitmap]::new(
        $source.Width, $source.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($working)
        try {
            $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
            $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
            $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
            $graphics.DrawImage($source, 0, 0, $source.Width, $source.Height)
        }
        finally {
            $graphics.Dispose()
        }

        if (-not $KeepBackground) {
            # Randweiss fluten. Nur zusammenhaengendes Weiss vom Bildrand wird durchsichtig;
            # eingeschlossene helle Flaechen (K, Brillenglaeser) bleiben unangetastet.
            $width = $working.Width
            $height = $working.Height
            $locked = $working.LockBits(
                [System.Drawing.Rectangle]::new(0, 0, $width, $height),
                [System.Drawing.Imaging.ImageLockMode]::ReadWrite,
                [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $stride = $locked.Stride
                $pixels = [byte[]]::new($stride * $height)
                [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $pixels, 0, $pixels.Length)

                # Neutrales Weiss: alle Kanaele hoch und kaum Farbstich.
                $queue = [System.Collections.Generic.Queue[int]]::new()
                for ($x = 0; $x -lt $width; $x++) {
                    $queue.Enqueue($x)
                    $queue.Enqueue(($height - 1) * $width + $x)
                }
                for ($y = 0; $y -lt $height; $y++) {
                    $queue.Enqueue($y * $width)
                    $queue.Enqueue($y * $width + $width - 1)
                }

                while ($queue.Count -gt 0) {
                    $index = $queue.Dequeue()
                    $offset = $index * 4
                    if ($pixels[$offset + 3] -eq 0) { continue }

                    $blue = $pixels[$offset]
                    $green = $pixels[$offset + 1]
                    $red = $pixels[$offset + 2]
                    if ($red -lt 235 -or $green -lt 235 -or $blue -lt 235) { continue }
                    if (([Math]::Max($red, [Math]::Max($green, $blue)) -
                            [Math]::Min($red, [Math]::Min($green, $blue))) -gt 12) { continue }

                    $pixels[$offset + 3] = 0
                    $x = $index % $width
                    $y = [int][Math]::Floor($index / $width)
                    if ($x -gt 0) { $queue.Enqueue($index - 1) }
                    if ($x -lt $width - 1) { $queue.Enqueue($index + 1) }
                    if ($y -gt 0) { $queue.Enqueue($index - $width) }
                    if ($y -lt $height - 1) { $queue.Enqueue($index + $width) }
                }

                [System.Runtime.InteropServices.Marshal]::Copy($pixels, 0, $locked.Scan0, $pixels.Length)
            }
            finally {
                $working.UnlockBits($locked)
            }
        }

        # Sichtbaren Rand bestimmen, damit das Motiv die Flaeche fuellt.
        $minX = $working.Width; $minY = $working.Height; $maxX = -1; $maxY = -1
        $boundsLocked = $working.LockBits(
            [System.Drawing.Rectangle]::new(0, 0, $working.Width, $working.Height),
            [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
            [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $boundsStride = $boundsLocked.Stride
            $boundsPixels = [byte[]]::new($boundsStride * $working.Height)
            [System.Runtime.InteropServices.Marshal]::Copy($boundsLocked.Scan0, $boundsPixels, 0, $boundsPixels.Length)
            for ($y = 0; $y -lt $working.Height; $y++) {
                $rowOffset = $y * $boundsStride
                for ($x = 0; $x -lt $working.Width; $x++) {
                    if ($boundsPixels[$rowOffset + $x * 4 + 3] -le 8) { continue }
                    if ($x -lt $minX) { $minX = $x }
                    if ($x -gt $maxX) { $maxX = $x }
                    if ($y -lt $minY) { $minY = $y }
                    if ($y -gt $maxY) { $maxY = $y }
                }
            }
        }
        finally {
            $working.UnlockBits($boundsLocked)
        }

        if ($maxX -lt 0) {
            throw "Im Markenbild ist nach dem Freistellen kein Motiv sichtbar."
        }

        # Quadratischer Ausschnitt um das Motiv, mit 2 % Luft, nie ueber den Bildrand hinaus.
        $motifWidth = $maxX - $minX + 1
        $motifHeight = $maxY - $minY + 1
        $side = [int][Math]::Ceiling([Math]::Max($motifWidth, $motifHeight) * 1.02)
        $side = [Math]::Min($side, [Math]::Min($working.Width, $working.Height))
        $centerX = ($minX + $maxX) / 2.0
        $centerY = ($minY + $maxY) / 2.0
        $srcX = [int][Math]::Round($centerX - $side / 2.0)
        $srcY = [int][Math]::Round($centerY - $side / 2.0)
        $srcX = [Math]::Max(0, [Math]::Min($srcX, $working.Width - $side))
        $srcY = [Math]::Max(0, [Math]::Min($srcY, $working.Height - $side))

        Write-Verbose ("Quelle: {0} x {1}; Motiv {2} x {3}; Ausschnitt {4} px ab {5},{6}" -f
            $working.Width, $working.Height, $motifWidth, $motifHeight, $side, $srcX, $srcY)


        function New-IconBitmap {
            param([int]$Size)

            $bitmap = [System.Drawing.Bitmap]::new(
                $Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
                $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                $graphics.Clear([System.Drawing.Color]::Transparent)
                $graphics.DrawImage(
                    $working,
                    [System.Drawing.Rectangle]::new(0, 0, $Size, $Size),
                    [System.Drawing.Rectangle]::new($srcX, $srcY, $side, $side),
                    [System.Drawing.GraphicsUnit]::Pixel)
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
                $sourceBytes = [byte[]]::new($locked.Stride * $height)
                [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $sourceBytes, 0, $sourceBytes.Length)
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
                [Array]::Copy($sourceBytes, $y * $stride, $dib, $offset, $width * 4)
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
                # ein einzelnes Byte je Bild - die Datei waere dann winzig und unbrauchbar.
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
    }
    finally {
        $working.Dispose()
    }
}
finally {
    $source.Dispose()
}

