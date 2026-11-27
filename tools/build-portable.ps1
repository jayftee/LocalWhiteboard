<#
  Builds the portable Local Whiteboard for developers: <OutputFolder>\LocalWhiteboard-<version>-portable-win-x64.zip

  The app is published framework-dependent: it runs on the .NET 10 runtime already installed on the machine
  (Microsoft.NETCore.App, which every .NET 10 SDK includes), and carries the Windows App SDK and Win2D itself, so nothing
  else needs installing. Unzipped, it runs from its own folder: nothing is unpacked elsewhere and no file type is
  registered. The zip holds one folder, LocalWhiteboard-<version>, so unzipping it never spills files.

  Everything the build writes goes inside the output folder; its scratch work folder is removed once the zip is written.
  The version is the one in src\Directory.Build.props; the build date is stamped now.

  Usage:  pwsh tools\build-portable.ps1 [-OutputFolder <folder>]     (default: artifacts\portable)
#>
param(
    [string]$OutputFolder = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\portable')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$appProject = Join-Path $root 'src\LocalWhiteboard.App\LocalWhiteboard.App.csproj'
$OutputFolder = [System.IO.Path]::GetFullPath($OutputFolder)
$work = Join-Path $OutputFolder 'work'
New-Item -ItemType Directory -Force $work | Out-Null

function Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Invoke-DotNet {
    $outputLines = & dotnet @args 2>&1
    $outputLines | Select-String -Pattern ' error |warning NETSDK|Build succeeded|Error\(s\)' | ForEach-Object { Write-Host ("   " + $_.Line.Substring(0, [Math]::Min(200, $_.Line.Length))) }
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed (exit $LASTEXITCODE)`n$($outputLines | Select-Object -Last 25 | Out-String)" }
}

$version = ([xml](Get-Content (Join-Path $root 'src\Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'no <Version> found in src\Directory.Build.props' }
$buildDate = Get-Date -Format 'yyyy-MM-dd'
$name = "LocalWhiteboard-$version"
Write-Host "Building portable version $version, build date $buildDate, into $OutputFolder"

Step '1/2  Publish the app, framework-dependent'
$appOut = Join-Path $work 'app'
Invoke-DotNet publish $appProject -c Release -r win-x64 '-p:Platform=x64' --artifacts-path $appOut '-p:SelfContained=false' '-p:PublishSingleFile=false' '-p:DebugType=none' "-p:BuildDate=$buildDate"
$appExe = Get-ChildItem (Join-Path $appOut 'publish') -Recurse -Filter 'LocalWhiteboard.exe' | Select-Object -First 1
if (-not $appExe) { throw "the published app was not found under $appOut\publish" }

Step '2/2  Zip it'
$folder = Join-Path $work $name
Move-Item $appExe.DirectoryName $folder
Set-Content -Path (Join-Path $folder 'README.txt') -Encoding utf8 -Value @"
Local Whiteboard $version, portable build (x64)

Run LocalWhiteboard.exe. It needs the .NET 10 runtime (Microsoft.NETCore.App), which every .NET 10 SDK includes;
without it, Windows offers the download: https://dotnet.microsoft.com/download/dotnet/10.0

This build runs from this folder and registers nothing: double-clicking a .localwhiteboard file will not open it here.
Your autosave and the log are kept in %LOCALAPPDATA%\LocalWhiteboard, shared with the installed version.

https://github.com/jayftee/LocalWhiteboard
"@
$output = Join-Path $OutputFolder "$name-portable-win-x64.zip"
Remove-Item $output -Force -ErrorAction SilentlyContinue
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($folder, $output, [System.IO.Compression.CompressionLevel]::Optimal, $true)
$fileCount = (Get-ChildItem $folder -Recurse -File).Count
Remove-Item $work -Recurse -Force
Write-Host ("`nDone: {0}  ({1:N1} MB, {2} files, version {3})" -f $output, ((Get-Item $output).Length / 1MB), $fileCount, $version) -ForegroundColor Green
