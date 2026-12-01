# Drives a private copy of the app with real mouse input. Nothing is sent unless the app's own window is in front,
# and only the process started here is ever closed.
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Native {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int Size; public int Flags; public IntPtr Cursor; public POINT Position; }
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO info);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT point);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder text, int count);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int count);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr instance, IntPtr name);
}
'@

# The exe a script drives: the one given with -Exe, or else the app's Release build
# (dotnet build src\LocalWhiteboard.App -c Release -p:Platform=x64).
function Resolve-AppExe([string]$Exe) {
    if (-not $Exe) { $Exe = Join-Path $PSScriptRoot '..\..\src\LocalWhiteboard.App\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\LocalWhiteboard.exe' }
    if (-not (Test-Path $Exe)) { throw "no app at $Exe; build it first" }
    return (Resolve-Path $Exe).Path
}

$script:proc = $null
$script:hwnd = [IntPtr]::Zero
$script:winLeft = 0
$script:winTop = 0

function Start-App([string]$Exe, [string]$BoardFile, [string]$DataFolder) {
    New-Item -ItemType Directory -Force -Path $DataFolder | Out-Null
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    $info.Arguments = '"' + $BoardFile + '"'
    $info.UseShellExecute = $false
    $info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $DataFolder
    $script:proc = [System.Diagnostics.Process]::Start($info)
    $deadline = (Get-Date).AddSeconds(30)
    while ($script:proc.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300; $script:proc.Refresh() }
    if ($script:proc.MainWindowHandle -eq 0) { throw 'the window never appeared' }
    Start-Sleep -Seconds 5
    $script:proc.Refresh()
    $script:hwnd = $script:proc.MainWindowHandle
    [Native]::SetForegroundWindow($script:hwnd) | Out-Null
    Start-Sleep -Milliseconds 800
    if ([Native]::GetForegroundWindow() -ne $script:hwnd) { throw 'the app is not in front; not sending any input' }
    $r = New-Object Native+RECT
    [Native]::GetWindowRect($script:hwnd, [ref]$r) | Out-Null
    $script:winLeft = $r.Left; $script:winTop = $r.Top
    # A mouse wheel turned while the test window is in front zooms the board (two notches once gave 70%). Ctrl+0 puts it back to 100%,
    # so every click below lands where the script expects. The scripts find the board on screen afterwards, so it does not matter
    # that the zoom is about the middle of the window.
    Key-Down 0x11; Key-Down 0x30; Key-Up 0x30; Key-Up 0x11
    Start-Sleep -Milliseconds 500
    "window at $($r.Left),$($r.Top) size $($r.Right - $r.Left)x$($r.Bottom - $r.Top)"
}

# Which window is in front, for a message: its title, its class and whether it belongs to the app.
function Describe-Front {
    $h = [Native]::GetForegroundWindow()
    $title = New-Object System.Text.StringBuilder 256; $class = New-Object System.Text.StringBuilder 256
    [Native]::GetWindowText($h, $title, 256) | Out-Null; [Native]::GetClassName($h, $class, 256) | Out-Null
    $owner = [uint32]0; [Native]::GetWindowThreadProcessId($h, [ref]$owner) | Out-Null
    $mine = if ($script:proc -and $owner -eq [uint32]$script:proc.Id) { "the app's own window" } else { "another program (process $owner)" }
    return "'$($title)' [$($class)], $mine"
}
# The window under a screen point, as the top-level window that owns it.
function Describe-WindowAt([int]$screenX, [int]$screenY) {
    $point = New-Object Native+POINT; $point.X = $screenX; $point.Y = $screenY
    $h = [Native]::GetAncestor([Native]::WindowFromPoint($point), 2)
    $title = New-Object System.Text.StringBuilder 256; $class = New-Object System.Text.StringBuilder 256
    [Native]::GetWindowText($h, $title, 256) | Out-Null; [Native]::GetClassName($h, $class, 256) | Out-Null
    $owner = [uint32]0; [Native]::GetWindowThreadProcessId($h, [ref]$owner) | Out-Null
    return [pscustomobject]@{ Mine = ($script:proc -and $owner -eq [uint32]$script:proc.Id); Text = "'$($title)' [$($class)] (process $owner)" }
}
function Assert-InFront {
    if ([Native]::GetForegroundWindow() -ne $script:hwnd) { throw "the app lost the front to $(Describe-Front); stopping so no input lands elsewhere" }
}

