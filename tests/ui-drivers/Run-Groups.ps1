param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
# Group, Ungroup, building a selection with Shift and Ctrl, copying by Ctrl+drag and the six aligns, in the real app, on the
# drive board (a magenta note at the origin, a rectangle at 100,100-300,200 drawn 4 wide, an ellipse at 450,100-600,180 drawn
# 4 wide, and a text). Reads the autosave for the numbers. Each check's label says what is expected.
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_groups"; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
$reopenedData = "$s\appdata_groups_reopened"; Remove-Item -Recurse -Force $reopenedData -ErrorAction SilentlyContinue
$VK_G = 0x47; $VK_U = 0x55

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-78} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Board([string]$folder = $script:dataNow) { Start-Sleep -Milliseconds 1700; return (Get-Content "$folder\autosave.localwhiteboard" -Raw | ConvertFrom-Json) }
function Groups([object]$board) { return @($board.groups | Where-Object { $_ }) }
function Shape([object]$board, [string]$kind) { return @($board.objs | Where-Object { $_.kind -eq $kind })[0] }
# A shape's bounds as drawn: its corners grown by half its line width.
function Box([object]$shape) {
    $half = $shape.width / 2
    return [pscustomobject]@{
        L = [Math]::Min($shape.x1, $shape.x2) - $half; R = [Math]::Max($shape.x1, $shape.x2) + $half
        T = [Math]::Min($shape.y1, $shape.y2) - $half; B = [Math]::Max($shape.y1, $shape.y2) + $half
    }
}
function Near([double]$a, [double]$b) { return [Math]::Abs($a - $b) -lt 0.01 }
function Invoke-WithKey([byte]$vk, [scriptblock]$action) { Key-Down $vk; try { & $action } finally { Key-Up $vk } }
function Open-Board([string]$file, [string]$folder) {
    $script:dataNow = $folder
    Start-App -Exe $exe -BoardFile $file -DataFolder $folder | Out-Null
    Save-Capture "$s\g_origin.png"; $script:origin = Find-Pixel "$s\g_origin.png" 255 0 255
    Click-At 50 125
}
function W([double]$wx, [double]$wy) { return @(($script:origin[0] + $wx), ($script:origin[1] + $wy)) }
function ClickW([double]$wx, [double]$wy) { $at = W $wx $wy; Click-At $at[0] $at[1] }
# Picks these board points' objects and nothing else: a click on empty board, then a click on the first, Ctrl+clicks on the rest.
function Pick([double[][]]$points) {
    ClickW 380 450
    ClickW $points[0][0] $points[0][1]
    for ($index = 1; $index -lt $points.Count; $index++) { $point = $points[$index]; Invoke-WithKey $VK_CONTROL { ClickW $point[0] $point[1] } }
}
function Align([string]$edge) { Press-Named 'Align'; Start-Sleep -Milliseconds 500; Press-Named "Align $edge"; Start-Sleep -Milliseconds 300 }

