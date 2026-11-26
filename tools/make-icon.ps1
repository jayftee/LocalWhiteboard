<#
  Generates the Local Whiteboard icon: src\LocalWhiteboard.App\Assets\app.ico and app-256.png beside it. The icon is drawn
  from vector shapes separately at every size (not one picture scaled down), with less detail at small sizes so 16 px stays
  readable. The launcher takes the same app.ico.

  Design: an emerald rounded tile, a white board, a coral squiggle and a pen.

  Usage:  pwsh tools\make-icon.ps1 [-OutIco <file>] [-OutPreview <file>]
          (by default it writes the app's Assets, and a contact sheet of every size to artifacts\icon-preview.png)
#>
param(
    [string]$OutIco = (Join-Path $PSScriptRoot '..\src\LocalWhiteboard.App\Assets\app.ico'),
    [string]$OutPreview = (Join-Path $PSScriptRoot '..\artifacts\icon-preview.png')
)

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

# Every size Windows can ask for (Explorer, taskbar at each DPI, Alt-Tab, jump lists, store tiles).
$sizes = 16, 18, 20, 22, 24, 28, 30, 32, 36, 40, 44, 48, 56, 60, 64, 72, 80, 96, 112, 120, 128, 144, 160, 176, 192, 208, 224, 240, 256

function C([string]$hex, [int]$alpha = 255) {
    $v = [Convert]::ToInt32($hex.TrimStart('#'), 16)
    [System.Drawing.Color]::FromArgb($alpha, ($v -shr 16) -band 255, ($v -shr 8) -band 255, $v -band 255)
}

function New-RoundedRect([double]$x, [double]$y, [double]$w, [double]$h, [double]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Max(0.01, $r * 2)
    $p.AddArc([single]$x, [single]$y, [single]$d, [single]$d, 180, 90)
    $p.AddArc([single]($x + $w - $d), [single]$y, [single]$d, [single]$d, 270, 90)
    $p.AddArc([single]($x + $w - $d), [single]($y + $h - $d), [single]$d, [single]$d, 0, 90)
    $p.AddArc([single]$x, [single]($y + $h - $d), [single]$d, [single]$d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconBitmap([int]$size) {
    $ss = 4                         # supersampling: draw at 4x, then average down for clean edges
    $S = $size * $ss
    $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    function U([double]$v) { [single]($v * $S) }

    # How much detail fits at this size
    $tiny = $size -le 24          # tile + board + one bold squiggle
    $small = $size -le 40         # adds the pen
    $detail = $size -ge 48        # adds board frame, marker tray, second scribble

    # 1. tile -------------------------------------------------------------
    $inset = if ($tiny) { 0.03 } else { 0.045 }
    $tile = New-RoundedRect (U $inset) (U $inset) (U (1 - 2 * $inset)) (U (1 - 2 * $inset)) (U 0.22)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, 0)), ([System.Drawing.PointF]::new($S, $S)), (C '#34D399'), (C '#047857')
    $g.FillPath($grad, $tile)
    if ($detail) {   # soft highlight along the top edge
        $hl = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, (U 0.04))), ([System.Drawing.PointF]::new(0, (U 0.5))), (C '#FFFFFF' 70), (C '#FFFFFF' 0)
        # the gradient ends exactly where the filled strip ends, so nothing repeats and no edge shows
        $g.SetClip($tile); $g.FillRectangle($hl, 0, 0, $S, (U 0.5)); $g.ResetClip()
    }

    # 2. board ------------------------------------------------------------
    $bx = 0.15; $by = 0.19; $bw = 0.70; $bh = 0.56
    if ($tiny) { $bx = 0.13; $by = 0.17; $bw = 0.74; $bh = 0.60 }
    if (-not $tiny) {   # shadow
        $sh = New-RoundedRect (U $bx) (U ($by + 0.025)) (U $bw) (U $bh) (U 0.07)
        $g.FillPath((New-Object System.Drawing.SolidBrush (C '#000000' 55)), $sh)
    }
    $board = New-RoundedRect (U $bx) (U $by) (U $bw) (U $bh) (U 0.07)
    $g.FillPath((New-Object System.Drawing.SolidBrush (C '#FFFFFF')), $board)
    if ($detail) {
        $pen0 = New-Object System.Drawing.Pen (C '#CBD5E1'), (U 0.014)
        $g.DrawPath($pen0, $board)
    }

    # 3. squiggle ---------------------------------------------------------
    $w = if ($size -le 18) { 0.12 } elseif ($tiny) { 0.105 } elseif ($small) { 0.085 } else { 0.07 }
    $coral = New-Object System.Drawing.Pen (C '#F97316'), (U $w)
    $coral.StartCap = 'Round'; $coral.EndCap = 'Round'; $coral.LineJoin = 'Round'
    $sq = New-Object System.Drawing.Drawing2D.GraphicsPath
    $sq.AddBezier((U 0.24), (U 0.55), (U 0.30), (U 0.28), (U 0.42), (U 0.28), (U 0.47), (U 0.46))
    $sq.AddBezier((U 0.47), (U 0.46), (U 0.52), (U 0.64), (U 0.62), (U 0.64), (U 0.69), (U 0.38))
    $g.DrawPath($coral, $sq)

    if ($detail) {   # a second, smaller scribble in purple under the first
        $pw = New-Object System.Drawing.Pen (C '#8B5CF6'), (U 0.04)
        $pw.StartCap = 'Round'; $pw.EndCap = 'Round'
        $g.DrawBezier($pw, (U 0.25), (U 0.66), (U 0.31), (U 0.60), (U 0.36), (U 0.70), (U 0.43), (U 0.64))
    }

    # 4. marker tray (large sizes only) ------------------------------------
    if ($detail) {
        $tray = New-RoundedRect (U 0.26) (U 0.775) (U 0.48) (U 0.045) (U 0.02)
        $g.FillPath((New-Object System.Drawing.SolidBrush (C '#E5E7EB')), $tray)
        foreach ($marker in @(@(0.31, '#F97316'), @(0.38, '#8B5CF6'), @(0.45, '#FBBF24'))) {
            $mk = New-RoundedRect (U $marker[0]) (U 0.745) (U 0.055) (U 0.035) (U 0.012)
            $g.FillPath((New-Object System.Drawing.SolidBrush (C $marker[1])), $mk)
        }
    }

    # 5. pen --------------------------------------------------------------
    if (-not $tiny) {
        $tipX = 0.60; $tipY = 0.86
        if ($small) { $tipX = 0.60; $tipY = 0.85 }
        $len = 0.40; $pw2 = if ($small) { 0.11 } else { 0.095 }; $tipLen = 0.09
        $state = $g.Save()
        $g.TranslateTransform((U $tipX), (U $tipY))
        $g.RotateTransform(-45)
        # white outline so the pen reads against both board and tile
        $outline = New-Object System.Drawing.Pen (C '#FFFFFF'), (U 0.03); $outline.LineJoin = 'Round'
        $body = New-Object System.Drawing.Drawing2D.GraphicsPath
        $body.AddPolygon([System.Drawing.PointF[]]@(
            [System.Drawing.PointF]::new(0, 0),
            [System.Drawing.PointF]::new((U $tipLen), (U (-$pw2 / 2))),
            [System.Drawing.PointF]::new((U $len), (U (-$pw2 / 2))),
            [System.Drawing.PointF]::new((U $len), (U ($pw2 / 2))),
            [System.Drawing.PointF]::new((U $tipLen), (U ($pw2 / 2))) ))
        $g.DrawPath($outline, $body)
        $g.FillPath((New-Object System.Drawing.SolidBrush (C '#374151')), $body)
        # coloured tip
        $tip = New-Object System.Drawing.Drawing2D.GraphicsPath
        $tip.AddPolygon([System.Drawing.PointF[]]@([System.Drawing.PointF]::new(0, 0), [System.Drawing.PointF]::new((U $tipLen), (U (-$pw2 / 2))), [System.Drawing.PointF]::new((U $tipLen), (U ($pw2 / 2)))))
        $g.FillPath((New-Object System.Drawing.SolidBrush (C '#F97316')), $tip)
        # band
        $g.FillRectangle((New-Object System.Drawing.SolidBrush (C '#FBBF24')), (U ($tipLen + 0.02)), (U (-$pw2 / 2)), (U 0.035), (U $pw2))
        $g.Restore($state)
    }

    $g.Dispose()

    # average down to the target size
    $out = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g2 = [System.Drawing.Graphics]::FromImage($out)
    $g2.InterpolationMode = 'HighQualityBicubic'
    $g2.PixelOffsetMode = 'HighQuality'
    $g2.CompositingMode = 'SourceCopy'
    $g2.DrawImage($bmp, 0, 0, $size, $size)
    $g2.Dispose(); $bmp.Dispose()
    return $out
}

