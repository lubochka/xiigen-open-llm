$ErrorActionPreference = 'Stop'
$taskSource = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold'
$taskPackage = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFT01'
$taskOut = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01'
$taskArtifact = 'experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskSource "$taskArtifact/source-copy-manifest.json") -Raw | ConvertFrom-Json
$taskFiles = @(
    'run.py'
    'compare.py'
    'experiment.json'
    '35.ExperimentsV2/Experiments/Rp01Micro/NEURAL-FROZEN-TRANSPOSE-01/Runner.csproj'
    "$taskArtifact/Program.cs"
    "$taskArtifact/source-copy-manifest.json"
    "$taskArtifact/one-factor.diff"
)
$taskFiles += @($taskManifest.files | ForEach-Object { "$taskArtifact/src/$($_.path)" })
foreach ($taskRelative in $taskFiles) {
    $taskTarget = Join-Path $taskPackage $taskRelative
    if (-not (Test-Path -LiteralPath $taskTarget)) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $taskTarget) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $taskSource $taskRelative) -Destination $taskTarget
    }
}
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
& 'C:/Python314/python.exe' (Join-Path $taskPackage 'run.py') --results-root $taskOut
if ($LASTEXITCODE -ne 0) { throw "EXPERIMENT_INCOMPLETE: $LASTEXITCODE; preserve logs; no retry" }
& 'C:/Python314/python.exe' (Join-Path $taskPackage 'compare.py') --results-root $taskOut
if ($LASTEXITCODE -ne 0) { throw "COMPARISON_FAILED: $LASTEXITCODE; do not rerun training" }
