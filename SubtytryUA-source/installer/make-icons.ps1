# Draws app.ico (on) and app-off.ico (off) into the source folder.
param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return ,$p
}

function Get-Image([int]$s, [string]$back, [string]$top, [string]$bottom) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $shapes = @(
        @($back, 0.03, 0.12, 0.94, 0.76, 0.17),
        @($top, 0.17, 0.34, 0.66, 0.13, 0.06),
        @($bottom, 0.27, 0.57, 0.46, 0.13, 0.06)
    )
    foreach ($q in $shapes) {
        $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($q[0]))
        $g.FillPath($brush, (New-RoundPath ($q[1] * $s) ($q[2] * $s) ($q[3] * $s) ($q[4] * $s) ($q[5] * $s)))
    }
    $g.Dispose()
    if ($s -lt 256) {
        # Small sizes are stored as 32-bit BMP: older icon readers do not understand PNG there.
        $m = New-Object System.IO.MemoryStream
        $w = New-Object System.IO.BinaryWriter $m
        $w.Write([int]40); $w.Write([int]$s); $w.Write([int](2 * $s))
        $w.Write([int16]1); $w.Write([int16]32)
        foreach ($n in 1..6) { $w.Write([int]0) }
        for ($y = $s - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $s; $x++) { $w.Write([int]$bmp.GetPixel($x, $y).ToArgb()) }
        }
        $w.Write((New-Object byte[] ([int]([Math]::Ceiling($s / 32) * 4 * $s))))
        return ,$m.ToArray()
    }
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

function Write-Ico([string]$file, [string]$back, [string]$top, [string]$bottom) {
    $sizes = 16, 20, 24, 32, 48, 64, 256
    $images = New-Object System.Collections.ArrayList
    foreach ($s in $sizes) { [void]$images.Add((Get-Image $s $back $top $bottom)) }
    $w = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($file))
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $b = [byte]($sizes[$i] % 256)
        $w.Write($b); $w.Write($b); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([uint16]1); $w.Write([uint16]32)
        $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($p in $images) { $w.Write([byte[]]$p) }
    $w.Close()
}

Write-Ico (Join-Path $OutDir 'app.ico') '#1F5FD0' '#FFFFFF' '#FFD83D'
Write-Ico (Join-Path $OutDir 'app-off.ico') '#6B7280' '#D1D5DB' '#D1D5DB'
