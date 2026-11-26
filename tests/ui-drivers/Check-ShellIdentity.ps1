param(
    [Parameter(Mandatory)] [string] $Exe,
    [string] $Out = (Join-Path $PSScriptRoot 'out'),
    [string] $AppExe
)
# Checks the taskbar identity of the app's window (ticket 37, user story 48), so that a pin survives an update. It reads the
# window's property store, first with the app started through a built single-file exe (-Exe), then with the app exe started
# directly (-AppExe; by default the one the launcher unpacked and started).
#
#   Started through the single-file exe: the AppUserModelID is jayftee.LocalWhiteboard, the relaunch command is the launcher
#   in quotes, the relaunch icon is "<launcher>,0", and the relaunch display name is "Local Whiteboard".
#   Started directly: the AppUserModelID is the same, and the three relaunch properties are not set.
#
# The launcher registers the .localwhiteboard file type under HKCU as it starts. The script exports the association before the
# run, puts it back afterwards (whatever happened), and checks it is back byte for byte. Each copy of the app gets its own
# private data folder, and only the processes the script started are closed. As every launch does, the launcher also
# removes the unpacked folders of older builds that are not running.
#
# Prints one PASS or FAIL line per check and a total; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
# The copy under test is found as a new LocalWhiteboard process with a window, so no other copy may be running, or start,
# while the check runs.
if (Get-Process LocalWhiteboard -ErrorAction SilentlyContinue) { throw 'close every copy of Local Whiteboard before running this check' }
New-Item -ItemType Directory -Force $Out | Out-Null

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class WindowProperties
{
    private static readonly Guid AppUserModelSet = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, IntPtr value);
        [PreserveSig] int SetValue(ref PropertyKey key, IntPtr value);
        [PreserveSig] int Commit();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

    [DllImport("propsys.dll", CharSet = CharSet.Unicode)]
    private static extern int PropVariantToStringAlloc(IntPtr value, out IntPtr text);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(IntPtr value);

    /// Reads one System.AppUserModel property of a window as text, or null when it is not set.
    public static string Read(IntPtr window, uint propertyId)
    {
        var iid = typeof(IPropertyStore).GUID;
        IPropertyStore store;
        Marshal.ThrowExceptionForHR(SHGetPropertyStoreForWindow(window, ref iid, out store));
        var key = new PropertyKey { FormatId = AppUserModelSet, PropertyId = propertyId };
        var value = Marshal.AllocCoTaskMem(24);
        try
        {
            for (var offset = 0; offset < 24; offset += 8) { Marshal.WriteInt64(value, offset, 0); }
            Marshal.ThrowExceptionForHR(store.GetValue(ref key, value));
            if (Marshal.ReadInt16(value) == 0)
            {
                return null;
            }

            IntPtr text;
            Marshal.ThrowExceptionForHR(PropVariantToStringAlloc(value, out text));
            try { return Marshal.PtrToStringUni(text); } finally { Marshal.FreeCoTaskMem(text); }
        }
        finally
        {
            PropVariantClear(value);
            Marshal.FreeCoTaskMem(value);
            Marshal.ReleaseComObject(store);
        }
    }
}
'@

$associationKeys = 'HKCU\Software\Classes\.localwhiteboard', 'HKCU\Software\Classes\LocalWhiteboard.Board'

function Export-Association([string] $folder) {
    New-Item -ItemType Directory -Force $folder | Out-Null
    Get-ChildItem $folder -Filter *.reg | Remove-Item
    foreach ($key in $associationKeys) {
        $file = Join-Path $folder ((Split-Path $key -Leaf).TrimStart('.') + '.reg')
        & reg.exe query $key 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) {
            & reg.exe export $key $file /y | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "could not export $key" }
        }
    }
}

function Restore-Association([string] $folder) {
    foreach ($key in $associationKeys) {
        & reg.exe query $key 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { & reg.exe delete $key /f | Out-Null }
    }
    foreach ($file in Get-ChildItem $folder -Filter *.reg) {
        & reg.exe import $file.FullName 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "could not import $($file.Name)" }
    }
}

function Get-FolderHashes([string] $folder) {
    @(Get-ChildItem $folder -Filter *.reg | Sort-Object Name | ForEach-Object { "$($_.Name) $((Get-FileHash $_.FullName).Hash)" }) -join '; '
}

