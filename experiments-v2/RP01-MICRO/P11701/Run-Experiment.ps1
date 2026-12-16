# The runner of experiment 117: the direction switches on the search and limits the common translation answer.
#
# What this file does, in human terms. It builds the experimental program once, launches it
# once and honestly records how every separate step ended. The build, the launch, the expiry
# of the time limit and the result are four different states, and each has its own receipt. A damaged receipt
# does not count as a success. The exit code is taken from the process itself and not from the shell pipeline.
#
# The claim of the attempt is created before the first model call, so an occupied attempt is not duplicated.

#
# The key -NormalizeOnly brings evidence already written to a form fit for publication
# with THE SAME logic with which an ordinary run writes. It builds nothing, launches nothing and does not touch
# the claim of the attempt: it is needed when the format has to be repaired while the training that took place must not be repeated.
param([switch]$NormalizeOnly)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$H = Split-Path -Parent $MyInvocation.MyCommand.Path
$R = Join-Path $H 'results\attempt-0001'
$BuildTimeoutSeconds = 600
$RunTimeoutSeconds   = 900
$TotalTimeoutSeconds = 1800

New-Item -ItemType Directory -Force -Path $R | Out-Null
$utf8NoBom = New-Object System.Text.UTF8Encoding $false

# Normalize-EvidenceText brings one text evidence file to a form fit for publication:
# without a byte order mark, line feeds as a single character, not a single trailing space,
# exactly one line feed at the end.
#
# Why this is needed exactly here. The build and run logs are written by redirecting the output of foreign
# processes, and on Windows they put a carriage return before the line feed. The whitespace check
# counts it as a trailing space, and such a log stops the publication. Therefore a log
# is put in order right after its stage and not before a commit.
function Normalize-EvidenceText {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $false }
    $raw = [System.IO.File]::ReadAllText($Path)
    if ($raw.Length -eq 0) { return $false }
    $lines = ($raw -replace "`r`n", "`n") -replace "`r", "`n"
    $fixed = (($lines -split "`n") | ForEach-Object { $_ -replace '[ \t]+$', '' }) -join "`n"
    $fixed = $fixed.TrimEnd("`n") + "`n"
    if ($fixed -ne $raw) {
        [System.IO.File]::WriteAllText($Path, $fixed, (New-Object System.Text.UTF8Encoding $false))
        return $true
    }
    return $false
}

