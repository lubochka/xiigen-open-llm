# The only entry point of the hundred and fifth experiment (P105-PRIMARY-01, subcase P105.1).
#
# The command assigned by the card:
#   pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10501/Run-Experiment.ps1"
#
# The order is strictly this: an exclusive claim -> a check of an existing
# terminal receipt -> its own Release build -> a launch of its own library ->
# a terminal exit code. The exit code is checked right after every command,
# and on a non-zero value the script stops BEFORE the next step.
#
# What is deliberately absent here: Start-Process, a background launch, polling loops,
# Start-Sleep, watchers and summary scripts "while we wait". Waiting for
# the terminal exit is a regular blocking wait on the same handle
# issued once.

$ErrorActionPreference = 'Stop'
# The exit code of an external command is analysed here by hand, so the automatic
# conversion of a non-zero code into an interrupting error is switched off: otherwise the script
# would break off before the attempt log and the exact error text are written.
$PSNativeCommandUseErrorActionPreference = $false

$HostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10501'
$ResultRoot = Join-Path $HostRoot 'results/attempt-0001'
$Project    = Join-Path $HostRoot 'Experiment.csproj'
$Dll        = Join-Path $HostRoot 'bin/Release/net9.0/LlmFromScratch.Tests.dll'
$ClaimPath  = Join-Path $ResultRoot 'execution.claim'
$LedgerPath = Join-Path $ResultRoot 'attempt-ledger.json'
$BuildLog   = Join-Path $ResultRoot 'build.log'
$RunLog     = Join-Path $ResultRoot 'runtime.log'

New-Item -ItemType Directory -Force -Path $ResultRoot | Out-Null

