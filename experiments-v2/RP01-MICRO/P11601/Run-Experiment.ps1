# Experiment one hundred and sixteen: "Cross-file artificial bigrams".
# Passport: cards/P116-e43-file-boundary.md, section P116-PRIMARY-01,
# subcase P116.1, the check profile D02.
#
# STRENGTHENING OF THE LAUNCHER AFTER AN AUDIT FINDING.
# The audit found two defects in the launchers of experiments 109-113: they returned success
# by the mere PRESENCE of an output file, including an erroneous or damaged one, and their
# control of the child process did not prove that it had finished. Here it is done differently:
#
#   1. The states are separate, and each has its own receipt:
#      PRIOR_RECEIPT_CHECK -> BUILD -> RUN -> OUTCOME.
#      No state inherits the conclusion of another.
#   2. The terminal receipt is PARSED and not checked for existence:
#      parsing the JSON, the mandatory schema, the sign of being terminal, an admissible
#      state and a numeric exit code. A damaged or incomplete receipt is
#      NOT "already done": it is a damaged past attempt, and the launcher
#      returns its own non-zero code with the exact reason.
#   3. The end of the process tree is OBSERVED: before the stop the identifiers
#      of the descendants are collected, the tree is stopped as a whole, then
#      the absence of both the process itself and every descendant is checked anew.
#   4. Errors are KEPT and not lost: the standard output and the error stream
#      go into separate files through redirection and not through a pipeline,
#      so the exit code is taken from the process itself and not from the pipeline.
#
# The order of execution contract thirty-four: first check the existing
# terminal receipt, so as not to reissue an attempt already paid for; then
# build the owner in release mode and save the build log; then execute
# one sequential launch; then return its exit code.
# The claim of the attempt is created by the program itself in the mode "only if the file does not exist"
# BEFORE any call to the trainable unit.

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$HostDir = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11601'
$Result = "$HostDir/results/attempt-0001"

# The limits of the execution contract: the build no more than 600 seconds, the launch no more than 900,
# all together no more than 1800. These are emergency bounds and not permission to reduce
# the data of the experiment.
$BuildDeadlineSeconds = 600
$RunDeadlineSeconds = 900

New-Item -ItemType Directory -Force -Path $Result | Out-Null

# All text evidence must be ready for publication from the first write:
# an encoding without a byte order mark, a line feed as a single character, without
# trailing spaces. The shell writes a carriage return by default, and the check
# of whitespace in differences fails on this, so every file written here
# is brought to the needed form right after the write.
function Write-EvidenceText {
    param([string]$Path, [string]$Text)
    $lines = $Text -split "`r`n|`r|`n" | ForEach-Object { $_.TrimEnd() }
    $clean = ($lines -join "`n").TrimEnd("`n") + "`n"
    [System.IO.File]::WriteAllText($Path, $clean, (New-Object System.Text.UTF8Encoding($false)))
}

function Repair-EvidenceText {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $raw = [System.IO.File]::ReadAllText($Path)
    $lines = $raw -split "`r`n|`r|`n" | ForEach-Object { $_.TrimEnd() }
    $clean = ($lines -join "`n").TrimEnd("`n") + "`n"
    [System.IO.File]::WriteAllText($Path, $clean, (New-Object System.Text.UTF8Encoding($false)))
}

function Write-StageReceipt {
    param([string]$Name, [hashtable]$Body)
    Write-EvidenceText -Path "$Result/$Name" -Text ($Body | ConvertTo-Json -Depth 6)
}