# ---- render every size, keep PNG bytes ----------------------------------------------------
$images = @{}
$pngs = @{}
foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $images[$size] = $bmp
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs[$size] = $ms.ToArray()
}

# ---- write the .ico (PNG-compressed entries, which Windows Vista and later read at any size) ---
New-Item -ItemType Directory -Force -Path (Split-Path $OutIco) | Out-Null
$fs = [System.IO.File]::Create($OutIco)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($size in $sizes) {
    $dim = if ($size -ge 256) { [byte]0 } else { [byte]$size }
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$pngs[$size].Length); $bw.Write([uint32]$offset)
    $offset += $pngs[$size].Length
}
foreach ($size in $sizes) { $bw.Write($pngs[$size]) }
$bw.Close(); $fs.Close()

# ---- the 256 px picture on its own, for the About box (a PNG is crisper there than an .ico frame) ----
$png256 = Join-Path (Split-Path $OutIco) 'app-256.png'
$images[256].Save($png256, [System.Drawing.Imaging.ImageFormat]::Png)

# ---- contact sheet for checking: every size at 1:1 on a checkerboard, small ones also magnified 4x -----
$sheet = New-Object System.Drawing.Bitmap 1500, 640
$gs = [System.Drawing.Graphics]::FromImage($sheet)
$gs.Clear([System.Drawing.Color]::FromArgb(245, 245, 245))
$light = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 255))
$dark = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(225, 225, 225))
for ($y = 0; $y -lt 640; $y += 16) { for ($x = 0; $x -lt 1500; $x += 16) { $brush = $light; if ((($x + $y) / 16) % 2 -ne 0) { $brush = $dark }; $gs.FillRectangle($brush, $x, $y, 16, 16) } }
$gs.InterpolationMode = 'NearestNeighbor'; $gs.PixelOffsetMode = 'Half'
# row 1: actual pixels
$x = 12
foreach ($size in $sizes) { if ($size -le 64) { $gs.DrawImage($images[$size], $x, 12, $size, $size); $x += $size + 10 } }
# row 2: the small sizes magnified 4x so the pixel work is visible
$x = 12
foreach ($size in 16, 20, 24, 32, 40, 48) { $gs.DrawImage($images[$size], $x, 100, $size * 4, $size * 4); $x += $size * 4 + 14 }
# row 3: large sizes
$gs.InterpolationMode = 'HighQualityBicubic'
$x = 12
foreach ($size in 96, 128, 192, 256) { $gs.DrawImage($images[$size], $x, 380, [Math]::Min($size, 256), [Math]::Min($size, 256)); $x += [Math]::Min($size, 256) + 16 }
New-Item -ItemType Directory -Force -Path (Split-Path $OutPreview) | Out-Null
$sheet.Save($OutPreview, [System.Drawing.Imaging.ImageFormat]::Png)

"Wrote $OutIco ($((Get-Item $OutIco).Length) bytes, $($sizes.Count) sizes: $($sizes -join ', '))"
