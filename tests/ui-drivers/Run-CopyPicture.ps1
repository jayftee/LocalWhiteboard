param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_copy"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:failed = @()
$script:passed = 0
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-66} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}

# The board (drive.localwhiteboard): a magenta note at the origin, a red rectangle from (100,100) to (300,200) with a line
# width of 4, a green ellipse and some text. Colours let a picture say what is in it.
function Colours([string]$png) {
    return [pscustomobject]@{
        Red     = Count-Pixels $png 224 49 49 25
        Green   = Count-Pixels $png 47 158 68 25
        Magenta = Count-Pixels $png 255 0 255 10
    }
}

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\p0.png"
    $o = Find-Pixel "$s\p0.png" 255 0 255
    $ox = $o[0]; $oy = $o[1]
    function W([double]$wx, [double]$wy) { return @(($ox + $wx), ($oy + $wy)) }
    $VK_C = 0x43; $VK_V = 0x56

    "--- one object selected, Ctrl+Shift+C ---"
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]
    Start-Sleep -Milliseconds 600
    Chord3 $VK_CONTROL $VK_SHIFT $VK_C
    Start-Sleep -Milliseconds 1500
    $size = Save-ClipboardPicture "$s\copy_selection.png"
    Expect 'the clipboard holds a picture' ($null -ne $size) "$($size -join ' x ')"
    # the rectangle's box is 204 x 104 (line width 4); plus 40 margin each side, at twice the size: (204 + 80) x 2 by (104 + 80) x 2
    Expect 'the picture is the rectangle with its margin, at twice the size' ($size[0] -eq 568 -and $size[1] -eq 368) "$($size -join ' x ') (expected 568 x 368)"
    $col = Colours "$s\copy_selection.png"
    Expect 'it shows the rectangle (red)' ($col.Red -gt 200) "$($col.Red) red pixels"
    Expect 'it leaves out the ellipse (green) and the note (magenta)' ($col.Green -eq 0 -and $col.Magenta -eq 0) "$($col.Green) green, $($col.Magenta) magenta"
    Save-Capture "$s\p1_after_copy.png"

    "--- the toolbar button does the same (after Ctrl+C, so the clipboard holds no picture to start with) ---"
    Chord $VK_CONTROL $VK_C
    Start-Sleep -Milliseconds 500
    Expect 'before the click the clipboard holds no picture' ($null -eq (Save-ClipboardPicture "$s\before_click.png")) ''
    Click-At $UI.CopyPicture[0] $UI.CopyPicture[1]                     # the new button, after Export PNG
    Start-Sleep -Milliseconds 1500
    $size = Save-ClipboardPicture "$s\copy_button.png"
    Expect 'clicking the button copies the selection as a picture' ($null -ne $size -and $size[0] -eq 568 -and $size[1] -eq 368) "$($size -join ' x ')"

    "--- the same rectangle turned a quarter: the picture is as tall as it was wide ---"
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]                                                   # a quarter turn to the right
    Start-Sleep -Milliseconds 700
    Chord3 $VK_CONTROL $VK_SHIFT $VK_C
    Start-Sleep -Milliseconds 1500
    $size = Save-ClipboardPicture "$s\copy_turned.png"
    Expect 'the turned rectangle gives a picture of the swapped size' ($size[0] -eq 368 -and $size[1] -eq 568) "$($size -join ' x ') (expected 368 x 568)"
    $col = Colours "$s\copy_turned.png"
    Expect 'it shows the turned rectangle and nothing else' ($col.Red -gt 200 -and $col.Green -eq 0) "$($col.Red) red, $($col.Green) green"

    "--- nothing selected: the whole board ---"
    Click-At 700 650                                                   # empty board: deselects
    Start-Sleep -Milliseconds 600
    Chord3 $VK_CONTROL $VK_SHIFT $VK_C
    Start-Sleep -Milliseconds 2000
    $whole = Save-ClipboardPicture "$s\copy_board.png"
    $col = Colours "$s\copy_board.png"
    Expect 'the whole board is a bigger picture' ($whole[0] -gt 568 -and $whole[1] -gt 368) "$($whole -join ' x ')"
    Expect 'it shows everything: rectangle, ellipse and note' ($col.Red -gt 100 -and $col.Green -gt 100 -and $col.Magenta -gt 100) "$($col.Red) red, $($col.Green) green, $($col.Magenta) magenta"

    "--- the copy and the paste in the app ---"
    Click-At 50 125
    $before = (Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json).objs.Count
    Chord $VK_CONTROL $VK_V
    Start-Sleep -Milliseconds 2200
    $after = Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json
    $images = @($after.objs | Where-Object { $_.type -eq 'image' })
    Expect 'Ctrl+V pastes the copied picture as a picture on the board' ($images.Count -eq 1 -and $after.objs.Count -eq $before + 1) "$($images.Count) picture(s), $($before) -> $($after.objs.Count) objects"

    "--- the old Ctrl+C is unchanged: it copies the objects, not a picture ---"
    Click-At 50 125
    $c = W 200 150; Click-At $c[0] $c[1]
    Start-Sleep -Milliseconds 600
    Chord $VK_CONTROL $VK_C
    Start-Sleep -Milliseconds 500
    $afterCtrlC = Save-ClipboardPicture "$s\after_ctrl_c.png"
    Expect 'Ctrl+C leaves no picture on the clipboard, only the objects' ($null -eq $afterCtrlC) 'the clipboard holds text only'
    $count = $after.objs.Count
    Chord $VK_CONTROL $VK_V
    Start-Sleep -Milliseconds 2200
    $final = Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json
    Expect 'Ctrl+V after Ctrl+C pastes a copy of the object' ($final.objs.Count -eq $count + 1 -and @($final.objs | Where-Object { $_.type -eq 'shape' }).Count -ge 3) "$count -> $($final.objs.Count) objects"

    "--- a copy to keep after the app is closed ---"
    Click-At 700 650
    Chord3 $VK_CONTROL $VK_SHIFT $VK_C
    Start-Sleep -Milliseconds 2000
}
finally { Stop-App }

Start-Sleep -Seconds 1
$kept = Save-ClipboardPicture "$s\copy_after_close.png"
Expect 'the picture is still on the clipboard after the app is closed' ($null -ne $kept -and $kept[0] -gt 568) "$($kept -join ' x ')"

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