# An observed stop of the whole process tree.
# First the identifiers of the descendants are collected, then the tree is stopped
# as a whole, then the absence is checked anew for every identifier.
# Returns the list of those that stayed alive: an empty list is exactly the proof.
function Stop-ProcessTreeObserved {
    param([System.Diagnostics.Process]$Proc, [string]$Stage)

    $targetId = $Proc.Id
    $childIds = @()
    try {
        $childIds = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$targetId" -ErrorAction Stop |
            Select-Object -ExpandProperty ProcessId)
    } catch {
        $childIds = @()
    }

    try { $Proc.Kill($true) } catch { }

    # We let the kernel finish the tree and then CHECK and do not assume.
    try { $Proc.WaitForExit(15000) | Out-Null } catch { }

    $survivors = @()
    try {
        $Proc.Refresh()
        if (-not $Proc.HasExited) { $survivors += $targetId }
    } catch {
        # The process no longer exists, and the object throws an exception. This is exactly the end.
    }

    foreach ($childId in $childIds) {
        $alive = $null
        try { $alive = Get-Process -Id $childId -ErrorAction Stop } catch { $alive = $null }
        if ($null -ne $alive) { $survivors += $childId }
    }

    # Descendants that appeared after the first measurement are checked too.
    try {
        $late = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$targetId" -ErrorAction Stop |
            Select-Object -ExpandProperty ProcessId)
        foreach ($lateId in $late) { if ($survivors -notcontains $lateId) { $survivors += $lateId } }
    } catch { }

    Write-StageReceipt -Name "tree-stop-$Stage.receipt.json" -Body @{
        schema = 'P11601-tree-stop-v1'
        stage = $Stage
        target_pid = $targetId
        observed_child_pids = $childIds
        survivors_after_stop = $survivors
        tree_termination_proven = ($survivors.Count -eq 0)
    }

    return $survivors
}

# Launching one child process with a real time limit, separate
# output and error files and an observed end of the tree.
function Invoke-ChildWithDeadline {
    param(
        [string]$FilePath,
        [string[]]$Arguments,
        [string]$StdoutPath,
        [string]$StderrPath,
        [int]$DeadlineSeconds,
        [string]$Stage
    )

    $started = Get-Date
    $proc = Start-Process -FilePath $FilePath -ArgumentList $Arguments `
        -RedirectStandardOutput $StdoutPath -RedirectStandardError $StderrPath `
        -NoNewWindow -PassThru

    # The process handle must be touched BEFORE the process ends: otherwise the runtime may
    # release the object and the exit code becomes unavailable. This is not an observation
    # of the state but the condition for the exit code to be readable at all.
    try { $null = $proc.Handle } catch { }

    $finishedInTime = $proc.WaitForExit($DeadlineSeconds * 1000)
    if ($finishedInTime) {
        # A full wait without a limit reads the redirected streams to the end, so that
        # the output and error logs are closed before they are brought to form.
        try { $proc.WaitForExit() } catch { }
    }
    $seconds = ((Get-Date) - $started).TotalSeconds

    Repair-EvidenceText -Path $StdoutPath
    Repair-EvidenceText -Path $StderrPath

    if (-not $finishedInTime) {
        # The TIMEOUT state is separate: it is NOT a build failure and NOT a launch failure.
        $survivors = Stop-ProcessTreeObserved -Proc $proc -Stage $Stage
        return [pscustomobject]@{
            State = 'TIMEOUT'
            ExitCode = $null
            Seconds = $seconds
            Pid = $proc.Id
            TreeTerminationProven = ($survivors.Count -eq 0)
            Survivors = $survivors
        }
    }

    $proc.Refresh()
    $code = $proc.ExitCode

    return [pscustomobject]@{
        State = if ($code -eq 0) { 'OK' } else { 'NONZERO_EXIT' }
        ExitCode = $code
        Seconds = $seconds
        Pid = $proc.Id
        TreeTerminationProven = $true
        Survivors = @()
    }
}

