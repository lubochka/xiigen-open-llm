# The runner of experiment one hundred and twenty-two (passport
# cards/P122-root-channel-unicode-digits-operators.md, section P122-PRIMARY-01,
# subcase P122.1 "keeping the differences of the root extraction at equal
# coordinates").
#
# WHY A SEPARATE RUNNER FILE. A direct call of the build from the shell is forbidden
# by the policy of the environment, while a huge inline command is a failure of constructing
# the command and not a product blocker. Therefore the build and the launch go through this file
# by its path and not by one line in the terminal. The same approach was used by experiments one hundred
# and eighteen to one hundred and twenty-one.
#
# THE STATES ARE SEPARATED, EACH HAS ITS OWN RECEIPT.
#   claim            - the claim of the attempt: it is created once, in the mode
#                      "only if the file does not exist";
#   build-preflight  - THE PRE-FLIGHT OF THE BUILD BEFORE THE LAUNCH: restoring the references and
#                      building the full set of product projects;
#   run              - launching the built assembly;
#   timeout          - the expiry of the time limit: a separate state, not a success and not
#                      a failure of the program;
#   outcome          - the result: the terminal receipt of the program is parsed.
#
# THE TERMINAL RECEIPT IS PARSED, A DAMAGED ONE DOES NOT COUNT AS A SUCCESS.
# THE END OF THE PROCESS TREE IS OBSERVED. THE OUTPUT AND THE ERROR STREAM GO INTO
# SEPARATE FILES. LOGS ARE WRITTEN WITHOUT TRAILING SPACES THE FIRST TIME.
#
# THE NAME OF THE BUILT ASSEMBLY. The experiment owner takes an assembly name from the list of our own assemblies
# 11.DPO/DPO.csproj:19-27, otherwise a real preference update is not reachable
# at all; the detailed explanation is in the note of Experiment.csproj. Therefore
# the built file is called ContinuousLearning.dll and not P12201Experiment.dll.

# The key `-PreflightOnly` performs ONLY the pre-flight of the build: without a claim, without
# a launch and without training. It is needed so that the closedness of the set of references and
# the compilation can be checked BEFORE the claim closes the attempt.
# The key `-Attempt` sets the directory of the attempt.
param([switch] $PreflightOnly, [string] $Attempt = 'attempt-0001')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Host0 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12201'
$ResultDir = "$Host0/results/$Attempt"
$Project = "$Host0/Experiment.csproj"
$Dll = "$Host0/bin/Release/net9.0/ContinuousLearning.dll"

# The time limits of the passport of this experiment: the total limit is one thousand eight hundred seconds (the section
# "Budget"), of them the build no longer than six hundred, the launch no longer than one thousand two hundred.
$BuildDeadlineSeconds = 600
$RuntimeDeadlineSeconds = 1200
$TotalDeadlineSeconds = 1800

New-Item -ItemType Directory -Force -Path $ResultDir | Out-Null

# Writing the text of a piece of evidence: without a byte order mark, a single
# line feed, trailing spaces are cut off the first time.
function Write-Evidence {
    param([string] $Path, [string] $Text)
    $lines = ($Text -replace "`r`n", "`n") -split "`n"
    $trimmed = $lines | ForEach-Object { $_.TrimEnd() }
    $body = ($trimmed -join "`n").TrimEnd("`n") + "`n"
    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($Path, $body, $utf8)
}

function Write-Receipt {
    param([string] $Stage, [hashtable] $Payload)
    $Payload['stage'] = $Stage
    $Payload['written_utc'] = (Get-Date).ToUniversalTime().ToString('o')
    $json = $Payload | ConvertTo-Json -Depth 8
    Write-Evidence -Path "$ResultDir/$Stage.receipt.json" -Text $json
}

$total = [System.Diagnostics.Stopwatch]::StartNew()

# ---------------------------------------------------------------------------
# The "claim" state. It is created before the build and before any training. A repeated
# launch by the same path is forbidden: a paid attempt is not reissued.
# ---------------------------------------------------------------------------
$claimPath = "$ResultDir/runner.claim"
$exitPath = "$ResultDir/exit.json"
if (-not $PreflightOnly) {
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes(
        "P12201 runner $Attempt`npid=$PID`nstarted_utc=$((Get-Date).ToUniversalTime().ToString('o'))`n")
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Dispose()
}
catch [System.IO.IOException] {
    Write-Receipt -Stage 'claim' -Payload @{
        state = 'REFUSED_ALREADY_CLAIMED'
        human = 'заявка раннера на эту попытку уже существует; повторный запуск запрещён'
        claim_path = $claimPath
    }
    Write-Host 'P12201_RUNNER_CLAIM_EXISTS: заявка уже есть, повторный запуск запрещён'
    exit 3
}

Write-Receipt -Stage 'claim' -Payload @{
    state = 'CLAIMED'
    human = 'заявка раннера создана до сборки и до любого обучения'
    claim_path = $claimPath
    pid = $PID
}

