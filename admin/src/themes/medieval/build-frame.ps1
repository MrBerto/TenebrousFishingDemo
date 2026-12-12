<#
.SYNOPSIS
Assembles frame.png, the 9-slice image the medieval group box uses as its CSS border-image, from the two hand-made
pieces beside it: frame-corner.png (the bottom-right corner) and frame-band.png (a horizontal band that tiles).

The other three corners are the corner mirrored, the sides are the band turned a quarter. Run it again after changing
either piece: powershell -ExecutionPolicy Bypass -File admin/src/themes/medieval/build-frame.ps1
#>
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$folder = $PSScriptRoot
$corner = [System.Drawing.Bitmap]::new((Join-Path $folder 'frame-corner.png'))
$band = [System.Drawing.Bitmap]::new((Join-Path $folder 'frame-band.png'))

$slice = $corner.Width
if ($corner.Height -ne $slice) { throw "frame-corner.png must be square; it is $($corner.Width)x$($corner.Height)." }
if ($band.Height -gt $slice) { throw "frame-band.png is taller ($($band.Height)) than the corner ($slice)." }

$size = 2 * $slice + $band.Width
$frame = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$canvas = [System.Drawing.Graphics]::FromImage($frame)
$canvas.Clear([System.Drawing.Color]::Transparent)
$canvas.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor

function Copy-Piece([System.Drawing.Bitmap] $piece, [System.Drawing.RotateFlipType] $turn, [int] $x, [int] $y) {
    $copy = $piece.Clone()
    $copy.RotateFlip($turn)
    $canvas.DrawImage($copy, [System.Drawing.Rectangle]::new($x, $y, $copy.Width, $copy.Height))
    $copy.Dispose()
}

$far = $slice + $band.Width
$outer = $size - $band.Height
Copy-Piece $corner ([System.Drawing.RotateFlipType]::Rotate180FlipNone) 0 0
Copy-Piece $corner ([System.Drawing.RotateFlipType]::RotateNoneFlipY) $far 0
Copy-Piece $corner ([System.Drawing.RotateFlipType]::RotateNoneFlipX) 0 $far
Copy-Piece $corner ([System.Drawing.RotateFlipType]::RotateNoneFlipNone) $far $far
Copy-Piece $band ([System.Drawing.RotateFlipType]::RotateNoneFlipY) $slice 0
Copy-Piece $band ([System.Drawing.RotateFlipType]::RotateNoneFlipNone) $slice $outer
Copy-Piece $band ([System.Drawing.RotateFlipType]::Rotate90FlipNone) 0 $slice
Copy-Piece $band ([System.Drawing.RotateFlipType]::Rotate270FlipNone) $outer $slice

$canvas.Dispose()
$output = Join-Path $folder 'frame.png'
$frame.Save($output, [System.Drawing.Imaging.ImageFormat]::Png)
$frame.Dispose(); $corner.Dispose(); $band.Dispose()
Write-Output "Wrote $output ($size x $size, slice $slice)."
