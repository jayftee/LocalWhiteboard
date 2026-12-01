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
        $script:ox = $o[0]; $script:oy = $o[1]; $script:data = $data
        & $actions
    }
    finally { Stop-App }
}
function Snap([string]$name) { Start-Sleep -Milliseconds 1800; Copy-Item "$script:data\autosave.localwhiteboard" "$s\$name.json" -Force; Save-Capture "$s\$name.png" }
function W([double]$wx, [double]$wy) { return @(($script:ox + $wx), ($script:oy + $wy)) }
# Drag a handle from a board point by (dx, dy) in a few steps.
function Pull([double]$wx, [double]$wy, [double]$dx, [double]$dy) {
    $pts = @(); foreach ($k in 0..6) { $f = $k / 6.0; $pts += , (W ($wx + $dx * $f) ($wy + $dy * $f)) }
    Drag-Through $pts
}

# Expected (rectangle drawn from 100,100 to 300,200; its box is two units bigger on every side for the line width):
#   after each pull:  x1,y1 - x2,y2
#   right  side +60 :  100,100 - 360,200      left  side -40 :   60,100 - 360,200
#   bottom side +50 :   60,100 - 360,250      top   side -30 :   60, 70 - 360,250
#   top-left (+20,+10): 80, 80 - 360,250      bottom-right (+40,+30): 80, 80 - 400,280
Run-Session 'H1' {
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]
    Start-Sleep -Milliseconds 700
    Save-Capture "$s\H1_selected.png"
    Pull 302 150  60   0;  Snap 'h1_right'
    Pull  98 150 -40   0;  Snap 'h2_left'
    Pull 210 202   0  50;  Snap 'h3_bottom'
    Pull 210  98   0 -30;  Snap 'h4_top'
    Pull  58  68  20  10;  Snap 'h5_topleft'
    Pull 362 252  40  30;  Snap 'h6_bottomright'
}

# A side handle on a turned rectangle: a quarter turn puts its top side on the right, at board point (252, 150).
# Pulling it 30 further out should give a frame 200 wide and 130 tall, still turned 90 degrees, with its middle at (215, 150).
Run-Session 'H2' {
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]                                   # a quarter turn to the right
    Start-Sleep -Milliseconds 700
    Pull 252 150 30 0
    Snap 'h7_turned_top'
}

# A side handle with two objects selected: the rectangle and the ellipse together have the box x 98..602, y 98..202.
# Pulling the right side out by 50 should stretch both along x only (y values unchanged).
Run-Session 'H3' {
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]
    Start-Sleep -Milliseconds 700
    $e = W 525 140
    Key-Down $VK_SHIFT
    try { Click-At $e[0] $e[1] } finally { Key-Up $VK_SHIFT }
    Start-Sleep -Milliseconds 700
    Save-Capture "$s\H3_both.png"
    Pull 602 150 50 0
    Snap 'h8_group_right'
}
