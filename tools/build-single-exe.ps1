<#
  Builds the single-file Local Whiteboard: <OutputFolder>\LocalWhiteboard.exe

  A Windows App SDK app cannot run as a true single-file exe (its XAML framework looks for resource files beside the
  running exe), so this packs the whole self-contained app into a zip and embeds it in a small launcher. On first run the
  launcher unpacks the app into %LOCALAPPDATA%\LocalWhiteboard\app\<id>\ and starts it; after that it just starts it.

  Steps: 1) publish the app as a folder  2) zip it and take its id  3) build the launcher with the zip inside  4) copy the
  result. Everything the build writes goes inside the output folder; its scratch work folder is removed once the exe is
  written, so the folder then holds the exe alone.

  The version is the one in src\Directory.Build.props, which both projects take; the build date is stamped now.

  Usage:  pwsh tools\build-single-exe.ps1 [-OutputFolder <folder>]     (default: artifacts\single-exe)
#>
param(
    [string]$OutputFolder = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\single-exe')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$appProject = Join-Path $root 'src\LocalWhiteboard.App\LocalWhiteboard.App.csproj'
$launcherProject = Join-Path $root 'src\LocalWhiteboard.Launcher\LocalWhiteboard.Launcher.csproj'
$OutputFolder = [System.IO.Path]::GetFullPath($OutputFolder)
$work = Join-Path $OutputFolder 'work'
New-Item -ItemType Directory -Force $work | Out-Null

# The native (AOT) compiler finds the C++ linker by running Visual Studio's vswhere.exe, which is not on PATH in a plain shell.
$vsInstaller = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if ((Test-Path "$vsInstaller\vswhere.exe") -and ($env:PATH -notlike "*$vsInstaller*")) { $env:PATH = "$vsInstaller;$env:PATH" }

function Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Invoke-DotNet {
    $outputLines = & dotnet @args 2>&1
    # IL warnings are the trimming and native AOT ones, which the launcher must not have.
    $outputLines | Select-String -Pattern ' error |warning NETSDK|warning IL|Build succeeded|Error\(s\)' | ForEach-Object { Write-Host ("   " + $_.Line.Substring(0, [Math]::Min(200, $_.Line.Length))) }
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed (exit $LASTEXITCODE)`n$($outputLines | Select-Object -Last 25 | Out-String)" }
}

$version = ([xml](Get-Content (Join-Path $root 'src\Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'no <Version> found in src\Directory.Build.props' }
$buildDate = Get-Date -Format 'yyyy-MM-dd'
Write-Host "Building version $version, build date $buildDate, into $OutputFolder"

Step '1/4  Publish the app as a self-contained folder'
$appOut = Join-Path $work 'app'
Remove-Item $appOut -Recurse -Force -ErrorAction SilentlyContinue
Invoke-DotNet publish $appProject -c Release -r win-x64 '-p:Platform=x64' --artifacts-path $appOut '-p:SelfContained=true' '-p:PublishSingleFile=false' '-p:DebugType=none' "-p:BuildDate=$buildDate"
$appExe = Get-ChildItem (Join-Path $appOut 'publish') -Recurse -Filter 'LocalWhiteboard.exe' | Select-Object -First 1
if (-not $appExe) { throw "the published app was not found under $appOut\publish" }
$published = $appExe.DirectoryName
Write-Host "   $((Get-ChildItem $published -Recurse -File).Count) files"

Step '2/4  Pack it into a zip'
$payloadDir = Join-Path $work 'payload'
Remove-Item $payloadDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $payloadDir | Out-Null
$zip = Join-Path $payloadDir 'payload.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($published, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
$id = (Get-FileHash $zip -Algorithm SHA256).Hash.Substring(0, 16).ToLowerInvariant()
$idFile = Join-Path $payloadDir 'payload.id'
Set-Content -Path $idFile -Value $id -NoNewline
Write-Host ("   payload.zip {0:N1} MB, id {1}" -f ((Get-Item $zip).Length / 1MB), $id)

Step '3/4  Build the launcher around it'
$launcherOut = Join-Path $work 'launcher'
Remove-Item $launcherOut -Recurse -Force -ErrorAction SilentlyContinue
$launcherArguments = @($launcherProject, '-c', 'Release', '-r', 'win-x64', '--artifacts-path', $launcherOut, "-p:PayloadZip=$zip", "-p:PayloadIdFile=$idFile", '-p:DebugType=none')
try {
    Write-Host '   trying a native build (no .NET needed to run it)'
    Invoke-DotNet publish @launcherArguments '-p:PublishAot=true'
} catch {
    Write-Host '   native build was not possible here (it needs the C++ linker); using a self-contained single file instead' -ForegroundColor Yellow
    Remove-Item $launcherOut -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-DotNet publish @launcherArguments '-p:PublishSingleFile=true' '-p:SelfContained=true' '-p:PublishTrimmed=true' '-p:EnableCompressionInSingleFile=false'
}
$exe = Get-ChildItem (Join-Path $launcherOut 'publish') -Recurse -Filter 'LocalWhiteboard.exe' | Select-Object -First 1
if (-not $exe) { throw 'the launcher exe was not produced' }

Step '4/4  Write the result'
$output = Join-Path $OutputFolder 'LocalWhiteboard.exe'
Copy-Item $exe.FullName $output -Force
Remove-Item $work -Recurse -Force
Write-Host ("`nDone: {0}  ({1:N1} MB, version {2})" -f $output, ((Get-Item $output).Length / 1MB), $version) -ForegroundColor Green
