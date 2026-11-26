param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$data = "$s\appdata_drive2"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

function Snapshot([string]$name) {
    Start-Sleep -Milliseconds 1800                      # the autosave is written 0.9 s after the last change
    Copy-Item "$data\autosave.localwhiteboard" "$s\$name.json" -Force
    Save-Capture "$s\$name.png"
}

try {
    Start-App -Exe (Resolve-AppExe $Exe) -BoardFile "$s\drive.localwhiteboard" -DataFolder $data
    Save-Capture "$s\t0.png"
    $o = Find-Pixel "$s\t0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function P([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }      # a board point as an image point (zoom 100%)

    Click-At 50 125                                     # Select tool
    $c = P 200 150; Click-At $c[0] $c[1]                # select the rectangle

    # 1. drag the round handle (above the middle of the top edge) a clockwise eighth of a turn about the middle
    $h = P 200 72
    $pts = @(, $h)
    foreach ($deg in 5, 10, 15, 20, 25, 30, 35, 40, 45) {
        $a = $deg * [Math]::PI / 180
        $pts += , @(($ox + 200 + 78 * [Math]::Sin($a)), ($oy + 150 - 78 * [Math]::Cos($a)))
    }
    Drag-Through $pts
    Snapshot 't1_dragged45'

    # 2. the quarter-turn-right button
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]
    Snapshot 't2_button_right'

    # 3. undo twice: both turns go, one step each
    Chord $VK_CONTROL $VK_Z
    Snapshot 't3_undo_one'
    Chord $VK_CONTROL $VK_Z
    Snapshot 't4_undo_two'
}
finally { Stop-App }
