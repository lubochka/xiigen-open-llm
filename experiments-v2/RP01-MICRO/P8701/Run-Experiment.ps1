#requires -Version 7
# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# Experiment 87. The only entry. The stages: an exclusive claim, a check of a ready
# result, pinning the fingerprints of the sources, a build of its own Release owner,
# one run, reading the mandatory result files.
#
# Exit codes: 0 success, 3 the fingerprints of the sources or the pre-flight, 4 the build,
# 5 the run, 6 the result files are missing, 7 the claim is taken,
# 8 the result already exists.
#
# -BuildOnly checks ONLY the build: not a single model call, no claim, no
# results directory. It is needed so that a compilation error does not cost a run.
# This key appeared in experiment 86 and paid off there.
param([switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$HostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8701'
$Attempt  = 'attempt-0001'
$Result   = "$HostRoot/results/$Attempt"
# The claim is bound to the ATTEMPT: the price of this binding is named in experiment 86 on a separate
# line, and the right repair (a sign that the owner is alive) is recorded as a work
# row; here it is NOT made.
$Claim    = "$HostRoot/runtime.$Attempt.claim"
$Repo     = 'C:/Projects/llm_mvp_core'
$Donor    = "$Repo/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"

function Sha256([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}
function Write-LfText([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText($Path, $normalized, (New-Object System.Text.UTF8Encoding $false))
}

# ── Only the build ───────────────────────────────────────────────────────────
if ($BuildOnly) {
    Write-Host 'Только сборка: ни одного вызова модели, заявка и каталог результата не создаются.'
    dotnet build "$HostRoot/Experiment.csproj" -c Release --nologo 2>&1 |
        Tee-Object -FilePath "$HostRoot/build.log"
    if ($LASTEXITCODE -ne 0) { Write-Host 'Сборка не прошла.'; exit 4 }
    Write-Host 'Сборка прошла.'
    exit 0
}

# ── A ready result ───────────────────────────────────────────────────────────
# Paying again for an attempt already performed is forbidden.
if (Test-Path -LiteralPath "$Result/status.json") {
    Write-Host "Результат уже существует: $Result/status.json. Повторный прогон не выполняется."
    exit 8
}

# ── The exclusive claim ──────────────────────────────────────────────────────
# Create-new: if the file already exists, then a run of this attempt is already going on.
try {
    $stream = [System.IO.File]::Open($Claim, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $stream.Close()
} catch {
    Write-Host "Заявка занята: $Claim. Другой прогон этой попытки уже идёт."
    exit 7
}

try {
    # ── The fingerprints of the sources before the build ─────────────────────
    $trainer = Sha256 "$Repo/11.DPO/DpoTrainer.cs"
    $weights = Sha256 "$Donor/S0.weights.bin"
    $expectedTrainer = 'a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20'
    $expectedWeights = '8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec'
    if ($trainer -ne $expectedTrainer) {
        Write-Host "Отпечаток обучения предпочтений не совпал: $trainer"
        exit 3
    }
    if ($weights -ne $expectedWeights) {
        Write-Host "Отпечаток весов общего старта не совпал: $weights"
        exit 3
    }

    # ── The build ────────────────────────────────────────────────────────────
    dotnet build "$HostRoot/Experiment.csproj" -c Release --nologo 2>&1 |
        Tee-Object -FilePath "$HostRoot/build.log"
    if ($LASTEXITCODE -ne 0) { Write-Host 'Сборка не прошла.'; exit 4 }

    # ── One run ──────────────────────────────────────────────────────────────
    New-Item -ItemType Directory -Force -Path $Result | Out-Null
    $dll = "$HostRoot/bin/Release/net9.0/P8701Experiment.dll"
    if (-not (Test-Path -LiteralPath $dll)) {
        $dll = (Get-ChildItem -Path "$HostRoot/bin" -Recurse -Filter 'P8701Experiment.dll' |
                Select-Object -First 1).FullName
    }
    if (-not $dll) { Write-Host 'Сборка не дала исполняемого файла хозяина.'; exit 4 }

    dotnet $dll 2>&1 | Tee-Object -FilePath "$Result/run.log"
    $runExit = $LASTEXITCODE
    if ($runExit -ne 0) {
        Write-Host "Прогон вернул код $runExit. Сырые данные сохранены."
        exit ($runExit -eq 3 ? 3 : 5)
    }

    # ── Reading the mandatory result files ───────────────────────────────────
    $required = @('preflight.json','before.json','arms.json','after.json','metrics.json','status.json','report.md')
    $missing = @()
    foreach ($name in $required) {
        if (-not (Test-Path -LiteralPath "$Result/$name")) { $missing += $name }
    }
    if ($missing.Count -gt 0) {
        Write-Host ('Отсутствуют обязательные файлы результата: ' + ($missing -join ', '))
        exit 6
    }

    Write-Host "Опыт 87 завершён. Результат: $Result"
    exit 0
}
finally {
    # The claim is removed under any outcome: it protects from simultaneous runs
    # and not from paying again. The check of a ready result above protects
    # from paying again.
    if (Test-Path -LiteralPath $Claim) { Remove-Item -LiteralPath $Claim -Force }
}
