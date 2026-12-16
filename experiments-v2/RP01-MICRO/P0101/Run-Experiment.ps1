# One recovery entry. Persistent claim prevents an accidental second training run.
$ErrorActionPreference = 'Stop'
$hostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0101'
$resultRoot = Join-Path $hostRoot 'results/dpo-recovery-2026-10-28'
New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null
if (Test-Path -LiteralPath (Join-Path $resultRoot 'status.json')) { throw 'Existing recovery receipt: inspect and continue its recorded stage explicitly; no automatic repeat.' }
$claimPath = Join-Path $resultRoot 'execution.claim'
$claim = [IO.File]::Open($claimPath, 'CreateNew', 'Write', 'None')
try {
    $binding = @{ provider='exec_command/write_stdin'; pid=$PID; start_utc=[DateTimeOffset]::UtcNow.ToString('O'); host=$hostRoot; result=$resultRoot; build_deadline_seconds=600; runtime_deadline_seconds=1200; total_deadline_seconds=1800 }
    $bytes = [Text.Encoding]::UTF8.GetBytes(($binding | ConvertTo-Json))
    $claim.Write($bytes,0,$bytes.Length)
    $claim.Flush($true)
    & dotnet build (Join-Path $hostRoot 'Experiment.csproj') -c Release --nologo -v minimal 2>&1 | Tee-Object -FilePath (Join-Path $resultRoot 'build.log')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & dotnet (Join-Path $hostRoot 'bin/Release/net9.0/P0101Experiment.dll') 2>&1 | Tee-Object -FilePath (Join-Path $resultRoot 'run.log')
    $code=$LASTEXITCODE
    [IO.File]::WriteAllText((Join-Path $resultRoot 'entry-exit.json'), (@{exit_code=$code;finished_utc=[DateTimeOffset]::UtcNow.ToString('O')} | ConvertTo-Json))
    exit $code
} finally { $claim.Dispose() }