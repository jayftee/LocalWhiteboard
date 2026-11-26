param([string] $Exe, [string] $Out = (Join-Path $PSScriptRoot 'out'), [string[]] $Only)
# Makes the test boards and runs every Run-*.ps1 against one exe (the app's Release build unless -Exe names another),
# saving each script's report as <script>.txt in the output folder next to its snapshots. -Only Turning,Snap runs just those.
. "$PSScriptRoot\AppDriver.ps1"
$exePath = Resolve-AppExe $Exe
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$Out = (Resolve-Path $Out).Path

foreach ($board in 'drive', 'edit', 'format', 'text') {
    & python (Join-Path $PSScriptRoot "make_${board}_board.py") (Join-Path $Out "$board.localwhiteboard") | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "make_${board}_board.py failed" }
}

$drivers = Get-ChildItem $PSScriptRoot -Filter 'Run-*.ps1' | Where-Object { $_.Name -ne 'Run-All.ps1' }
if ($Only) { $drivers = $drivers | Where-Object { $_.BaseName.Substring(4) -in $Only } }
"running $(@($drivers).Count) scripts against $exePath"
foreach ($driver in $drivers) {
    $report = Join-Path $Out "$($driver.BaseName).txt"
    "--- $($driver.BaseName)"
    try { & $driver.FullName -Exe $exePath -Out $Out *>&1 | ForEach-Object { "$_" } | Tee-Object -FilePath $report | Select-Object -Last 3 }
    catch { "STOPPED: $_" | Tee-Object -FilePath $report -Append }
}
