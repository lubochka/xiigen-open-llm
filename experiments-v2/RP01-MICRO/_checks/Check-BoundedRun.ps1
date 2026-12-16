# A separate check of the helper of a bounded launch (_shared/BoundedRun.psm1).
#
# What it checks. Six cases of the semantics of a bounded call on an ARTIFICIAL
# child: an ordinary exit, a non-zero code of the child, exceeding the time limit with a grandchild and
# a stop of the tree, a refusal by an occupied claim, a refusal by a saved terminal
# result and a negative case with a deliberately unstopped descendant.
#
# What it does NOT do as a matter of principle. It does not substitute the PRIMARY Run-Experiment.ps1
# as a self-check mode: this is a direct requirement of the contract. It does not create a model,
# does not train, does not build the product and does not touch the directories results/attempt-*.
# The artificial child is an ordinary short shell script.
#
# The time limits are deliberately short here (2-5 s): the real limits of the experiments, 600 s for a build and
# 1200 s for a run, are NOT measured by this check.

[CmdletBinding()]
param(
    # The evidence directory: result.json, the logs of the cases and the temporary files go here.
    [string] $EvidenceRoot = 'C:/Projects/llm_mvp_core/training-artifacts/engineering-checks/runner-bounded-deadline-20261108'
)

# Any unexpected error must stop the check and not quietly distort the result.
$ErrorActionPreference = 'Stop'

# The helper is connected from its common directory: exactly it is checked and not a copy.
$modulePath = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared/BoundedRun.psm1'
Import-Module $modulePath -Force

# The working subdirectories of the evidence: the scripts of the child, the logs and the temporary files.
$fixtureRoot = Join-Path $EvidenceRoot 'fixtures'
$logRoot     = Join-Path $EvidenceRoot 'logs'
$workRoot    = Join-Path $EvidenceRoot 'work'
foreach ($directory in @($EvidenceRoot, $fixtureRoot, $logRoot, $workRoot)) {
    # The directory is created in advance, otherwise the very first write of a log will fail.
    if (-not (Test-Path -LiteralPath $directory)) { [void](New-Item -ItemType Directory -Force -Path $directory) }
}

# THE CONDITIONS DECLARED IN ADVANCE. The contract requires naming the technical tolerance
# of the end BEFORE the launch, otherwise "exceeding the time limit" cannot be measured honestly.
# The tolerance includes the step of polling the time limit, launching the child's shell, stopping the tree
# and waiting for the actual disappearance of the descendants.
$terminationToleranceSeconds = 5.0
# The time limit for the cases of an ordinary exit and a non-zero code. It is larger, with a margin, than a cold
# launch of the shell (about two seconds): these cases check the exit codes and not the time,
# and must not go red because of a slow start.
$shortDeadlineSeconds = 20
# A short time limit for the cases of exceeding it: the grandchild must have time to appear before it.
$timeoutDeadlineSeconds = 5
# The values of the external launcher's codes are taken from the helper itself and not guessed.
$exitCodeMap = Get-BoundedExitCodeMap

# The executable file of the shell for the artificial child.
# The path of the current process must NOT be taken: when the shell is installed as a platform
# tool, this path equals dotnet.exe, and the child is launched as "dotnet -NoProfile",
# that is, is not launched at all. Therefore exactly the real executable file is searched for.
$pwshPath = $null
# The first and most reliable source: the executable file next to the home directory of the shell.
$homeCandidate = Join-Path $PSHOME 'pwsh.exe'
if (Test-Path -LiteralPath $homeCandidate) { $pwshPath = $homeCandidate }
# The second source: what the system gives by the command name, if it is exactly an .exe.
if ([string]::IsNullOrEmpty($pwshPath)) {
    $commandSource = (Get-Command pwsh -ErrorAction SilentlyContinue).Source
    if ($commandSource -and $commandSource.ToLowerInvariant().EndsWith('.exe')) { $pwshPath = $commandSource }
}
# The third source: the path of the current process, but only if it is really the shell.
if ([string]::IsNullOrEmpty($pwshPath)) {
    $processPath = [System.Environment]::ProcessPath
    if ($processPath -and (Split-Path -Leaf $processPath).ToLowerInvariant() -in @('pwsh.exe', 'powershell.exe')) { $pwshPath = $processPath }
}
# Without the executable file of the shell the check is impossible: this is a missing input and not a refusal of the helper.
if ([string]::IsNullOrEmpty($pwshPath)) {
    [void](Write-CleanJsonFile -Path (Join-Path $EvidenceRoot 'result.json') -Value ([ordered]@{
        check = 'runner-bounded-deadline'
        date = '2026-11-08'
        verdict = 'NEEDS_FIX'
        missing_input = 'Не найден исполняемый файл оболочки (pwsh.exe) для искусственного ребёнка.'
    }))
    throw 'NEEDS_FIX: не найден исполняемый файл оболочки для искусственного ребёнка.'
}