# Normalize-AllEvidence goes over all text evidence of the attempt.
function Normalize-AllEvidence {
    param([string]$Root)
    $changed = @()
    Get-ChildItem -LiteralPath $Root -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Extension -in @('.json', '.log', '.md', '.txt', '.claim') } |
        ForEach-Object { if (Normalize-EvidenceText $_.FullName) { $changed += $_.FullName.Substring($Root.Length).TrimStart('\','/') } }
    return $changed
}

# ── The trusted passport of the run ───────────────────────────────────────────
# Why it is here. Formerly the acceptance of a receipt did not compare the run with any assignment:
# it looked only at the presence of the fields, the schema and the numeric exit code. Therefore a foreign or
# substituted receipt passed, and the composition of the executed stages was taken from the very
# receipt being checked. Now the identification of the run and the full composition of the stages are assigned
# HERE and are never read from the answer being checked.
$PassportExperiment         = 'P117-PRIMARY-01'
$PassportAttempt            = 'attempt-0001'
$PassportSource             = 'D05 — направление русский→английский'
$PassportPhase              = 'P117.1 — шлюз поиска по семантическому понятию'
$ScientificStage            = 'scientific-run'
$ScientificStateAccepted    = 'научный прогон завершён и принят'
$ScientificStateNotAccepted = 'научный прогон не принят'

# The full composition of the assigned stages of the shell. The result receipt must record the state
# of EACH of them separately and not one common sign of success.
$AssignedShellStages = @('build', 'run', $ScientificStage)

# The admissible list of states of each stage. Arbitrary text does not count as a state.
$AllowedStageStates = @{}
$AllowedStageStates['build'] = @(
    'сборка успешна',
    'сборка не прошла',
    'сборка не завершилась за отведённое время')
$AllowedStageStates['run'] = @(
    'запуск завершён успешно',
    'запуск завершён с ошибкой',
    'запуск не завершился за отведённое время',
    'собранная программа не найдена')
$AllowedStageStates[$ScientificStage] = @($ScientificStateAccepted, $ScientificStateNotAccepted)
$AllowedStageStates['outcome'] = @(
    'итог: опыт выполнен и принят по наблюдению',
    'итог: опыт не принят',
    'итог: сборка не завершилась за отведённое время',
    'итог: сборка не прошла, программа не запускалась',
    'итог: собранная программа не найдена',
    'итог: запуск не завершился за отведённое время, частичные данные сохранены')

# The expectation of each stage SET IN ADVANCE: which exact state counts as passed.
# Formerly no expectation existed: the state was simply copied into the result, and
# "passed" meant only that the return code of the last command turned out to be zero.
$AcceptedStageStates = @{}
$AcceptedStageStates['build'] = @('сборка успешна')
$AcceptedStageStates['run'] = @('запуск завершён успешно')
$AcceptedStageStates[$ScientificStage] = @($ScientificStateAccepted)

function Write-Receipt {
    # Every receipt carries the identification of the run from the trusted passport and its own identification
    # of the stage. Formerly these fields did not exist at all, so the acceptance could not compare a receipt
    # with the assignment.
    param([string]$Name, [string]$Stage, [hashtable]$Body)
    $Body['receipt_schema'] = 'p117-receipt-v1'
    $Body['receipt_name'] = $Name
    $Body['experiment'] = $PassportExperiment
    $Body['attempt'] = $PassportAttempt
    $Body['source'] = $PassportSource
    $Body['phase'] = $PassportPhase
    $Body['stage'] = $Stage
    $Body['written_at_utc'] = (Get-Date).ToUniversalTime().ToString('o')
    $json = ($Body | ConvertTo-Json -Depth 8) -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText((Join-Path $R "$Name.json"), $json + "`n", $utf8NoBom)
}

function Read-Receipt {
    # What was not right here. Line 91 of the former version returned a value,
    #   terminal = [bool]$o.terminal
    # while in this shell ANY non-empty string is converted to true, so a receipt with
    # the value "false" was read as "the run is finished". Besides, only the PRESENCE
    # of the fields was checked and not their kind: the state could be arbitrary text, and the identification of the run
    # was not compared with anything.
    #
    # What now. The root must be an object; the sign of being terminal must be
    # a real logical value and not a string; the state must be in the list
    # of the needed stage; the experiment, the attempt, the source, the phase and the stage must match the trusted
    # passport. Any conversion is made AFTER these checks.
    param([string]$Path, [string]$ExpectedStage)
    if (-not (Test-Path -LiteralPath $Path)) {
        return @{ usable = $false; why = 'квитанции нет' }
    }
    try { $o = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json }
    catch { return @{ usable = $false; why = 'квитанция не разбирается: ' + $_.Exception.Message } }

    # An empty value, an array, a string and a number are not an object. Parsing a literal
    # null returns an empty value and does NOT throw an error, so it must be rejected
    # here, before any checks of the fields.
    if ($null -eq $o) {
        return @{ usable = $false; why = 'корень квитанции пустой: разбор вернул пустое значение' }
    }
    if ($o -is [array]) {
        return @{ usable = $false; why = 'корень квитанции массив, а не объект' }
    }
    if ($o -is [string]) {
        return @{ usable = $false; why = 'корень квитанции строка, а не объект' }
    }
    if ($o -is [valuetype]) {
        return @{ usable = $false; why = 'корень квитанции одиночное значение, а не объект' }
    }

    foreach ($field in @('receipt_schema', 'experiment', 'attempt', 'source', 'phase', 'stage', 'terminal', 'state', 'exit_code')) {
        if ($null -eq $o.PSObject.Properties[$field]) {
            return @{ usable = $false; why = "в квитанции нет поля $field" }
        }
    }
    if ($o.receipt_schema -ne 'p117-receipt-v1') {
        return @{ usable = $false; why = 'чужая схема квитанции: ' + $o.receipt_schema }
    }
    # A real logical value and not a conversion of a string: this is where the string "false" dies.
    if ($o.terminal -isnot [bool]) {
        return @{ usable = $false; why = 'признак терминальности не логическое значение, а ' + $o.terminal.GetType().Name }
    }
    if ($o.exit_code -isnot [int] -and $o.exit_code -isnot [long]) {
        return @{ usable = $false; why = 'код выхода не число' }
    }
    if ($o.experiment -ne $PassportExperiment) {
        return @{ usable = $false; why = 'опыт квитанции не совпал с паспортом: ' + $o.experiment }
    }
    if ($o.attempt -ne $PassportAttempt) {
        return @{ usable = $false; why = 'попытка квитанции не совпала с паспортом: ' + $o.attempt }
    }
    if ($o.source -ne $PassportSource) {
        return @{ usable = $false; why = 'источник квитанции не совпал с паспортом: ' + $o.source }
    }
    if ($o.phase -ne $PassportPhase) {
        return @{ usable = $false; why = 'фаза квитанции не совпала с паспортом: ' + $o.phase }
    }
    if ($ExpectedStage -and $o.stage -ne $ExpectedStage) {
        return @{ usable = $false; why = 'квитанция стадии ' + $o.stage + ' не завершает стадию ' + $ExpectedStage }
    }
    if ($AllowedStageStates.ContainsKey([string]$o.stage) -and
        $AllowedStageStates[[string]$o.stage] -notcontains [string]$o.state) {
        return @{ usable = $false; why = 'состояние «' + $o.state + '» не входит в перечень стадии ' + $o.stage }
    }

    return @{
        usable    = $true
        terminal  = $o.terminal
        stage     = [string]$o.stage
        state     = [string]$o.state
        exit_code = [int]$o.exit_code
    }
}

function Observe-ProcessTree {
    # What was wrong here. The former version wrote process_tree_exited = ...HasExited,
    # that is, it proved the exit of ONLY the root process; children and grandchildren were not observed
    # at all, and a live tree was declared finished.
    #
    # What now. The descendants are walked recursively, the root is identified by its number TOGETHER with
    # its start time (a reused number does not count as the former process), and an error
    # of the enumeration gives uncertainty and not an empty successful set.
    param([int]$RootProcessId, [datetime]$RootStartedUtc)

    try {
        $all = Get-CimInstance -ClassName Win32_Process -ErrorAction Stop |
            Select-Object ProcessId, ParentProcessId, CreationDate
    }
    catch {
        return @{ state = 'TREE_UNKNOWN'; alive = @(); why = 'перечисление процессов не удалось: ' + $_.Exception.Message }
    }
    if ($null -eq $all) {
        return @{ state = 'TREE_UNKNOWN'; alive = @(); why = 'перечисление процессов вернуло пустой результат' }
    }

    $reasons = @()
    $root = $all | Where-Object {
        $_.ProcessId -eq $RootProcessId -and
        $null -ne $_.CreationDate -and
        [math]::Abs((($_.CreationDate).ToUniversalTime() - $RootStartedUtc).TotalSeconds) -lt 2
    }
    $reused = $all | Where-Object {
        $_.ProcessId -eq $RootProcessId -and
        ($null -eq $_.CreationDate -or
         [math]::Abs((($_.CreationDate).ToUniversalTime() - $RootStartedUtc).TotalSeconds) -ge 2)
    }
    if ($reused) {
        $reasons += ('номер процесса ' + $RootProcessId + ' занят другим процессом: прежним корнем он не считается')
    }

    $alive = @()
    if ($root) { $alive += $RootProcessId }

    $frontier = @($RootProcessId)
    $walked = @($RootProcessId)
    while ($frontier.Count -gt 0) {
        $next = @()
        foreach ($parent in $frontier) {
            foreach ($child in ($all | Where-Object { $_.ParentProcessId -eq $parent })) {
                if ($walked -contains $child.ProcessId) { continue }
                $walked += $child.ProcessId
                $alive += $child.ProcessId
                $next += $child.ProcessId
            }
        }
        $frontier = $next
    }

    if ($alive.Count -gt 0) {
        $reasons += ('в назначенном дереве живы процессы: ' + ($alive -join ', '))
        return @{ state = 'TREE_ALIVE'; alive = $alive; why = ($reasons -join '; ') }
    }
    if (-not $root -and $reused) {
        return @{ state = 'TREE_UNKNOWN'; alive = @(); why = ($reasons -join '; ') }
    }
    return @{ state = 'TREE_EXITED'; alive = @(); why = 'назначенное дерево наблюдено завершённым, включая потомков и внуков' }
}

# ── The mode of bringing the format in order without a launch ─────────────────
if ($NormalizeOnly) {
    $changedFiles = Normalize-AllEvidence $R
    if ($changedFiles.Count -eq 0) {
        Write-Host 'все доказательства уже в пригодном для публикации виде'
    }
    else {
        Write-Host ('приведено в порядок файлов: ' + $changedFiles.Count)
        $changedFiles | ForEach-Object { Write-Host ('  ' + $_) }
    }
    exit 0
}

# ── Step 1. The exclusive claim of the attempt ────────────────────────────────
$claimPath = Join-Path $R 'entry.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes(
        "p117 attempt-0001 pid=$PID start=" + (Get-Date).ToUniversalTime().ToString('o') + "`n")
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Close()
    Write-Host 'заявка на попытку создана'
}
catch [System.IO.IOException] {
    Write-Host 'заявка уже существует — эта попытка не дублируется'
    # A repeated entry reads the already existing result with the strict acceptance and returns its
    # confirmed outcome without a new launch. Formerly the sign of being terminal here was
    # the result of converting a string, so a receipt with the value "false" opened an exit
    # with its own code.
    $existing = Read-Receipt (Join-Path $R 'outcome.receipt.json') 'outcome'
    if ($existing.usable -and $existing.terminal) {
        Write-Host ('у попытки уже есть терминальная квитанция, состояние: ' + $existing.state)
        exit [int]$existing.exit_code
    }
    Write-Host ('терминальной годной квитанции нет: ' + $existing.why + ' — повторный запуск не выполняется')
    exit 4
}

