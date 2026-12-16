# The entry of experiment one hundred and twenty-three: "the geometry reaches the new trained critic
# with the same fields of the quality check".
#
# WHAT THIS SCRIPT DOES, IN SIMPLE WORDS.
#   1. Creates an exclusive claim of the attempt, so that one and the same attempt cannot
#      be replayed a second time.
#   2. If the terminal receipt of the attempt already exists and can be parsed, it
#      restarts nothing and returns its exit code.
#   3. Builds its own Release owner of the experiment.
#   4. Launches exactly one limited program of arms A, B, C plus the skeleton
#      diagnostic.
#   5. Reads the terminal receipt of the program and derives the result FROM OBSERVATIONS:
#      the parsed receipt, the return code of the process, the composition of the passed stages.
#      There is no constant "terminal" sign here: this has already been found twice as a defect.
#
# The time limits from the passport of the card: build <= 600 s, run <= 1200 s, total <= 1800 s.

param([switch] $PreflightOnly, [string] $Attempt = 'attempt-0001')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Host0 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12301'
$ResultDir = "$Host0/results/$Attempt"
$Project = "$Host0/Experiment.csproj"
$Dll = "$Host0/bin/Release/net9.0/GeometryCritic.dll"

$BuildDeadlineSeconds = 600
$RuntimeDeadlineSeconds = 1200
$TotalDeadlineSeconds = 1800

New-Item -ItemType Directory -Force -Path $ResultDir | Out-Null

# Writing textual evidence in a form fit for a commit:
# UTF-8 without a byte order mark, the LF line feed, without trailing spaces.
function Write-Evidence {
    param([string] $Path, [string] $Text)
    $lines = ($Text -replace "`r`n", "`n") -split "`n"
    $trimmed = $lines | ForEach-Object { $_.TrimEnd() }
    $body = ($trimmed -join "`n").TrimEnd("`n") + "`n"
    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($Path, $body, $utf8)
}

# The receipt of a stage: only named fields, no tuples of values.
function Write-Receipt {
    param([string] $Stage, [hashtable] $Payload)
    $Payload['stage'] = $Stage
    $Payload['written_utc'] = (Get-Date).ToUniversalTime().ToString('o')
    $json = $Payload | ConvertTo-Json -Depth 8
    Write-Evidence -Path "$ResultDir/$Stage.receipt.json" -Text $json
}

$total = [System.Diagnostics.Stopwatch]::StartNew()
$claimPath = "$ResultDir/runner.claim"
$exitPath = "$ResultDir/exit.json"

if (-not $PreflightOnly) {
    # The exclusive claim is created BEFORE the build and BEFORE any training.
    try {
        $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
        $claimBytes = [System.Text.Encoding]::UTF8.GetBytes(
            "P12301 runner $Attempt`npid=$PID`nstarted_utc=$((Get-Date).ToUniversalTime().ToString('o'))`n")
        $claimStream.Write($claimBytes, 0, $claimBytes.Length)
        $claimStream.Dispose()
    }
    catch [System.IO.IOException] {
        Write-Receipt -Stage 'claim' -Payload @{
            state = 'REFUSED_ALREADY_CLAIMED'
            human = 'заявка раннера на эту попытку уже существует; повторный запуск запрещён'
            claim_path = $claimPath
        }
        Write-Host 'P12301_RUNNER_CLAIM_EXISTS: заявка уже есть, повторный запуск запрещён'
        exit 3
    }

    Write-Receipt -Stage 'claim' -Payload @{
        state = 'CLAIMED'
        human = 'заявка раннера создана до сборки и до любого обучения'
        claim_path = $claimPath
        pid = $PID
    }

    # Early protection from a repeat: a parsed terminal receipt is returned
    # as it is, the training is not paid for a second time.
    if (Test-Path -LiteralPath $exitPath) {
        $existing = $null
        try { $existing = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json } catch { $existing = $null }
        if ($null -ne $existing -and $null -ne $existing.Status) {
            Write-Receipt -Stage 'outcome' -Payload @{
                state = 'ALREADY_TERMINAL'
                human = 'терминальная квитанция программы уже существует и разобрана; попытка не переигрывается'
                existing_status = [string] $existing.Status
                existing_exit_code = [int] $existing.ExitCode
            }
            Write-Host "P12301_ALREADY_TERMINAL: $($existing.Status)"
            exit ([int] $existing.ExitCode)
        }
    }
}

