# The runner of experiment one hundred and eighteen: does the learned text of a plan reach the answer given.
#
# What this file does, in human terms. It builds the experimental program once, launches it
# once and honestly records how every separate step ended. The build, the launch, the expiry
# of the time limit and the result are four DIFFERENT states, and each has its own receipt. A damaged receipt
# does not count as a success: it is reread and parsed by its schema, the sign of being terminal,
# the state and the exit code. The exit code is taken from the process itself and not from the shell pipeline.
# The end of the process tree is observed, while the output and the error stream go into separate files.
#
# The claim of the attempt is created before the first call of the mechanism, so an occupied attempt is not duplicated.
#
# The key -Preflight only builds and launches nothing. It is needed to make sure BEFORE a launch
# that the set of references to the product projects is closed. The lesson of experiment one hundred and seventeen: there the isolated
# build of nine files turned out not to be closed and failed, while a build that is not closed does not
# prove the state of the product. The pre-flight build does not create the claim of the attempt and does not write the result receipt.
#
# The key -NormalizeOnly brings evidence already written to a form fit for publication
# with THE SAME logic with which an ordinary run writes. It builds nothing and launches nothing.
# The key -Rescore recomputes the verdicts of the blind evaluator with the CORRECTED rubric from the already saved
# bodies of the answers. It builds the program (the rubric changed) and launches it in the recompute mode:
# not a single lesson and not a single call to the mechanism. It does not create the claim of the attempt and does not overwrite
# the result receipt of the run that took place: it writes its own separate receipt. It is needed because
# the first count turned out to be defective through the fault of the measuring tool, while repeating the training that took place
# for the sake of repairing the measuring tool is forbidden by the rules.
param([switch]$Preflight, [switch]$NormalizeOnly, [switch]$Rescore)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$H = Split-Path -Parent $MyInvocation.MyCommand.Path
$R = Join-Path $H 'results\attempt-0001'
$BuildTimeoutSeconds = 900
$RunTimeoutSeconds   = 900
$TotalTimeoutSeconds = 2400

New-Item -ItemType Directory -Force -Path $R | Out-Null
$utf8NoBom = New-Object System.Text.UTF8Encoding $false

# Normalize-EvidenceText brings one text evidence file to a form fit for publication:
# without a byte order mark, line feeds as a single character, not a single trailing space,
# exactly one line feed at the end.
#
# Why this is needed exactly here. The build and run logs are written by redirecting the output of foreign
# processes, and on Windows they put a carriage return before the line feed. The whitespace check
# counts it as a trailing space, and such a log stops the publication. In experiment one hundred and seventeen
# seven evidence files were born exactly so and blocked someone else's commit. Therefore a log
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

function Write-Receipt {
    param([string]$Name, [hashtable]$Body)
    $Body['receipt_schema'] = 'p118-receipt-v1'
    $Body['receipt_name'] = $Name
    $Body['written_at_utc'] = (Get-Date).ToUniversalTime().ToString('o')
    $json = ($Body | ConvertTo-Json -Depth 8) -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText((Join-Path $R "$Name.json"), $json + "`n", $utf8NoBom)
}

function Read-Receipt {
    # A receipt counts as fit only if it can be parsed and carries its schema, the sign
    # of being terminal, a human state and a numeric exit code.
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) {
        return @{ usable = $false; why = 'квитанции нет' }
    }
    try { $o = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json }
    catch { return @{ usable = $false; why = 'квитанция не разбирается: ' + $_.Exception.Message } }

    foreach ($field in @('receipt_schema', 'terminal', 'state', 'exit_code')) {
        if ($null -eq $o.PSObject.Properties[$field]) {
            return @{ usable = $false; why = "в квитанции нет поля $field" }
        }
    }
    if ($o.receipt_schema -ne 'p118-receipt-v1') {
        return @{ usable = $false; why = 'чужая схема квитанции: ' + $o.receipt_schema }
    }
    if ($o.exit_code -isnot [int] -and $o.exit_code -isnot [long]) {
        return @{ usable = $false; why = 'код выхода не число' }
    }
    return @{ usable = $true; terminal = [bool]$o.terminal; state = [string]$o.state; exit_code = [int]$o.exit_code }
}