# Coordinates below are pixels in the captured window image.
function Move-To([double]$x, [double]$y) {
    Assert-InFront
    # Injected absolute input (0..65535 over the primary screen), so the app sees real pointer moves while a button is down.
    Add-Type -AssemblyName System.Windows.Forms
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $ax = [uint32]([Math]::Round(($script:winLeft + $x) * 65535.0 / ($screen.Width - 1)))
    $ay = [uint32]([Math]::Round(($script:winTop + $y) * 65535.0 / ($screen.Height - 1)))
    # Whatever is under the point must be the app, whatever is in front: another window covering it would get the click.
    $under = Describe-WindowAt ([int]($script:winLeft + $x)) ([int]($script:winTop + $y))
    if (-not $under.Mine) { throw "the point ($($script:winLeft + $x), $($script:winTop + $y)) is covered by $($under.Text), not the app; not sending input" }
    [Native]::mouse_event(0x8001, $ax, $ay, 0, [UIntPtr]::Zero)      # MOVE | ABSOLUTE
    Start-Sleep -Milliseconds 40
}
function Click-At([double]$x, [double]$y) {
    Move-To $x $y
    Assert-InFront
    [Native]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60
    [Native]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 400
}
function DoubleClick-At([double]$x, [double]$y) {
    Move-To $x $y
    Assert-InFront
    foreach ($i in 1, 2) {
        [Native]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 40
        [Native]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 70
    }
    Start-Sleep -Milliseconds 700
}
# Types into whatever has the keyboard focus in the app (SendKeys syntax: {ESC} for Escape).
function Type-Keys([string]$keys) {
    Add-Type -AssemblyName System.Windows.Forms
    Assert-InFront
    [System.Windows.Forms.SendKeys]::SendWait($keys)
    Start-Sleep -Milliseconds 500
}
# A script that stops in the middle of a drag or a chord would leave the button or a key held down, and the next script's
# clicks would then go wrong. What is held is remembered, and Stop-App lets it go.
$script:buttonHeld = $false
$script:heldKeys = [System.Collections.Generic.List[byte]]::new()
function Press-At([double]$x, [double]$y) { Move-To $x $y; Assert-InFront; [Native]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); $script:buttonHeld = $true; Start-Sleep -Milliseconds 80 }
function Release { Assert-InFront; [Native]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); $script:buttonHeld = $false; Start-Sleep -Milliseconds 400 }
function Reset-HeldInput {
    if ($script:buttonHeld) { [Native]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); $script:buttonHeld = $false }
    foreach ($key in @($script:heldKeys)) { [Native]::keybd_event($key, 0, 2, [UIntPtr]::Zero) }
    $script:heldKeys.Clear()
}
function Drag-Through($points) {
    Press-At $points[0][0] $points[0][1]
    for ($i = 1; $i -lt $points.Count; $i++) { Move-To $points[$i][0] $points[$i][1]; Start-Sleep -Milliseconds 30 }
    Release
}
function Key-Down([byte]$vk) { Assert-InFront; [Native]::keybd_event($vk, 0, 0, [UIntPtr]::Zero); $script:heldKeys.Add($vk); Start-Sleep -Milliseconds 60 }
function Key-Up([byte]$vk) { [Native]::keybd_event($vk, 0, 2, [UIntPtr]::Zero); [void]$script:heldKeys.Remove($vk); Start-Sleep -Milliseconds 120 }
function Chord([byte]$modifier, [byte]$vk) { Key-Down $modifier; Key-Down $vk; Key-Up $vk; Key-Up $modifier; Start-Sleep -Milliseconds 400 }
$VK_SHIFT = 0x10; $VK_CONTROL = 0x11; $VK_A = 0x41; $VK_Z = 0x5A