function Write-Line([string]$text) {
    Write-Output ("[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $text)
}

function Add-Attempt([string]$kind, [string]$outcome, [int]$exitCode, [double]$seconds, [string]$note) {
    $attempts = @()
    if (Test-Path -LiteralPath $LedgerPath) {
        $existing = Get-Content -LiteralPath $LedgerPath -Raw | ConvertFrom-Json
        if ($null -ne $existing) { $attempts = @($existing) }
    }
    $attempts += [ordered]@{
        kind        = $kind
        outcome     = $outcome
        exit_code   = $exitCode
        seconds     = [math]::Round($seconds, 3)
        note        = $note
        pid         = $PID
        utc         = (Get-Date).ToUniversalTime().ToString('o')
    }
    $attempts | ConvertTo-Json -Depth 6 -AsArray | Set-Content -LiteralPath $LedgerPath -Encoding utf8NoBOM
}

# ── 1. An exclusive claim on the exact identifier, atomically ────────────────
# The suffix -2 is forbidden: an occupied identifier is not bypassed with a new name.
$claimExisted = $false
try {
    $stream = [System.IO.File]::Open($ClaimPath, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $claim = [ordered]@{
            experiment = 'P105-PRIMARY-01'
            subcase    = 'P105.1'
            host       = $HostRoot
            pid        = $PID
            started    = (Get-Date).ToUniversalTime().ToString('o')
            machine    = $env:COMPUTERNAME
        } | ConvertTo-Json -Depth 4
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($claim)
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally { $stream.Dispose() }
    Write-Line "заявка создана: $ClaimPath"
}
catch [System.IO.IOException] {
    $claimExisted = $true
    Write-Line "заявка уже существует: разбираю её состояние, нового идентификатора не создаю"
}

if ($claimExisted) {
    $stageReached = 'UNKNOWN'
    $claimPid = $null
    $statusPath = Join-Path $ResultRoot 'status.json'
    if (Test-Path -LiteralPath $statusPath) {
        $status = Get-Content -LiteralPath $statusPath -Raw | ConvertFrom-Json
        if ($status.PSObject.Properties.Name -contains 'stage_reached') {
            $stageReached = [string]$status.stage_reached
        }
    }
    if (Test-Path -LiteralPath $ClaimPath) {
        $claimDoc = Get-Content -LiteralPath $ClaimPath -Raw | ConvertFrom-Json
        if ($claimDoc.PSObject.Properties.Name -contains 'pid') { $claimPid = [int]$claimDoc.pid }
    }

    $alive = $false
    if ($null -ne $claimPid) {
        $existing = Get-Process -Id $claimPid -ErrorAction SilentlyContinue
        if ($null -ne $existing) { $alive = $true }
    }

    if ($alive) {
        Add-Attempt 'claim' 'refused_live_owner' 5 0 "живой владелец заявки с номером процесса $claimPid"
        Write-Line "ОТКАЗ: заявкой владеет живой процесс $claimPid. Ждать нужно тот же дескриптор, а не запускать второй."
        exit 5
    }
    if ($stageReached -in @('UPDATE_ISSUED', 'STATE_SAVED', 'READOUT', 'TERMINAL')) {
        Add-Attempt 'claim' 'refused_after_update_issued' 4 0 "достигнутая стадия: $stageReached"
        Write-Line "ОТКАЗ: обновление уже выдавалось (стадия $stageReached). Восстановление читает то же сохранённое состояние без нового обучения."
        exit 4
    }
    Add-Attempt 'claim' 'host_repair_allowed_pre_model' 0 0 "достигнутая стадия: $stageReached; владелец заявки не жив"
    Write-Line "ремонт оснастки разрешён: стадия $stageReached, ни одного обновления не выдавалось; цена прошлых попыток сохранена в журнале"
}

# ── 2. An existing terminal receipt: do not reissue a paid attempt ───────────
$receiptPath = Join-Path $ResultRoot 'receipt.json'
if (Test-Path -LiteralPath $receiptPath) {
    Add-Attempt 'receipt' 'refused_existing_terminal_receipt' 3 0 $receiptPath
    Write-Line "ОТКАЗ: терминальная расписка уже существует ($receiptPath). Оплаченная попытка не переиздаётся."
    exit 3
}

# ── 3. Its own Release build ─────────────────────────────────────────────────
Write-Line 'сборка хозяина опыта (Release)'
$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build $Project -c Release -v minimal --nologo 2>&1 | Tee-Object -FilePath $BuildLog
$buildExit = $LASTEXITCODE
$buildWatch.Stop()
if ($buildExit -ne 0) {
    Add-Attempt 'build' 'failed' $buildExit $buildWatch.Elapsed.TotalSeconds 'ошибки сборки сохранены в build.log'
    Write-Line "ОТКАЗ сборки, код выхода $buildExit. Ни одного обращения к модели и оптимизатору не было: стадия PRE_MODEL."
    Write-Line "Точный текст ошибок: $BuildLog"
    exit $buildExit
}
Add-Attempt 'build' 'ok' 0 $buildWatch.Elapsed.TotalSeconds 'Release-сборка хозяина'
Write-Line ("сборка готова за {0:F1} с" -f $buildWatch.Elapsed.TotalSeconds)
if ($buildWatch.Elapsed.TotalSeconds -gt 600) {
    Write-Line 'ВНИМАНИЕ: сборка превысила назначенный предел 600 с; это записано в журнал попыток'
}

if (-not (Test-Path -LiteralPath $Dll)) {
    Add-Attempt 'build' 'missing_output' 6 $buildWatch.Elapsed.TotalSeconds $Dll
    Write-Line "ОТКАЗ: сборка завершилась успешно, но библиотека не найдена: $Dll"
    exit 6
}

# ── 4. Launching its own library with the assigned command ───────────────────
# A call of exactly its own library, without reflection from PowerShell and without a common dispatcher.
Write-Line 'запуск ограниченной программы: плечо A, плечо B, контроль псевдонима'
$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet exec $Dll 2>&1 | Tee-Object -FilePath $RunLog
$runExit = $LASTEXITCODE
$runWatch.Stop()
Add-Attempt 'runtime' $(if ($runExit -eq 0) { 'ok' } else { 'failed' }) $runExit $runWatch.Elapsed.TotalSeconds 'ограниченная программа A/B/контроль'
Write-Line ("программа завершилась за {0:F1} с, код выхода {1}" -f $runWatch.Elapsed.TotalSeconds, $runExit)
if ($runWatch.Elapsed.TotalSeconds -gt 1200) {
    Write-Line 'ВНИМАНИЕ: прогон превысил назначенный предел 1200 с; это записано в журнал попыток'
}

# ── 5. The terminal receipt ──────────────────────────────────────────────────
$total = $buildWatch.Elapsed.TotalSeconds + $runWatch.Elapsed.TotalSeconds
[ordered]@{
    experiment      = 'P105-PRIMARY-01'
    subcase         = 'P105.1'
    host            = $HostRoot
    result_root     = $ResultRoot
    build_exit_code = $buildExit
    run_exit_code   = $runExit
    build_seconds   = [math]::Round($buildWatch.Elapsed.TotalSeconds, 3)
    run_seconds     = [math]::Round($runWatch.Elapsed.TotalSeconds, 3)
    total_seconds   = [math]::Round($total, 3)
    deadline_build  = 600
    deadline_run    = 1200
    deadline_total  = 1800
    within_deadline = ($buildWatch.Elapsed.TotalSeconds -le 600) -and ($runWatch.Elapsed.TotalSeconds -le 1200) -and ($total -le 1800)
    status          = $(if ($runExit -eq 0) { 'TERMINAL_OK' } else { 'TERMINAL_FAILED' })
    pid             = $PID
    finished        = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $receiptPath -Encoding utf8NoBOM
Write-Line "терминальная расписка записана: $receiptPath"

exit $runExit