$totalWatch = [System.Diagnostics.Stopwatch]::StartNew()

# ── Step 2. The build. A separate state, a separate receipt ───────────────────
$buildOut = Join-Path $R 'build-1.stdout.log'
$buildErr = Join-Path $R 'build-1.stderr.log'
$csproj = Join-Path $H 'Experiment.csproj'

$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
$buildProc = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('build', $csproj, '-c', 'Release', '--nologo', '-v', 'minimal') `
    -NoNewWindow -PassThru -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr
# The start time of the root process is the second half of its identification. Without it
# a reused process number cannot be told apart from the former process.
try { $buildStartUtc = $buildProc.StartTime.ToUniversalTime() } catch { $buildStartUtc = [datetime]::MinValue }
$buildProcId = $buildProc.Id
$buildFinished = $buildProc.WaitForExit($BuildTimeoutSeconds * 1000)
$buildWatch.Stop()

# The build logs are put in order right after their stage and not before a commit.
Normalize-EvidenceText $buildOut | Out-Null
Normalize-EvidenceText $buildErr | Out-Null

if (-not $buildFinished) {
    # The expiry of the time limit is a separate state, not a success and not an ordinary failure.
    try { $buildProc.Kill($true) } catch { }
    $buildProc.WaitForExit(30000) | Out-Null
    # The process tree is observed recursively: the end of the root does not prove the end of the tree.
    $buildTree = Observe-ProcessTree $buildProcId $buildStartUtc
    Write-Receipt 'build-1.receipt' 'build' @{
        state = 'сборка не завершилась за отведённое время'
        terminal = $true
        timed_out = $true
        exit_code = 124
        elapsed_ms = $buildWatch.ElapsedMilliseconds
        process_tree_state = $buildTree.state
        process_tree_alive = $buildTree.alive
        process_tree_why = $buildTree.why
    }
    Write-Receipt 'outcome.receipt' 'outcome' @{
        state = 'итог: сборка не завершилась за отведённое время'
        terminal = $true
        exit_code = 124
        stage_not_completed = 'build'
        assigned_stage_composition = $AssignedShellStages
        observed_stage_states = @{
            build = 'сборка не завершилась за отведённое время'
            run = 'не исполнялась'
            scientific = 'не исполнялась'
        }
    }
    exit 124
}

$buildExit = $buildProc.ExitCode
# The process tree is observed recursively and not by the exit of the root alone.
$buildTree = Observe-ProcessTree $buildProcId $buildStartUtc
Write-Receipt 'build-1.receipt' 'build' @{
    state = if ($buildExit -eq 0) { 'сборка успешна' } else { 'сборка не прошла' }
    terminal = $true
    timed_out = $false
    exit_code = $buildExit
    elapsed_ms = $buildWatch.ElapsedMilliseconds
    process_tree_state = $buildTree.state
    process_tree_alive = $buildTree.alive
    process_tree_why = $buildTree.why
    stdout_log = 'build-1.stdout.log'
    stderr_log = 'build-1.stderr.log'
}

if ($buildExit -ne 0) {
    Write-Receipt 'outcome.receipt' 'outcome' @{
        state = 'итог: сборка не прошла, программа не запускалась'
        terminal = $true
        exit_code = $buildExit
        stage_not_completed = 'build'
        assigned_stage_composition = $AssignedShellStages
        observed_stage_states = @{
            build = 'сборка не прошла'
            run = 'не исполнялась'
            scientific = 'не исполнялась'
        }
    }
    Write-Host ('сборка не прошла, код выхода ' + $buildExit)
    exit $buildExit
}

# ── Step 3. One launch. A separate state, a separate receipt ──────────────────
$exe = Join-Path $H 'bin\Release\net9.0\P11701Experiment.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    Write-Receipt 'run-1.receipt' 'run' @{
        state = 'собранная программа не найдена'
        terminal = $true
        exit_code = 5
        expected_path = $exe
    }
    Write-Receipt 'outcome.receipt' 'outcome' @{
        state = 'итог: собранная программа не найдена'
        terminal = $true
        exit_code = 5
        stage_not_completed = 'run'
        assigned_stage_composition = $AssignedShellStages
        observed_stage_states = @{
            build = 'сборка успешна'
            run = 'собранная программа не найдена'
            scientific = 'не исполнялась'
        }
    }
    exit 5
}

$runOut = Join-Path $R 'runtime.stdout.log'
$runErr = Join-Path $R 'runtime.stderr.log'
$remaining = [Math]::Min($RunTimeoutSeconds, [Math]::Max(1, $TotalTimeoutSeconds - [int]$totalWatch.Elapsed.TotalSeconds))

$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$runProc = Start-Process -FilePath $exe -ArgumentList @($R) `
    -NoNewWindow -PassThru -RedirectStandardOutput $runOut -RedirectStandardError $runErr