function Save-Capture([string]$OutPng) {
    $script:proc.Refresh()
    $r = New-Object Native+RECT
    [Native]::GetWindowRect($script:hwnd, [ref]$r) | Out-Null
    $w = $r.Right - $r.Left; $h = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [Native]::PrintWindow($script:hwnd, $hdc, 2) | Out-Null
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($OutPng, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# The first pixel (left to right, top to bottom) of exactly this colour, as image coordinates.
function Find-Pixel([string]$Png, [int]$R, [int]$G, [int]$B) {
    $bmp = [System.Drawing.Bitmap]::FromFile($Png)
    try {
        for ($y = 0; $y -lt $bmp.Height; $y++) {
            for ($x = 0; $x -lt $bmp.Width; $x++) {
                $c = $bmp.GetPixel($x, $y)
                if ($c.R -eq $R -and $c.G -eq $G -and $c.B -eq $B) { return @($x, $y) }
            }
        }
    } finally { $bmp.Dispose() }
    return $null
}

function Stop-App {
    Reset-HeldInput
    if ($script:proc -and -not $script:proc.HasExited) { $script:proc.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2 }
    if ($script:proc -and -not $script:proc.HasExited) { $script:proc.Kill() }
}

# The system cursor showing right now, by name (compared with the standard Windows cursors).
$script:CursorNames = @{ 32512 = 'Arrow'; 32513 = 'IBeam'; 32515 = 'Cross'; 32642 = 'SizeNWSE'; 32643 = 'SizeNESW'; 32644 = 'SizeWE'; 32645 = 'SizeNS'; 32646 = 'SizeAll'; 32649 = 'Hand' }
function Get-CursorName {
    $info = New-Object Native+CURSORINFO
    $info.Size = [System.Runtime.InteropServices.Marshal]::SizeOf($info)
    [Native]::GetCursorInfo([ref]$info) | Out-Null
    foreach ($id in $script:CursorNames.Keys) {
        if ([Native]::LoadCursor([IntPtr]::Zero, [IntPtr]$id) -eq $info.Cursor) { return $script:CursorNames[$id] }
    }
    return "unknown($($info.Cursor))"
}
# Moves the pointer there, gives the app a moment, and reads the cursor.
function Cursor-At([double]$x, [double]$y) { Move-To $x $y; Start-Sleep -Milliseconds 220; return (Get-CursorName) }


# Two modifier keys held while one key is pressed, e.g. Ctrl+Shift+C.
function Chord3([byte]$modifier1, [byte]$modifier2, [byte]$vk) {
    Key-Down $modifier1; Key-Down $modifier2; Key-Down $vk; Key-Up $vk; Key-Up $modifier2; Key-Up $modifier1; Start-Sleep -Milliseconds 400
}

# The picture on the clipboard, saved as a PNG; returns its size, or $null when the clipboard holds no picture.
# Reading a clipboard image needs a single-threaded apartment, which Windows PowerShell can be asked for.
function Save-ClipboardPicture([string]$OutPng) {
    Remove-Item $OutPng -ErrorAction SilentlyContinue
    $command = "Add-Type -AssemblyName System.Windows.Forms,System.Drawing; `$i = [System.Windows.Forms.Clipboard]::GetImage(); if (`$i) { `$i.Save('$OutPng', [System.Drawing.Imaging.ImageFormat]::Png); `$i.Dispose() }"
    & powershell.exe -NoProfile -STA -Command $command | Out-Null
    if (-not (Test-Path $OutPng)) { return $null }
    $img = [System.Drawing.Image]::FromFile($OutPng)
    $size = @($img.Width, $img.Height)
    $img.Dispose()
    return $size
}

# How many pixels (looking at every 2nd one) are close to a colour.
function Count-Pixels([string]$Png, [int]$R, [int]$G, [int]$B, [int]$Tolerance) {
    $bmp = [System.Drawing.Bitmap]::FromFile($Png)
    try {
        $n = 0
        for ($y = 0; $y -lt $bmp.Height; $y += 2) {
            for ($x = 0; $x -lt $bmp.Width; $x += 2) {
                $c = $bmp.GetPixel($x, $y)
                if ([Math]::Abs($c.R - $R) -le $Tolerance -and [Math]::Abs($c.G - $G) -le $Tolerance -and [Math]::Abs($c.B - $B) -le $Tolerance) { $n++ }
            }
        }
        return $n
    } finally { $bmp.Dispose() }
}

# A dialog the app opens (a file picker) is a different window, so "the app is in front" means: the window in front belongs to the app's process.
function Wait-AppDialog([int]$Seconds = 10) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $front = [Native]::GetForegroundWindow()
        $owner = [uint32]0
        [Native]::GetWindowThreadProcessId($front, [ref]$owner) | Out-Null
        if ($front -ne $script:hwnd -and $owner -eq [uint32]$script:proc.Id) { Start-Sleep -Milliseconds 700; return $true }
        Start-Sleep -Milliseconds 250
    }
    return $false
}