# Launching one stage with its own time limit, logs and an observed exit.
function Invoke-Stage {
    param(
        [string] $Stage,
        [string] $FilePath,
        [string[]] $Arguments,
        [int] $DeadlineSeconds
    )

    $stdoutPath = "$ResultDir/$Stage.stdout.log"
    $stderrPath = "$ResultDir/$Stage.stderr.log"
    New-Item -ItemType File -Force -Path $stdoutPath | Out-Null
    New-Item -ItemType File -Force -Path $stderrPath | Out-Null

    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $FilePath -ArgumentList $Arguments `
        -RedirectStandardOutput $stdoutPath -RedirectStandardError $stderrPath `
        -NoNewWindow -PassThru

    $timedOut = $false
    if (-not $process.WaitForExit($DeadlineSeconds * 1000)) {
        $timedOut = $true
        try { taskkill.exe /PID $process.Id /T /F | Out-Null } catch { }
        $null = $process.WaitForExit(30 * 1000)
        Write-Receipt -Stage 'timeout' -Payload @{
            state = 'DEADLINE_REACHED'
            human = "срок состояния «$Stage» истёк; дерево процессов завершено, выход наблюдался"
            inner_stage = $Stage
            deadline_seconds = $DeadlineSeconds
            elapsed_seconds = $watch.Elapsed.TotalSeconds
            process_id = $process.Id
            process_has_exited_after_kill = $process.HasExited
        }
    }
    $watch.Stop()

    $exitCode = if ($process.HasExited) { $process.ExitCode } else { $null }
    $stdoutText = if (Test-Path -LiteralPath $stdoutPath) { Get-Content -LiteralPath $stdoutPath -Raw } else { '' }
    $stderrText = if (Test-Path -LiteralPath $stderrPath) { Get-Content -LiteralPath $stderrPath -Raw } else { '' }
    if ($null -eq $stdoutText) { $stdoutText = '' }
    if ($null -eq $stderrText) { $stderrText = '' }
    Write-Evidence -Path $stdoutPath -Text $stdoutText
    Write-Evidence -Path $stderrPath -Text $stderrText

    # The state of a stage is derived from an observation and not from a constant.
    $stageState = 'EXIT_NONZERO'
    $stageHuman = 'состояние завершилось ненулевым кодом выхода'
    if ($timedOut) {
        $stageState = 'TIMED_OUT'
        $stageHuman = 'состояние не дошло до выхода в срок'
    }
    elseif ($exitCode -eq 0) {
        $stageState = 'EXIT_ZERO'
        $stageHuman = 'состояние завершилось кодом выхода ноль'
    }

    Write-Receipt -Stage $Stage -Payload @{
        state = $stageState
        human = $stageHuman
        file_path = $FilePath
        arguments = ($Arguments -join ' ')
        exit_code = $exitCode
        timed_out = $timedOut
        elapsed_seconds = $watch.Elapsed.TotalSeconds
        deadline_seconds = $DeadlineSeconds
        process_id = $process.Id
        stdout_log = "$Stage.stdout.log"
        stderr_log = "$Stage.stderr.log"
        stdout_bytes = (Get-Item -LiteralPath $stdoutPath).Length
        stderr_bytes = (Get-Item -LiteralPath $stderrPath).Length
    }

    return [pscustomobject] @{ ExitCode = $exitCode; TimedOut = $timedOut; Elapsed = $watch.Elapsed.TotalSeconds }
}

# ── Building the experiment owner ──
$preflight = Invoke-Stage -Stage 'build-preflight' -FilePath 'dotnet' `
    -Arguments @('build', $Project, '-c', 'Release', '--nologo', '-v', 'minimal') `
    -DeadlineSeconds $BuildDeadlineSeconds

