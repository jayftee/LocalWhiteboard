param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
$s = $Out; New-Item -ItemType Directory -Force -Path $s | Out-Null
. "$PSScriptRoot\AppDriver.ps1"
Add-Type -AssemblyName System.Windows.Forms
$exe = Resolve-AppExe $Exe
$data = "$s\appdata_export"
Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
$target = "$s\exported_board.png"
Remove-Item $target -ErrorAction SilentlyContinue

# Export PNG goes through the Save dialog. This clicks the button, waits for the dialog (a window of the app's own process, in
# front), types the file name and presses Enter, and then looks at the file: the same board must come out as Copy as picture gave.
$failed = @(); $passed = 0
function Expect([string]$label, [bool]$ok, [string]$detail) {
    if ($ok) { $script:passed++ } else { $script:failed += "$label : $detail" }
    "{0,-66} {1}  {2}" -f $label, $(if ($ok) { 'ok' } else { 'WRONG' }), $detail
}

try {
    Start-App -Exe $exe -BoardFile "$s\drive.localwhiteboard" -DataFolder $data | Out-Null
    Click-At $UI.ExportPng[0] $UI.ExportPng[1]                         # Export PNG
    $dialog = Wait-AppDialog
    Expect 'the Save dialog opened' $dialog ''
    if ($dialog) {
        [System.Windows.Forms.SendKeys]::SendWait($target.Replace('(', '{(}').Replace(')', '{)}') + '{ENTER}')
        Start-Sleep -Seconds 4
    }
}
finally { Stop-App }

Expect 'the PNG file was written' (Test-Path $target) $target
if (Test-Path $target) {
    $img = [System.Drawing.Image]::FromFile($target); $size = @($img.Width, $img.Height); $img.Dispose()
    # the whole board, at twice the size: the same picture Copy as picture makes from the same board (1364 x 819)
    Expect 'it is the whole board at twice the size, with its margin' ($size[0] -eq 1364 -and $size[1] -eq 819) "$($size -join ' x ') (expected 1364 x 819)"
    $red = Count-Pixels $target 224 49 49 25; $green = Count-Pixels $target 47 158 68 25; $magenta = Count-Pixels $target 255 0 255 10
    Expect 'it shows the rectangle, the ellipse and the note' ($red -gt 100 -and $green -gt 100 -and $magenta -gt 100) "$red red, $green green, $magenta magenta"
}
"`n$passed as expected, $($failed.Count) wrong"
$failed
