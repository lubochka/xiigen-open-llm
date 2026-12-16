$ErrorActionPreference = 'Stop'
$taskSource = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/wiki-margin/scaffold'
$taskPackage = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/WM01'
$taskOut = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/WM01/results'
$taskSourceRel = '35.ExperimentsV2/Experiments/Rp01Micro/WIKI-MARGIN-01'
$taskHostRel = 'experiments-v2/RP01-MICRO/WIKI-MARGIN-01'
$taskHost = Join-Path $taskPackage $taskHostRel
$taskSources = Join-Path $taskPackage $taskSourceRel
$taskFiles = @(
    "$taskSourceRel/NativeRoutingContracts.cs"
    "$taskSourceRel/BaselineModel.cs"
    "$taskSourceRel/CandidateModel.cs"
    "$taskSourceRel/Program.cs"
    "$taskSourceRel/fixture.json"
    "$taskSourceRel/source-provenance.json"
    "$taskSourceRel/checksums.sha256"
    "$taskSourceRel/compare.py"
    "$taskHostRel/WikiMarginLearning.csproj"
    "$taskHostRel/NuGet.Config"
)
foreach ($taskRelative in $taskFiles) {
    $taskTarget = Join-Path $taskPackage $taskRelative
    if (-not (Test-Path -LiteralPath $taskTarget)) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $taskTarget) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $taskSource $taskRelative) -Destination $taskTarget
    }
}
if (Test-Path -LiteralPath $taskOut) { throw 'EXISTING_RESULT: preserve; no automatic rerun' }
foreach ($taskBuild in @("$taskHost/bin", "$taskHost/obj")) {
    if (Test-Path -LiteralPath $taskBuild) { throw "EXISTING_BUILD: preserve $taskBuild; do not rebuild" }
}
[IO.Directory]::CreateDirectory($taskOut) | Out-Null
& 'C:/Program Files/dotnet/dotnet.exe' restore "$taskHost/WikiMarginLearning.csproj" --configfile "$taskHost/NuGet.Config" *> "$taskOut/restore.log"
if ($LASTEXITCODE -ne 0) { throw "RESTORE_FAILED: $LASTEXITCODE; no retry" }
& 'C:/Program Files/dotnet/dotnet.exe' build "$taskHost/WikiMarginLearning.csproj" -c Release --no-restore *> "$taskOut/build.log"
if ($LASTEXITCODE -ne 0) { throw "BUILD_FAILED: $LASTEXITCODE; no retry" }
foreach ($arm in @('A','B')) {
    & 'C:/Program Files/dotnet/dotnet.exe' "$taskHost/bin/Release/net9.0/WikiMarginLearning.dll" --arm $arm --output "$taskOut/$arm" *> "$taskOut/$arm-process.log"
    if ($LASTEXITCODE -ne 0) { throw "ARM_FAILED: $arm / $LASTEXITCODE; no retry" }
}
& 'C:/Python314/python.exe' "$taskSources/compare.py" "$taskOut/A/report.json" "$taskOut/B/report.json" "$taskOut/comparison.json" *> "$taskOut/compare.log"
if ($LASTEXITCODE -ne 0) { throw "COMPARE_FAILED: $LASTEXITCODE; do not rerun arms" }
