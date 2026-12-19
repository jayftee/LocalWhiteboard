param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
# Connectors in the real app: multi-lines are drawn click by click (ended with a double-click and Enter, taken back with
# Backspace, dropped with Escape); two boxes are drawn and linked anchor to anchor by a multi-arrow, whose nodes are added with
# Alt+click, dragged (with Shift for right angles) and removed with Ctrl+Alt+click; an end is dragged off its anchor and back;
# a box is moved and deleted; the diagram is duplicated, saved with Ctrl+S, checked in the saved file and opened again.
# Makes its own board (a magenta note at the origin). Each check's label says what is expected.
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
$s = (Resolve-Path $s).Path
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_connectors"; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
$reopenedData = "$s\appdata_connectors_reopened"; Remove-Item -Recurse -Force $reopenedData -ErrorAction SilentlyContinue
$boardFile = "$s\connectors.localwhiteboard"
@{ format = 'local-whiteboard'; version = 1; assets = @{}; view = @{ tx = 120; ty = 150; s = 1.0 }; bg = 'dots'; dark = $false
    objs = @(@{ type = 'note'; x = 0; y = 0; w = 40; h = 40; color = '#ff00ff'; text = ''; size = 18 }) } |
    ConvertTo-Json -Depth 5 | Set-Content $boardFile
$VK_ALT = 0x12; $VK_D = 0x44; $VK_S = 0x53; $VK_Y = 0x59

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-84} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Read-Board([string]$file) { return (Get-Content $file -Raw | ConvertFrom-Json) }
function Board { Start-Sleep -Milliseconds 1700; return (Read-Board "$script:dataNow\autosave.localwhiteboard") }
function MultiLines([object]$board) { return @($board.objs | Where-Object { $_.kind -eq 'multiline' }) }
function Arrows([object]$board) { return @($board.objs | Where-Object { $_.kind -eq 'multiarrow' }) }
function Arrow([object]$board) { return @(Arrows $board)[0] }
function Boxes([object]$board) { return @($board.objs | Where-Object { $_.kind -eq 'rect' }) }
function MiddleNodes([object]$arrow) { return @($arrow.pts | Where-Object { $_ }) }
# The middle of a side of a box, which is where its anchor on that side is.
function AnchorOf([object]$box, [string]$at) {
    $middleX = ($box.x1 + $box.x2) / 2; $middleY = ($box.y1 + $box.y2) / 2
    switch ($at) {
        'left' { return @([Math]::Min($box.x1, $box.x2), $middleY) }
        'right' { return @([Math]::Max($box.x1, $box.x2), $middleY) }
        'top' { return @($middleX, [Math]::Min($box.y1, $box.y2)) }
        'bottom' { return @($middleX, [Math]::Max($box.y1, $box.y2)) }
    }
}
function Near([double]$a, [double]$b, [double]$within = 0.01) { return [Math]::Abs($a - $b) -le $within }
function OnSpot([double]$x, [double]$y, $point, [double]$within = 0.01) { return (Near $x $point[0] $within) -and (Near $y $point[1] $within) }
# Whether an end of the arrow is attached to a box on a side, and lies on that anchor.
function Attached([object]$arrow, [string]$end, [object]$box, [string]$at) {
    $attachment = $arrow.$end
    $place = if ($end -eq 'from') { @($arrow.x1, $arrow.y1) } else { @($arrow.x2, $arrow.y2) }
    return $attachment -and $attachment.id -eq $box.id -and $attachment.at -eq $at -and (At $place[0] $place[1] (AnchorOf $box $at))
}
function NodeText([object]$arrow) { return (@(MiddleNodes $arrow | ForEach-Object { "$($_[0]),$($_[1])" }) -join ' ') }
function Path([object]$arrow) {
    $nodes = "$($arrow.x1),$($arrow.y1)", (NodeText $arrow), "$($arrow.x2),$($arrow.y2)"
    return (@($nodes | Where-Object { $_ }) -join ' ')
}
function Invoke-WithKey([byte]$vk, [scriptblock]$action) { Key-Down $vk; try { & $action } finally { Key-Up $vk } }
function Invoke-WithCtrlAlt([scriptblock]$action) { Key-Down $VK_CONTROL; Key-Down $VK_ALT; try { & $action } finally { Key-Up $VK_ALT; Key-Up $VK_CONTROL } }
function Open-Board([string]$folder) {
    $script:dataNow = $folder
    Start-App -Exe $exe -BoardFile $boardFile -DataFolder $folder | Out-Null
    Save-Capture "$s\c_origin.png"; $script:origin = Find-Pixel "$s\c_origin.png" 255 0 255
}
function W([double]$wx, [double]$wy) { return @(($script:origin[0] + $wx), ($script:origin[1] + $wy)) }
function ClickW([double]$wx, [double]$wy) { $at = W $wx $wy; Click-At $at[0] $at[1] }
# A drag through board points.
function DragW([double[][]]$points) { Drag-Through @($points | ForEach-Object { , (W $_[0] $_[1]) }) }
# The box of the pixels of a colour within some board units of a board point, in a capture; $null if there are none.
function Find-Near([string]$png, [double]$wx, [double]$wy, [int]$reach, [int[]]$rgb) {
    $at = W $wx $wy
    return Find-ColourBoxIn $png $rgb[0] $rgb[1] $rgb[2] 40 ([int]$at[0] - $reach) ([int]$at[1] - $reach) ([int]$at[0] + $reach + 1) ([int]$at[1] + $reach + 1)
}

