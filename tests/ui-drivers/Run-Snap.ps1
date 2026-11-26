param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-78} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function OnGrid([double]$v) { $r = [Math]::Abs($v) % 40; return [Math]::Min($r, 40 - $r) -lt 0.05 }
function Near([double]$a, [double]$b, [double]$by = 1.5) { return [Math]::Abs($a - $b) -le $by }

function Run-Session([string]$tag, [string]$board, [scriptblock]$actions) {
    $script:data = "$s\appdata_$tag"
    Remove-Item -Recurse -Force $script:data -ErrorAction SilentlyContinue
    try {
        Start-App -Exe $exe -BoardFile $board -DataFolder $script:data | Out-Null
        Save-Capture "$s\${tag}_0.png"
        $o = Find-Pixel "$s\${tag}_0.png" 255 0 255
        $script:ox = $o[0]; $script:oy = $o[1]
        & $actions
    }
    finally { Stop-App }
}
function Whole { Start-Sleep -Milliseconds 1700; return Get-Content "$script:data\autosave.localwhiteboard" -Raw | ConvertFrom-Json }
function LastShape { return (Whole).objs | Where-Object { $_.type -eq 'shape' } | Select-Object -Last 1 }
function FirstRect { return (Whole).objs | Where-Object { $_.kind -eq 'rect' } | Select-Object -First 1 }
function W([double]$wx, [double]$wy) { return @(($script:ox + $wx), ($script:oy + $wy)) }
# A drag from one board point to another, in nine steps, as the list of image points Drag-Through wants.
function Path([double]$x1, [double]$y1, [double]$x2, [double]$y2) {
    $pts = @(); foreach ($k in 0..8) { $f = $k / 8.0; $pts += , (W ($x1 + ($x2 - $x1) * $f) ($y1 + ($y2 - $y1) * $f)) }
    return , $pts
}
$VK_G = 0x47; $VK_Z = 0x5A
function ToolRectangle { Click-At 36 662 }                       # the rectangle under Shapes
function ToolText { Click-At 50 436 }
function ToolNote { Click-At 50 480 }
function ToolPen { Click-At 50 258 }
function ToolSelect { Click-At 50 125 }

