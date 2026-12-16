param([switch]$ResumeBuild)
# The only entry point of experiment P23-PRIMARY-01 (subcase P23.1, an embedding prefix of 64 tokens).
# The order: an exclusive claim -> a Release build -> one launch -> recording the receipts.
$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$repoRoot = 'C:/Projects/llm_mvp_core'
$resultRoot = Join-Path $taskRoot 'results/attempt-0001'
$clock = [Diagnostics.Stopwatch]::StartNew()
[IO.Directory]::CreateDirectory($resultRoot) | Out-Null
$claimPath = Join-Path $resultRoot 'entry.claim'
if ($ResumeBuild) {
    # A repeated build is admitted only before the first launch of the runtime.
    if (!(Test-Path -LiteralPath $claimPath) -or (Test-Path -LiteralPath (Join-Path $resultRoot 'runtime.claim'))) {
        throw 'ResumeBuild is restricted to an existing attempt with zero runtime entries.'
    }
    $old = Get-Content -Raw -LiteralPath (Join-Path $resultRoot 'entry-receipt.json') | ConvertFrom-Json
    if ($old.phase -ne 'BUILD_FAILED') { throw 'No failed preparation build to resume.' }
} else {
    # The claim is created before the first call to the model and does not admit a second attempt.
    $claim = [IO.File]::Open($claimPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes("P23-PRIMARY-01; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
        $claim.Write($bytes)
    } finally { $claim.Dispose() }
}
if (Test-Path -LiteralPath (Join-Path $resultRoot 'exit.json')) { throw 'Terminal runtime receipt already exists; no relaunch.' }
$head = & git -C $repoRoot rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Cannot record repository HEAD.' }
[IO.File]::WriteAllText((Join-Path $resultRoot 'head.txt'), $head + "`n", [Text.UTF8Encoding]::new($false))
$buildNumber = @(Get-ChildItem -LiteralPath $resultRoot -Filter 'build-*.stdout.log').Count + 1
$buildOut = Join-Path $resultRoot "build-$buildNumber.stdout.log"
$buildErr = Join-Path $resultRoot "build-$buildNumber.stderr.log"
$buildClock = [Diagnostics.Stopwatch]::StartNew()
$build = Start-Process -FilePath 'dotnet' -ArgumentList @('build', (Join-Path $taskRoot 'Experiment.csproj'), '-c', 'Release', '--nologo', '-v', 'minimal') -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr -PassThru
$buildPid = $build.Id
$buildStart = $build.StartTime.ToUniversalTime().ToString('O')
if (!$build.WaitForExit(600000)) {
    $build.Kill($true)
    $build.WaitForExit()
    $buildExit = 124
} else { $buildExit = $build.ExitCode }
$buildClock.Stop()
$buildRecord = @{phase= $(if ($buildExit -eq 0) {'BUILD_COMPLETE'} else {'BUILD_FAILED'}); pid=$buildPid; start_utc=$buildStart; exit_code=$buildExit; elapsed_seconds=$buildClock.Elapsed.TotalSeconds; resume_before_any_runtime=[bool]$ResumeBuild}
[IO.File]::WriteAllText((Join-Path $resultRoot "build-$buildNumber.receipt.json"), ($buildRecord | ConvertTo-Json) + "`n")
[IO.File]::WriteAllText((Join-Path $resultRoot 'entry-receipt.json'), ($buildRecord | ConvertTo-Json) + "`n")
if ($buildExit -ne 0) { Get-Content -LiteralPath $buildOut -Tail 40; Get-Content -LiteralPath $buildErr -Tail 20; exit $buildExit }
# The claim of the only launch of the runtime.
[IO.File]::WriteAllText((Join-Path $resultRoot 'runtime.claim'), "P23-PRIMARY-01 runtime; UTC=$([DateTime]::UtcNow.ToString('O'))`n")
$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtimeArguments = @((Join-Path $taskRoot 'bin/Release/net9.0/P2301Experiment.dll'))
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList $runtimeArguments -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
$runtimePid = $runtime.Id
$runtimeStart = $runtime.StartTime.ToUniversalTime().ToString('O')
[IO.File]::WriteAllText((Join-Path $resultRoot 'runtime-process.json'), (@{pid=$runtimePid;start_utc=$runtimeStart;attempt='attempt-0001';deadline_seconds=900} | ConvertTo-Json) + "`n")
if (!$runtime.WaitForExit(900000)) {
    $runtime.Kill($true)
    $runtime.WaitForExit()
    $runtimeExit = 124
} else { $runtimeExit = $runtime.ExitCode }
$runClock.Stop()
$receipt = @{phase='TERMINAL';pid=$runtimePid;start_utc=$runtimeStart;exit_code=$runtimeExit;runtime_seconds=$runClock.Elapsed.TotalSeconds;entry_total_seconds=$clock.Elapsed.TotalSeconds;attempt='attempt-0001'}
[IO.File]::WriteAllText((Join-Path $resultRoot 'exit.json'), ($receipt | ConvertTo-Json) + "`n")
[IO.File]::WriteAllText((Join-Path $resultRoot 'entry-receipt.json'), ($receipt | ConvertTo-Json) + "`n")
Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stdout.log')
if ($runtimeExit -ne 0) { Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stderr.log') -Tail 40 }
exit $runtimeExit