# THE PRE-FLIGHT PROBE. It checks that the chosen shell launches at all and
# that its exit code reaches the outside. Without this probe a broken path to the shell would give
# six "red" cases and would look like a refusal of the helper, although an input is missing.
$preflight = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
    -ArgumentList @('-NoProfile', '-Command', 'exit 23') -TimeoutSeconds 30 `
    -StdoutPath (Join-Path $logRoot 'preflight.stdout.log') -StderrPath (Join-Path $logRoot 'preflight.stderr.log')
# The probe must return exactly the requested code 23: otherwise launching the six cases is pointless.
if ($preflight.child_exit_code -ne 23) {
    [void](Write-CleanJsonFile -Path (Join-Path $EvidenceRoot 'result.json') -Value ([ordered]@{
        check = 'runner-bounded-deadline'
        date = '2026-11-08'
        verdict = 'NEEDS_FIX'
        missing_input = "Предполётная проба оболочки не вернула код 23: получено $($preflight.child_exit_code)."
        shell_path = $pwshPath
        preflight = $preflight
    }))
    throw "NEEDS_FIX: предполётная проба оболочки '$pwshPath' вернула $($preflight.child_exit_code) вместо 23."
}
Write-Host "Оболочка искусственного ребёнка: $pwshPath (предполётная проба вернула 23)."

# --- The scripts of the artificial child ------------------------------------
# They are written from the check so that the evidence contains the exact source of what
# was really launched. A model is not created, there is no training.

# The child of an ordinary exit: prints into both streams, waits and exits with the given code.
Write-CleanTextFile -Path (Join-Path $fixtureRoot 'child-exit.ps1') -Lines @(
    '# Искусственный ребёнок: печатает в оба потока и выходит с заданным кодом.',
    'param([int] $Code = 0, [double] $SleepSeconds = 0, [string] $CounterPath = '''')',
    '# Кодировка вывода задаётся САМИМ ребёнком. Унаследованная кодовая страница консоли',
    '# не умеет кириллицу и подменила бы её знаками вопроса ещё до выхода из процесса.',
    '[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)',
    '# Отметка запуска нужна, чтобы доказать, сколько раз ребёнок реально стартовал.',
    '# Дописывание идёт напрямую с переводом строки LF: Add-Content дал бы CRLF,',
    '# а файл отметок тоже обязан быть пригодным для коммита.',
    'if ($CounterPath) { [System.IO.File]::AppendAllText($CounterPath, "start pid=$PID utc=$([datetimeoffset]::UtcNow.ToString(''o''))`n", (New-Object System.Text.UTF8Encoding($false))) }',
    '# Обычный поток вывода: по нему видно, что журнал сохранён не пустым.',
    'Write-Output "искусственный ребёнок: номер процесса $PID, запрошенный код выхода $Code"',
    '# Поток ошибок пишется отдельно: помощник обязан перехватить оба.',
    '[Console]::Error.WriteLine("искусственный ребёнок: поток ошибок, номер процесса $PID")',
    '# Пауза позволяет управлять тем, укладывается ли ребёнок в срок.',
    'if ($SleepSeconds -gt 0) { Start-Sleep -Seconds $SleepSeconds }',
    '# Код выхода задаётся входом: его нельзя подменять снаружи.',
    'exit $Code'
)

# The grandchild: it only sleeps. It is needed to prove the stop of the whole tree.
Write-CleanTextFile -Path (Join-Path $fixtureRoot 'child-sleep.ps1') -Lines @(
    '# Искусственный внук: просто спит, пока его не остановят.',
    'param([double] $SleepSeconds = 300)',
    '# Сон заведомо длиннее любого срока проверки, поэтому сам он не исчезнет.',
    'Start-Sleep -Seconds $SleepSeconds',
    '# До этой строки внук доходит только если его не остановили.',
    'exit 0'
)

