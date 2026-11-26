param([Parameter(Mandatory)] [string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'), [string] $Board = (Join-Path $Out 'drive.localwhiteboard'))
# Starts a built (single-file) exe the way a user would, with a private data folder, waits for the real app window (the launcher
# unpacks the app first), captures it, and closes only what it started.
$s = $Out
. "$PSScriptRoot\AppDriver.ps1"
$data = Join-Path $s 'appdata_smoke'; Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $data | Out-Null
$before = @(Get-Process LocalWhiteboard -ErrorAction SilentlyContinue | ForEach-Object Id)
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $Exe; $info.Arguments = '"' + $Board + '"'; $info.UseShellExecute = $false
$info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $data
$launcher = [System.Diagnostics.Process]::Start($info)
$app = $null
$deadline = (Get-Date).AddSeconds(90)
while ((Get-Date) -lt $deadline -and -not $app) {
    Start-Sleep -Milliseconds 500
    $app = Get-Process LocalWhiteboard -ErrorAction SilentlyContinue | Where-Object { $_.Id -notin $before -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1
}
if (-not $app) { Stop-Process -Id $launcher.Id -ErrorAction SilentlyContinue; throw 'the app window never appeared' }
"launcher pid $($launcher.Id) (exited: $($launcher.HasExited)); app pid $($app.Id), path $($app.Path)"
Start-Sleep -Seconds 4
$script:hwnd = $app.MainWindowHandle; $script:proc = $app
Save-Capture "$s\smoke.png"
"title: $($app.MainWindowTitle)"
$app.CloseMainWindow() | Out-Null
Start-Sleep -Seconds 2
if (-not $app.HasExited) { $app.Kill() }
"app closed: $($app.HasExited)"
