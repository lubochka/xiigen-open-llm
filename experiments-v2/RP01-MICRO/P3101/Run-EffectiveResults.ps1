# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
#
# The launcher of the NEW resolver of the effective result of the experiment
# P31-PRIMARY-01 (P31.1).
#
# What it does: builds the separate owner of the resolver effective/ and launches
# it. The resolver reads the already saved raw data and the correction bound to their
# fingerprint, gives separate counters and updates the derived
# texts. There is no training, no measurements and no calls to the mechanism of the experiment.
#
# What it does NOT do: it does not launch the former experiment, does not touch its claim
# execution.claim, does not rewrite the former receipts results/attempt-0001/*.
#
# The logs are numbered. The name of the log of a former attempt is never reused:
# the trace of an unsuccessful approach must stay readable.

$ErrorActionPreference = 'Stop'

$host_root     = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101'
$evidence_root = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R8-EFFECTIVE-RESULTS-RESOLVER-attempt-0001'
$project       = "$host_root/effective/EffectiveResults.csproj"

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $evidence_root | Out-Null

# Writing text: UTF-8 without a byte order mark, only Unix line feeds.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# The next free attempt number: the former logs are never erased.
function Get-NextAttemptLogPath {
    param([string] $Directory, [string] $BaseName)
    $used = @(Get-ChildItem -LiteralPath $Directory -Filter "$BaseName-attempt-*.log" -ErrorAction SilentlyContinue |
        ForEach-Object {
            if ($_.BaseName -match '-attempt-(\d+)$') { [int]$Matches[1] } else { 0 }
        })
    # The conversion to an integer is mandatory: the Measure-Object summary returns a number with
    # a fractional part, while the name pattern "{1:D2}" accepts only an integer. Without
    # this conversion the choice of a name failed on the second and every following attempt.
    $next = 1
    if ($used.Count -gt 0) { $next = [int](($used | Measure-Object -Maximum).Maximum) + 1 }
    return (Join-Path $Directory ("{0}-attempt-{1:D2}.log" -f $BaseName, [int]$next))
}

$build_log = Get-NextAttemptLogPath -Directory $evidence_root -BaseName 'Build-P3101-EffectiveResults'
$run_log   = Get-NextAttemptLogPath -Directory $evidence_root -BaseName 'Run-P3101-EffectiveResults'

# ── A build of only the owner of the resolver ───────────────────────────────
Write-Host "сборка разрешителя: $project"
$build_output = & dotnet build $project -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $build_log -Text (($build_output | ForEach-Object { "$_" }) -join "`n")
Write-Host "код возврата сборки: $build_code; журнал: $build_log"
if ($build_code -ne 0) {
    Write-Host 'ОСТАНОВКА: сборка разрешителя не прошла; разбор не выполняется'
    exit 7
}

# ── Launching the resolver ──────────────────────────────────────────────────
$assembly = "$host_root/effective/bin/Release/net9.0/P3101EffectiveResults.dll"
Write-Host "запуск разрешителя: $assembly"
$run_output = & dotnet $assembly $host_root $evidence_root 2>&1
$run_code = $LASTEXITCODE
$run_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $run_log -Text (($run_output | ForEach-Object { "$_" }) -join "`n")
Write-Host "код возврата разрешителя: $run_code; журнал: $run_log"

exit $run_code