# The box (left, top, right, bottom) of the pixels close to a colour inside a region of the capture, looking at every pixel; $null if there are none.
function Find-ColourBoxIn([string]$Png, [int]$R, [int]$G, [int]$B, [int]$Tolerance, [int]$Left, [int]$Top, [int]$Right, [int]$Bottom) {
    $bmp = [System.Drawing.Bitmap]::FromFile($Png)
    try {
        $x0 = [int]::MaxValue; $y0 = [int]::MaxValue; $x1 = -1; $y1 = -1
        for ($y = $Top; $y -lt [Math]::Min($Bottom, $bmp.Height); $y++) {
            for ($x = $Left; $x -lt [Math]::Min($Right, $bmp.Width); $x++) {
                $c = $bmp.GetPixel($x, $y)
                if ([Math]::Abs($c.R - $R) -le $Tolerance -and [Math]::Abs($c.G - $G) -le $Tolerance -and [Math]::Abs($c.B - $B) -le $Tolerance) {
                    if ($x -lt $x0) { $x0 = $x }; if ($x -gt $x1) { $x1 = $x }
                    if ($y -lt $y0) { $y0 = $y }; if ($y -gt $y1) { $y1 = $y }
                }
            }
        }
        if ($x1 -lt 0) { return $null }
        return @($x0, $y0, $x1, $y1)
    } finally { $bmp.Dispose() }
}

# A control the app names for accessibility (AutomationProperties.Name), found through UI Automation in the app's own
# process: menus that pop up are found too. Waits up to the given seconds for it to show.
function Find-NamedElement([string]$Name, [int]$Seconds = 5) {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $automation = [System.Windows.Automation.AutomationElement]
    $condition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition($automation::ProcessIdProperty, $script:proc.Id)),
        (New-Object System.Windows.Automation.PropertyCondition($automation::NameProperty, $Name)))
    $deadline = (Get-Date).AddSeconds($Seconds)
    do {
        $element = $automation::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if ($element -and -not $element.Current.IsOffscreen) { return $element }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $deadline)
    throw "the app shows no control named '$Name'"
}
# The middle of a named control, as pixels of a capture.
function Find-Named([string]$Name) {
    $box = (Find-NamedElement $Name).Current.BoundingRectangle
    return @(($box.X + ($box.Width / 2) - $script:winLeft), ($box.Y + ($box.Height / 2) - $script:winTop))
}
# A real click on a named control.
function Press-Named([string]$Name) { $at = Find-Named $Name; Click-At $at[0] $at[1] }
# Whether a named control can be pressed now, or is greyed out.
function Test-NamedEnabled([string]$Name) { return (Find-NamedElement $Name).Current.IsEnabled }

# Where the buttons are in the 1280 x 800 window, as pixels of a capture. The panel on the right appears while something is
# selected; it is centred down the window, so a button added to it moves all the others (read them again with Find-Named).
# The text buttons are where they are while a text (not a note) is selected: the bottom panel is centred, so its buttons
# move with whatever else it shows.
$UI = @{
    Duplicate = @(1239, 224); TurnLeft = @(1239, 267); TurnRight = @(1239, 301)
    ToFront = @(1239, 344); Forward = @(1239, 378); Backward = @(1239, 412); ToBack = @(1239, 446)
    Delete = @(1239, 600)
    ExportPng = @(427, 68); CopyPicture = @(471, 68); SnapToggle = @(681, 68); DarkToggle = @(725, 68)
    Bold = @(786, 755); Italic = @(820, 755); Underline = @(854, 755); AlignLeft = @(899, 755); AlignCenter = @(932, 755); AlignRight = @(966, 755)
}
