param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_textwrap"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-70} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function CursorIs([string]$label, [double]$x, [double]$y, [string]$expected) {
    $actual = Cursor-At $x $y
    Expect $label ($actual -eq $expected) "$actual (expected $expected)"
}
function CursorIsNot([string]$label, [double]$x, [double]$y, [string]$unwanted) {
    $actual = Cursor-At $x $y
    Expect $label ($actual -ne $unwanted) "$actual (must not be $unwanted)"
}
function Snap([string]$name) { Start-Sleep -Milliseconds 1800; Copy-Item "$data\autosave.localwhiteboard" "$s\$name.json" -Force; Save-Capture "$s\$name.png" }
function Objects([string]$name) { return (Get-Content "$s\$name.json" -Raw | ConvertFrom-Json).objs }
function Pull([double]$x, [double]$y, [double]$dx, [double]$dy) {
    $pts = @(); foreach ($k in 0..8) { $f = $k / 8.0; $pts += , @(($x + $dx * $f), ($y + $dy * $f)) }
    Drag-Through $pts
}
# The box of the selected text, read from the blue handles in a capture: the handles' outer edge is 5 pixels beyond the box.
function TextBox([string]$png, [double]$left, [double]$top, [double]$right, [double]$bottom) {
    $b = Find-ColourBoxIn $png 37 99 235 20 ([int]$left) ([int]$top) ([int]$right) ([int]$bottom)
    return @(($b[0] + 5), ($b[1] + 5), ($b[2] - 5), ($b[3] - 5))        # left, top (the round handle is above, so the caller knows the top), right, bottom
}