# ── State 1. Parsing an already existing terminal receipt ───────────────────
# The existence of the file proves NOTHING: the receipt is parsed by its fields.
$exitPath = "$Result/exit.json"
if (Test-Path -LiteralPath $exitPath) {
    $parsed = $null
    $parseError = $null
    try {
        $parsed = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json
    } catch {
        $parseError = $_.Exception.Message
    }

    $problems = @()
    if ($null -eq $parsed) {
        $problems += "квитанция не разбирается как JSON: $parseError"
    } else {
        if ($parsed.schema -ne 'P11601-exit-v1') { $problems += "схема квитанции не та: '$($parsed.schema)'" }
        if ($parsed.terminal -ne $true) { $problems += 'признак терминальности не установлен' }
        if ($null -eq $parsed.exit_code) { $problems += 'код выхода отсутствует' }
        if ($parsed.status -notin @('COMPLETED', 'FAILED', 'CLAIM_TAKEN')) {
            $problems += "состояние '$($parsed.status)' не является терминальным"
        }
    }

    if ($problems.Count -eq 0) {
        Write-Host 'P11601_PRIOR_RECEIPT_TERMINAL: разобранная терминальная квитанция этой попытки уже есть.'
        Write-Host "  состояние: $($parsed.status); код выхода: $($parsed.exit_code); обращений к памяти: $($parsed.predict_calls)"
        Write-Host '  повторный запуск не выполняется: попытка уже оплачена.'
        Write-StageReceipt -Name 'prior-receipt.check.json' -Body @{
            schema = 'P11601-prior-receipt-v1'
            state = 'PRIOR_RECEIPT_TERMINAL'
            parsed = $true
            prior_status = [string]$parsed.status
            prior_exit_code = [int]$parsed.exit_code
            rerun_performed = $false
        }
        exit 4
    }

    # A damaged receipt is NOT a success and NOT permission to restart silently.
    Write-Host 'P11601_PRIOR_RECEIPT_DAMAGED: квитанция прошлой попытки есть, но она не проходит разбор.'
    foreach ($problem in $problems) { Write-Host "  причина: $problem" }
    Write-Host '  повреждённая расписка успехом не считается; решение о новой попытке принимает исполнитель.'
    Write-StageReceipt -Name 'prior-receipt.check.json' -Body @{
        schema = 'P11601-prior-receipt-v1'
        state = 'PRIOR_RECEIPT_DAMAGED'
        parsed = ($null -ne $parsed)
        problems = $problems
        rerun_performed = $false
    }
    exit 5
}

Write-StageReceipt -Name 'prior-receipt.check.json' -Body @{
    schema = 'P11601-prior-receipt-v1'
    state = 'NO_PRIOR_RECEIPT'
    parsed = $false
    problems = @()
    rerun_performed = $true
}

# ── State 2. The build ──────────────────────────────────────────────────────
$buildStdout = "$Result/build-1.stdout.log"
$buildStderr = "$Result/build-1.stderr.log"

