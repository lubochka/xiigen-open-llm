#requires -Version 7
# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# Experiment 86. The only entry. The stages: an exclusive claim, a check of a ready
# result, pinning the fingerprints of the sources, a build of its own Release owner,
# one run, reading the mandatory result files.
# Exit codes: 0 success, 3 the fingerprints of the sources, 4 the build, 5 the run,
# 6 the result files are missing, 7 the claim is taken, 8 the result already exists.
# -BuildOnly checks only the build: not a single model call, no claim,
# no results directory. It is needed so as not to spend a run on a compilation error.
param([switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Host1   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8601'
# A DEVIATION FROM THE PASSPORT, recorded visibly: the passport pins attempt-0001.
# Attempt 1 stopped in the check of the inputs BEFORE the first model call and is kept
# DELIBERATELY as proof of the early protection; not one of its bytes, including the claim
# file, is changed or deleted. The corrected run goes into attempt 2.
$Attempt = 'attempt-0002'
$Result  = "$Host1/results/$Attempt"
# The claim is bound to the ATTEMPT. The claim of attempt 1 (runtime.claim) stays on disk
# untouched: the same name, the same zero size, the same time.
# The price of the edit is named in the report on a separate line: mutual exclusion now
# works only inside one attempt and not between any two runs
# of this owner. The right repair, a sign in the claim that the owner is alive,
# is recorded as a separate work row and is NOT made in this slice.
$Claim   = "$Host1/runtime.$Attempt.claim"
$Repo    = 'C:/Projects/llm_mvp_core'
$Donor   = "$Repo/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"
$Card    = "$Repo/docs/plans/replanning-possible-diffs/experimets/cards/P86-fractional-response-mask.md"

function Write-LfText([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText($Path, $normalized, (New-Object System.Text.UTF8Encoding $false))
}
function Sha256([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

if ($BuildOnly) {
    Write-Host 'Только сборка: ни одного вызова модели, заявка и результат не создаются.'
    dotnet build "$Host1/Experiment.csproj" -c Release --nologo 2>&1 | Tee-Object -FilePath "$Host1/build.log"
    if ($LASTEXITCODE -ne 0) { Write-Host 'Сборка не прошла.'; exit 4 }
    Write-Host 'Сборка прошла.'
    exit 0
}

Write-Host 'Этап 1 из 6: проверка готового результата и заявки.'
if (Test-Path -LiteralPath $Result) {
    Write-Host "Результат уже существует: $Result. Повторный автоматический прогон запрещён."
    exit 8
}
if (Test-Path -LiteralPath $Claim) {
    Write-Host "Заявка этой попытки занята: $Claim. Разбирать существующий запуск, не начинать новый."
    exit 7
}

Write-Host 'Этап 2 из 6: закрепление отпечатков источников до первого вызова модели.'
$expected = @{
    $Card                      = 'fd50c59a4ab904dfe883316ce0ca74ada104d63844864cbdd26d1d9eb6f6b4c0'
    "$Repo/11.DPO/DpoTrainer.cs" = 'a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20'
    "$Donor/S0.weights.bin"    = '8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec'
}
$mismatch = $false
foreach ($path in $expected.Keys) {
    if (-not (Test-Path -LiteralPath $path)) { Write-Host "Отсутствует источник: $path"; $mismatch = $true; continue }
    $actual = Sha256 $path
    if ($actual -ne $expected[$path]) {
        Write-Host "Отпечаток разошёлся: $path"
        Write-Host "  ожидался: $($expected[$path])"
        Write-Host "  получен:  $actual"
        $mismatch = $true
    } else {
        Write-Host "  совпал: $([System.IO.Path]::GetFileName($path))"
    }
}
if ($mismatch) { exit 3 }

Write-Host 'Этап 3 из 6: сборка Release-хозяина опыта.'
$buildLog = "$Host1/build.log"
dotnet build "$Host1/Experiment.csproj" -c Release --nologo 2>&1 | Tee-Object -FilePath $buildLog
if ($LASTEXITCODE -ne 0) { Write-Host "Сборка не прошла, см. $buildLog"; exit 4 }

Write-Host 'Этап 4 из 6: один прогон опыта.'
$runLog = "$Host1/run.log"
$dll = "$Host1/bin/Release/net9.0/P8601Experiment.dll"
if (-not (Test-Path -LiteralPath $dll)) { Write-Host "Нет сборки: $dll"; exit 4 }
dotnet $dll --execute 2>&1 | Tee-Object -FilePath $runLog
$runExit = $LASTEXITCODE
if ($runExit -ne 0) { Write-Host "Прогон завершился с кодом $runExit, см. $runLog"; exit 5 }

Write-Host 'Этап 5 из 6: чтение обязательных файлов результата.'
$required = @(
    'source-pins.json', 'data.json', 'derivative-panel.json', 'finite-difference-panel.json',
    'binary-control.json', 'degenerate-control.json', 'copy-faithfulness.json',
    'arm-A.json', 'arm-B.json', 'arms.json', 'comparison.json', 'readings.json',
    'budget-and-environment.json', 'status.json', 'report.md', 'events.ndjson'
)
$missing = @()
foreach ($file in $required) {
    if (-not (Test-Path -LiteralPath "$Result/$file")) { $missing += $file }
}
if ($missing.Count -gt 0) {
    Write-Host "Отсутствуют файлы результата: $($missing -join ', ')"
    exit 6
}
foreach ($file in $required | Where-Object { $_ -like '*.json' }) {
    try { Get-Content -LiteralPath "$Result/$file" -Raw | ConvertFrom-Json | Out-Null }
    catch { Write-Host "Файл результата не читается как JSON: $file"; exit 6 }
}

Write-Host 'Этап 6 из 6: снятие заявки.'
# ONLY the claim of the current attempt is removed. Never touch the claim of attempt 1.
Remove-Item -LiteralPath $Claim -Force -ErrorAction SilentlyContinue

$status = Get-Content -LiteralPath "$Result/status.json" -Raw | ConvertFrom-Json
Write-Host ''
Write-Host "execution_status:   $($status.execution_status)"
Write-Host "learning_validity:  $($status.learning_validity)"
Write-Host "hypothesis_status:  $($status.hypothesis_status)"
Write-Host "Отчёт: $Result/report.md"
exit 0