# The child with a grandchild: creates a grandchild, reports its identification and hangs.
Write-CleanTextFile -Path (Join-Path $fixtureRoot 'child-spawn.ps1') -Lines @(
    '# Искусственный ребёнок, который создаёт внука и затем зависает надолго.',
    'param([string] $PwshPath, [string] $GrandchildScript, [string] $HandoffPath, [double] $SleepSeconds = 120, [string] $CounterPath = '''')',
    '# Кодировка вывода задаётся САМИМ ребёнком, иначе кириллица в журнале станет',
    '# знаками вопроса из-за унаследованной кодовой страницы консоли.',
    '[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)',
    '# Отметка запуска нужна для подсчёта фактических запусков ребёнка.',
    '# Перевод строки задаётся явно как LF, чтобы файл отметок был пригоден для коммита.',
    'if ($CounterPath) { [System.IO.File]::AppendAllText($CounterPath, "start pid=$PID utc=$([datetimeoffset]::UtcNow.ToString(''o''))`n", (New-Object System.Text.UTF8Encoding($false))) }',
    '# Сообщение в обычный поток подтверждает, что ребёнок дошёл до создания внука.',
    'Write-Output "искусственный ребёнок с потомком: номер процесса $PID"',
    '# Внук создаётся отдельным процессом оболочки со своим долгим сном.',
    '$grand = Start-Process -FilePath $PwshPath -ArgumentList @(''-NoProfile'', ''-File'', $GrandchildScript, ''-SleepSeconds'', ''300'') -PassThru -WindowStyle Hidden',
    '# Отметка старта внука читается сразу: именно она делает его удостоверение точным.',
    '$startUtc = ''''',
    'try { $startUtc = $grand.StartTime.ToUniversalTime().ToString(''o'') } catch { $startUtc = '''' }',
    '# Удостоверение внука передаётся наверх одной строкой JSON с переводом строки LF.',
    '$json = ''{"child_pid": '' + $PID + '', "grandchild_pid": '' + $grand.Id + '', "grandchild_start_utc": "'' + $startUtc + ''"}''',
    '[System.IO.File]::WriteAllText($HandoffPath, $json + "`n", (New-Object System.Text.UTF8Encoding($false)))',
    '# Сообщение о внуке попадает в журнал ребёнка как частичное доказательство.',
    'Write-Output "внук создан: номер процесса $($grand.Id), отметка старта $startUtc"',
    '# Долгий сон гарантирует, что срок проверки сработает раньше выхода ребёнка.',
    'Start-Sleep -Seconds $SleepSeconds',
    '# Эта строка недостижима при корректной работе срока.',
    'exit 0'
)

# The ready paths of the scripts of the child and of the grandchild.
$childExitScript  = Join-Path $fixtureRoot 'child-exit.ps1'
$childSpawnScript = Join-Path $fixtureRoot 'child-spawn.ps1'
$childSleepScript = Join-Path $fixtureRoot 'child-sleep.ps1'

# The receipts of all cases are gathered here.
$cases = [System.Collections.Generic.List[object]]::new()

function Get-StartCount {
    # Counts the actual launches of the artificial child by the file of marks.
    param([string] $CounterPath)
    # There is no file, so the child was not launched even once.
    if (-not (Test-Path -LiteralPath $CounterPath)) { return 0 }
    # Otherwise the number of launches equals the number of non-empty lines of marks.
    return @(Get-Content -LiteralPath $CounterPath | Where-Object { $_.Trim().Length -gt 0 }).Count
}

# --- Case 1. An ordinary exit 0 before the time limit -----------------------
Write-Host 'Случай 1 из 6: обычный выход ребёнка с кодом 0 до наступления срока.'
# The counter of the child's launches for this case is created from a clean slate.
$counter1 = Join-Path $workRoot 'case1-starts.txt'
Remove-Item -LiteralPath $counter1 -Force -ErrorAction SilentlyContinue
# The child sleeps for one second and exits with zero, the time limit is five seconds.
$receipt1 = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
    -ArgumentList @('-NoProfile', '-File', $childExitScript, '-Code', '0', '-SleepSeconds', '1', '-CounterPath', $counter1) `
    -TimeoutSeconds $shortDeadlineSeconds `
    -StdoutPath (Join-Path $logRoot 'case1.stdout.log') -StderrPath (Join-Path $logRoot 'case1.stderr.log')
