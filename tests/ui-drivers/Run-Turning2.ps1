param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe

function Run-Session([string]$tag, [scriptblock]$actions) {
    $data = "$s\appdata_$tag"
    Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
    try {
        Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
        Save-Capture "$s\${tag}_0.png"
        $o = Find-Pixel "$s\${tag}_0.png" 255 0 255
        $script:ox = $o[0]; $script:oy = $o[1]
        $script:data = $data
        & $actions
    }
    finally { Stop-App }
}
function Snap([string]$name) { Start-Sleep -Milliseconds 1800; Copy-Item "$script:data\autosave.localwhiteboard" "$s\$name.json" -Force; Save-Capture "$s\$name.png" }
function W([double]$wx, [double]$wy) { return @(($script:ox + $wx), ($script:oy + $wy)) }

# ---- session A: resize a turned rectangle along its own sides, then a Shift-snapped turn of the ellipse ----
Run-Session 'A' {
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]                          # select the rectangle
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]                                              # a quarter turn to the right: 90 degrees
    Snap 'a1_turned90'

    # its resize handle is at the turned bottom-right corner of the padded box: board point (148, 252)
    $hx = 148; $hy = 252
    $pts = @(); foreach ($k in 0..6) { $f = $k / 6.0; $pts += , (W ($hx - 30 * $f) ($hy + 60 * $f)) }     # 60 along its own width (down the screen), 30 along its own height (left)
    Drag-Through $pts
    Snap 'a2_resized_turned'

    # Shift-turn the ellipse: select it, then drag its round handle to about 22 degrees from straight up
    $e = W 525 140; Click-At $e[0] $e[1]
    Start-Sleep -Milliseconds 700
    $pts = @(); foreach ($deg in 0, 6, 12, 18, 22) { $a = $deg * [Math]::PI / 180; $pts += , (W (525 + 70 * [Math]::Sin($a)) (140 - 70 * [Math]::Cos($a))) }
    Key-Down $VK_SHIFT
    try { Drag-Through $pts } finally { Key-Up $VK_SHIFT }
    Snap 'a3_shift_snapped'
}

# ---- session B: turn two objects together about the middle of their shared box ----
Run-Session 'B' {
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]                          # the rectangle
    Start-Sleep -Milliseconds 700
    $e = W 525 140
    Key-Down $VK_SHIFT
    try { Click-At $e[0] $e[1] } finally { Key-Up $VK_SHIFT }     # Shift-click adds the ellipse
    Snap 'b1_both_selected'
    # the shared box is x 98..602, y 98..202, so its round handle is at (350, 70); a quarter turn puts it at (430, 150)
    $pts = @(); foreach ($deg in 0, 15, 30, 45, 60, 75, 90) { $a = $deg * [Math]::PI / 180; $pts += , (W (350 + 80 * [Math]::Sin($a)) (150 - 80 * [Math]::Cos($a))) }
    Drag-Through $pts
    Snap 'b2_group_turned'
}
