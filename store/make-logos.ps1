# Draws the package logos (same shape as app.ico).
param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null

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

# $fill: share of the image height taken by the icon
function Write-Logo([string]$name, [int]$w, [int]$h, [double]$fill) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $s = $h * $fill; $ox = ($w - $s) / 2; $oy = ($h - $s) / 2
    foreach ($q in @(
        @('#1F5FD0', 0.03, 0.12, 0.94, 0.76, 0.17),
        @('#FFFFFF', 0.17, 0.34, 0.66, 0.13, 0.06),
        @('#FFD83D', 0.27, 0.57, 0.46, 0.13, 0.06))) {
        $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($q[0]))
        $g.FillPath($brush, (New-RoundPath ($ox + $q[1] * $s) ($oy + $q[2] * $s) ($q[3] * $s) ($q[4] * $s) ($q[5] * $s)))
    }
    $g.Dispose()
    $bmp.Save((Join-Path $OutDir "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
}

foreach ($scale in 100, 150, 200) {
    $k = $scale / 100
    Write-Logo "StoreLogo.scale-$scale" (50 * $k) (50 * $k) 0.9
    Write-Logo "Square44x44Logo.scale-$scale" (44 * $k) (44 * $k) 0.9
    Write-Logo "Square150x150Logo.scale-$scale" (150 * $k) (150 * $k) 0.5
    Write-Logo "Wide310x150Logo.scale-$scale" (310 * $k) (150 * $k) 0.5
}
foreach ($size in 16, 24, 32, 48, 256) {
    Write-Logo "Square44x44Logo.targetsize-$size" $size $size 1
    Write-Logo "Square44x44Logo.targetsize-${size}_altform-unplated" $size $size 1
    Write-Logo "Square44x44Logo.targetsize-${size}_altform-lightunplated" $size $size 1
}