# The start time of the root process of the launch is the second half of its identification.
try { $runStartUtc = $runProc.StartTime.ToUniversalTime() } catch { $runStartUtc = [datetime]::MinValue }
$runProcId = $runProc.Id
$runFinished = $runProc.WaitForExit($remaining * 1000)
$runWatch.Stop()

# The run logs are put in order right after their stage.
Normalize-EvidenceText $runOut | Out-Null
Normalize-EvidenceText $runErr | Out-Null

if (-not $runFinished) {
    try { $runProc.Kill($true) } catch { }
    $runProc.WaitForExit(30000) | Out-Null
    # The process tree is observed recursively: after the time limit a live grandchild forbids being terminal.
    $runTree = Observe-ProcessTree $runProcId $runStartUtc
    Write-Receipt 'run-1.receipt' 'run' @{
        state = 'запуск не завершился за отведённое время'
        terminal = $true
        timed_out = $true
        exit_code = 124
        elapsed_ms = $runWatch.ElapsedMilliseconds
        process_tree_state = $runTree.state
        process_tree_alive = $runTree.alive
        process_tree_why = $runTree.why
        partial_evidence_preserved = $true
    }
    Write-Receipt 'outcome.receipt' 'outcome' @{
        state = 'итог: запуск не завершился за отведённое время, частичные данные сохранены'
        terminal = $true
        exit_code = 124
        stage_not_completed = 'run'
        assigned_stage_composition = $AssignedShellStages
        observed_stage_states = @{
            build = 'сборка успешна'
            run = 'запуск не завершился за отведённое время'
            scientific = 'не исполнялась'
        }
    }
    exit 124
}

