# Retakes the README's screenshots (docs\images) from the app's Release build, on the board make_demo_board.py makes.
# Run it after a change to the interface, look at every picture, and commit them. It moves the real mouse.
#   .\Capture-Readme.ps1 [-Exe <file>] [-Out <folder>] [-Only selection,editing]
param([string]$Exe, [string]$Out = (Join-Path $PSScriptRoot '..\..\docs\images'),
    [string[]]$Only = @('overview', 'selection', 'editing', 'dark-ruler', 'about'))
. "$PSScriptRoot\AppDriver.ps1"
Add-Type -Namespace Readme -Name Window -MemberDefinition '[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr hwnd, int command);'
$exe = Resolve-AppExe $Exe
$Out = (Resolve-Path $Out).Path
$work = Join-Path $PSScriptRoot 'out\readme'
New-Item -ItemType Directory -Force $work | Out-Null

foreach ($shot in $Only) {
    $dark = $shot -eq 'dark-ruler'
    $board = Join-Path $work $(if ($dark) { 'demo-dark.localwhiteboard' } else { 'demo.localwhiteboard' })
    python (Join-Path $PSScriptRoot 'make_demo_board.py') $board $(if ($dark) { '--dark' })
    $data = Join-Path $work "data_$shot"
    Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force $data | Out-Null
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $exe; $info.Arguments = '"' + $board + '"'; $info.UseShellExecute = $false
    $info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $data
    # Not Start-App: that puts the zoom back to 100%, and these pictures keep the board's own view.
    $script:proc = [System.Diagnostics.Process]::Start($info)
    try {
        $deadline = (Get-Date).AddSeconds(30)
        while ($script:proc.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300; $script:proc.Refresh() }
        Start-Sleep -Seconds 5
        $script:proc.Refresh(); $script:hwnd = $script:proc.MainWindowHandle
        # Windows may refuse to bring another process's window forward; minimizing and restoring it gets it there.
        [Readme.Window]::ShowWindow($script:hwnd, 6) | Out-Null
        [Readme.Window]::ShowWindow($script:hwnd, 9) | Out-Null
        [Native]::SetForegroundWindow($script:hwnd) | Out-Null
        Start-Sleep -Milliseconds 800
        Assert-InFront
        $r = New-Object Native+RECT; [Native]::GetWindowRect($script:hwnd, [ref]$r) | Out-Null
        $script:winLeft = $r.Left; $script:winTop = $r.Top
        switch ($shot) {
            'overview' { Type-Keys 'p' }
            'selection' { Type-Keys 'v'; Click-At 611 590 }
            'editing' {
                Type-Keys 'v'; DoubleClick-At 633 390
                Type-Keys '^{END}'; Type-Keys '{ENTER}'; Type-Keys "$([char]0x2022) Dark board"
            }
            'dark-ruler' {
                Type-Keys 'r'; Type-Keys 'p'
                # The ruler comes up mid-window: drag it below the drawing, take the red ink and run the pen along its edge.
                Drag-Through @(@(640, 411), @(640, 550), @(640, 690))
                Click-At 452 755
                Drag-Through @(@(300, 660), @(500, 658), @(750, 661), @(980, 660))
            }
            'about' { Type-Keys '{F1}' }
        }
        Start-Sleep -Seconds 1
        Save-Capture (Join-Path $Out "$shot.png")
        "saved $shot.png ($($r.Right - $r.Left)x$($r.Bottom - $r.Top))"
    } finally {
        Reset-HeldInput
        # Killed rather than closed, so an edited board does not stop on the question about saving.
        if (-not $script:proc.HasExited) { $script:proc.Kill() }
    }
}