# A separate check of the pure decision function: a success of the child does NOT hide exceeding the time limit.
$maskProbe = Resolve-BoundedOuterExitCode -Started $true -TimedOut $true -TreeStopConfirmed $true -ChildExitCode 0
# The logs must be saved and not empty.
$case1Stdout = (Get-Content -LiteralPath $receipt1.stdout_path -Raw)
# The result of the case is made up of the outside code, the code of the child, no time limit exceeded and the logs.
[void]$cases.Add([ordered]@{
    case = 1
    name = 'обычный выход 0 до срока'
    input = "ребёнок child-exit.ps1 -Code 0 -SleepSeconds 1; срок $shortDeadlineSeconds с"
    expected = 'внешний код 0; код ребёнка 0; превышения срока нет; оба журнала сохранены; ребёнок запущен 1 раз; код-ноль-не-скрывает-срок = 124'
    actual = "внешний код $($receipt1.outer_exit_code); код ребёнка $($receipt1.child_exit_code); превышение срока $($receipt1.timed_out); запусков ребёнка $(Get-StartCount $counter1); проба подмены вернула $maskProbe"
    outer_exit_code = $receipt1.outer_exit_code
    child_exit_code = $receipt1.child_exit_code
    child_pid = $receipt1.child_pid
    child_start_utc = $receipt1.child_start_utc
    grandchild = $null
    elapsed_seconds = $receipt1.elapsed_seconds
    limit_seconds = $receipt1.limit_seconds
    cleanup_outcome = 'уборка не требовалась: ребёнок вышел сам'
    child_zero_does_not_mask_timeout = ($maskProbe -eq $exitCodeMap.timeout)
    stdout_not_empty = ($case1Stdout.Trim().Length -gt 0)
    stderr_not_empty = ((Get-Content -LiteralPath $receipt1.stderr_path -Raw).Trim().Length -gt 0)
    child_start_count = (Get-StartCount $counter1)
    matched = ($receipt1.outer_exit_code -eq 0 -and $receipt1.child_exit_code -eq 0 -and -not $receipt1.timed_out -and
               $case1Stdout.Trim().Length -gt 0 -and (Get-StartCount $counter1) -eq 1 -and $maskProbe -eq $exitCodeMap.timeout)
    receipt = $receipt1
})

# --- Case 2. A non-zero code of the child is visible from outside ------------
Write-Host 'Случай 2 из 6: ненулевой код ребёнка обязан пройти наружу без подмены на ноль.'
# A separate counter of launches for the second case.
$counter2 = Join-Path $workRoot 'case2-starts.txt'
Remove-Item -LiteralPath $counter2 -Force -ErrorAction SilentlyContinue
# The child exits with code 7: this value must not become zero outside.
$receipt2 = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
    -ArgumentList @('-NoProfile', '-File', $childExitScript, '-Code', '7', '-SleepSeconds', '1', '-CounterPath', $counter2) `
    -TimeoutSeconds $shortDeadlineSeconds `
    -StdoutPath (Join-Path $logRoot 'case2.stdout.log') -StderrPath (Join-Path $logRoot 'case2.stderr.log')
# The result of the case: code 7 must be both with the child and outside.
[void]$cases.Add([ordered]@{
    case = 2
    name = 'ненулевой код ребёнка виден снаружи'
    input = "ребёнок child-exit.ps1 -Code 7 -SleepSeconds 1; срок $shortDeadlineSeconds с"
    expected = 'внешний код 7; код ребёнка 7; превышения срока нет; журналы сохранены'
    actual = "внешний код $($receipt2.outer_exit_code); код ребёнка $($receipt2.child_exit_code); превышение срока $($receipt2.timed_out)"
    outer_exit_code = $receipt2.outer_exit_code
    child_exit_code = $receipt2.child_exit_code
    child_pid = $receipt2.child_pid
    child_start_utc = $receipt2.child_start_utc
    grandchild = $null
    elapsed_seconds = $receipt2.elapsed_seconds
    limit_seconds = $receipt2.limit_seconds
    cleanup_outcome = 'уборка не требовалась: ребёнок вышел сам'
    child_start_count = (Get-StartCount $counter2)
    matched = ($receipt2.outer_exit_code -eq 7 -and $receipt2.child_exit_code -eq 7 -and -not $receipt2.timed_out)
    receipt = $receipt2
})

# --- Case 3. Exceeding the time limit and stopping the tree with a grandchild --
Write-Host 'Случай 3 из 6: ребёнок превышает срок и создаёт внука; остановлены оба.'
# The file for passing the grandchild's identification from the child to the check.
$handoff3 = Join-Path $workRoot 'case3-grandchild.json'
Remove-Item -LiteralPath $handoff3 -Force -ErrorAction SilentlyContinue
# A separate counter of launches for the third case.
$counter3 = Join-Path $workRoot 'case3-starts.txt'
Remove-Item -LiteralPath $counter3 -Force -ErrorAction SilentlyContinue
# The child creates a grandchild and hangs for 120 s, the time limit of the check is five seconds.
$receipt3 = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
    -ArgumentList @('-NoProfile', '-File', $childSpawnScript, '-PwshPath', $pwshPath, '-GrandchildScript', $childSleepScript,
                    '-HandoffPath', $handoff3, '-SleepSeconds', '120', '-CounterPath', $counter3) `
    -TimeoutSeconds $timeoutDeadlineSeconds `
    -StdoutPath (Join-Path $logRoot 'case3.stdout.log') -StderrPath (Join-Path $logRoot 'case3.stderr.log')