# ---------------------------------------------------------------------------
# A check of the existing terminal receipt of the program. If the experiment is already
# finished, a paid attempt is not replayed.
# ---------------------------------------------------------------------------
if (Test-Path -LiteralPath $exitPath) {
    $existing = $null
    try { $existing = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json } catch { $existing = $null }
    if ($null -ne $existing -and $null -ne $existing.status) {
        Write-Receipt -Stage 'outcome' -Payload @{
            state = 'ALREADY_TERMINAL'
            human = 'терминальная квитанция программы уже существует и разобрана; попытка не переигрывается'
            existing_status = [string] $existing.status
            existing_exit_code = [int] $existing.exit_code
        }
        Write-Host "P12201_ALREADY_TERMINAL: $($existing.status)"
        exit ([int] $existing.exit_code)
    }
}
}

# ---------------------------------------------------------------------------
# The common launch of an external process with separate output and error stream files,
# an observed end of the process tree and its own time limit.
# ---------------------------------------------------------------------------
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
        # The "expiry of the time limit" state is separate. The end of the process tree
        # is observed: first the command, then a check of the fact of the exit.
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

# ---------------------------------------------------------------------------
# The "pre-flight of the build" state BEFORE the launch: the references point to the product projects
# themselves, the closedness of the set is guaranteed by construction and not by a list
# of files. The lesson of experiment one hundred and seventeen.
# ---------------------------------------------------------------------------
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
    Write-Host 'P12201_BUILD_PREFLIGHT_FAILED: сборка не прошла, запуск не начинался'
    exit 2
}

if (-not (Test-Path -LiteralPath $Dll)) {
    Write-Receipt -Stage 'outcome' -Payload @{
        state = 'BUILD_OUTPUT_MISSING'
        human = 'сборка вернула код ноль, но собранной сборки по ожидаемому пути нет'
        expected_dll = $Dll
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12201_BUILD_OUTPUT_MISSING: нет собранной сборки по ожидаемому пути'
    exit 2
}

# The pre-flight is finished. With the key `-PreflightOnly` the experiment is not launched: not a single
# claim, not a single training, not a single call to the ordinary consumer.
if ($PreflightOnly) {
    Write-Receipt -Stage 'preflight-outcome' -Payload @{
        state = 'BUILD_PREFLIGHT_PASSED_NO_RUN'
        human = 'предполёт сборки прошёл: полный набор ссылок на продуктовые проекты собрался, замкнутость гарантирована построением; запуск и обучение не выполнялись'
        build_exit_code = $preflight.ExitCode
        build_elapsed_seconds = $preflight.Elapsed
        built_assembly = $Dll
        built_assembly_bytes = (Get-Item -LiteralPath $Dll).Length
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12201_BUILD_PREFLIGHT_PASSED: сборка зелёная, запуск не выполнялся'
    exit 0
}

# ---------------------------------------------------------------------------
# The "launch" state. The time limit of the launch is counted separately from the time limit of the build, and the common
# limit is checked before the start.
# ---------------------------------------------------------------------------
$remaining = $TotalDeadlineSeconds - [int] $total.Elapsed.TotalSeconds
if ($remaining -lt 30) {
    Write-Receipt -Stage 'outcome' -Payload @{
        state = 'TOTAL_DEADLINE_EXHAUSTED_BEFORE_RUN'
        human = 'общий срок исчерпан сборкой; запуск не начинался'
        total_elapsed_seconds = $total.Elapsed.TotalSeconds
    }
    Write-Host 'P12201_TOTAL_DEADLINE_EXHAUSTED: запуск не начинался'
    exit 2
}
$runDeadline = [Math]::Min($RuntimeDeadlineSeconds, $remaining)

$run = Invoke-Stage -Stage 'run' -FilePath 'dotnet' -Arguments @($Dll, $Attempt) -DeadlineSeconds $runDeadline

# ---------------------------------------------------------------------------
# The "result" state. The terminal receipt of the program is PARSED. A damaged
# or missing receipt does not count as a success, even with an exit code of zero.
# ---------------------------------------------------------------------------
$terminalParsed = $false
$terminalStatus = 'ОТСУТСТВУЕТ'
$terminalExit = $null
$parseError = ''
if (Test-Path -LiteralPath $exitPath) {
    try {
        $parsed = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json
        if ($null -ne $parsed.status -and $null -ne $parsed.exit_code) {
            $terminalParsed = $true
            $terminalStatus = [string] $parsed.status
            $terminalExit = [int] $parsed.exit_code
        }
        else { $parseError = 'в квитанции нет обязательных полей состояния и кода выхода' }
    }
    catch { $parseError = "квитанция не разобралась: $($_.Exception.Message)" }
}
else { $parseError = 'терминальная квитанция программы не создана' }

$outcomeState = 'COMPLETED'
$outcomeHuman = 'опыт завершён: код выхода ноль и терминальная квитанция разобрана'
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
    terminal_receipt_parse_error = $parseError
    deadlines = @{
        build_seconds = $BuildDeadlineSeconds
        runtime_seconds = $RuntimeDeadlineSeconds
        total_seconds = $TotalDeadlineSeconds
    }
}

Write-Host "P12201 итог: $outcomeState; код выхода процесса: $($run.ExitCode); квитанция разобрана: $terminalParsed"

if ($outcomeState -eq 'COMPLETED') { exit 0 }
exit 5