function Invoke-Build {
    # The build as a separate state. Returns the exit code of the process.
    param([string]$Tag)
    $buildOut = Join-Path $R "build-$Tag.stdout.log"
    $buildErr = Join-Path $R "build-$Tag.stderr.log"
    $csproj = Join-Path $H 'Experiment.csproj'

    $buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
    $buildProc = Start-Process -FilePath 'dotnet' `
        -ArgumentList @('build', $csproj, '-c', 'Release', '--nologo', '-v', 'minimal') `
        -NoNewWindow -PassThru -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr
    $buildFinished = $buildProc.WaitForExit($BuildTimeoutSeconds * 1000)
    $buildWatch.Stop()

    # The build logs are put in order right after their stage and not before a commit.
    Normalize-EvidenceText $buildOut | Out-Null
    Normalize-EvidenceText $buildErr | Out-Null

    if (-not $buildFinished) {
        try { $buildProc.Kill($true) } catch { }
        $buildProc.WaitForExit(30000) | Out-Null
        Write-Receipt "build-$Tag.receipt" @{
            state = 'сборка не завершилась за отведённое время'
            terminal = $true
            timed_out = $true
            exit_code = 124
            elapsed_ms = $buildWatch.ElapsedMilliseconds
            process_tree_exited = $buildProc.HasExited
        }
        return 124
    }

    $code = $buildProc.ExitCode
    Write-Receipt "build-$Tag.receipt" @{
        state = if ($code -eq 0) { 'сборка успешна' } else { 'сборка не прошла' }
        terminal = $true
        timed_out = $false
        exit_code = $code
        elapsed_ms = $buildWatch.ElapsedMilliseconds
        process_tree_exited = $buildProc.HasExited
        stdout_log = "build-$Tag.stdout.log"
        stderr_log = "build-$Tag.stderr.log"
        reference_set_note = 'подключён продуктовый проект 42.ProjectWikiDomain целиком, поэтому его транзитивное замыкание собирает MSBuild и набор замкнут построением'
    }
    return $code
}

# ── The mode of bringing the format in order without a launch ─────────────────
if ($NormalizeOnly) {
    # The wrapper @() is mandatory: with one changed file the shell unrolls the array into a string,
    # and an access to the property "number of elements" fails in strict mode. This was my mistake,
    # inherited from the runner of experiment one hundred and seventeen; it is absent in the main path of the run, because
    # there the result goes straight into an iteration over the elements.
    $changedFiles = @(Normalize-AllEvidence $R)
    if ($changedFiles.Count -eq 0) {
        Write-Host 'все доказательства уже в пригодном для публикации виде'
    }
    else {
        Write-Host ('приведено в порядок файлов: ' + $changedFiles.Count)
        $changedFiles | ForEach-Object { Write-Host ('  ' + $_) }
    }
    exit 0
}

# ── The pre-flight mode: only the build, the closedness of the set ────────────
if ($Preflight) {
    Write-Host 'предполёт: проверяется только сборка, механизм не запускается'
    $code = Invoke-Build 'preflight'
    if ($code -eq 0) {
        Write-Host 'предполёт: набор ссылок замкнут, сборка прошла'
    }
    else {
        Write-Host ('предполёт: сборка не прошла, код выхода ' + $code)
    }
    exit $code
}

# ── The mode of recomputing the verdicts with the corrected rubric ────────────
if ($Rescore) {
    Write-Host 'пересчёт: механизм не запускается, уроков нет, считаются уже сохранённые тела ответов'
    $buildExit = Invoke-Build 'rescore'
    if ($buildExit -ne 0) {
        Write-Host ('пересчёт: сборка не прошла, код выхода ' + $buildExit)
        exit $buildExit
    }

    $exe = Join-Path $H 'bin\Release\net9.0\P11801Experiment.exe'
    $rsOut = Join-Path $R 'rescore.stdout.log'
    $rsErr = Join-Path $R 'rescore.stderr.log'
    $rsWatch = [System.Diagnostics.Stopwatch]::StartNew()
    $rsProc = Start-Process -FilePath $exe -ArgumentList @($R, 'rescore') `
        -NoNewWindow -PassThru -RedirectStandardOutput $rsOut -RedirectStandardError $rsErr
    $rsFinished = $rsProc.WaitForExit($RunTimeoutSeconds * 1000)
    $rsWatch.Stop()
    Normalize-EvidenceText $rsOut | Out-Null
    Normalize-EvidenceText $rsErr | Out-Null

    if (-not $rsFinished) {
        try { $rsProc.Kill($true) } catch { }
        $rsProc.WaitForExit(30000) | Out-Null
        Write-Receipt 'rescore.receipt' @{
            state = 'пересчёт не завершился за отведённое время'
            terminal = $true
            timed_out = $true
            exit_code = 124
            elapsed_ms = $rsWatch.ElapsedMilliseconds
            process_tree_exited = $rsProc.HasExited
        }
        exit 124
    }

    $rsExit = $rsProc.ExitCode
    Write-Receipt 'rescore.receipt' @{
        state = if ($rsExit -eq 0) { 'пересчёт выполнен исправленной рубрикой' } else { 'пересчёт завершился с ошибкой' }
        terminal = $true
        timed_out = $false
        exit_code = $rsExit
        elapsed_ms = $rsWatch.ElapsedMilliseconds
        process_tree_exited = $rsProc.HasExited
        stdout_log = 'rescore.stdout.log'
        stderr_log = 'rescore.stderr.log'
        lessons_in_rescore = 0
        model_calls_in_rescore = 0
        note = 'состоявшееся обучение не повторялось; квитанция итога прогона не перезаписывалась'
    }

    Normalize-AllEvidence $R | ForEach-Object { Write-Host ('приведён в порядок: ' + $_) }
    Write-Host ('пересчёт: код выхода процесса ' + $rsExit)
    exit $rsExit
}

# ── Step 1. The exclusive claim of the attempt ────────────────────────────────
$claimPath = Join-Path $R 'entry.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes(
        "p118 attempt-0001 pid=$PID start=" + (Get-Date).ToUniversalTime().ToString('o') + "`n")
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Close()
    Write-Host 'заявка на попытку создана'
}
catch [System.IO.IOException] {
    Write-Host 'заявка уже существует — эта попытка не дублируется'
    $existing = Read-Receipt (Join-Path $R 'outcome.receipt.json')
    if ($existing.usable -and $existing.terminal) {
        Write-Host ('у попытки уже есть терминальная квитанция, состояние: ' + $existing.state)
        exit [int]$existing.exit_code
    }
    Write-Host ('терминальной годной квитанции нет: ' + $existing.why + ' — повторный запуск не выполняется')
    exit 4
}

