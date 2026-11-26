param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_entry"; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-78} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Objects { Start-Sleep -Milliseconds 1700; return (Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json).objs }
function TextOf([string]$startsWith) { return (Objects | Where-Object { $_.type -eq 'text' -and $_.text -like "$startsWith*" } | Select-Object -First 1).text }
function NoteText { return (Objects | Where-Object { $_.type -eq 'note' -and $_.w -gt 100 } | Select-Object -First 1).text }
function Count { return @(Objects).Count }

# "Enters the edit mode" is judged by what typing does: if an edit box is open the letters go into the text, otherwise nowhere
# (or, with a drawing tool, nothing is typed into the board at all).
try {
    Start-App -Exe $exe -BoardFile "$s\format.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\e0.png"; $o = Find-Pixel "$s\e0.png" 255 0 255
    function W([double]$wx, [double]$wy) { return @(($o[0] + $wx), ($o[1] + $wy)) }
    $plain = W 520 112; $note = W 200 360; $three = W 150 115
    $VK_F2 = 0x71

    "--- Select tool ---"
    Click-At 50 125
    DoubleClick-At $plain[0] $plain[1]                                  # no click first: the text is not selected
    Type-Keys 'A'; Type-Keys '{ESC}'
    Expect 'double-click on a text that is not selected opens it for editing' ((TextOf 'Plain') -eq 'PlainA') "'$(TextOf 'Plain')'"

    Click-At 700 650
    Click-At $plain[0] $plain[1]
    Key-Down $VK_F2; Key-Up $VK_F2
    Start-Sleep -Milliseconds 400
    Type-Keys 'B'; Type-Keys '{ESC}'
    Expect 'a selected text and F2 opens it for editing' ((TextOf 'Plain') -eq 'PlainAB') "'$(TextOf 'Plain')'"

    Click-At 700 650
    Click-At $note[0] $note[1]
    Key-Down $VK_F2; Key-Up $VK_F2
    Start-Sleep -Milliseconds 400
    Type-Keys 'N'; Type-Keys '{ESC}'
    Expect 'a selected note and F2 opens it for editing' ((NoteText) -like '*wrapN') "'$(NoteText)'"

    DoubleClick-At $note[0] $note[1]
    Type-Keys 'M'; Type-Keys '{ESC}'
    Expect 'double-click on a note opens it for editing' ((NoteText) -like '*wrapNM') "'$(NoteText)'"

    "--- after pressing a button in the bottom panel (the keyboard focus may be elsewhere) ---"
    Click-At 700 650
    Click-At $three[0] $three[1]
    Click-At $UI.Bold[0] $UI.Bold[1]                                    # the Bold button
    Key-Down $VK_F2; Key-Up $VK_F2
    Start-Sleep -Milliseconds 400
    Type-Keys 'C'; Type-Keys '{ESC}'
    Expect 'F2 still works right after pressing the Bold button' ((TextOf 'First line') -like '*ThirdC') "'$(TextOf 'First line')'"

    "--- two texts selected: F2 has no single text to edit, and must not do anything odd ---"
    Click-At 700 650
    Click-At $plain[0] $plain[1]
    $k = 0; Key-Down 0x10; try { Click-At $three[0] $three[1] } finally { Key-Up 0x10 }
    Key-Down $VK_F2; Key-Up $VK_F2
    Start-Sleep -Milliseconds 400
    Type-Keys 'Q'; Type-Keys '{ESC}'
    Expect 'F2 with two texts selected edits neither' ((TextOf 'Plain') -eq 'PlainAB' -and (TextOf 'First line') -like '*ThirdC') ''

    "--- the Text tool: a click on something that is already there ---"
    Click-At 700 650
    $before = Count
    Click-At 50 436                                                     # the Text tool
    Click-At $plain[0] $plain[1]
    Type-Keys 'T'; Type-Keys '{ESC}'
    Expect 'Text tool: a click on an existing text edits it (no second text is made)' ((TextOf 'Plain') -eq 'PlainABT' -and (Count) -eq $before) "'$(TextOf 'Plain')', objects $before -> $(Count)"
    DoubleClick-At $plain[0] $plain[1]
    Type-Keys 'U'; Type-Keys '{ESC}'
    # The first click opens the text; the second lands in the edit box and puts the caret where it was clicked, so the typed letter goes there.
    $edited = (Objects | Where-Object { $_.type -eq 'text' -and $_.text -like 'Pl*ainABT' } | Select-Object -First 1).text
    Expect 'Text tool: a double-click on it opens that text (the letter goes in at the caret) and makes nothing new' ($null -ne $edited -and ($edited -replace 'U', '') -eq 'PlainABT' -and $edited.Contains('U') -and (Count) -eq $before) "'$edited', objects $before -> $(Count)"
    Click-At $note[0] $note[1]
    Type-Keys 'V'; Type-Keys '{ESC}'
    Expect 'Text tool: a click on a note edits the note' ((NoteText) -like '*wrapNMV' -and (Count) -eq $before) "'$(NoteText)', objects $before -> $(Count)"
    $empty = W 700 450
    Click-At $empty[0] $empty[1]
    Type-Keys 'Fresh'; Type-Keys '{ESC}'
    Expect 'Text tool: a click on empty board still makes a new text' ((TextOf 'Fresh') -eq 'Fresh' -and (Count) -eq $before + 1) "objects $before -> $(Count)"

    "--- the Note tool ---"
    $before = Count
    Click-At 50 480                                                     # the Note tool
    Click-At $note[0] $note[1]
    Type-Keys 'W'; Type-Keys '{ESC}'
    Expect 'Note tool: a click on an existing note edits it (no second note is made)' ((NoteText) -like '*wrapNMVW' -and (Count) -eq $before) "'$(NoteText)', objects $before -> $(Count)"
    $short = W 506 112
    Click-At $short[0] $short[1]
    Type-Keys 'X'; Type-Keys '{ESC}'
    $edited2 = (Objects | Where-Object { $_.type -eq 'text' -and $_.text -like '*X*' -and $_.text -like 'Pl*' } | Select-Object -First 1).text
    Expect 'Note tool: a click on a text edits that text' ($null -ne $edited2 -and ($edited2 -replace 'X', '') -eq $edited -and (Count) -eq $before) "'$edited2', objects $before -> $(Count)"
    $emptyToo = W 800 520
    Click-At $emptyToo[0] $emptyToo[1]
    Type-Keys 'Fresh note'; Type-Keys '{ESC}'
    Expect 'Note tool: a click on empty board still makes a new note' ((Count) -eq $before + 1) "objects $before -> $(Count)"
}
finally { Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
