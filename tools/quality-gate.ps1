<#
  The quality gate: what every ticket must pass before it is done.

    1. Build the whole solution from scratch with every warning treated as an error (analyzers included).
    2. Run every test (the Slow ones too) with code coverage, written as Cobertura XML.
    3. Each platform-free project (Domain, Persistence, Editor) needs at least 90% line and 85% branch coverage.
       A project with no source files yet has nothing to cover and is reported as such.
    4. No method anywhere in the solution may have a CRAP score above 15 (Crap4DotNet).

  Usage:  pwsh tools\quality-gate.ps1 [-Configuration Debug|Release]
  Output: artifacts\coverage.cobertura.xml and artifacts\crap.json; exit code 0 when the gate passes, 1 when it fails.
#>
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$solution = Join-Path $root 'LocalWhiteboard.slnx'
$artifactsFolder = Join-Path $root 'artifacts'
$coverageFile = Join-Path $artifactsFolder 'coverage.cobertura.xml'
$crapFile = Join-Path $artifactsFolder 'crap.json'

$gatedProjects = 'LocalWhiteboard.Domain', 'LocalWhiteboard.Persistence', 'LocalWhiteboard.Editor'
$minimumLineRate = 0.90
$minimumBranchRate = 0.85
$crapThreshold = 15

$failures = [System.Collections.Generic.List[string]]::new()

function Write-Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }

function Invoke-Native([string]$description, [scriptblock]$command) {
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$description failed (exit code $LASTEXITCODE)." }
}

Push-Location $root
try {
    New-Item -ItemType Directory -Force $artifactsFolder | Out-Null
    Invoke-Native 'Restoring the local tools' { dotnet tool restore }

    Write-Step '1/4  Build (no incremental build, warnings are errors)'
    Invoke-Native 'The build' { dotnet build $solution -c $Configuration --no-incremental -p:TreatWarningsAsErrors=true -nologo -clp:ErrorsOnly }

    Write-Step '2/4  Test with coverage'
    Remove-Item $coverageFile -ErrorAction SilentlyContinue
    Invoke-Native 'The tests' { dotnet dotnet-coverage collect -f cobertura -o $coverageFile "dotnet test $solution -c $Configuration --no-build" }

    Write-Step '3/4  Coverage of the platform-free projects'
    $packages = @{}
    foreach ($package in ([xml](Get-Content $coverageFile -Raw)).coverage.packages.package) { $packages[$package.name] = $package }
    foreach ($project in $gatedProjects) {
        $sources = Get-ChildItem (Join-Path $root "src\$project") -Recurse -Filter *.cs |
            Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
        if (-not $sources) {
            Write-Host ("   {0,-30} no source files yet: nothing to cover" -f $project)
            continue
        }
        if (-not $packages.ContainsKey($project)) {
            $failures.Add("$project has source files but no coverage at all: no test loads it.")
            continue
        }
        $lineRate = [double]$packages[$project].'line-rate'
        $branchRate = [double]$packages[$project].'branch-rate'
        Write-Host ("   {0,-30} lines {1,6:P1}   branches {2,6:P1}" -f $project, $lineRate, $branchRate)
        if ($lineRate -lt $minimumLineRate) { $failures.Add(("{0}: line coverage {1:P1} is below {2:P0}." -f $project, $lineRate, $minimumLineRate)) }
        if ($branchRate -lt $minimumBranchRate) { $failures.Add(("{0}: branch coverage {1:P1} is below {2:P0}." -f $project, $branchRate, $minimumBranchRate)) }
    }

    Write-Step "4/4  CRAP scores (threshold $crapThreshold)"
    # The tool exits 1 when a method is over the threshold, which is checked below from the report itself; any other
    # outcome without a fresh report is a failure of the tool, never a pass on an old report.
    Remove-Item $crapFile -ErrorAction SilentlyContinue
    & dotnet dotnet-crap analyze $solution --coverage $coverageFile --threshold $crapThreshold --output $crapFile | Out-Null
    if ($LASTEXITCODE -notin 0, 1 -or -not (Test-Path $crapFile)) { throw "The CRAP analysis failed (exit code $LASTEXITCODE)." }
    $report = Get-Content $crapFile -Raw | ConvertFrom-Json
    Write-Host ("   {0} methods, average CRAP {1:N1}, highest {2:N1}" -f $report.stats.methodCount, $report.stats.averageCrap,
        ($report.methods | Measure-Object -Property crap -Maximum).Maximum)
    foreach ($method in $report.methods | Where-Object { $_.crap -gt $crapThreshold } | Sort-Object crap -Descending) {
        $failures.Add(("CRAP {0:N1} (complexity {1}, coverage {2:P0}): {3}  {4}:{5}" -f
            $method.crap, $method.complexity, $method.coverage, $method.fullName, $method.filePath, $method.lineNumber))
    }
}
catch {
    $failures.Add($_.Exception.Message)
}
finally {
    Pop-Location
}

if ($failures.Count -gt 0) {
    Write-Host "`nQuality gate FAILED:" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "   - $_" -ForegroundColor Red }
    exit 1
}
Write-Host "`nQuality gate passed." -ForegroundColor Green
exit 0