if ($preflight.TimedOut -or $preflight.ExitCode -ne 0) {
    Write-Receipt -Stage 'outcome' -Payload @{
        state = 'BUILD_PREFLIGHT_FAILED'
        human = 'предполёт сборки не прошёл: запуск не начинался, обучения не было'
        build_exit_code = $preflight.ExitCode
        build_timed_out = $preflight.TimedOut
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12301_BUILD_PREFLIGHT_FAILED: сборка не прошла, запуск не начинался'
    exit 2
}

if (-not (Test-Path -LiteralPath $Dll)) {
    Write-Receipt -Stage 'outcome' -Payload @{
        state = 'BUILD_OUTPUT_MISSING'
        human = 'сборка вернула код ноль, но собранной сборки по ожидаемому пути нет'
        expected_dll = $Dll
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12301_BUILD_OUTPUT_MISSING: нет собранной сборки по ожидаемому пути'
    exit 2
}

if ($PreflightOnly) {
    Write-Receipt -Stage 'preflight-outcome' -Payload @{
        state = 'BUILD_PREFLIGHT_PASSED_NO_RUN'
        human = 'предполёт сборки прошёл: ссылки на живые продуктовые проекты собрались; запуск и обучение не выполнялись'
        build_exit_code = $preflight.ExitCode
        build_elapsed_seconds = $preflight.Elapsed
        built_assembly = $Dll
        built_assembly_bytes = (Get-Item -LiteralPath $Dll).Length
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12301_BUILD_PREFLIGHT_PASSED: сборка зелёная, запуск не выполнялся'
    exit 0
}

$remaining = $TotalDeadlineSeconds - [int] $total.Elapsed.TotalSeconds
if ($remaining -lt 30) {
    Write-Receipt -Stage 'outcome' -Payload @{
        state = 'TOTAL_DEADLINE_EXHAUSTED_BEFORE_RUN'
        human = 'общий срок исчерпан сборкой; запуск не начинался'
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12301_TOTAL_DEADLINE_EXHAUSTED: запуск не начинался'
    exit 2
}

# ── One run of the limited program of the arms ──
$runDeadline = [Math]::Min($RuntimeDeadlineSeconds, $remaining)
$run = Invoke-Stage -Stage 'run' -FilePath 'dotnet' -Arguments @($Dll, $Attempt) -DeadlineSeconds $runDeadline

# ── Parsing the terminal receipt of the program ──
$terminalParsed = $false
$terminalStatus = 'ОТСУТСТВУЕТ'
$terminalExit = $null
$terminalAcceptance = 'ОТСУТСТВУЕТ'
$terminalValidity = 'ОТСУТСТВУЕТ'
$terminalHypothesis = 'ОТСУТСТВУЕТ'
$terminalStagesObserved = $null
$terminalEmptyBlocks = $null
$parseError = ''

if (Test-Path -LiteralPath $exitPath) {
    try {
        $parsed = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json
        if ($null -ne $parsed.Status -and $null -ne $parsed.ExitCode) {
            $terminalParsed = $true
            $terminalStatus = [string] $parsed.Status
            $terminalExit = [int] $parsed.ExitCode
            $terminalAcceptance = [string] $parsed.AcceptanceState
            $terminalValidity = [string] $parsed.LearningValidity
            $terminalHypothesis = [string] $parsed.HypothesisStatus
            $terminalStagesObserved = [int] $parsed.StagesObserved
            $terminalEmptyBlocks = [int] $parsed.EvidenceBlocksEmpty
        }
        else { $parseError = 'в квитанции нет обязательных полей состояния и кода выхода' }
    }
    catch { $parseError = "квитанция не разобралась: $($_.Exception.Message)" }
}
else { $parseError = 'терминальная квитанция программы не создана' }

# The result of the runner is derived from observations: the time limit, the parsing of the receipt, the return code
# of the process, the code inside the receipt, the number of empty mandatory blocks.
$outcomeState = 'COMPLETED'
$outcomeHuman = 'опыт завершён: код выхода ноль, терминальная квитанция разобрана, пустых обязательных блоков нет'

if ($run.TimedOut) {
    $outcomeState = 'RUN_TIMED_OUT'
    $outcomeHuman = 'запуск не дошёл до выхода в срок; сохранённые сырые данные остаются как есть'
}
elseif (-not $terminalParsed) {
    $outcomeState = 'TERMINAL_RECEIPT_UNUSABLE'
    $outcomeHuman = 'терминальная квитанция программы отсутствует или повреждена; успехом это не считается'
}
elseif ($run.ExitCode -ne 0) {
    $outcomeState = 'RUN_EXIT_NONZERO'
    $outcomeHuman = 'процесс завершился ненулевым кодом выхода'
}
elseif ($terminalExit -ne 0) {
    $outcomeState = 'TERMINAL_RECEIPT_NONZERO'
    $outcomeHuman = 'программа сама записала ненулевой код выхода: обязательная проверка не зачтена'
}
elseif ($terminalEmptyBlocks -ne 0) {
    $outcomeState = 'EVIDENCE_BLOCKS_EMPTY'
    $outcomeHuman = 'часть обязательных блоков свидетельств вышла пустой; успехом это не считается'
}

Write-Receipt -Stage 'outcome' -Payload @{
    state = $outcomeState
    human = $outcomeHuman
    run_exit_code = $run.ExitCode
    run_timed_out = $run.TimedOut
    run_elapsed_seconds = $run.Elapsed
    build_elapsed_seconds = $preflight.Elapsed
    total_elapsed_seconds = $total.Elapsed.TotalSeconds
    terminal_receipt_parsed = $terminalParsed
    terminal_receipt_status = $terminalStatus
    terminal_receipt_exit_code = $terminalExit
    terminal_receipt_acceptance_state = $terminalAcceptance
    terminal_receipt_learning_validity = $terminalValidity
    terminal_receipt_hypothesis_status = $terminalHypothesis
    terminal_receipt_stages_observed = $terminalStagesObserved
    terminal_receipt_evidence_blocks_empty = $terminalEmptyBlocks
    terminal_receipt_parse_error = $parseError
    deadlines = @{
        build_seconds = $BuildDeadlineSeconds
        runtime_seconds = $RuntimeDeadlineSeconds
        total_seconds = $TotalDeadlineSeconds
    }
}

Write-Host "P12301 итог раннера: $outcomeState"
Write-Host "P12301 код выхода процесса: $($run.ExitCode); квитанция разобрана: $terminalParsed; состояние программы: $terminalStatus"
Write-Host "P12301 приёмка: $terminalAcceptance; учебная достоверность: $terminalValidity; гипотеза: $terminalHypothesis"

if ($outcomeState -eq 'COMPLETED') { exit 0 }
exit 5