$runExit = $runProc.ExitCode
# The process tree is observed recursively and not by the exit of the root alone.
$runTree = Observe-ProcessTree $runProcId $runStartUtc
Write-Receipt 'run-1.receipt' 'run' @{
    state = if ($runExit -eq 0) { 'запуск завершён успешно' } else { 'запуск завершён с ошибкой' }
    terminal = $true
    timed_out = $false
    exit_code = $runExit
    elapsed_ms = $runWatch.ElapsedMilliseconds
    process_tree_state = $runTree.state
    process_tree_alive = $runTree.alive
    process_tree_why = $runTree.why
    stdout_log = 'runtime.stdout.log'
    stderr_log = 'runtime.stderr.log'
}

# ── Step 4. The result is determined by observation and not by a return code ──
# What was wrong here. The former version derived the state of the result from $runExit, the return
# code of the last command, wrote terminal = $true constantly and recorded only
# two exit codes and the time. Neither the composition of the assigned stages, nor their separate states,
# nor the full cost of the run were in the receipt. Therefore a zero exit code declared
# the experiment performed even when the scientific stage had not closed.
#
# What now. The result is made up of observations: the acceptance of the scientific receipt of the program,
# the state of EACH assigned stage separately and the completeness of the process tree.
# Five reasons for withdrawing fitness are named separately. The full cost is carried over
# from the receipt of the program, which counted it by the common accounting.
$totalWatch.Stop()

