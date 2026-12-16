# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry of experiment P79-PRIMARY-01 (subcase P79.1, the check profile D02).
# The order is rigid: first the exclusive claim, then a check that there is no
# terminal receipt, only then a build of its own owner in Release mode and
# one sequential run. The terminal exit code is returned.
#
# -ResumeBuild is permitted only for a repeated build of an already claimed attempt
# that has not had a single launch of the executable file yet. It does not create
# a second claim and does not reissue a paid attempt.

param([switch]$ResumeBuild)
$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$repoRoot = 'C:/Projects/llm_mvp_core'
$resultRoot = Join-Path $taskRoot 'results/attempt-0001'
$clock = [Diagnostics.Stopwatch]::StartNew()
[IO.Directory]::CreateDirectory($resultRoot) | Out-Null

# Step 1. The exclusive claim of this attempt.
$claimPath = Join-Path $resultRoot 'entry.claim'
if ($ResumeBuild) {
    if (!(Test-Path -LiteralPath $claimPath)) { throw 'ResumeBuild требует уже существующей заявки.' }
    if (Test-Path -LiteralPath (Join-Path $resultRoot 'runtime.claim')) {
        throw 'ResumeBuild запрещён: исполняемый файл этой попытки уже запускался.'
    }
    $old = Get-Content -Raw -LiteralPath (Join-Path $resultRoot 'entry-receipt.json') | ConvertFrom-Json
    if ($old.phase -ne 'BUILD_FAILED') { throw 'Нет неудавшейся подготовительной сборки для повтора.' }
} else {
    $claim = [IO.File]::Open($claimPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes("P79-PRIMARY-01 P79.1 D02; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
        $claim.Write($bytes)
    } finally { $claim.Dispose() }
}

# Step 2. The terminal receipt must be absent: a paid attempt is not reissued.
if (Test-Path -LiteralPath (Join-Path $resultRoot 'exit.json')) {
    throw 'Терминальный чек прогона уже существует; повторный запуск запрещён.'
}

$head = & git -C $repoRoot rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Не удалось прочитать вершину репозитория.' }
[IO.File]::WriteAllText((Join-Path $resultRoot 'head.txt'), $head + "`n", [Text.UTF8Encoding]::new($false))

# Step 3. A build of only its own owner, limit 600 seconds.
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
$buildRecord = @{phase = $(if ($buildExit -eq 0) { 'BUILD_COMPLETE' } else { 'BUILD_FAILED' }); pid = $buildPid; start_utc = $buildStart; exit_code = $buildExit; elapsed_seconds = $buildClock.Elapsed.TotalSeconds; resume_before_any_runtime = [bool]$ResumeBuild }
[IO.File]::WriteAllText((Join-Path $resultRoot "build-$buildNumber.receipt.json"), ($buildRecord | ConvertTo-Json) + "`n")
[IO.File]::WriteAllText((Join-Path $resultRoot 'entry-receipt.json'), ($buildRecord | ConvertTo-Json) + "`n")
if ($buildExit -ne 0) { Get-Content -LiteralPath $buildOut -Tail 40; exit $buildExit }

# Step 4. One sequential run, limit 1200 seconds.
[IO.File]::WriteAllText((Join-Path $resultRoot 'runtime.claim'), "started UTC=$([DateTime]::UtcNow.ToString('O'))`n", [Text.UTF8Encoding]::new($false))
$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P7901Experiment.dll')) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
$runtimePid = $runtime.Id
$runtimeStart = $runtime.StartTime.ToUniversalTime().ToString('O')
[IO.File]::WriteAllText((Join-Path $resultRoot 'runtime-process.json'), (@{pid = $runtimePid; start_utc = $runtimeStart; attempt = 'attempt-0001'; deadline_seconds = 1200 } | ConvertTo-Json) + "`n")
if (!$runtime.WaitForExit(1200000)) {
    $runtime.Kill($true)
    $runtime.WaitForExit()
    $runtimeExit = 124
} else { $runtimeExit = $runtime.ExitCode }
$runClock.Stop()

# Step 5. An independent protection from an empty green run.
# The exit code 0 is accepted only when the status is really recorded and
# at least one exam position was selected and predicted.
$guard = 'НЕ ПРОВЕРЕНО'
$statusPath = Join-Path $resultRoot 'status.json'
if ($runtimeExit -eq 0) {
    if (!(Test-Path -LiteralPath $statusPath)) {
        $guard = 'ПУСТОЙ ПРОГОН: status.json не записан'
        $runtimeExit = 90
    } else {
        $status = Get-Content -Raw -LiteralPath $statusPath | ConvertFrom-Json
        $positions = [int]$status.summary.actual_positions
        if ($positions -le 0) {
            $guard = 'ПУСТОЙ ПРОГОН: ни одна проверка не совпала с отбором (actual_positions=0)'
            $runtimeExit = 91
        } elseif ($status.execution_status -ne 'COMPLETED') {
            $guard = "НЕПОЛНЫЙ ПРОГОН: execution_status=$($status.execution_status)"
            $runtimeExit = 92
        } else {
            $guard = "ОТБОР НЕПУСТОЙ: actual_positions=$positions"
        }
    }
}

$receipt = @{phase = 'TERMINAL'; pid = $runtimePid; start_utc = $runtimeStart; exit_code = $runtimeExit; runtime_seconds = $runClock.Elapsed.TotalSeconds; entry_total_seconds = $clock.Elapsed.TotalSeconds; attempt = 'attempt-0001'; empty_run_guard = $guard; deadline_build_seconds = 600; deadline_runtime_seconds = 1200; deadline_total_seconds = 1800 }
[IO.File]::WriteAllText((Join-Path $resultRoot 'exit.json'), ($receipt | ConvertTo-Json) + "`n")
[IO.File]::WriteAllText((Join-Path $resultRoot 'entry-receipt.json'), ($receipt | ConvertTo-Json) + "`n")
Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stdout.log')
Write-Output "empty_run_guard: $guard"
if ($runtimeExit -ne 0) { Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stderr.log') -Tail 40 }
exit $runtimeExit