try {
    Open-Board $data

    "--- a multi-line is drawn click by click ---"
    Type-Keys 's'
    Press-Named 'Multi-line'
    $ink = @(27, 27, 27)
    ClickW 100 250
    ClickW 200 250
    ClickW 200 330
    ClickW 300 330
    $at = W 420 330; Move-To $at[0] $at[1]
    Start-Sleep -Milliseconds 400
    Save-Capture "$s\c0_clicking.png"
    Expect 'between clicks the last segment reaches the pointer' ($null -ne (Find-Near "$s\c0_clicking.png" 360 330 6 $ink)) ''
    Expect 'nothing is on the board until the line ends' (@(MultiLines (Board)).Count -eq 0) ''
    Type-Keys '{BACKSPACE}'
    $at = W 320 280; DoubleClick-At $at[0] $at[1]
    $lines = MultiLines (Board)
    Expect 'Backspace takes back a node, and a double-click places the last and ends the line' ($lines.Count -eq 1 -and (Path $lines[0]) -eq '100,250 200,250 200,330 320,280') "$($lines.Count) line(s): $(if ($lines.Count) { Path $lines[0] })"
    $at = W 450 280; Move-To $at[0] $at[1]
    Start-Sleep -Milliseconds 400
    Save-Capture "$s\c0_after.png"
    Expect 'once it has ended nothing follows the pointer' ($null -eq (Find-Near "$s\c0_after.png" 385 280 6 $ink)) ''
    Chord $VK_CONTROL $VK_Z
    Expect 'one undo removes the whole line' (@(MultiLines (Board)).Count -eq 0) ''
    ClickW 100 280
    ClickW 200 280
    Type-Keys '{ENTER}'
    $lines = MultiLines (Board)
    Expect 'Enter ends the line at the last node placed' ($lines.Count -eq 1 -and (Path $lines[0]) -eq '100,280 200,280') "$($lines.Count) line(s)"
    Chord $VK_CONTROL $VK_Z
    ClickW 100 280
    ClickW 200 280
    Type-Keys '{ESC}'
    Type-Keys '{ENTER}'
    Expect 'Escape drops the whole line' (@(MultiLines (Board)).Count -eq 0) ''

    "--- two boxes are drawn and linked anchor to anchor ---"
    Type-Keys 's'
    Press-Named 'Rectangle'
    DragW @(@(100, 100), @(160, 140), @(220, 180))
    DragW @(@(500, 300), @(560, 340), @(620, 380))
    Press-Named 'Multi-arrow'
    $from = W 224 143; Press-At $from[0] $from[1]
    Start-Sleep -Milliseconds 400
    Save-Capture "$s\c1_start.png"
    Release
    foreach ($point in @(@(360, 240), @(496, 337))) { $at = W $point[0] $point[1]; Move-To $at[0] $at[1] }
    Start-Sleep -Milliseconds 400
    Save-Capture "$s\c1_drawing.png"
    ClickW 496 337
    $board = Board
    $a, $b = Boxes $board
    Expect 'two boxes and one multi-arrow are on the board' (@(Boxes $board).Count -eq 2 -and @(Arrows $board).Count -eq 1) "$(@($board.objs).Count) objects"
    foreach ($anchor in @(@('start', (AnchorOf $a 'right'), 'c1_start'), @('end', (AnchorOf $b 'left'), 'c1_drawing'))) {
        $mark = Find-Near "$s\$($anchor[2]).png" $anchor[1][0] $anchor[1][1] 9 @(37, 99, 235)
        $width = if ($mark) { $mark[2] - $mark[0] + 1 } else { 0 }
        Expect "while drawing, the anchor under the $($anchor[0]) is highlighted" ($width -ge 10) "$width px of selection blue across"
    }
    $arrow = Arrow $board
    Expect 'the start is attached to the right side of the first box' (Attached $arrow 'from' $a 'right') (Path $arrow)
    Expect 'the end is attached to the left side of the second box' (Attached $arrow 'to' $b 'left') (Path $arrow)

    "--- Alt+click adds a node; a node is dragged; Shift holds right angles ---"
    Type-Keys 'v'
    ClickW 360 240
    Invoke-WithKey $VK_ALT { ClickW 360 240 }
    $arrow = Arrow (Board)
    Expect 'Alt+click on the segment adds a node there' (@(MiddleNodes $arrow).Count -eq 1 -and (OnSpot @(MiddleNodes $arrow)[0][0] @(MiddleNodes $arrow)[0][1] @(360, 240) 2)) (Path $arrow)
    DragW @(@(360, 240), @(360, 190), @(360, 140))
    $arrow = Arrow (Board)
    Expect 'dragging the node moves it alone' ((OnSpot @(MiddleNodes $arrow)[0][0] @(MiddleNodes $arrow)[0][1] @(360, 140) 2) -and (Attached $arrow 'from' $a 'right') -and (Attached $arrow 'to' $b 'left')) (Path $arrow)
    Invoke-WithKey $VK_ALT { ClickW 430 240 }
    $arrow = Arrow (Board)
    Expect 'Alt+click on the second segment adds a second node' (@(MiddleNodes $arrow).Count -eq 2) (Path $arrow)
    Invoke-WithKey $VK_SHIFT { DragW @(@(430, 240), @(400, 290), @(370, 330)) }
    $arrow = Arrow (Board)
    $first, $second = MiddleNodes $arrow
    Expect 'Shift+drag puts the node where one segment is upright and the other level' (@(MiddleNodes $arrow).Count -eq 2 -and (Near $second[0] $first[0]) -and (Near $second[1] $arrow.y2)) (Path $arrow)

    "--- Ctrl+Alt+click removes a node, and only a node between the ends ---"
    $staircase = Path $arrow
    Invoke-WithKey $VK_ALT { ClickW 360 240 }
    Expect 'Alt+click on the upright segment adds a third node' (@(MiddleNodes (Arrow (Board))).Count -eq 3) (Path (Arrow (Board)))
    $stepped = Path (Arrow (Board))
    Invoke-WithCtrlAlt { ClickW 220 140 }
    Expect 'Ctrl+Alt+click on an end removes nothing' ((Path (Arrow (Board))) -eq $stepped) (Path (Arrow (Board)))
    Invoke-WithCtrlAlt { ClickW 290 140 }
    Expect 'Ctrl+Alt+click on a segment does nothing' ((Path (Arrow (Board))) -eq $stepped) (Path (Arrow (Board)))
    Invoke-WithCtrlAlt { ClickW 360 240 }
    $arrow = Arrow (Board)
    Expect 'Ctrl+Alt+click on the middle node removes it and joins its neighbours' ((Path $arrow) -eq $staircase) (Path $arrow)
    Chord $VK_CONTROL $VK_Z
    Expect 'one undo brings the node back' ((Path (Arrow (Board))) -eq $stepped) (Path (Arrow (Board)))
    Chord $VK_CONTROL $VK_Y
    Expect 'redo removes it again' (@(MiddleNodes (Arrow (Board))).Count -eq 2) (Path (Arrow (Board)))

    "--- an end is dragged off its anchor and back on ---"
    DragW @(@(500, 340), @(470, 390), @(450, 420))
    $arrow = Arrow (Board)
    Expect 'dragging the end away from every anchor detaches it' ($null -eq $arrow.to -and (OnSpot $arrow.x2 $arrow.y2 @(450, 420) 2)) (Path $arrow)
    DragW @(@(450, 420), @(480, 380), @(496, 337))
    $arrow = Arrow (Board)
    Expect 'dragging it back near the anchor attaches it again' (Attached $arrow 'to' $b 'left') (Path $arrow)
    DragW @(@(500, 340), @(530, 310), @(562, 298))
    Expect 'dragging it onto another anchor moves it there' (Attached (Arrow (Board)) 'to' $b 'top') (Path (Arrow (Board)))
    Chord $VK_CONTROL $VK_Z
    $arrow = Arrow (Board)
    $nodes = NodeText $arrow
    $ink = @([int]"0x$($arrow.color.Substring(1, 2))", [int]"0x$($arrow.color.Substring(3, 2))", [int]"0x$($arrow.color.Substring(5, 2))")

    "--- a box is moved: the end follows, live, and the nodes stay ---"
    Type-Keys '{ESC}'
    $from = W 530 300; Press-At $from[0] $from[1]
    foreach ($down in 330, 360) { $at = W 530 $down; Move-To $at[0] $at[1] }
    Start-Sleep -Milliseconds 400
    Save-Capture "$s\c2_moving.png"
    Release
    # The last segment now runs from (360, 340) down to (500, 400).
    Expect 'while the box is dragged the line is already drawn to its new anchor' ($null -ne (Find-Near "$s\c2_moving.png" 430 370 6 $ink)) ''
    $board = Board
    $a, $b = Boxes $board
    $arrow = Arrow $board
    Expect 'the box moved 60 down' (Near $b.y1 360 2) "y1 $($b.y1)"
    Expect 'the end went with it and both ends are still attached' ((Attached $arrow 'from' $a 'right') -and (Attached $arrow 'to' $b 'left')) (Path $arrow)
    Expect 'the nodes stayed where they were' ((NodeText $arrow) -eq $nodes) (Path $arrow)

    "--- the marquee picks the line by its path ---"
    Type-Keys '{ESC}'
    DragW @(@(410, 170), @(450, 200), @(480, 240))
    Type-Keys '{DEL}'
    Expect 'a marquee inside the bounds, clear of the path, picks nothing' (@(Arrows (Board)).Count -eq 1) ''
    DragW @(@(270, 110), @(290, 140), @(310, 170))
    Type-Keys '{DEL}'
    Expect 'a marquee over a segment picks the line' (@(Arrows (Board)).Count -eq 0) ''
    Chord $VK_CONTROL $VK_Z

    "--- deleting a box leaves the line, detached ---"
    ClickW 130 100
    Type-Keys '{DEL}'
    $board = Board
    $arrow = Arrow $board
    Expect 'the line stays where it was with its start detached' (@(Boxes $board).Count -eq 1 -and $null -eq $arrow.from -and $null -ne $arrow.to -and (OnSpot $arrow.x1 $arrow.y1 (AnchorOf $a 'right'))) (Path $arrow)
    Chord $VK_CONTROL $VK_Z
    Expect 'undo brings the box back, attached' (Attached (Arrow (Board)) 'from' $a 'right') ''

    "--- the diagram is duplicated, and the copy is attached to itself ---"
    Chord $VK_CONTROL $VK_A
    Chord $VK_CONTROL $VK_D
    $board = Board
    $boxes = Boxes $board
    $arrows = Arrows $board
    Expect 'Ctrl+D copies both boxes and the line' ($boxes.Count -eq 4 -and $arrows.Count -eq 2) "$($boxes.Count) boxes, $($arrows.Count) line(s)"
    Expect 'the copy of the line is attached to the copies of the boxes' ((Attached $arrows[1] 'from' $boxes[2] 'right') -and (Attached $arrows[1] 'to' $boxes[3] 'left')) (Path $arrows[1])
    Expect 'the original is still attached to the original boxes' ((Attached $arrows[0] 'from' $boxes[0] 'right') -and (Attached $arrows[0] 'to' $boxes[1] 'left')) (Path $arrows[0])

    "--- the board is saved, and opened again ---"
    Type-Keys '{ESC}'
    Chord $VK_CONTROL $VK_S
    Start-Sleep -Milliseconds 1500
    Save-Capture "$s\c3_saved.png"
    $saved = Read-Board $boardFile
    $boxes = Boxes $saved
    $arrows = Arrows $saved
    Expect 'Ctrl+S writes a version 2 board with both diagrams' ($saved.version -eq 2 -and $boxes.Count -eq 4 -and $arrows.Count -eq 2) "version $($saved.version), $(@($saved.objs).Count) objects"
    Expect 'the saved lines have their nodes' (@(MiddleNodes $arrows[0]).Count -eq 2 -and @(MiddleNodes $arrows[1]).Count -eq 2) "$(Path $arrows[0]) | $(Path $arrows[1])"
    Expect 'the saved lines are attached to their own boxes' ((Attached $arrows[0] 'from' $boxes[0] 'right') -and (Attached $arrows[0] 'to' $boxes[1] 'left') -and (Attached $arrows[1] 'from' $boxes[2] 'right') -and (Attached $arrows[1] 'to' $boxes[3] 'left')) ''
    $savedPaths = @($arrows | ForEach-Object { Path $_ })
    $savedNodes = NodeText $arrows[0]
    Stop-App
    Open-Board $reopenedData
    Type-Keys 'v'    # the app starts with the pen
    # A move of the first box, up this time, shows that the reopened board still has the attachment, and writes an autosave to read.
    $original = $boxes[0]
    DragW @(@(($original.x1 + 30), $original.y1), @(($original.x1 + 30), ($original.y1 - 20)), @(($original.x1 + 30), ($original.y1 - 40)))
    $board = Board
    $boxes = Boxes $board
    $arrows = Arrows $board
    Expect 'the first box moved on the reopened board' (Near $boxes[0].y1 ($original.y1 - 40) 2) "y1 $($boxes[0].y1)"
    Expect 'its line followed, its other end and nodes as saved' ((Attached $arrows[0] 'from' $boxes[0] 'right') -and (Attached $arrows[0] 'to' $boxes[1] 'left') -and (NodeText $arrows[0]) -eq $savedNodes) (Path $arrows[0])
    Expect 'the other line came back as it was saved' ((Path $arrows[1]) -eq $savedPaths[1] -and (Attached $arrows[1] 'from' $boxes[2] 'right') -and (Attached $arrows[1] 'to' $boxes[3] 'left')) (Path $arrows[1])
}
finally { Reset-HeldInput; Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