# The scientific receipt of the program. A successful exit of the process does NOT replace it.
$scientific = Read-Receipt (Join-Path $R 'run-completion.receipt.json') $ScientificStage

# The receipts of the build and launch stages are reread with the strict acceptance.
$buildReceipt = Read-Receipt (Join-Path $R 'build-1.receipt.json') 'build'
$runReceipt   = Read-Receipt (Join-Path $R 'run-1.receipt.json') 'run'

$stageReads = @{}
$stageReads['build'] = $buildReceipt
$stageReads['run'] = $runReceipt
$stageReads[$ScientificStage] = $scientific

# Five reasons for withdrawing fitness, each with its own name.
$missingStages = @()
$unknownStages = @()
$failedStages = @()
$duplicateStages = @()
$unassignedStages = @()
$observedStageStates = @{}
$seenStages = @()

foreach ($stage in $AssignedShellStages) {
    if ($seenStages -contains $stage) { $duplicateStages += $stage; continue }
    $seenStages += $stage
    $read = $stageReads[$stage]

    if ($null -eq $read) {
        $missingStages += $stage
        $observedStageStates[$stage] = 'наблюдения нет'
        continue
    }
    if (-not $read.usable) {
        if ($read.why -eq 'квитанции нет') {
            $missingStages += $stage
            $observedStageStates[$stage] = 'расписки стадии нет'
        }
        else {
            $unknownStages += $stage
            $observedStageStates[$stage] = 'состояние неизвестно: ' + $read.why
        }
        continue
    }
    if (-not $read.terminal) {
        $unknownStages += $stage
        $observedStageStates[$stage] = 'стадия не дошла до конечного состояния'
        continue
    }

    $observedStageStates[$stage] = $read.state
    if ($AcceptedStageStates[$stage] -notcontains $read.state) {
        $failedStages += $stage
    }
}

# An extra stage outside the assignment: a receipt whose stage is not listed in the passport.
foreach ($file in (Get-ChildItem -LiteralPath $R -Filter '*.receipt.json' -File -ErrorAction SilentlyContinue)) {
    $probe = Read-Receipt $file.FullName ''
    if ($probe.usable -and $probe.stage -ne 'outcome' -and ($AssignedShellStages -notcontains $probe.stage)) {
        $unassignedStages += $probe.stage
    }
}

