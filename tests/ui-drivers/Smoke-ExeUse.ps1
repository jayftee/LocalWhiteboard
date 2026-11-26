param([Parameter(Mandatory)] [string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'))
# A short real use of a built exe: select the rectangle, turn it, switch snap on, draw a shape, then read what the exe autosaved.
$s = $Out
. "$PSScriptRoot\AppDriver.ps1"
$board = Join-Path $s 'drive.localwhiteboard'
$data = Join-Path $s 'appdata_smoke2'; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $data | Out-Null
$before = @(Get-Process LocalWhiteboard -ErrorAction SilentlyContinue | ForEach-Object Id)
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $Exe; $info.Arguments = '"' + $board + '"'; $info.UseShellExecute = $false
$info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $data
$launcher = [System.Diagnostics.Process]::Start($info)
$app = $null; $deadline = (Get-Date).AddSeconds(90)
while ((Get-Date) -lt $deadline -and -not $app) {
    Start-Sleep -Milliseconds 500
    $app = Get-Process LocalWhiteboard -ErrorAction SilentlyContinue | Where-Object { $_.Id -notin $before -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1
}
if (-not $app) { throw 'the app window never appeared' }
try {
    $script:proc = $app; $script:hwnd = $app.MainWindowHandle
    Start-Sleep -Seconds 4
    [Native]::SetForegroundWindow($script:hwnd) | Out-Null; Start-Sleep -Milliseconds 800
    $r = New-Object Native+RECT; [Native]::GetWindowRect($script:hwnd, [ref]$r) | Out-Null
    $script:winLeft = $r.Left; $script:winTop = $r.Top
    Assert-InFront
    Key-Down 0x11; Key-Down 0x30; Key-Up 0x30; Key-Up 0x11; Start-Sleep -Milliseconds 500      # Ctrl+0: 100%
    Save-Capture "$s\smoke2_0.png"
    $o = Find-Pixel "$s\smoke2_0.png" 255 0 255
    Click-At 50 125
    Click-At ($o[0] + 200) ($o[1] + 150)
    Start-Sleep -Milliseconds 600
    Click-At $UI.TurnRight[0] $UI.TurnRight[1]
    Key-Down 0x47; Key-Up 0x47                                                                 # G: snap on
    Click-At 36 662                                                                            # the rectangle shape tool
    Drag-Through @(@(($o[0] + 513), ($o[1] + 227)), @(($o[0] + 560), ($o[1] + 250)), @(($o[0] + 651), ($o[1] + 288)))
    Start-Sleep -Milliseconds 2200
    $saved = Get-Content "$data\autosave.localwhiteboard" -Raw | ConvertFrom-Json
    $rect = $saved.objs | Where-Object { $_.kind -eq 'rect' } | Select-Object -First 1
    $drawn = $saved.objs | Where-Object { $_.kind -eq 'rect' } | Select-Object -Last 1
    "turned rectangle angle: $($rect.angle)   (expected 90)"
    "snap saved: $($saved.snap)   (expected True)"
    "new rectangle: ($($drawn.x1), $($drawn.y1)) to ($($drawn.x2), $($drawn.y2))   (expected on 40-unit lines)"
    Save-Capture "$s\smoke2_1.png"
}
finally {
    $app.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2
    if (-not $app.HasExited) { $app.Kill() }
}
