param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_cursors"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Check([string]$label, [double]$x, [double]$y, [string]$expected) {
    $actual = Cursor-At $x $y
    if ($actual -eq $expected) { $script:passed++ } else { $script:failed += "$label : expected $expected, got $actual" }
    "{0,-58} {1,-9} {2}" -f $label, $actual, $(if ($actual -eq $expected) { 'ok' } else { "WRONG (expected $expected)" })
}
function CheckNow([string]$label, [string]$expected) {
    $actual = Get-CursorName
    if ($actual -eq $expected) { $script:passed++ } else { $script:failed += "$label : expected $expected, got $actual" }
    "{0,-58} {1,-9} {2}" -f $label, $actual, $(if ($actual -eq $expected) { 'ok' } else { "WRONG (expected $expected)" })
}

# Where a handle of the selection box is on the board: the box's middle, its size, its turn (degrees) and the handle's fractions.
function HandlePoint($cx, $cy, $w, $h, $deg, $fx, $fy) {
    $a = $deg * [Math]::PI / 180
    $dx = ($fx - 0.5) * $w; $dy = ($fy - 0.5) * $h
    return @(($cx + $dx * [Math]::Cos($a) - $dy * [Math]::Sin($a)), ($cy + $dx * [Math]::Sin($a) + $dy * [Math]::Cos($a)))
}
$handles = [ordered]@{ TopLeft = @(0, 0); Top = @(0.5, 0); TopRight = @(1, 0); Right = @(1, 0.5); BottomRight = @(1, 1); Bottom = @(0.5, 1); BottomLeft = @(0, 1); Left = @(0, 0.5) }

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\c0.png"
    $o = Find-Pixel "$s\c0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function W([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }
    $empty = W 700 450

    "--- the tools, with the pointer on empty board ---"
    $tools = [ordered]@{ Select = @(125, 'Arrow'); Lasso = @(170, 'Cross'); Pan = @(215, 'Hand'); Pen = @(258, 'Cross'); Pencil = @(302, 'Cross'); Marker = @(347, 'Cross'); Eraser = @(392, 'Cross'); Text = @(436, 'IBeam'); Note = @(480, 'Cross'); Image = @(524, 'Cross') }
    foreach ($name in $tools.Keys) {
        Click-At 50 $tools[$name][0]
        Check "tool $name" $empty[0] $empty[1] $tools[$name][1]
    }
    Click-At 36 662                                                    # the rectangle button under Shapes
    Check 'tool Shapes (rectangle)' $empty[0] $empty[1] 'Cross'

    "--- Space held turns any tool into the hand ---"
    Click-At 50 258                                                    # the pen
    Key-Down 0x20
    Check 'pen with Space held' $empty[0] $empty[1] 'Hand'
    Key-Up 0x20
    Check 'pen after Space is let go' $empty[0] $empty[1] 'Cross'

    "--- Select tool: an object, then its eight handles and the round handle ---"
    Click-At 50 125
    $ellipse = W 525 140
    Check 'over an unselected object' $ellipse[0] $ellipse[1] 'Arrow'
    $c = W 200 150; Click-At $c[0] $c[1]                               # select the rectangle
    Check 'over the selected rectangle' $c[0] $c[1] 'SizeAll'
    Check 'over empty board again' $empty[0] $empty[1] 'Arrow'
    $expectedUpright = @{ TopLeft = 'SizeNWSE'; Top = 'SizeNS'; TopRight = 'SizeNESW'; Right = 'SizeWE'; BottomRight = 'SizeNWSE'; Bottom = 'SizeNS'; BottomLeft = 'SizeNESW'; Left = 'SizeWE' }
    foreach ($h in $handles.Keys) {
        $p = HandlePoint 200 150 204 104 0 $handles[$h][0] $handles[$h][1]; $q = W $p[0] $p[1]
        Check "upright box, $h handle" $q[0] $q[1] $expectedUpright[$h]
    }
    $r = W 200 72; Check 'upright box, round rotation handle' $r[0] $r[1] 'Hand'

    "--- while dragging ---"
    Press-At $c[0] $c[1]; Move-To ($c[0] + 30) ($c[1] + 10); Start-Sleep -Milliseconds 250
    CheckNow 'while moving the rectangle' 'SizeAll'
    Release
    $rect2 = W 230 160                                                  # it moved by (30, 10); its centre is now (230, 160)
    $p = HandlePoint 230 160 204 104 0 1 0.5; $q = W $p[0] $p[1]
    Press-At $q[0] $q[1]; Move-To ($q[0] + 20) $q[1]; Start-Sleep -Milliseconds 250
    CheckNow 'while dragging the right-side handle' 'SizeWE'
    Move-To ($q[0] + 20) ($q[1] + 60); Start-Sleep -Milliseconds 250
    CheckNow '... still, though the pointer has wandered off it' 'SizeWE'
    Release
    Press-At (($ox + 650)) ($oy + 520); Move-To ($ox + 700) ($oy + 560); Start-Sleep -Milliseconds 250
    CheckNow 'while dragging out a selection rectangle' 'Arrow'
    Release

    "--- the Pan tool while panning ---"
    Click-At 50 215
    Press-At $empty[0] $empty[1]; Move-To ($empty[0] + 25) ($empty[1] + 5); Start-Sleep -Milliseconds 250
    CheckNow 'while panning' 'SizeAll'
    Release
    Click-At 50 125
}
finally { Stop-App }

"`n$($script:passed) cursors as expected, $($script:failed.Count) wrong"
$script:failed
