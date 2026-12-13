param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
# Distribute Horizontally and Vertically in the real app, on the drive board (a magenta 40 x 40 note at the origin, a
# rectangle at 100,100-300,200 and an ellipse at 450,100-600,180, both drawn 4 wide). Reads the autosave for the numbers.
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_distribute"; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
$VK_G = 0x47

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-78} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Board { Start-Sleep -Milliseconds 1700; return (Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json) }
function Shape([object]$board, [string]$kind) { return @($board.objs | Where-Object { $_.kind -eq $kind })[0] }
function Note([object]$board) { return @($board.objs | Where-Object { $_.type -eq 'note' })[0] }
function Near([double]$a, [double]$b) { return [Math]::Abs($a - $b) -lt 0.01 }
function Order([object]$board) { return (@($board.objs | ForEach-Object { if ($_.kind) { $_.kind } else { $_.type } }) -join ' ') }
function W([double]$wx, [double]$wy) { return @(($script:origin[0] + $wx), ($script:origin[1] + $wy)) }
function ClickW([double]$wx, [double]$wy) { $at = W $wx $wy; Click-At $at[0] $at[1] }
# Picks these board points' objects and nothing else: a click on empty board, then a click on the first, Ctrl+clicks on the rest.
function Pick([double[][]]$points) {
    ClickW 380 450
    ClickW $points[0][0] $points[0][1]
    for ($index = 1; $index -lt $points.Count; $index++) {
        $point = $points[$index]
        Key-Down $VK_CONTROL; try { ClickW $point[0] $point[1] } finally { Key-Up $VK_CONTROL }
    }
}
function Distribute([string]$direction) { Press-Named 'Distribute'; Start-Sleep -Milliseconds 500; Press-Named "Distribute $direction"; Start-Sleep -Milliseconds 300 }

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\d_origin.png"; $script:origin = Find-Pixel "$s\d_origin.png" 255 0 255
    Click-At 50 125

    "--- greyed out until three are picked ---"
    Pick @(@(20, 20), @(200, 150))
    Expect 'Distribute is greyed out with two picked' (-not (Test-NamedEnabled 'Distribute')) ''
    Pick @(@(20, 20), @(200, 150), @(525, 140))
    Save-Capture "$s\d1_three_picked.png"
    Expect 'Distribute is enabled with three picked' (Test-NamedEnabled 'Distribute') ''

    "--- horizontally: the note and the ellipse are the ends, the gaps are 102 ---"
    Distribute 'Horizontally'
    Save-Capture "$s\d2_horizontal.png"
    $board = Board
    $rect = Shape $board 'rect'; $ellipse = Shape $board 'ellipse'; $note = Note $board
    Expect 'the rectangle moves across to leave equal gaps' ((Near $rect.x1 144) -and (Near $rect.x2 344)) "rect x $($rect.x1)-$($rect.x2)"
    Expect 'the ends stay and nothing moves up or down' ((Near $note.x 0) -and (Near $ellipse.x1 450) -and (Near $rect.y1 100) -and (Near $ellipse.y1 100)) "note x $($note.x), ellipse x1 $($ellipse.x1), rect y1 $($rect.y1)"
    Expect 'the stacking order is kept' ((Order $board) -eq 'note rect ellipse text') (Order $board)
    Chord $VK_CONTROL $VK_Z
    Expect 'one undo takes it back' (Near (Shape (Board) 'rect').x1 100) ''

    "--- vertically: the note and the rectangle are the ends; they do not fit, so they overlap by 13 ---"
    Pick @(@(525, 140), @(200, 150), @(20, 20))
    Distribute 'Vertically'
    Save-Capture "$s\d3_vertical.png"
    $board = Board
    $rect = Shape $board 'rect'; $ellipse = Shape $board 'ellipse'; $note = Note $board
    Expect 'the ellipse moves up to overlap both neighbours equally' (Near $ellipse.y1 29) "ellipse y1 $($ellipse.y1)"
    Expect 'the ends stay and nothing moves left or right' ((Near $note.y 0) -and (Near $rect.y1 100) -and (Near $rect.x1 100) -and (Near $ellipse.x1 450)) "note y $($note.y), rect y1 $($rect.y1)"
    Chord $VK_CONTROL $VK_Z

    "--- a group counts as one ---"
    Pick @(@(200, 150), @(525, 140))
    Chord3 $VK_CONTROL $VK_SHIFT $VK_G
    Pick @(@(20, 20), @(200, 150))
    Expect 'a group and one object are only two, so Distribute is greyed out' (-not (Test-NamedEnabled 'Distribute')) ''
}
finally { Reset-HeldInput; Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
