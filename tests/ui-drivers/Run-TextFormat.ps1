param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_format"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-72} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Snap([string]$name) { Start-Sleep -Milliseconds 1800; Copy-Item "$data\autosave.localwhiteboard" "$s\$name.json" -Force; Save-Capture "$s\$name.png" }
function Board([string]$name) { return (Get-Content "$s\$name.json" -Raw | ConvertFrom-Json).objs }
function Texts([string]$name) { return @((Board $name) | Where-Object { $_.type -eq 'text' }) }
function ByText([string]$name, [string]$startsWith) { return (Texts $name) | Where-Object { $_.text -like "$startsWith*" } | Select-Object -First 1 }
function Note([string]$name) { return @((Board $name) | Where-Object { $_.type -eq 'note' -and $_.w -gt 100 })[0] }
function Has($o, [string]$key) { return $null -ne $o.PSObject.Properties[$key] }

# The dark pixels of the text on one line of the picture: their left and right edge (looking for the text colour, not the blue selection).
function LineExtent([string]$png, [double]$left, [double]$top, [double]$right, [double]$bottom) {
    return Find-ColourBoxIn $png 27 27 27 45 ([int]$left) ([int]$top) ([int]$right) ([int]$bottom)
}
# The most dark pixels in any one row of a block: an underline is a row nearly as long as the line.
function WidestDarkRow([string]$png, [int]$left, [int]$top, [int]$right, [int]$bottom) {
    $bmp = [System.Drawing.Bitmap]::FromFile($png)
    try {
        $best = 0
        for ($y = $top; $y -lt $bottom; $y++) {
            $n = 0
            for ($x = $left; $x -lt $right; $x++) { $c = $bmp.GetPixel($x, $y); if ($c.R -lt 90 -and $c.G -lt 90 -and $c.B -lt 90) { $n++ } }
            if ($n -gt $best) { $best = $n }
        }
        return $best
    } finally { $bmp.Dispose() }
}

