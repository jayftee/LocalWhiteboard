param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_cursors2"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Check([string]$label, [double]$x, [double]$y, [string]$expected) {
    $actual = Cursor-At $x $y
    if ($actual -eq $expected) { $script:passed++ } else { $script:failed += "$label : expected $expected, got $actual" }
    "{0,-58} {1,-9} {2}" -f $label, $actual, $(if ($actual -eq $expected) { 'ok' } else { "WRONG (expected $expected)" })
}
function HandlePoint($cx, $cy, $w, $h, $deg, $fx, $fy) {
    $a = $deg * [Math]::PI / 180
    $dx = ($fx - 0.5) * $w; $dy = ($fy - 0.5) * $h
    return @(($cx + $dx * [Math]::Cos($a) - $dy * [Math]::Sin($a)), ($cy + $dx * [Math]::Sin($a) + $dy * [Math]::Cos($a)))
}
$handles = [ordered]@{ TopLeft = @(0, 0); Top = @(0.5, 0); TopRight = @(1, 0); Right = @(1, 0.5); BottomRight = @(1, 1); Bottom = @(0.5, 1); BottomLeft = @(0, 1); Left = @(0, 0.5) }

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\k0.png"
    $o = Find-Pixel "$s\k0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function W([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }

    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]                               # select the rectangle (box 204 x 104 about (200, 150))
    Start-Sleep -Milliseconds 700

    # turn it an eighth of a turn with the round handle
    $pts = @(, (W 200 72))                                                              # the comma keeps the point from being flattened into the list
    foreach ($deg in 5, 10, 15, 20, 25, 30, 35, 40, 45) { $a = $deg * [Math]::PI / 180; $pts += , (W (200 + 78 * [Math]::Sin($a)) (150 - 78 * [Math]::Cos($a))) }
    Drag-Through $pts
    Start-Sleep -Milliseconds 700

    "--- the box turned 45 degrees: each cursor follows its handle's direction on the screen ---"
    $at45 = @{ TopLeft = 'SizeNS'; Top = 'SizeNESW'; TopRight = 'SizeWE'; Right = 'SizeNWSE'; BottomRight = 'SizeNS'; Bottom = 'SizeNESW'; BottomLeft = 'SizeWE'; Left = 'SizeNWSE' }
    foreach ($h in $handles.Keys) {
        $p = HandlePoint 200 150 204 104 45 $handles[$h][0] $handles[$h][1]; $q = W $p[0] $p[1]
        Check "turned 45, $h handle" $q[0] $q[1] $at45[$h]
    }
    $stem = HandlePoint 200 150 204 104 45 0.5 0
    $a = 45 * [Math]::PI / 180
    $q = W ($stem[0] + 28 * [Math]::Sin($a)) ($stem[1] - 28 * [Math]::Cos($a))      # 28 beyond the top edge, along the box's own up
    Check 'turned 45, round rotation handle' $q[0] $q[1] 'Hand'
    $end = W (200 + 0.7071 * 80) (150 + 0.7071 * 80)                                  # on the turned rectangle, outside the upright box
    Check 'over the turned rectangle beyond its old outline' $end[0] $end[1] 'SizeAll'
    $old = W 295 105                                                                  # in the old upright rectangle's corner, now empty
    Check 'over the corner the rectangle no longer fills' $old[0] $old[1] 'Arrow'

    "--- a quarter turn more (135 degrees) ---"
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]
    Start-Sleep -Milliseconds 700
    $at135 = @{ TopLeft = 'SizeWE'; Top = 'SizeNWSE'; TopRight = 'SizeNS'; Right = 'SizeNESW'; BottomRight = 'SizeWE'; Bottom = 'SizeNWSE'; BottomLeft = 'SizeNS'; Left = 'SizeNESW' }
    foreach ($h in $handles.Keys) {
        $p = HandlePoint 200 150 204 104 135 $handles[$h][0] $handles[$h][1]; $q = W $p[0] $p[1]
        Check "turned 135, $h handle" $q[0] $q[1] $at135[$h]
    }

    "--- the ruler ---"
    Click-At 50 565                                                                     # the ruler button
    Click-At 700 700                                                                    # take the pointer off the button and deselect
    # The ruler is placed at the middle of the canvas: half the window across, and half the way down below the 31 pixel title bar
    # (8 pixel borders), which is the same offset the board's own origin showed in the first capture.
    Save-Capture "$s\k1_ruler.png"
    $img = [System.Drawing.Image]::FromFile("$s\k1_ruler.png")
    $rcx = $img.Width / 2; $rcy = 31 + ($img.Height - 31 - 8) / 2
    $img.Dispose()
    "ruler expected at ($rcx, $rcy)"
    $handleX = $rcx + 450 + 20
    Click-At 50 125
    Check 'Select tool over the ruler body' $rcx $rcy 'SizeAll'
    Check 'Select tool over the ruler turning handle' $handleX $rcy 'Hand'
    Click-At 50 258                                                                     # the pen
    Check 'pen over the ruler body, away from the edge' $rcx $rcy 'SizeAll'
    Check 'pen at the ruler edge, where it starts a straight line' $rcx ($rcy - 34) 'Cross'
    Check 'pen over the ruler turning handle' $handleX $rcy 'Hand'
    Click-At 50 215                                                                     # the Pan tool
    Check 'Pan tool over the ruler body (the ruler is ignored)' $rcx $rcy 'Hand'
    Click-At 50 392                                                                     # the eraser
    Check 'eraser over the ruler body (the ruler is ignored)' $rcx $rcy 'Cross'
    Click-At 50 258
    Press-At $rcx $rcy; Move-To ($rcx + 40) ($rcy + 40); Start-Sleep -Milliseconds 250
    $moving = Get-CursorName; "{0,-58} {1}" -f 'while moving the ruler', $moving
    if ($moving -eq 'SizeAll') { $script:passed++ } else { $script:failed += "while moving the ruler: expected SizeAll, got $moving" }
    Release
    $rcx += 40; $rcy += 40
    Press-At ($rcx + 470) $rcy; Move-To ($rcx + 470) ($rcy + 60); Start-Sleep -Milliseconds 250
    $turning = Get-CursorName; "{0,-58} {1}" -f 'while turning the ruler', $turning
    if ($turning -eq 'Hand') { $script:passed++ } else { $script:failed += "while turning the ruler: expected Hand, got $turning" }
    Release
}
finally { Stop-App }

"`n$($script:passed) cursors as expected, $($script:failed.Count) wrong"
$script:failed
