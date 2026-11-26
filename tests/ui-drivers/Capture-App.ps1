param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $BoardFile,
    [Parameter(Mandatory)] [string] $DataFolder,
    [Parameter(Mandatory)] [string] $OutPng,
    [int] $WaitSeconds = 6,
    [string] $Keys = ''
)

# Starts a private copy of the app (its own data folder, so it never touches real work or joins a running copy),
# captures the window's own pixels, and closes only the process started here.
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Win {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@

New-Item -ItemType Directory -Force -Path $DataFolder | Out-Null
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $Exe
$info.Arguments = '"' + $BoardFile + '"'
$info.UseShellExecute = $false
$info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $DataFolder
$proc = [System.Diagnostics.Process]::Start($info)
try {
    $deadline = (Get-Date).AddSeconds(30)
    while ($proc.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300; $proc.Refresh() }
    if ($proc.MainWindowHandle -eq 0) { throw 'the window never appeared' }
    Start-Sleep -Seconds $WaitSeconds
    $proc.Refresh()
    $h = $proc.MainWindowHandle
    if ($Keys -ne '') {
        # Keys go to whatever is in front, so they are only sent once this window is confirmed to be the one in front.
        [Win]::SetForegroundWindow($h) | Out-Null
        Start-Sleep -Milliseconds 800
        if ([Win]::GetForegroundWindow() -eq $h) { [System.Windows.Forms.SendKeys]::SendWait($Keys); Start-Sleep -Seconds 2; "sent keys $Keys" }
        else { 'NOT in front: keys were not sent' }
    }
    $r = New-Object Win+RECT
    [Win]::GetWindowRect($h, [ref]$r) | Out-Null
    $w = $r.Right - $r.Left; $ht = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap $w, $ht
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    $ok = [Win]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($OutPng, [System.Drawing.Imaging.ImageFormat]::Png)
    "captured ${w}x${ht} printwindow=$ok pid=$($proc.Id)"
}
finally {
    if (-not $proc.HasExited) { $proc.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2 }
    if (-not $proc.HasExited) { $proc.Kill() }
}