try {
    Open-Board "$s\drive.localwhiteboard" $data
    ClickW 380 450

    "--- picking: Ctrl+click adds, Shift+click adds, the buttons follow ---"
    Pick @(,@(200, 150))
    Expect 'Group is greyed out with one object picked' (-not (Test-NamedEnabled 'Group')) ''
    Invoke-WithKey $VK_CONTROL { ClickW 525 140 }
    Save-Capture "$s\g1_two_picked.png"
    Expect 'Group is enabled with two picked' (Test-NamedEnabled 'Group') ''
    Expect 'Ungroup is greyed out with no group picked' (-not (Test-NamedEnabled 'Ungroup')) ''
    Expect 'Align is enabled with two picked' (Test-NamedEnabled 'Align') ''

    "--- Ctrl+Shift+G groups; a click on one member picks the group; a drag moves both ---"
    Chord3 $VK_CONTROL $VK_SHIFT $VK_G
    $board = Board
    Expect 'Ctrl+Shift+G makes one group of the two' ((Groups $board).Count -eq 1 -and @((Groups $board)[0].members).Count -eq 2) "$((Groups $board).Count) group(s)"
    Expect 'grouping keeps the stacking order' ((@($board.objs | ForEach-Object { if ($_.kind) { $_.kind } else { $_.type } }) -join ' ') -eq 'note rect ellipse text') ''
    ClickW 380 450
    $from = W 200 150; $to = W 200 210
    Drag-Through @($from, $to)
    $board = Board
    Expect 'dragging the rectangle moves the ellipse with it' ((Near (Shape $board 'rect').y1 160) -and (Near (Shape $board 'ellipse').y1 160)) "rect y1 $((Shape $board 'rect').y1), ellipse y1 $((Shape $board 'ellipse').y1)"
    Chord $VK_CONTROL $VK_Z

    "--- Ctrl+Shift+U ungroups ---"
    Pick @(,@(200, 150))
    Chord3 $VK_CONTROL $VK_SHIFT $VK_U
    Expect 'Ctrl+Shift+U takes the group apart' ((Groups (Board)).Count -eq 0) ''

    "--- the buttons, and a group inside a group ---"
    Pick @(@(200, 150), @(525, 140))
    Press-Named 'Group'
    Expect 'the Group button makes a group' ((Groups (Board)).Count -eq 1) ''
    Invoke-WithKey $VK_SHIFT { ClickW 150 312 }
    Press-Named 'Group'
    $groups = Groups (Board)
    Expect 'grouping the group with the text nests it' ($groups.Count -eq 2 -and @($groups | Where-Object { $_.members -contains $groups[0].id }).Count -eq 1) "$($groups.Count) group(s)"
    Press-Named 'Ungroup'
    Expect 'the Ungroup button takes one level away' ((Groups (Board)).Count -eq 1) ''

    "--- Ctrl with a marquee adds what it picks ---"
    Pick @(,@(20, 20))
    Invoke-WithKey $VK_CONTROL { $from = W 80 285; $to = W 320 360; Drag-Through @($from, $to) }
    Press-Named 'Group'
    $groups = Groups (Board)
    Expect 'a Ctrl marquee added the text to the note, and they group' ($groups.Count -eq 2 -and @($groups | Where-Object { @($_.members).Count -eq 2 -and $_.members -notcontains $groups[0].id }).Count -ge 1) "$($groups.Count) group(s)"
    Press-Named 'Ungroup'
    Pick @(,@(20, 20))
    Invoke-WithKey $VK_SHIFT { $from = W 80 285; $to = W 320 360; Drag-Through @($from, $to) }
    Press-Named 'Group'
    Expect 'a Shift marquee adds the same way' ((Groups (Board)).Count -eq 2) "$((Groups (Board)).Count) group(s)"
    Press-Named 'Ungroup'

    "--- Ctrl+Shift+U on a text does not underline it ---"
    Pick @(,@(150, 312))
    Chord3 $VK_CONTROL $VK_SHIFT $VK_U
    $text = @((Board).objs | Where-Object { $_.type -eq 'text' })[0]
    Expect 'Ctrl+Shift+U leaves a selected text as it was' (-not $text.underline) "underline = $($text.underline)"

    "--- Ctrl+drag copies the group as a new group ---"
    ClickW 380 450
    $from = W 200 150; $to = W 200 400
    Invoke-WithKey $VK_CONTROL { Drag-Through @($from, $to) }
    $board = Board
    Expect 'Ctrl+drag adds two objects and one group' (@($board.objs).Count -eq 6 -and (Groups $board).Count -eq 2) "$(@($board.objs).Count) objects, $((Groups $board).Count) group(s)"
    $originalIds = @($board.objs | Select-Object -First 4 | ForEach-Object { $_.id })
    $copyGroup = @(Groups $board | Where-Object { ($_.members | Where-Object { $originalIds -contains $_ }).Count -eq 0 })
    Expect 'the original stays where it was and the new group holds only the copies' ((Near (Shape $board 'rect').y1 100) -and $copyGroup.Count -eq 1) "original rect y1 $((Shape $board 'rect').y1)"
    Chord $VK_CONTROL $VK_Z

    "--- the six aligns: the ellipse lines up with the rectangle, picked first ---"
    Pick @(,@(200, 150)); Press-Named 'Ungroup'
    Pick @(@(200, 150), @(525, 140))
    Save-Capture "$s\g2_reference.png"
    # The rectangle, picked first, is outlined solid and 3 px wide at its left edge (board x 98), which shows as 2 px of full
    # selection blue; the ellipse's 1 px dashed line only shows pale blue (about 200,216,250), so none of it is full blue.
    $rectEdge = W 98 150; $ellipseEdge = W 448 140
    $rectLine = Find-ColourBoxIn "$s\g2_reference.png" 37 99 235 40 ([int]$rectEdge[0] - 5) ([int]$rectEdge[1] - 20) ([int]$rectEdge[0] + 5) ([int]$rectEdge[1] + 20)
    $ellipseLine = Find-ColourBoxIn "$s\g2_reference.png" 37 99 235 40 ([int]$ellipseEdge[0] - 5) ([int]$ellipseEdge[1] - 20) ([int]$ellipseEdge[0] + 5) ([int]$ellipseEdge[1] + 20)
    $rectWidth = if ($rectLine) { $rectLine[2] - $rectLine[0] + 1 } else { 0 }
    $ellipseWidth = if ($ellipseLine) { $ellipseLine[2] - $ellipseLine[0] + 1 } else { 0 }
    Expect 'the reference is outlined more heavily than the other' ($rectWidth -ge 2 -and $ellipseWidth -lt $rectWidth) "full blue $rectWidth px and $ellipseWidth px wide"
    $expectedEdges = [ordered]@{ Left = { Near $_.L 98 }; Center = { Near (($_.L + $_.R) / 2) 200 }; Right = { Near $_.R 302 }; Top = { Near $_.T 98 }; Middle = { Near (($_.T + $_.B) / 2) 150 }; Bottom = { Near $_.B 202 } }
    foreach ($edge in $expectedEdges.Keys) {
        Align $edge
        $box = Box (Shape (Board) 'ellipse')
        $rect = Box (Shape (Board) 'rect')
        Expect "Align $edge lines the ellipse up and leaves the rectangle" ((@($box) | Where-Object $expectedEdges[$edge]).Count -eq 1 -and (Near $rect.L 98) -and (Near $rect.T 98)) "ellipse $($box.L),$($box.T)-$($box.R),$($box.B)"
        # The ellipse's top is already the rectangle's, so Align Top moves nothing and leaves no step to undo.
        if ($edge -ne 'Top') { Chord $VK_CONTROL $VK_Z }
    }

    "--- picked the other way round, the rectangle lines up with the ellipse ---"
    Pick @(@(525, 140), @(200, 150))
    Align 'Right'
    Expect 'with the ellipse picked first, the rectangle moves to its right edge' ((Near (Box (Shape (Board) 'rect')).R 602) -and (Near (Box (Shape (Board) 'ellipse')).R 602)) "rect right $((Box (Shape (Board) 'rect')).R)"
    Chord $VK_CONTROL $VK_Z

    "--- one picked lines up with everything else ---"
    Pick @(,@(525, 140))
    Align 'Top'
    Expect 'Align Top lines one ellipse up with the top of everything else (the note at 0)' (Near (Box (Shape (Board) 'ellipse')).T 0) ''
    Chord $VK_CONTROL $VK_Z
    Align 'Left'
    Expect 'Align Left lines it up with the left of everything else (the note at 0)' (Near (Box (Shape (Board) 'ellipse')).L 0) ''
    Chord $VK_CONTROL $VK_Z

    "--- a grouped board is saved, opened again, and still grouped ---"
    Pick @(@(200, 150), @(525, 140))
    Chord3 $VK_CONTROL $VK_SHIFT $VK_G
    Start-Sleep -Milliseconds 1700
    Copy-Item "$data\autosave.localwhiteboard" "$s\grouped.localwhiteboard" -Force
    Stop-App
    Open-Board "$s\grouped.localwhiteboard" $reopenedData
    Expect 'the reopened board has its group' ((Groups (Board)).Count -eq 1) ''
    ClickW 380 450
    $from = W 200 150; $to = W 200 210
    Drag-Through @($from, $to)
    $board = Board
    Expect 'a drag from the reopened rectangle still moves the ellipse with it' ((Near (Shape $board 'ellipse').y1 160)) "ellipse y1 $((Shape $board 'ellipse').y1)"
}
finally { Reset-HeldInput; Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