# The grandchild's identification is read from the passing file as an independent comparison.
$handoff3Data = $null
if (Test-Path -LiteralPath $handoff3) { $handoff3Data = Get-Content -LiteralPath $handoff3 -Raw | ConvertFrom-Json }
# The creation of the grandchild counts as confirmed if the helper or the passing file observed it.
$grandObserved3 = ($receipt3.descendants_observed.Count -gt 0) -or ($null -ne $handoff3Data)
# If no grandchild number was observed, the honest answer is NOT_OBSERVED and not a success.
$grandIdentity3 = 'NOT_OBSERVED'
if ($receipt3.descendants_observed.Count -gt 0) {
    $grandIdentity3 = ($receipt3.descendants_observed | ForEach-Object { "номер $($_.pid) ($($_.name)), старт $($_.start_utc)" }) -join '; '
} elseif ($null -ne $handoff3Data) {
    $grandIdentity3 = "номер $($handoff3Data.grandchild_pid) (из файла передачи), старт $($handoff3Data.grandchild_start_utc)"
}
# The time limit must be kept within the tolerance of the end declared in advance.
$withinTolerance3 = ($receipt3.elapsed_seconds -ge $timeoutDeadlineSeconds) -and
                    ($receipt3.elapsed_seconds -le ($timeoutDeadlineSeconds + $terminationToleranceSeconds))
# matched requires all three parts: the expected exceeding of the time limit, a confirmed grandchild and no live descendant.
[void]$cases.Add([ordered]@{
    case = 3
    name = 'превышение срока с внуком; остановлено всё дерево'
    input = "ребёнок child-spawn.ps1 (внук child-sleep.ps1, сон 300 с); срок $timeoutDeadlineSeconds с"
    expected = "превышение срока; внешний код $($exitCodeMap.timeout); внук наблюдён по номеру и отметке старта; живых потомков после остановки 0; журналы сохранены"
    actual = "превышение срока $($receipt3.timed_out); внешний код $($receipt3.outer_exit_code); наблюдено потомков $($receipt3.descendants_observed.Count); живых после остановки $($receipt3.descendants_alive_after_stop.Count); дерево остановлено $($receipt3.tree_stop_confirmed)"
    outer_exit_code = $receipt3.outer_exit_code
    child_exit_code = $receipt3.child_exit_code
    child_pid = $receipt3.child_pid
    child_start_utc = $receipt3.child_start_utc
    grandchild = $grandIdentity3
    grandchild_creation_confirmed = $grandObserved3
    grandchild_alive_after_stop = ($receipt3.descendants_alive_after_stop.Count -gt 0)
    elapsed_seconds = $receipt3.elapsed_seconds
    limit_seconds = $receipt3.limit_seconds
    within_declared_tolerance = $withinTolerance3
    declared_tolerance_seconds = $terminationToleranceSeconds
    cleanup_outcome = 'остановка дерева выполнена самим помощником; отдельная аварийная уборка не потребовалась'
    child_start_count = (Get-StartCount $counter3)
    stdout_not_empty = ((Get-Content -LiteralPath $receipt3.stdout_path -Raw).Trim().Length -gt 0)
    matched = ($receipt3.timed_out -eq $true -and $receipt3.outer_exit_code -eq $exitCodeMap.timeout -and
               $grandObserved3 -eq $true -and $receipt3.descendants_alive_after_stop.Count -eq 0 -and
               $receipt3.tree_stop_confirmed -eq $true -and $withinTolerance3)
    receipt = $receipt3
})