$script:failures = 0
function Format-Value($value) { if ($null -eq $value) { '(not set)' } else { $value } }

# Compares case-sensitively, or, with -Path, ignoring case, as Windows paths do.
function Check([string] $what, $expected, $actual, [switch] $Path) {
    $same = if ($Path) { $expected -eq $actual } else { $expected -ceq $actual }
    if ($same) { "PASS  $what = $(Format-Value $actual)" }
    else { $script:failures++; "FAIL  $what = $(Format-Value $actual); expected $(Format-Value $expected)" }
}

# Starts an exe with a private data folder and waits for a new app window, then for the launcher (when one was started) to
# finish its registration and clean-up. Returns the app's process.
function Start-Copy([string] $file, [string] $dataName) {
    $data = Join-Path $Out $dataName
    Remove-Item -Recurse -Force $data -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force $data | Out-Null
    $runningIds = @(Get-Process LocalWhiteboard -ErrorAction SilentlyContinue | ForEach-Object Id)
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $file
    $info.UseShellExecute = $false
    $info.EnvironmentVariables['LOCAL_WHITEBOARD_DATA'] = $data
    $info.EnvironmentVariables.Remove('LOCAL_WHITEBOARD_LAUNCHER')
    $started = [System.Diagnostics.Process]::Start($info)
    $app = $null
    $deadline = (Get-Date).AddSeconds(90)
    while ((Get-Date) -lt $deadline -and -not $app) {
        Start-Sleep -Milliseconds 500
        $app = Get-Process LocalWhiteboard -ErrorAction SilentlyContinue |
            Where-Object { $_.Id -notin $runningIds -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1
    }
    if (-not $app) {
        Stop-Process -Id $started.Id -ErrorAction SilentlyContinue
        throw "no app window appeared for $file"
    }
    if ($started.Id -ne $app.Id -and -not $started.WaitForExit(30000)) { throw "the launcher $file did not finish" }
    Start-Sleep -Seconds 2
    $app
}

function Stop-Copy($app) {
    $app.CloseMainWindow() | Out-Null
    if (-not $app.WaitForExit(10000)) { $app.Kill() }
}

# The System.AppUserModel property ids.
$propertyIds = [ordered]@{ Id = 5; Command = 2; Icon = 3; DisplayName = 4 }

function Read-Identity($app) {
    $window = $app.MainWindowHandle
    $identity = [ordered]@{}
    foreach ($name in $propertyIds.Keys) { $identity[$name] = [WindowProperties]::Read($window, $propertyIds[$name]) }
    $identity
}

$saved = Join-Path $Out 'association-before'
$restored = Join-Path $Out 'association-after'
Export-Association $saved
"association saved: $(Get-FolderHashes $saved)"
try {
    $app = Start-Copy $Exe 'appdata_identity_launcher'
    "through the single-file exe: app pid $($app.Id), $($app.Path)"
    if (-not $AppExe) { $AppExe = $app.Path }
    try { $identity = Read-Identity $app } finally { Stop-Copy $app }
    Check 'launcher: System.AppUserModel.ID' 'jayftee.LocalWhiteboard' $identity.Id
    Check 'launcher: RelaunchCommand' "`"$Exe`"" $identity.Command -Path
    Check 'launcher: RelaunchIconResource' "$Exe,0" $identity.Icon -Path
    Check 'launcher: RelaunchDisplayNameResource' 'Local Whiteboard' $identity.DisplayName

    $direct = Start-Copy $AppExe 'appdata_identity_direct'
    "the app exe directly: app pid $($direct.Id), $($direct.Path)"
    try { $identity = Read-Identity $direct } finally { Stop-Copy $direct }
    Check 'direct: System.AppUserModel.ID' 'jayftee.LocalWhiteboard' $identity.Id
    Check 'direct: RelaunchCommand' $null $identity.Command
    Check 'direct: RelaunchIconResource' $null $identity.Icon
    Check 'direct: RelaunchDisplayNameResource' $null $identity.DisplayName
}
catch {
    $script:failures++
    "FAIL  the run stopped: $_"
}
finally {
    Restore-Association $saved
    Export-Association $restored
    Check 'file association restored byte for byte' (Get-FolderHashes $saved) (Get-FolderHashes $restored)
}

"$script:failures failed"
exit $script:failures