try {
    Start-App -Exe $exe -BoardFile "$s\text.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\w0.png"
    $o = Find-Pixel "$s\w0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function W([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }

    "--- the text, selected: which handles it shows ---"
    Click-At 50 125
    $t = W 200 112; Click-At $t[0] $t[1]
    Start-Sleep -Milliseconds 800
    Save-Capture "$s\w1_selected.png"
    $box = TextBox "$s\w1_selected.png" ($ox + 80) ($oy + 95) ($ox + 900) ($oy + 200)
    $left = $box[0]; $right = $box[2]; $bottom = $box[3]
    $top = $oy + 100                                                      # the text is drawn from y = 100
    $midY = ($top + $bottom) / 2; $midX = ($left + $right) / 2
    $width0 = $right - $left; $height0 = $bottom - $top
    "text box read from the capture: x $left..$right, y $top..$bottom  ($width0 x $height0)"
    CursorIs 'left handle' $left $midY 'SizeWE'
    CursorIs 'right handle' $right $midY 'SizeWE'
    CursorIs 'top-left corner' $left $top 'SizeNWSE'
    CursorIs 'bottom-right corner' $right $bottom 'SizeNWSE'
    CursorIsNot 'no top handle' $midX $top 'SizeNS'
    CursorIsNot 'no bottom handle' $midX $bottom 'SizeNS'

    "--- pull the right side in: the text wraps at that width, the font stays ---"
    Pull $right $midY (-250) 0
    Snap 'w2_narrow'
    $text = (Objects 'w2_narrow') | Where-Object { $_.type -eq 'text' }
    Expect 'the text now has a wrap width' ($null -ne $text.w) "w = $($text.w)"
    Expect 'its width is the width asked for' ([Math]::Abs($text.w - ($width0 - 250)) -lt 2) "w = $($text.w), expected about $($width0 - 250)"
    Expect 'its font size did not change' ($text.size -eq 22) "size $($text.size)"
    Expect 'its top-left corner did not move' ($text.x -eq 100 -and $text.y -eq 100) "($($text.x), $($text.y))"
    $box2 = TextBox "$s\w2_narrow.png" ($ox + 80) ($oy + 95) ($ox + 900) ($oy + 400)
    $height2 = $box2[3] - $top
    Expect 'the text reflowed onto more lines: the box is taller' ($height2 -gt $height0 * 1.8) "height $height0 -> $height2"
    Expect 'and the box is the narrower width' ([Math]::Abs(($box2[2] - $box2[0]) - ($width0 - 250)) -lt 3) "width $($box2[2] - $box2[0])"

    "--- pull it out wide again: one line, still a box ---"
    $rightNow = $box2[2]; $midNow = $top + ($box2[3] - $top) / 2
    CursorIs 'right handle of the narrow box' $rightNow $midNow 'SizeWE'
    Pull $rightNow $midNow 400 0
    Snap 'w3_wide'
    $text = (Objects 'w3_wide') | Where-Object { $_.type -eq 'text' }
    Expect 'the width is bigger than the line needed' ($text.w -gt $width0 + 100) "w = $($text.w)"
    $box3 = TextBox "$s\w3_wide.png" ($ox + 80) ($oy + 95) ($ox + 1000) ($oy + 300)
    Expect 'it is back to a single line' (($box3[3] - $top) -lt $height0 * 1.2) "height $($box3[3] - $top)"

    "--- a corner scales the font and the wrap width together ---"
    $rightWide = $box3[2]; $midWide = $top + ($box3[3] - $top) / 2        # where the right handle is NOW, after widening
    Pull $rightWide $midWide (-($box3[2] - $box3[0] - 400)) 0              # back to a box about 400 wide
    Start-Sleep -Milliseconds 800
    Save-Capture "$s\w4_before_corner.png"
    $bx = TextBox "$s\w4_before_corner.png" ($ox + 80) ($oy + 95) ($ox + 1000) ($oy + 400)
    Snap 'w4b_narrow_again'
    $before = (Objects 'w4b_narrow_again') | Where-Object { $_.type -eq 'text' }
    Pull $bx[2] $bx[3] 100 120
    Snap 'w5_corner'
    $text = (Objects 'w5_corner') | Where-Object { $_.type -eq 'text' }
    $fontRatio = $text.size / $before.size; $wrapRatio = $text.w / $before.w
    Expect 'the font got bigger' ($text.size -gt $before.size * 1.05) "size $($before.size) -> $($text.size)"
    Expect 'the wrap width grew by the same factor' ([Math]::Abs($fontRatio - $wrapRatio) -lt 0.02) "font x$([Math]::Round($fontRatio, 3)), width x$([Math]::Round($wrapRatio, 3))"
    Expect 'the top-left corner did not move' ([Math]::Abs($text.x - $before.x) -lt 0.5 -and [Math]::Abs($text.y - $before.y) -lt 0.5) "($($before.x), $($before.y)) -> ($($text.x), $($text.y))"

    "--- editing wrapped text: the edit box wraps at the same width ---"
    $wBefore = $text.w
    $inside = W ($text.x + 40) ($text.y + 10)
    DoubleClick-At $inside[0] $inside[1]
    Save-Capture "$s\w6_editing.png"
    Type-Keys ' and some extra words'
    Type-Keys '{ESC}'
    Snap 'w7_edited'
    $text = (Objects 'w7_edited') | Where-Object { $_.type -eq 'text' }
    Expect 'the new words are in the text' ($text.text -like '*some extra words') "'$($text.text.Substring($text.text.Length - 30))'"
    Expect 'the wrap width is the same after editing' ([Math]::Abs($text.w - $wBefore) -lt 0.01) "$wBefore -> $($text.w)"

    "--- a horizontal line: just its two ends ---"
    Click-At 50 125
    $ln = W 250 500; Click-At $ln[0] $ln[1]
    Start-Sleep -Milliseconds 800
    Save-Capture "$s\w8_hline.png"
    $l = W 98 500; $r = W 402 500; $tm = W 250 498; $tl = W 98 498
    CursorIs 'its left end' $l[0] $l[1] 'SizeAll'
    CursorIs 'its right end' $r[0] $r[1] 'SizeAll'
    CursorIsNot 'nothing across it at the top' $tm[0] $tm[1] 'SizeNS'
    CursorIs 'where a corner would be, the end handle answers' $tl[0] $tl[1] 'SizeAll'
    Pull $r[0] $r[1] 60 40                                                   # pulled sideways and down
    Snap 'w9_hline_end_moved'
    $line = (Objects 'w9_hline_end_moved') | Where-Object { $_.type -eq 'shape' -and $_.kind -eq 'line' -and $_.x1 -lt 200 }
    Expect 'the right end went with the pointer' (([Math]::Abs($line.x2 - 460) -lt 1) -and ([Math]::Abs($line.y2 - 540) -lt 1)) "to $($line.x2), $($line.y2)"
    Expect 'and the left end stayed' (([Math]::Abs($line.x1 - 100) -lt 1) -and ([Math]::Abs($line.y1 - 500) -lt 1)) "from $($line.x1), $($line.y1)"

    "--- a vertical line: its top and bottom ---"
    Click-At 50 125
    $vl = W 600 400; Click-At $vl[0] $vl[1]
    Start-Sleep -Milliseconds 800
    $top2 = W 600 298; $bot2 = W 600 502; $lm = W 598 400; $tl2 = W 598 298
    CursorIs 'its top end' $top2[0] $top2[1] 'SizeAll'
    CursorIs 'its bottom end' $bot2[0] $bot2[1] 'SizeAll'
    CursorIsNot 'nothing across it at the left' $lm[0] $lm[1] 'SizeWE'
    CursorIs 'where a corner would be, the end handle answers' $tl2[0] $tl2[1] 'SizeAll'
    Save-Capture "$s\w10_vline.png"
    Pull $bot2[0] $bot2[1] 60 40                                             # the line's body shows the same cursor, so the drag proves the handle
    Snap 'w11_vline_end_moved'
    $line = (Objects 'w11_vline_end_moved') | Where-Object { $_.type -eq 'shape' -and $_.kind -eq 'line' -and $_.x1 -gt 500 }
    Expect 'the bottom end went with the pointer' (([Math]::Abs($line.x2 - 660) -lt 1) -and ([Math]::Abs($line.y2 - 540) -lt 1)) "to $($line.x2), $($line.y2)"
    Expect 'and the top end stayed' (([Math]::Abs($line.x1 - 600) -lt 1) -and ([Math]::Abs($line.y1 - 300) -lt 1)) "from $($line.x1), $($line.y1)"
}
finally { Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