$totalWatch = [System.Diagnostics.Stopwatch]::StartNew()

# ── Step 2. The build. A separate state, a separate receipt ───────────────────
$buildExit = Invoke-Build '1'
if ($buildExit -ne 0) {
    Write-Receipt 'outcome.receipt' @{
        state = 'итог: сборка не прошла, механизм не запускался'
        terminal = $true
        exit_code = $buildExit
        stage_not_completed = 'build'
    }
    Write-Host ('сборка не прошла, код выхода ' + $buildExit)
    exit $buildExit
}

# ── Step 3. One launch. A separate state, a separate receipt ──────────────────
$exe = Join-Path $H 'bin\Release\net9.0\P11801Experiment.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    Write-Receipt 'run-1.receipt' @{
        state = 'собранная программа не найдена'
        terminal = $true
        exit_code = 5
        expected_path = $exe
    }
    Write-Receipt 'outcome.receipt' @{
        state = 'итог: собранная программа не найдена'
        terminal = $true
        exit_code = 5
        stage_not_completed = 'run'
    }
    exit 5
}

$runOut = Join-Path $R 'runtime.stdout.log'
$runErr = Join-Path $R 'runtime.stderr.log'
$remaining = [Math]::Min($RunTimeoutSeconds, [Math]::Max(1, $TotalTimeoutSeconds - [int]$totalWatch.Elapsed.TotalSeconds))

$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$runProc = Start-Process -FilePath $exe -ArgumentList @($R) `
    -NoNewWindow -PassThru -RedirectStandardOutput $runOut -RedirectStandardError $runErr
$runFinished = $runProc.WaitForExit($remaining * 1000)
$runWatch.Stop()

# The run logs are put in order right after their stage.
Normalize-EvidenceText $runOut | Out-Null
Normalize-EvidenceText $runErr | Out-Null

if (-not $runFinished) {
    try { $runProc.Kill($true) } catch { }
    $runProc.WaitForExit(30000) | Out-Null
    Write-Receipt 'run-1.receipt' @{
        state = 'запуск не завершился за отведённое время'
        terminal = $true
        timed_out = $true
        exit_code = 124
        elapsed_ms = $runWatch.ElapsedMilliseconds
        process_tree_exited = $runProc.HasExited
        partial_evidence_preserved = $true
    }
    Write-Receipt 'outcome.receipt' @{
        state = 'итог: запуск не завершился за отведённое время, частичные данные сохранены'
        terminal = $true
        exit_code = 124
        stage_not_completed = 'run'
    }
    exit 124
}

$runExit = $runProc.ExitCode
Write-Receipt 'run-1.receipt' @{
    state = if ($runExit -eq 0) { 'запуск завершён успешно' } else { 'запуск завершён с ошибкой' }
    terminal = $true
    timed_out = $false
    exit_code = $runExit
    elapsed_ms = $runWatch.ElapsedMilliseconds
    process_tree_exited = $runProc.HasExited
    stdout_log = 'runtime.stdout.log'
    stderr_log = 'runtime.stderr.log'
}

# ── Step 4. The result. The exit code is taken from the process ───────────────
$totalWatch.Stop()
Write-Receipt 'outcome.receipt' @{
    state = if ($runExit -eq 0) { 'итог: опыт выполнен' } else { 'итог: опыт завершился с ошибкой' }
    terminal = $true
    exit_code = $runExit
    build_exit_code = $buildExit
    run_exit_code = $runExit
    total_elapsed_ms = $totalWatch.ElapsedMilliseconds
    results_dir = 'results/attempt-0001'
}

# The last pass over all text evidence of the attempt: not one of them must stay even for a moment
# in a form that does not pass, because someone else's publication that takes the whole tree may carry
# it away in exactly that state.
Normalize-AllEvidence $R | ForEach-Object { Write-Host ('приведён в порядок: ' + $_) }

# The result receipt is reread and parsed: an unfit receipt does not count as a success.
$check = Read-Receipt (Join-Path $R 'outcome.receipt.json')
if (-not $check.usable) {
    Write-Host ('квитанция итога непригодна: ' + $check.why)
    exit 6
}
Write-Host ('состояние: ' + $check.state + '; код выхода процесса: ' + $check.exit_code)
exit [int]$check.exit_code