# The full cost of the run is carried over from the receipt of the program without recomputation.
$costBlock = $null
if ($scientific.usable) {
    try { $costBlock = (Get-Content -LiteralPath (Join-Path $R 'run-completion.receipt.json') -Raw | ConvertFrom-Json).full_cost }
    catch { $costBlock = $null }
}

# The process trees of both stages must be observed as finished.
$treeExited = ($buildTree.state -eq 'TREE_EXITED') -and ($runTree.state -eq 'TREE_EXITED')

$accepted = ($missingStages.Count -eq 0) -and
            ($unknownStages.Count -eq 0) -and
            ($failedStages.Count -eq 0) -and
            ($duplicateStages.Count -eq 0) -and
            ($unassignedStages.Count -eq 0) -and
            $treeExited -and
            ($null -ne $costBlock)

# The exit code: zero only with an accepted result. The real code of a failure is kept,
# and a zero return code no longer counts as a success by itself.
$outcomeExit = if ($accepted) { 0 } elseif ($runExit -ne 0) { $runExit } else { 7 }

Write-Receipt 'outcome.receipt' 'outcome' @{
    state = if ($accepted) { 'итог: опыт выполнен и принят по наблюдению' } else { 'итог: опыт не принят' }
    terminal = $true
    exit_code = $outcomeExit
    accepted_by_observation = $accepted
    assigned_stage_composition = $AssignedShellStages
    observed_stage_states = $observedStageStates
    revoked_validity_causes = @{
        missing_stages = $missingStages
        unknown_stages = $unknownStages
        failed_stages = $failedStages
        duplicate_stages = $duplicateStages
        unassigned_stages = $unassignedStages
    }
    scientific_receipt_admitted = $scientific.usable
    scientific_receipt_why = if ($scientific.usable) { 'расписка принята строгой приёмкой' } else { $scientific.why }
    process_tree_build = $buildTree.state
    process_tree_run = $runTree.state
    process_tree_why = $buildTree.why + ' | ' + $runTree.why
    full_cost = $costBlock
    build_exit_code = $buildExit
    run_exit_code = $runExit
    total_elapsed_ms = $totalWatch.ElapsedMilliseconds
    build_elapsed_ms = $buildWatch.ElapsedMilliseconds
    run_elapsed_ms = $runWatch.ElapsedMilliseconds
    physical_attempts = 1
    results_dir = 'results/attempt-0001'
}

# The last pass over all text evidence of the attempt: not one of them must stay even for a moment
# in a form that does not pass, because someone else's publication that takes the whole tree may carry
# it away in exactly that state.
Normalize-AllEvidence $R | ForEach-Object { Write-Host ('приведён в порядок: ' + $_) }

# The result receipt is reread with the strict acceptance: an unfit receipt does not count as a success.
$check = Read-Receipt (Join-Path $R 'outcome.receipt.json') 'outcome'
if (-not $check.usable) {
    Write-Host ('расписка итога непригодна: ' + $check.why)
    exit 6
}
# The human result: what was observed at each assigned stage and why the result is accepted or not.
Write-Host ('состояние: ' + $check.state)
Write-Host ('принято по наблюдению: ' + $(if ($accepted) { 'да' } else { 'нет' }))
Write-Host ('назначенных стадий: ' + $AssignedShellStages.Count +
            '; отсутствует: ' + $missingStages.Count +
            '; неизвестно: ' + $unknownStages.Count +
            '; провалено: ' + $failedStages.Count +
            '; дублировано: ' + $duplicateStages.Count +
            '; вне назначения: ' + $unassignedStages.Count)
Write-Host ('дерево процессов: сборка ' + $buildTree.state + ', запуск ' + $runTree.state)
if ($null -ne $costBlock) {
    Write-Host ('полная стоимость: всего проходов ' + $costBlock.grand_total +
                ' (научных ' + $costBlock.scientific_total +
                ', контроля реализации ' + $costBlock.implementation_control_total + ')')
}
else {
    Write-Host 'полная стоимость не наблюдена: расписка завершения программы не принята'
}
Write-Host ('код выхода: ' + $check.exit_code)
exit [int]$check.exit_code
