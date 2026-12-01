param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_actions"; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue

$script:passed = 0; $script:failed = @()
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-70} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}
function Objects { Start-Sleep -Milliseconds 1700; return (Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json).objs }
# The objects back to front, as short names: note, rect, ellipse, text.
function Order { return (Objects | ForEach-Object { if ($_.type -eq 'shape') { $_.kind } else { $_.type } }) -join ' ' }
function Press($button) { Click-At $button[0] $button[1] }

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Save-Capture "$s\a0.png"; $o = Find-Pixel "$s\a0.png" 255 0 255
    function W([double]$wx, [double]$wy) { return @(($o[0] + $wx), ($o[1] + $wy)) }
    Click-At 50 125

    "--- with nothing selected the panel is not there ---"
    Press $UI.Delete
    Expect 'a click where the panel buttons would be does nothing (the panel is hidden)' ((Order) -eq 'note rect ellipse text') "'$(Order)'"
    Save-Capture "$s\a1_nothing_selected.png"

    "--- arrange: the four buttons ---"
    $rect = W 200 150; Click-At $rect[0] $rect[1]
    Start-Sleep -Milliseconds 600
    Save-Capture "$s\a2_selected.png"
    Press $UI.Forward;  Expect 'Bring forward moves it one step up' ((Order) -eq 'note ellipse rect text') "'$(Order)'"
    Press $UI.Backward; Expect 'Send backward moves it one step down' ((Order) -eq 'note rect ellipse text') "'$(Order)'"
    Press $UI.ToFront;  Expect 'Bring to front puts it on top of everything' ((Order) -eq 'note ellipse text rect') "'$(Order)'"
    Press $UI.ToBack;   Expect 'Send to back puts it under everything' ((Order) -eq 'rect note ellipse text') "'$(Order)'"

    "--- duplicate, turn, delete ---"
    Press $UI.Duplicate
    $afterDuplicate = Objects
    Expect 'Duplicate makes a second rectangle' (@($afterDuplicate).Count -eq 5 -and @($afterDuplicate | Where-Object { $_.kind -eq 'rect' }).Count -eq 2) "$(@($afterDuplicate).Count) objects"
    Press $UI.TurnRight
    $copy = Objects | Where-Object { $_.kind -eq 'rect' -and $_.angle } | Select-Object -First 1
    Expect 'Turn right turns the selected copy a quarter to the right' ($null -ne $copy -and [Math]::Abs($copy.angle - 90) -lt 0.01) "angle $($copy.angle)"
    Press $UI.TurnLeft; Press $UI.TurnLeft
    $copy = Objects | Where-Object { $_.kind -eq 'rect' -and $_.angle } | Select-Object -First 1
    Expect 'two Turn lefts later it is a quarter to the left' ($null -ne $copy -and [Math]::Abs($copy.angle + 90) -lt 0.01) "angle $($copy.angle)"
    $deleteAt = Find-Named 'Delete'
    Click-At $deleteAt[0] $deleteAt[1]
    $afterDelete = Objects
    Expect 'Delete removes the selected copy and keeps the original' (@($afterDelete).Count -eq 4 -and @($afterDelete | Where-Object { $_.kind -eq 'rect' -and -not $_.angle }).Count -eq 1) "$(@($afterDelete).Count) objects"
    Click-At $deleteAt[0] $deleteAt[1]
    Expect 'then nothing is selected, the panel is hidden, and another click there does nothing' (@(Objects).Count -eq 4) "$(@(Objects).Count) objects"

    "--- the panel stays out of the way of the bottom one ---"
    $t = W 150 315; Click-At $t[0] $t[1]
    Start-Sleep -Milliseconds 700
    Save-Capture "$s\a3_text_selected.png"
}
finally { Stop-App }

"`n$($script:passed) as expected, $($script:failed.Count) wrong"
$script:failed