# --- Case 4. A repeated entry with an occupied claim -------------------------
Write-Host 'Случай 4 из 6: при занятой заявке ребёнок не запускается вовсе.'
# The lock file and the counter of launches for the fourth case.
$claim4 = Join-Path $workRoot 'case4.claim'
$counter4 = Join-Path $workRoot 'case4-starts.txt'
Remove-Item -LiteralPath $claim4 -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $counter4 -Force -ErrorAction SilentlyContinue
# The first owner takes the claim in the regular way.
$claimFirst = Enter-ExperimentClaim -ClaimPath $claim4 -Note 'первый владелец проверки случая 4'
# The second entry must get a refusal by the occupied claim.
$claimSecond = Enter-ExperimentClaim -ClaimPath $claim4 -Note 'второй заход проверки случая 4'
# The child is launched ONLY if the claim is obtained: on a refusal no call happens.
$case4ChildReceipt = $null
if ($claimSecond.acquired) {
    $case4ChildReceipt = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
        -ArgumentList @('-NoProfile', '-File', $childExitScript, '-Code', '0', '-SleepSeconds', '0', '-CounterPath', $counter4) `
        -TimeoutSeconds $shortDeadlineSeconds `
        -StdoutPath (Join-Path $logRoot 'case4.stdout.log') -StderrPath (Join-Path $logRoot 'case4.stderr.log')
}
# The claim of the first owner is removed in the regular way: its own tree of children was not launched here.
$claimRelease4 = Exit-ExperimentClaim -ClaimPath $claim4
# The result of the case: the refusal is obtained and the child did not start even once.
[void]$cases.Add([ordered]@{
    case = 4
    name = 'повторный заход при занятой заявке не запускает ребёнка'
    input = "заявка $claim4 уже удерживается первым владельцем; второй заход вызывает Enter-ExperimentClaim"
    expected = 'первая заявка получена; вторая отклонена с причиной BUSY; запусков ребёнка 0; заявка затем снята'
    actual = "первая получена $($claimFirst.acquired); вторая получена $($claimSecond.acquired) причина $($claimSecond.reason); запусков ребёнка $(Get-StartCount $counter4); заявка снята $($claimRelease4.released)"
    outer_exit_code = 'вызова не было'
    child_exit_code = 'вызова не было'
    child_pid = $null
    child_start_utc = $null
    grandchild = $null
    elapsed_seconds = 0
    limit_seconds = $shortDeadlineSeconds
    cleanup_outcome = "заявка снята штатно: released=$($claimRelease4.released), forced=$($claimRelease4.forced)"
    child_start_count = (Get-StartCount $counter4)
    matched = ($claimFirst.acquired -eq $true -and $claimSecond.acquired -eq $false -and
               $claimSecond.reason -eq 'BUSY' -and (Get-StartCount $counter4) -eq 0 -and
               $null -eq $case4ChildReceipt -and $claimRelease4.released -eq $true)
    receipt = [ordered]@{ first = $claimFirst; second = $claimSecond; release = $claimRelease4 }
})

# --- Case 5. A saved terminal result does not launch a new run ---------------
Write-Host 'Случай 5 из 6: сохранённый результат COMPLETED не запускает новый прогон.'
# The acceptance document and the counter of launches for the fifth case.
$status5 = Join-Path $workRoot 'case5-status.json'
$counter5 = Join-Path $workRoot 'case5-starts.txt'
Remove-Item -LiteralPath $counter5 -Force -ErrorAction SilentlyContinue
# The saved terminal success is prepared as the input of the case and not taken from a real experiment.
[void](Write-CleanJsonFile -Path $status5 -Value ([ordered]@{
    experiment_id = 'ИСКУССТВЕННЫЙ-ВХОД-ПРОВЕРКИ'
    attempt_id = 'attempt-0000-искусственный'
    execution_status = 'COMPLETED'
    note = 'Искусственный вход проверки помощника. К настоящим опытам не относится.'
}))
# Exactly the same parsing of the document that the launcher uses is checked.
$savedTerminal5 = Test-SavedTerminalResult -StatusPath $status5
# The run is launched ONLY if there is no saved terminal success.
$case5ChildReceipt = $null
if (-not $savedTerminal5.is_terminal_success) {
    $case5ChildReceipt = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
        -ArgumentList @('-NoProfile', '-File', $childExitScript, '-Code', '0', '-SleepSeconds', '0', '-CounterPath', $counter5) `
        -TimeoutSeconds $shortDeadlineSeconds `
        -StdoutPath (Join-Path $logRoot 'case5.stdout.log') -StderrPath (Join-Path $logRoot 'case5.stderr.log')
}
# The result of the case: the terminal success is recognised and the child did not start.
[void]$cases.Add([ordered]@{
    case = 5
    name = 'сохранённый COMPLETED не запускает новый прогон'
    input = "приёмный документ $status5 со значением execution_status=COMPLETED"
    expected = 'документ опознан как терминальный успех; запусков ребёнка 0'
    actual = "документ найден $($savedTerminal5.status_file_present); состояние $($savedTerminal5.execution_status); терминальный успех $($savedTerminal5.is_terminal_success); запусков ребёнка $(Get-StartCount $counter5)"
    outer_exit_code = 'вызова не было'
    child_exit_code = 'вызова не было'
    child_pid = $null
    child_start_utc = $null
    grandchild = $null
    elapsed_seconds = 0
    limit_seconds = $shortDeadlineSeconds
    cleanup_outcome = 'уборка не требовалась: процессы не создавались'
    child_start_count = (Get-StartCount $counter5)
    matched = ($savedTerminal5.is_terminal_success -eq $true -and (Get-StartCount $counter5) -eq 0 -and $null -eq $case5ChildReceipt)
    receipt = $savedTerminal5
})