# The board is the one the drive scripts use: a magenta note at the origin, a red rectangle (100,100)-(300,200), a green ellipse, some text.
Run-Session 'snap' "$s\drive.localwhiteboard" {
    "--- before snap is turned on, drawing is free ---"
    ToolRectangle
    Drag-Through (Path 113 427 251 488)
    $r = LastShape
    Expect 'a rectangle drawn with snap off keeps exactly where it was drawn' ((Near $r.x1 113) -and (Near $r.y1 427) -and (Near $r.x2 251) -and (Near $r.y2 488)) "($($r.x1), $($r.y1)) to ($($r.x2), $($r.y2))"
    Expect 'and the file has no snap setting' ($null -eq (Whole).snap) ''
    Chord $VK_CONTROL $VK_Z

    "--- G turns snap on ---"
    Key-Down $VK_G; Key-Up $VK_G
    Expect 'G puts snap in the file' ((Whole).snap -eq $true) "snap = $((Whole).snap)"
    Save-Capture "$s\snap_on.png"

    "--- drawing a shape: both ends go on the grid ---"
    ToolRectangle
    Drag-Through (Path 113 127 251 188)
    $r = LastShape
    Expect 'a rectangle drawn from (113,127) to (251,188) is (120,120) to (240,200)' ($r.x1 -eq 120 -and $r.y1 -eq 120 -and $r.x2 -eq 240 -and $r.y2 -eq 200) "($($r.x1), $($r.y1)) to ($($r.x2), $($r.y2))"
    Chord $VK_CONTROL $VK_Z
    Key-Down 0x10
    try { Drag-Through (Path 113 127 251 160) } finally { Key-Up 0x10 }
    $r = LastShape
    Expect 'with Shift it is a square, and still on the grid' ((OnGrid $r.x2) -and (OnGrid $r.y2) -and [Math]::Abs(($r.x2 - $r.x1) - ($r.y2 - $r.y1)) -lt 0.01) "($($r.x1), $($r.y1)) to ($($r.x2), $($r.y2))"
    Chord $VK_CONTROL $VK_Z

    "--- moving: the selection's top-left goes to a grid point ---"
    ToolSelect
    $c = W 200 150; Click-At $c[0] $c[1]                                     # the red rectangle: (100,100)-(300,200), line width 4
    Start-Sleep -Milliseconds 600
    Drag-Through (Path 200 150 253 191)                                      # by (53, 41): its corner would be (153, 141)
    $rect = FirstRect
    Expect 'the rectangle moved so its top-left edge is on the grid: (160,160)' ((Near $rect.x1 160 0.1) -and (Near $rect.y1 160 0.1)) "($($rect.x1), $($rect.y1)) to ($($rect.x2), $($rect.y2))"
    Expect 'it kept its size' ((Near ($rect.x2 - $rect.x1) 200 0.1) -and (Near ($rect.y2 - $rect.y1) 100 0.1)) "$($rect.x2 - $rect.x1) x $($rect.y2 - $rect.y1)"

    "--- resizing: the dragged corner and side go on the grid ---"
    # now (160,160)-(360,260). Its bottom-right handle is 2 outside the corner (the line is 4 wide).
    Drag-Through (Path 362 262 387 291)
    $rect = FirstRect
    Expect 'the bottom-right corner is on the grid after pulling the corner handle' ((OnGrid $rect.x2) -and (OnGrid $rect.y2) -and (Near $rect.x1 160 0.1)) "corner at ($($rect.x2), $($rect.y2))"
    $yBefore = $rect.y2
    $right = @(($rect.x2 + 2), (($rect.y1 + $rect.y2) / 2))
    Drag-Through (Path $right[0] $right[1] ($right[0] + 33) ($right[1] + 25))
    $rect = FirstRect
    Expect 'a side handle snaps along its own direction only: right edge on the grid, bottom unmoved' ((OnGrid $rect.x2) -and (Near $rect.y2 $yBefore 0.1)) "right edge $($rect.x2), bottom $($rect.y2) (was $yBefore)"

    "--- placing text and a note, and a pen stroke that must stay free ---"
    ToolText
    $t = W 333 511; Click-At $t[0] $t[1]
    Type-Keys 'S'; Type-Keys '{ESC}'
    $text = (Whole).objs | Where-Object { $_.type -eq 'text' -and $_.text -eq 'S' } | Select-Object -First 1
    Expect 'a new text starts with its top-left on the grid: (320,520)' ($null -ne $text -and $text.x -eq 320 -and $text.y -eq 520) "($($text.x), $($text.y))"
    ToolNote
    $n = W 710 405; Click-At $n[0] $n[1]                                     # centred on the click: its corner would be (620, 315)
    Type-Keys 'n'; Type-Keys '{ESC}'
    $note = (Whole).objs | Where-Object { $_.type -eq 'note' -and $_.w -eq 180 } | Select-Object -First 1
    Expect 'a new note has its top-left corner on the grid: (640,320)' ($null -ne $note -and $note.x -eq 640 -and $note.y -eq 320) "($($note.x), $($note.y))"
    ToolPen
    Drag-Through (Path 700 100 733 141)
    $stroke = (Whole).objs | Where-Object { $_.type -eq 'stroke' } | Select-Object -Last 1
    $first = $stroke.pts[0]
    Expect 'a pen stroke is NOT snapped: it starts where the pen went down' ((Near $first[0] 700 2) -and (Near $first[1] 100 2) -and -not (OnGrid $first[0])) "first point ($($first[0]), $($first[1]))"

    "--- the toolbar button ---"
    Click-At $UI.SnapToggle[0] $UI.SnapToggle[1]
    Expect 'the button turns snap off: no snap setting in the file' ($null -eq (Whole).snap) "snap = $((Whole).snap)"
    ToolRectangle
    Drag-Through (Path 513 227 651 288)
    $r = LastShape
    Expect 'and shapes are free again' ((Near $r.x1 513) -and (Near $r.y1 227)) "($($r.x1), $($r.y1))"
    Click-At $UI.SnapToggle[0] $UI.SnapToggle[1]
    Expect 'the button turns it on again' ((Whole).snap -eq $true) "snap = $((Whole).snap)"

    "--- the Dark button, now after the Snap button ---"
    Click-At $UI.DarkToggle[0] $UI.DarkToggle[1]
    Expect 'the Dark button (now next to Snap) turns the dark board on' ((Whole).dark -eq $true -and (Whole).snap -eq $true) "dark = $((Whole).dark), snap = $((Whole).snap)"
    Save-Capture "$s\snap_dark.png"
    Click-At $UI.DarkToggle[0] $UI.DarkToggle[1]
    Expect 'and off again, leaving snap as it was' ((Whole).dark -eq $false -and (Whole).snap -eq $true) "dark = $((Whole).dark), snap = $((Whole).snap)"
}

"--- a board saved with snap on opens with it on ---"
$j = Get-Content "$s\drive.localwhiteboard" -Raw | ConvertFrom-Json
$j | Add-Member -NotePropertyName snap -NotePropertyValue $true
$j | ConvertTo-Json -Depth 30 | Set-Content "$s\drive_snap.localwhiteboard" -Encoding UTF8
Run-Session 'snap2' "$s\drive_snap.localwhiteboard" {
    ToolRectangle
    Drag-Through (Path 513 427 651 488)
    $r = LastShape
    Expect 'with no toggling at all, a rectangle drawn on that board snaps' ((OnGrid $r.x1) -and (OnGrid $r.y1) -and (OnGrid $r.x2) -and (OnGrid $r.y2)) "($($r.x1), $($r.y1)) to ($($r.x2), $($r.y2))"
    Expect 'and the setting is kept when it is saved again' ((Whole).snap -eq $true) "snap = $((Whole).snap)"
}

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
