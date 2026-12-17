# Draws the little bear app icon and saves it as assets\bear.ico (plus a preview PNG).
# Run:  powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'assets'
New-Item -ItemType Directory -Force $assets | Out-Null

function New-Bear([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $size / 256.0
    $g.ScaleTransform($s, $s)

    $fur     = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(176, 122, 82))
    $furDark = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(120, 78, 50)), 6
    $inner   = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(236, 184, 160))
    $muzzle  = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(243, 222, 196))
    $dark    = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(58, 40, 32))
    $white   = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $cheek   = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(150, 240, 140, 150))
    $smile   = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(58, 40, 32)), 6
    $smile.StartCap = 'Round'; $smile.EndCap = 'Round'

    # Ears
    foreach ($x in 22, 160) {
        $g.FillEllipse($fur, $x, 22, 74, 74);   $g.DrawEllipse($furDark, $x, 22, 74, 74)
        $g.FillEllipse($inner, $x + 17, 39, 40, 40)
    }
    # Head
    $g.FillEllipse($fur, 24, 44, 208, 196); $g.DrawEllipse($furDark, 24, 44, 208, 196)
    # Muzzle
    $g.FillEllipse($muzzle, 80, 138, 96, 78)
    # Eyes with a sparkle
    foreach ($x in 78, 156) {
        $g.FillEllipse($dark, $x, 108, 24, 28)
        $g.FillEllipse($white, $x + 6, 113, 9, 9)
    }
    # Cheeks
    $g.FillEllipse($cheek, 46, 150, 34, 22)
    $g.FillEllipse($cheek, 176, 150, 34, 22)
    # Nose and smile
    $g.FillEllipse($dark, 112, 150, 32, 22)
    $g.DrawArc($smile, 108, 160, 20, 26, 20, 140)
    $g.DrawArc($smile, 128, 160, 20, 26, 20, 140)

    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($sz in $sizes) {
    $bmp = New-Bear $sz
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($sz -eq 256) { $bmp.Save((Join-Path $assets 'bear.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $bmp.Dispose()
    $pngs += ,($ms.ToArray())
}

# ICO file: header, one directory entry per size, then the PNG images.
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$pngs[$i].Length); $w.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $assets 'bear.ico'), $out.ToArray())
"Saved assets\bear.ico"