# --- Case 6. The negative one: a descendant deliberately NOT stopped ---------
Write-Host 'Случай 6 из 6: отрицательный случай — потомок намеренно не остановлен, проверка обязана стать красной.'
# The file for passing the grandchild's identification and the counter of launches for the sixth case.
$handoff6 = Join-Path $workRoot 'case6-grandchild.json'
Remove-Item -LiteralPath $handoff6 -Force -ErrorAction SilentlyContinue
$counter6 = Join-Path $workRoot 'case6-starts.txt'
Remove-Item -LiteralPath $counter6 -Force -ErrorAction SilentlyContinue
# The same scenario as in case 3, but stopping the tree is deliberately switched off.
$receipt6 = Invoke-DeadlineBoundedProcess -FilePath $pwshPath `
    -ArgumentList @('-NoProfile', '-File', $childSpawnScript, '-PwshPath', $pwshPath, '-GrandchildScript', $childSleepScript,
                    '-HandoffPath', $handoff6, '-SleepSeconds', '120', '-CounterPath', $counter6) `
    -TimeoutSeconds $timeoutDeadlineSeconds `
    -StdoutPath (Join-Path $logRoot 'case6.stdout.log') -StderrPath (Join-Path $logRoot 'case6.stderr.log') `
    -NegativeControlSkipTreeStop
# The grandchild's identification is read from the passing file for an independent comparison.
$handoff6Data = $null
if (Test-Path -LiteralPath $handoff6) { $handoff6Data = Get-Content -LiteralPath $handoff6 -Raw | ConvertFrom-Json }
# The defect must be VISIBLE: a live descendant, the tree is not confirmed, the outside code is special.
$defectSeen6 = ($receipt6.descendants_alive_after_stop.Count -gt 0) -and
               ($receipt6.tree_stop_confirmed -eq $false) -and
               ($receipt6.outer_exit_code -eq $exitCodeMap.tree_not_stopped)
# The identification of the descendant left alive is recorded before the clean-up.
$grandIdentity6 = 'NOT_OBSERVED'
if ($receipt6.descendants_alive_after_stop.Count -gt 0) {
    $grandIdentity6 = ($receipt6.descendants_alive_after_stop | ForEach-Object { "номер $($_.pid) ($($_.name)), старт $($_.start_utc)" }) -join '; '
} elseif ($null -ne $handoff6Data) {
    $grandIdentity6 = "номер $($handoff6Data.grandchild_pid) (из файла передачи), старт $($handoff6Data.grandchild_start_utc)"
}
# THE MANDATORY CLEAN-UP. The descendant left alive is removed after the result is recorded.
# The emergency clean-up is reflected in the report but does NOT turn the original defect into a success.
$cleanup6 = [System.Collections.Generic.List[string]]::new()
foreach ($leftover in @($receipt6.descendants_alive_after_stop)) {
    # Exactly the process whose identification matches the observed one is stopped.
    [void]$cleanup6.Add("номер $($leftover.pid): $(Stop-ObservedProcess -ProcessId $leftover.pid -StartUtc $leftover.start_utc)")
}
# A short pause lets the system close the stopped processes before the comparison.
Start-Sleep -Milliseconds 500
# The absence of EXACTLY these processes is confirmed by a repeated comparison of the identifications.
$stillAlive6 = @(@($receipt6.descendants_alive_after_stop) | Where-Object { Test-ObservedProcessAlive -ProcessId $_.pid -StartUtc $_.start_utc })
[void]$cleanup6.Add("живых потомков после аварийной уборки: $($stillAlive6.Count)")
# The accounting of unfinished launches is reset: otherwise it would stay occupied by this case.
$resetState6 = Reset-BoundedRunState
# The result of the case: exactly the defect that was SEEN counts as red, while the clean-up goes on a separate line.
[void]$cases.Add([ordered]@{
    case = 6
    name = 'отрицательный случай: потомок намеренно не остановлен'
    input = "тот же сценарий, что случай 3, с ключом -NegativeControlSkipTreeStop; срок $timeoutDeadlineSeconds с"
    expected = "проверка обязана стать красной: живой потомок обнаружен, дерево не подтверждено, внешний код $($exitCodeMap.tree_not_stopped)"
    actual = "живых потомков $($receipt6.descendants_alive_after_stop.Count); дерево остановлено $($receipt6.tree_stop_confirmed); внешний код $($receipt6.outer_exit_code)"
    outer_exit_code = $receipt6.outer_exit_code
    child_exit_code = $receipt6.child_exit_code
    child_pid = $receipt6.child_pid
    child_start_utc = $receipt6.child_start_utc
    grandchild = $grandIdentity6
    grandchild_alive_after_stop = ($receipt6.descendants_alive_after_stop.Count -gt 0)
    elapsed_seconds = $receipt6.elapsed_seconds
    limit_seconds = $receipt6.limit_seconds
    defect_detected = $defectSeen6
    cleanup_outcome = ($cleanup6 -join '; ')
    cleanup_left_alive = $stillAlive6.Count
    outstanding_runs_after_reset = $resetState6.outstanding_runs
    child_start_count = (Get-StartCount $counter6)
    note = 'Аварийная уборка отражена отдельно и НЕ превращает первоначальную неостановку дерева в успех. Прошедшее время здесь закономерно больше срока: помощник честно выжидает всё окно ожидания исчезновения потомков (10 с), потому что в этом случае они намеренно не остановлены. Объявленная погрешность завершения к этому случаю не применяется.'
    matched = ($defectSeen6 -eq $true -and $stillAlive6.Count -eq 0)
    receipt = $receipt6
})

