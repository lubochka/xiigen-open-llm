$ErrorActionPreference = 'Stop'
# The only external command of experiment N63-AR-CAP.
# The order: check of occupancy of the result -> execution claim -> build ->
# one sequential launch, which itself goes through all stages of A and B.
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63R'
$R = "$h/results"
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

# Before the build and the training: an occupied result is not overwritten, a second attempt is not assigned.
if (Test-Path -LiteralPath $R) { Say 'EXISTS_OR_UNKNOWN: result root already present'; throw 'EXISTS_OR_UNKNOWN' }

# Early protection from a repeat: the claim is created atomically and is not deleted on an error.
$claimPath = "$h/execution.claim"
try {
    $claim = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes(
        "N63-AR-CAP-01`nresultRoot=$R`nutc=$([DateTimeOffset]::UtcNow.ToString('o'))`n")
    $claim.Write($bytes, 0, $bytes.Length)
    $claim.Dispose()
} catch [System.IO.IOException] {
    Say 'ALREADY_STARTED_NO_RERUN'
    throw 'ALREADY_STARTED_NO_RERUN'
}
Say 'claim created'

Say 'build'
dotnet build "$h/Runner.csproj" -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$h/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'N63R build failed; no run.' }
Say 'build ok'

Say 'run all stages'
& dotnet "$h/bin/Release/net9.0/N63RRunner.dll" --out $R 2>&1 |
    Out-File -FilePath "$h/run.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "RUN_FAILED exit=$LASTEXITCODE"; throw 'N63R run failed; preserve evidence; no retry.' }
Say 'ALL_STAGES_DONE'
