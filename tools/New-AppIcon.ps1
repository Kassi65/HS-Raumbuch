#Requires -Version 5.1
<#
  Erzeugt das Programmsymbol (app.ico, 16–256 px, PNG-komprimiert) im HubeSoft-Stil:
  abgerundetes Quadrat mit blauem Verlauf, weißer Grundriss, orangefarbener Türbogen.
  Beispiel:  .\tools\New-AppIcon.ps1
#>
param([string]$Ziel = (Join-Path $PSScriptRoot '..\src\HSRaumbuch.Web\Symbol.ico'))
Add-Type -AssemblyName System.Drawing
$groessen = 16, 24, 32, 48, 64, 128, 256

# HubeSoft-Farben (wie HS-Backup und HS-HEIC2JPG)
$verlaufStart = [System.Drawing.Color]::FromArgb(38, 166, 214)
$verlaufEnde  = [System.Drawing.Color]::FromArgb(25, 82, 170)
$hell         = [System.Drawing.Color]::FromArgb(245, 250, 255)
$akzent       = [System.Drawing.Color]::FromArgb(255, 122, 48)

function New-RundRechteck([float]$x, [float]$y, [float]$b, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $b - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $b - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    $p
}

$pngs = foreach ($s in $groessen) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Hintergrund: abgerundetes Quadrat mit Verlauf
    $rand = [Math]::Max(1, $s * 0.04)
    $bg = New-RundRechteck $rand $rand ($s - 2 * $rand) ($s - 2 * $rand) ($s * 0.18)
    $verlauf = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)), (New-Object System.Drawing.PointF($s, $s)), $verlaufStart, $verlaufEnde)
    $g.FillPath($verlauf, $bg)

    # --- Motiv: Grundriss mit zwei Räumen und orangefarbenem Türbogen (wie wwwroot\symbol.svg, Raster 64) ---
    $f = $s / 64.0
    $stift = New-Object System.Drawing.Pen($hell, [float]([Math]::Max(1.5, 5 * $f)))
    $g.DrawRectangle($stift, [float](12 * $f), [float](14 * $f), [float](40 * $f), [float](36 * $f))
    $innen = New-Object System.Drawing.Pen($hell, [float]([Math]::Max(1.2, 4 * $f)))
    $g.DrawLine($innen, [float](34 * $f), [float](14 * $f), [float](34 * $f), [float](27 * $f))
    $g.DrawLine($innen, [float](34 * $f), [float](37 * $f), [float](34 * $f), [float](50 * $f))
    $g.DrawLine($innen, [float](34 * $f), [float](32 * $f), [float](52 * $f), [float](32 * $f))
    $g.FillPie((New-Object System.Drawing.SolidBrush($akzent)), [float](23 * $f), [float](26 * $f), [float](22 * $f), [float](22 * $f), 180, 90)
    # --- Ende Motiv ---

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}

# ICO-Datei zusammensetzen: Header, Verzeichnis, PNG-Daten
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($out)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$groessen.Count)
$offset = 6 + 16 * $groessen.Count
for ($i = 0; $i -lt $groessen.Count; $i++) {
    $s = $groessen[$i]; $daten = $pngs[$i]
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256))   # 256 wird als 0 kodiert
    $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$daten.Length); $w.Write([uint32]$offset)
    $offset += $daten.Length
}
foreach ($daten in $pngs) { $w.Write($daten) }
$w.Flush()
$pfad = [System.IO.Path]::GetFullPath($Ziel)
[System.IO.File]::WriteAllBytes($pfad, $out.ToArray())
Write-Host "Symbol geschrieben: $pfad"