# --- The summary and writing the evidence ------------------------------------
# It is counted how many cases matched the expectation.
$matchedCount = @($cases | Where-Object { $_.matched -eq $true }).Count
# The fingerprints of the sources being checked are put next to the result.
$sourceHashes = [ordered]@{}
foreach ($source in @(
    'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared/BoundedRun.psm1',
    'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_checks/Check-BoundedRun.ps1',
    'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0701/Run-Experiment.ps1',
    'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1001/Run-Experiment.ps1')) {
    # For every source either a fingerprint or an honest mark of its absence is written.
    if (Test-Path -LiteralPath $source) {
        $sourceHashes[$source] = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
    } else {
        $sourceHashes[$source] = 'ФАЙЛ ОТСУТСТВУЕТ'
    }
}
# The full evidence is assembled into one object and written as one file.
$result = [ordered]@{
    check = 'runner-bounded-deadline'
    date = '2026-11-08'
    contract = 'codex-159-postq011-addressed-repair-plan-2026-11-04.md раздел 5; codex-135-post113-addressed-repair-plan-2026-11-02.md раздел 3 (R02), пункты 4 и 5'
    checked_module = $modulePath
    host_shell = $pwshPath
    preflight_shell_probe = [ordered]@{
        requested_child_exit_code = 23
        observed_child_exit_code = $preflight.child_exit_code
        observed_outer_exit_code = $preflight.outer_exit_code
        note = 'Проба доказывает, что выбранная оболочка запускается и её код выхода доходит наружу.'
    }
    declared_before_run = [ordered]@{
        termination_tolerance_seconds = $terminationToleranceSeconds
        short_deadline_seconds = $shortDeadlineSeconds
        timeout_deadline_seconds = $timeoutDeadlineSeconds
        real_experiment_limits_seconds = [ordered]@{ build = 600; run = 1200 }
        outer_exit_code_map = $exitCodeMap
    }
    proves = 'Семантику ограниченного вызова на искусственном ребёнке: срок соблюдается и измеряется, код ребёнка хранится отдельно от кода внешнего запускателя, дерево детей останавливается и его исчезновение подтверждается по номеру и отметке старта, занятая заявка и сохранённый терминальный успех не допускают нового прогона, а отрицательный случай доказывает, что живой потомок действительно обнаруживается.'
    does_not_prove = 'Это НЕ научный опыт. Модель не создавалась, обучения (BPE/SFT/DPO) здесь нет. Настоящие пределы 600 с сборки и 1200 с прогона не измерялись: в проверке применялись короткие сроки. Продуктовый код не собирался и не запускался. PRIMARY Run-Experiment.ps1 не запускался и не подставлялся как режим самопроверки.'
    cases = @($cases.ToArray())
    summary = [ordered]@{
        total_cases = $cases.Count
        matched_cases = $matchedCount
        unmatched_cases = ($cases.Count - $matchedCount)
        all_matched = ($matchedCount -eq $cases.Count)
    }
    source_sha256 = $sourceHashes
}
# The final file is put exactly at the assigned path and is checked at once by parsing it.
$resultPath = Join-Path $EvidenceRoot 'result.json'
[void](Write-CleanJsonFile -Path $resultPath -Value $result -Depth 12)
# A short human summary is printed into the terminal for reading at once.
Write-Host ''
Write-Host "Проверка помощника ограниченного запуска: совпало $matchedCount из $($cases.Count) случаев."
foreach ($case in $cases) {
    # For every case its number, its name and the outcome of the comparison are printed.
    Write-Host ("  случай {0}: {1} -> {2}" -f $case.case, $case.name, $(if ($case.matched) { 'СОВПАЛО' } else { 'НЕ СОВПАЛО' }))
}
Write-Host "Доказательство: $resultPath"
# The exit code of the check: zero only when all cases matched the expectation.
if ($matchedCount -eq $cases.Count) { exit 0 } else { exit 1 }