try {
    Start-App -Exe $exe -BoardFile "$s\format.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\x0.png"
    $o = Find-Pixel "$s\x0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function W([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }
    # The Text group's buttons, in the bottom panel while a text is selected (read from a capture of that state).
    $bold = $UI.Bold; $italic = $UI.Italic; $underline = $UI.Underline; $left = $UI.AlignLeft; $centre = $UI.AlignCenter; $right = $UI.AlignRight
    $VK_B = 0x42; $VK_I = 0x49; $VK_U = 0x55; $VK_Z = 0x5A

    "--- a text selected: the Text group and the buttons ---"
    Click-At 50 125
    $t = W 150 115; Click-At $t[0] $t[1]
    Start-Sleep -Milliseconds 800
    Snap 'x1_selected'
    $a = ByText 'x1_selected' 'First line'
    Expect 'to begin with the text has no style keys in the file' (-not (Has $a 'bold') -and -not (Has $a 'italic') -and -not (Has $a 'underline') -and -not (Has $a 'align')) ''
    $widthPlain = (LineExtent "$s\x1_selected.png" ($ox + 90) ($oy + 130) ($ox + 440) ($oy + 152))
    $plainSecondLine = $widthPlain[2] - $widthPlain[0]

    Click-At $bold[0] $bold[1]
    Snap 'x2_bold'
    $a = ByText 'x2_bold' 'First line'
    Expect 'the Bold button makes the text bold in the file' ($a.bold -eq $true) "bold = $($a.bold)"
    $boldSecondLine = (LineExtent "$s\x2_bold.png" ($ox + 90) ($oy + 130) ($ox + 440) ($oy + 152))
    Expect 'bold letters are really wider on the board' (($boldSecondLine[2] - $boldSecondLine[0]) -gt $plainSecondLine + 6) "line 2 was $plainSecondLine px, now $($boldSecondLine[2] - $boldSecondLine[0])"

    Click-At $italic[0] $italic[1]
    Click-At $underline[0] $underline[1]
    Snap 'x3_bold_italic_underline'
    $a = ByText 'x3_bold_italic_underline' 'First line'
    Expect 'Italic and Underline are in the file too' ($a.italic -eq $true -and $a.underline -eq $true -and $a.bold -eq $true) "italic $($a.italic), underline $($a.underline)"
    $row = WidestDarkRow "$s\x3_bold_italic_underline.png" ($ox + 95) ($oy + 100) ($ox + 440) ($oy + 135)
    $lineWidth = (LineExtent "$s\x3_bold_italic_underline.png" ($ox + 90) ($oy + 104) ($ox + 440) ($oy + 124))
    Expect 'an underline is drawn under the line (a row of dark pixels nearly as long as the line)' ($row -ge 0.85 * ($lineWidth[2] - $lineWidth[0])) "widest dark row $row of a $($lineWidth[2] - $lineWidth[0]) px line"

    "--- alignment: the three lines sit left, centre and right in the block ---"
    $plainLine1 = $null
    Click-At $centre[0] $centre[1]
    Snap 'x4_centre'
    $a = ByText 'x4_centre' 'First line'
    Expect 'the Centre button is saved as align = center' ($a.align -eq 'center') "align = $($a.align)"
    $l1 = LineExtent "$s\x4_centre.png" ($ox + 90) ($oy + 104) ($ox + 440) ($oy + 124)
    $l2 = LineExtent "$s\x4_centre.png" ($ox + 90) ($oy + 133) ($ox + 440) ($oy + 153)
    $c1 = ($l1[0] + $l1[2]) / 2; $c2 = ($l2[0] + $l2[2]) / 2
    Expect 'centred: the short first line and the longer second line have the same middle' ([Math]::Abs($c1 - $c2) -lt 4 -and ($l1[2] - $l1[0]) -lt ($l2[2] - $l2[0]) - 20) "middles $c1 and $c2"
    Click-At $right[0] $right[1]
    Snap 'x5_right'
    $a = ByText 'x5_right' 'First line'
    $l1 = LineExtent "$s\x5_right.png" ($ox + 90) ($oy + 104) ($ox + 440) ($oy + 124)
    $l2 = LineExtent "$s\x5_right.png" ($ox + 90) ($oy + 133) ($ox + 440) ($oy + 153)
    Expect 'right: align = right, and both lines end at the same place' ($a.align -eq 'right' -and [Math]::Abs($l1[2] - $l2[2]) -lt 4) "right edges $($l1[2]) and $($l2[2])"
    Click-At $left[0] $left[1]
    Snap 'x6_left'
    $a = ByText 'x6_left' 'First line'
    $l1 = LineExtent "$s\x6_left.png" ($ox + 90) ($oy + 104) ($ox + 440) ($oy + 124)
    $l2 = LineExtent "$s\x6_left.png" ($ox + 90) ($oy + 133) ($ox + 440) ($oy + 153)
    Expect 'left: nothing is saved for it, and both lines start at the same place' (-not (Has $a 'align') -and [Math]::Abs($l1[0] - $l2[0]) -lt 4) "left edges $($l1[0]) and $($l2[0])"

    "--- turning things off, and undo ---"
    Click-At $bold[0] $bold[1]
    Click-At $italic[0] $italic[1]
    Click-At $underline[0] $underline[1]
    Snap 'x7_all_off'
    $a = ByText 'x7_all_off' 'First line'
    Expect 'with everything off the text is plain in the file again' (-not (Has $a 'bold') -and -not (Has $a 'italic') -and -not (Has $a 'underline')) ''
    Chord $VK_CONTROL $VK_Z
    Snap 'x8_undo'
    $a = ByText 'x8_undo' 'First line'
    Expect 'one undo brings back what the last click changed (underline)' ($a.underline -eq $true -and -not (Has $a 'align')) "underline = $($a.underline)"

    "--- Ctrl+B, Ctrl+I, Ctrl+U on the board ---"
    Click-At 700 650                                                    # empty board: deselect
    Click-At $t[0] $t[1]                                                # select the text again
    Start-Sleep -Milliseconds 500
    Chord $VK_CONTROL $VK_B
    Snap 'x9_ctrl_b'
    $a = ByText 'x9_ctrl_b' 'First line'
    Expect 'Ctrl+B toggles bold on the selection' ($a.bold -eq $true) "bold = $($a.bold)"
    Chord $VK_CONTROL $VK_B
    Snap 'x10_ctrl_b_again'
    $a = ByText 'x10_ctrl_b_again' 'First line'
    Expect 'and again turns it off' (-not (Has $a 'bold')) ''

    "--- a note ---"
    $n = W 200 360; Click-At $n[0] $n[1]
    Start-Sleep -Milliseconds 500
    Chord $VK_CONTROL $VK_I
    Chord $VK_CONTROL $VK_U
    Snap 'x11_note'
    $note = Note 'x11_note'
    Expect 'Ctrl+I and Ctrl+U style a selected note' ($note.italic -eq $true -and $note.underline -eq $true) "italic $($note.italic), underline $($note.underline)"
    Expect 'the note is the same size as before' ($note.w -eq 260 -and $note.h -eq 130) "$($note.w) x $($note.h)"

    "--- editing: the style goes with the text and the edit box stays open ---"
    $plain = W 520 112
    Click-At $plain[0] $plain[1]
    DoubleClick-At $plain[0] $plain[1]
    Chord $VK_CONTROL $VK_B
    Type-Keys 'x'
    Save-Capture "$s\x12_editing_bold.png"
    Click-At $italic[0] $italic[1]                                      # a toolbar button while editing: the editor must not close
    Type-Keys 'y'
    Type-Keys '{ESC}'
    Snap 'x13_edited'
    $edited = ByText 'x13_edited' 'Plain'
    Expect 'the typed letters (before and after clicking the button) are in the text' ($edited.text -eq 'Plainxy') "'$($edited.text)'"
    Expect 'bold (Ctrl+B in the box) and italic (the button) were both kept' ($edited.bold -eq $true -and $edited.italic -eq $true) "bold $($edited.bold), italic $($edited.italic)"

    "--- a style change alone, with nothing typed, is kept ---"
    $again = W 520 112
    Click-At 700 650
    Click-At $again[0] $again[1]
    DoubleClick-At $again[0] $again[1]
    Chord $VK_CONTROL $VK_U
    Type-Keys '{ESC}'
    Snap 'x14_style_only'
    $edited = ByText 'x14_style_only' 'Plain'
    Expect 'underline set while editing and nothing typed is saved' ($edited.underline -eq $true -and $edited.text -eq 'Plainxy') "underline $($edited.underline), text '$($edited.text)'"

    "--- new text takes the style set with the Text tool ---"
    Click-At 50 436                                                     # the Text tool
    Chord $VK_CONTROL $VK_B
    $spot = W 520 300; Click-At $spot[0] $spot[1]
    Type-Keys 'New one'
    Type-Keys '{ESC}'
    Snap 'x15_new_text'
    $new = ByText 'x15_new_text' 'New one'
    Expect 'a text made after Ctrl+B with the Text tool is bold' ($null -ne $new -and $new.bold -eq $true) "bold = $($new.bold)"
}
finally { Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
