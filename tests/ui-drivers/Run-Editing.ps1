param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_edit"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

function Snap([string]$name) { Start-Sleep -Milliseconds 1800; Copy-Item "$data\autosave.localwhiteboard" "$s\$name.json" -Force; Save-Capture "$s\$name.png" }

# Expected: while editing, the edit box lies over the turned note / text at the same angle; after Escape the note says
# "hello world" and is still turned 20 degrees; the turned text grows along its own direction, its start staying put.
try {
    Start-App -Exe $exe -BoardFile "$s\edit.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\e0.png"
    $o = Find-Pixel "$s\e0.png" 255 0 255
    function W([double]$wx, [double]$wy) { return @(($o[0] + $wx), ($o[1] + $wy)) }

    Click-At 50 125                                           # Select tool
    $n = W 210 160                                            # the middle of the turned note
    Click-At $n[0] $n[1]
    Start-Sleep -Milliseconds 700
    DoubleClick-At $n[0] $n[1]                                # edit it
    Save-Capture "$s\e1_editing_note.png"
    Type-Keys ' world and more words to wrap'
    Save-Capture "$s\e2_typed_in_note.png"
    Type-Keys '{ESC}'
    Snap 'e3_note_committed'

    $t = W 160 345                                            # near the middle of the turned text
    Click-At $t[0] $t[1]
    Start-Sleep -Milliseconds 700
    Save-Capture "$s\e4_text_selected.png"
    DoubleClick-At $t[0] $t[1]
    Save-Capture "$s\e5_editing_text.png"
    Type-Keys ' grows along its own direction'
    Save-Capture "$s\e6_typed_in_text.png"
    Type-Keys '{ESC}'
    Snap 'e7_text_committed'
}
finally { Stop-App }
