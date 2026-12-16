# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
#
# EXPERIMENT 88 (owner P8801). The single entry point.
# The order: an exclusive claim on the run -> a check of a ready result ->
# a Release build -> one run -> the exit code.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$hostRoot = Split-Path -Parent $PSCommandPath
$resultsDir = Join-Path $hostRoot 'results/attempt-0001'
$claimPath = Join-Path $hostRoot 'results/attempt-0001/execution.claim'
$statusPath = Join-Path $resultsDir 'status.json'
$buildLog = Join-Path $resultsDir 'build.log'
$runLog = Join-Path $resultsDir 'host-run.log'

New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

# A ready result is not restarted: a repeated run would spoil the measurements
# already obtained.
if (Test-Path -LiteralPath $statusPath) {
    $existing = Get-Content -LiteralPath $statusPath -Raw | ConvertFrom-Json
    if ($existing.execution_status -eq 'COMPLETED') {
        Write-Host "Итог уже существует: execution_status=COMPLETED. Повторный прогон не выполняется."
        exit 0
    }
}

# The exclusive claim: a second run of the same directory does not begin.
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $claimWriter = New-Object System.IO.StreamWriter($claimStream)
    $claimWriter.WriteLine("pid=$PID")
    $claimWriter.WriteLine("start_utc=$([DateTimeOffset]::UtcNow.ToString('o'))")
    $claimWriter.Flush()
}
catch [System.IO.IOException] {
    Write-Host "Заявка на прогон уже существует: $claimPath. Этот прогон не начинается."
    exit 4
}

try {
    # A build of only this owner, in Release mode.
    Write-Host "Сборка хозяина опыта (Release)."
    & dotnet build (Join-Path $hostRoot 'Experiment.csproj') -c Release --nologo 2>&1 | Tee-Object -FilePath $buildLog
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: сборка вернула код $LASTEXITCODE."
        exit 5
    }

    # One run of the built program.
    Write-Host "Прогон опыта."
    $dll = Join-Path $hostRoot 'bin/Release/net9.0/P8801Experiment.dll'
    & dotnet $dll 2>&1 | Tee-Object -FilePath $runLog
    $runExit = $LASTEXITCODE
    Write-Host "Код выхода программы опыта: $runExit"
    exit $runExit
}
finally {
    # The claim is released so that the directory does not stay blocked.
    if ($null -ne $claimWriter) { $claimWriter.Dispose() }
    if ($null -ne $claimStream) { $claimStream.Dispose() }
}