$build = Invoke-ChildWithDeadline -FilePath 'dotnet' `
    -Arguments @('build', "$HostDir/Experiment.csproj", '-c', 'Release', '--nologo') `
    -StdoutPath $buildStdout -StderrPath $buildStderr `
    -DeadlineSeconds $BuildDeadlineSeconds -Stage 'build'

Write-StageReceipt -Name 'build-1.receipt.json' -Body @{
    schema = 'P11601-build-v1'
    stage = 'build'
    state = $build.State
    exit_code = $build.ExitCode
    seconds = [math]::Round($build.Seconds, 3)
    deadline_seconds = $BuildDeadlineSeconds
    within_deadline = ($build.Seconds -le $BuildDeadlineSeconds)
    child_pid = $build.Pid
    tree_termination_proven = $build.TreeTerminationProven
    survivors_after_stop = $build.Survivors
    stdout_log = 'build-1.stdout.log'
    stderr_log = 'build-1.stderr.log'
}

if ($build.State -eq 'TIMEOUT') {
    Write-Host "P11601_BUILD_TIMEOUT: сборка не завершилась за $BuildDeadlineSeconds секунд; дерево процессов остановлено, доказательство остановки — $($build.TreeTerminationProven)."
    exit 124
}

if ($build.State -ne 'OK') {
    Write-Host "P11601_BUILD_FAILED: сборка вернула код $($build.ExitCode) за $([math]::Round($build.Seconds,1)) секунд. Вывод и поток ошибок сохранены в build-1.stdout.log и build-1.stderr.log."
    exit $build.ExitCode
}

Write-Host "P11601_BUILD_OK: сборка завершилась за $([math]::Round($build.Seconds,1)) секунд."

# ── State 3. One sequential launch ──────────────────────────────────────────
$dll = "$HostDir/bin/Release/net9.0/P11601Experiment.dll"
if (-not (Test-Path -LiteralPath $dll)) {
    Write-Host "P11601_ARTIFACT_MISSING: собранная сборка не найдена по пути $dll."
    Write-StageReceipt -Name 'run-1.receipt.json' -Body @{
        schema = 'P11601-run-v1'
        stage = 'runtime'
        state = 'ARTIFACT_MISSING'
        expected_path = $dll
    }
    exit 6
}

$runStdout = "$Result/runtime.stdout.log"
$runStderr = "$Result/runtime.stderr.log"

$run = Invoke-ChildWithDeadline -FilePath 'dotnet' -Arguments @($dll) `
    -StdoutPath $runStdout -StderrPath $runStderr `
    -DeadlineSeconds $RunDeadlineSeconds -Stage 'runtime'

Write-StageReceipt -Name 'run-1.receipt.json' -Body @{
    schema = 'P11601-run-v1'
    stage = 'runtime'
    state = $run.State
    exit_code = $run.ExitCode
    seconds = [math]::Round($run.Seconds, 3)
    deadline_seconds = $RunDeadlineSeconds
    within_deadline = ($run.Seconds -le $RunDeadlineSeconds)
    child_pid = $run.Pid
    tree_termination_proven = $run.TreeTerminationProven
    survivors_after_stop = $run.Survivors
    stdout_log = 'runtime.stdout.log'
    stderr_log = 'runtime.stderr.log'
}

if ($run.State -eq 'TIMEOUT') {
    Write-Host "P11601_RUN_TIMEOUT: запуск не завершился за $RunDeadlineSeconds секунд; дерево процессов остановлено, доказательство остановки — $($run.TreeTerminationProven). Расход неизвестен и сохранён как неизвестный."
    exit 124
}

# ── State 4. The result ─────────────────────────────────────────────────────
# The result is taken from the PARSED own receipt of the program and not from the fact
# that some file appeared.
$outcomeProblems = @()
$outcome = $null
if (-not (Test-Path -LiteralPath $exitPath)) {
    $outcomeProblems += 'программа не записала терминальную квитанцию exit.json'
} else {
    try {
        $outcome = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json
    } catch {
        $outcomeProblems += "терминальная квитанция не разбирается: $($_.Exception.Message)"
    }
}

# The root of the receipt must be an object, and this is checked BEFORE any checks of the fields.
#
# What was wrong here. Parsing a literal null returns an empty value and does NOT throw
# an error, so the parsing branch above added not a single reason, the whole block of checks
# below was skipped entirely, the list of reasons stayed empty, and the result receipt got
# the state COMPLETED_AND_PARSED next to the field receipt_parsed = false, while the exit code
# stayed zero. The same happened with an array and with a string at the root.
if ($null -eq $outcome -and $outcomeProblems.Count -eq 0) {
    $outcomeProblems += 'корень терминальной квитанции пустой: разбор вернул пустое значение'
}
elseif ($outcome -is [array]) {
    $outcomeProblems += 'корень терминальной квитанции массив, а не объект'
    $outcome = $null
}
elseif ($outcome -is [string]) {
    $outcomeProblems += 'корень терминальной квитанции строка, а не объект'
    $outcome = $null
}
elseif ($outcome -is [valuetype]) {
    $outcomeProblems += 'корень терминальной квитанции одиночное значение, а не объект'
    $outcome = $null
}

if ($null -ne $outcome) {
    if ($outcome.schema -ne 'P11601-exit-v1') { $outcomeProblems += "схема квитанции не та: '$($outcome.schema)'" }
    # A real logical value and not a conversion of a string: the string "true" does not count as being terminal.
    if ($outcome.terminal -isnot [bool]) {
        $outcomeProblems += 'признак терминальности не логическое значение'
    }
    elseif ($outcome.terminal -ne $true) { $outcomeProblems += 'признак терминальности не установлен' }
    if ($null -eq $outcome.exit_code) { $outcomeProblems += 'код выхода отсутствует' }
    elseif ([int]$outcome.exit_code -ne [int]$run.ExitCode) {
        $outcomeProblems += "код в квитанции $($outcome.exit_code) не совпал с кодом процесса $($run.ExitCode)"
    }
    if ($outcome.status -ne 'COMPLETED') { $outcomeProblems += "состояние программы: $($outcome.status)" }
    if ($null -ne $outcome.mandatory_failures -and @($outcome.mandatory_failures).Count -gt 0) {
        foreach ($failure in @($outcome.mandatory_failures)) { $outcomeProblems += "обязательный контроль не пройден: $failure" }
    }
}

# The state of the result and the sign of parsing can no longer contradict each other: both
# are derived from one observation. Formerly the state COMPLETED_AND_PARSED could stand
# next to receipt_parsed = false, because the first was computed from an empty list of reasons
# and the second from the result of parsing.
$outcomeAccepted = ($outcomeProblems.Count -eq 0) -and ($null -ne $outcome)

Write-StageReceipt -Name 'outcome.receipt.json' -Body @{
    schema = 'P11601-outcome-v1'
    stage = 'outcome'
    state = if ($outcomeAccepted) { 'COMPLETED_AND_PARSED' } else { 'NOT_ACCEPTED' }
    receipt_parsed = ($null -ne $outcome)
    accepted_by_observation = $outcomeAccepted
    process_exit_code = $run.ExitCode
    receipt_exit_code = if ($null -ne $outcome) { $outcome.exit_code } else { $null }
    predict_calls = if ($null -ne $outcome) { $outcome.predict_calls } else { $null }
    # The full composition of the assigned stages and the state of each of them separately.
    assigned_stage_composition = @('build', 'run', 'outcome')
    observed_stage_states = @{
        build = if ($build.ExitCode -eq 0) { 'сборка успешна' } else { 'сборка не прошла' }
        run = if ($run.ExitCode -eq 0) { 'запуск завершён успешно' } else { 'запуск завершён с ошибкой' }
        outcome = if ($outcomeAccepted) { 'итог принят по наблюдению' } else { 'итог не принят' }
    }
    # The full cost of the run. What was not observed is recorded as not observed and not as zero.
    full_cost = @{
        build_seconds = $build.Seconds
        run_seconds = $run.Seconds
        physical_attempts = 1
        predict_calls_observed = ($null -ne $outcome -and $null -ne $outcome.predict_calls)
        predict_calls = if ($null -ne $outcome) { $outcome.predict_calls } else { $null }
        learn_calls_observed = ($null -ne $outcome -and $null -ne $outcome.learn_calls)
        learn_calls = if ($null -ne $outcome) { $outcome.learn_calls } else { $null }
        unobserved_note =
            'стоимость обучения этой оболочкой наблюдается только через собственную квитанцию программы; ' +
            'отсутствие величины означает «не наблюдено», а не нуль'
    }
    problems = $outcomeProblems
}

# The result is not accepted if there is at least one reason OR if there is no parsed object.
# A zero return code of the process does not by itself count as a success.
if (-not $outcomeAccepted) {
    Write-Host 'P11601_OUTCOME_NOT_ACCEPTED: запуск завершился, но итог не принят.'
    foreach ($problem in $outcomeProblems) { Write-Host "  причина: $problem" }
    if ($run.ExitCode -ne 0) { exit $run.ExitCode } else { exit 7 }
}

Write-Host "P11601_COMPLETED: сборка $([math]::Round($build.Seconds,1)) секунд, запуск $([math]::Round($run.Seconds,1)) секунд, обращений к обученной памяти $($outcome.predict_calls), код выхода $($run.ExitCode)."
exit $run.ExitCode
