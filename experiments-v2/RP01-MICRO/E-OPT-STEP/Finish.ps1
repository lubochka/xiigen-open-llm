$ErrorActionPreference = 'Stop'
# Brings experiment E-OPT-STEP to the end in one process: waits for the build already in progress,
# then executes arm A and arm B. The order is A -> B, without repeats.
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/E-OPT-STEP'
$r = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/finish.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }

'start' | Out-File -FilePath $log -Encoding utf8
Say 'waiting for the build already in flight'

# We wait for the completion of the build started separately. We do not begin a build of our own, so as
# not to collide on the same intermediate directories.
$deadline = (Get-Date).AddMinutes(10)
while (-not (Test-Path -LiteralPath "$h/build.status")) {
    if ((Get-Date) -gt $deadline) { Say 'BUILD_WAIT_TIMEOUT'; throw 'BUILD_WAIT_TIMEOUT' }
    Start-Sleep -Seconds 5
}
$status = (Get-Content -LiteralPath "$h/build.status" -Raw).Trim()
Say "build status = $status"
if ($status -ne 'BOTH_BUILDS_OK') { throw "BUILD_NOT_OK: $status" }

Say 'arm A start'
& dotnet "$h/bin/A/Release/net9.0/N62Runner.dll" --arm A "$r/A" 2>&1 |
    Out-File -FilePath "$h/run-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "ARM_A_FAILED exit=$LASTEXITCODE"; throw 'A failed; preserve evidence; no B or retry.' }
Say 'arm A done'

Say 'arm B start'
& dotnet "$h/bin/B/Release/net9.0/N62Runner.dll" --arm B "$r/B" 2>&1 |
    Out-File -FilePath "$h/run-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "ARM_B_FAILED exit=$LASTEXITCODE"; throw 'B failed; preserve evidence; no retry.' }
Say 'arm B done'
Say 'BOTH_ARMS_DONE'
