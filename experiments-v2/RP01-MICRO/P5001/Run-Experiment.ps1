# The launcher of experiment P50-PRIMARY-01, subcase P50.1, the check profile D08:
# "does the order of the steps of work become more accurate if the graph builder reads
# the actual answer of a trained memory instead of a match of names".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner; a repeated launch over
#      a finished attempt is forbidden, continuing after a failure is permitted;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order
#      mark and only LF, BEFORE the build;
#   4) a comparison of the product sources immediately before the build;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned;
#   7) bringing the logs to LF line feeds.
#
# All logs of the run are put into
# experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001.
# The TestResults folder is not used here deliberately: it is excluded by a rule of
# .gitignore, and evidence from it would not get into a commit.
#
# The protection from an empty run lives in the worker process itself: it compares the number
# of assigned and performed updates of the memory, the size of the panel, the number of graphs,
# the number of node calls and the change of the state, and returns code 9 on
# a mismatch.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

#   The key -ContinueAfterIncompleteCheck permits a second pass into the same results
#   folder. It requires that the raw files of the previous pass were saved in advance
#   in results/attempt-0001/run-01-first-pass, that is, nothing
#   is erased. Without this key a repeat over a ready attempt is forbidden.

param([switch] $ContinueAfterIncompleteCheck)

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001'
$result_root = "$host_root/results/attempt-0001"
$runner_root = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001'
$repository  = 'C:/Projects/llm_mvp_core'
$status_path = "$result_root/status.json"
$build_log   = "$runner_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '5fab02209b631e3f840ca2d9d50f3fc7e470236c'

# The fingerprints of the product files at the moment of the first reading.
$first_read_pins = [ordered]@{
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'        = 'd52cb63dd2bad5acf53a04970b427945e2a37232f6c9b13c05a3acfd8b4e3ead'
    '21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs'    = '5373e7d2bda8c72bca984360a9a8424ca1ced46c2b00012670ff8320d8dbb902'
    '35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs' = 'e18f1b814506a064be7930a48b508604a47b0ac912c138426997e7049ec9abd2'
    '35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs'   = '01f2c42345ad6cd897f49b6d61d548280c55026ff340ef447ad13772ca9b8f66'
}

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null
New-Item -ItemType Directory -Force -Path $runner_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only LF.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# The common contract of admitting a launch: the very same one that the experiments
# going through the binding helper use. It is connected before the build and before the training.
. 'C:/Projects/llm_mvp_core/experiments-v2/_runners/run-binding/New-RunBinding.ps1'

# The built assembly of this experiment owner: it is also part of the fingerprint of the launch plan.
$assembly = "$host_root/bin/Release/net9.0/P5001Experiment.dll"
# The fingerprint of the launch plan: what exactly was going to be launched and with what.
$launch_plan_digest = Get-RunBindingTextDigest -Text (@(
    'dotnet', $assembly, $result_root, $repository, $runner_root) -join '|')

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
$continuation_authorized = $false
$accumulated_cost = $null
if (Test-Path -LiteralPath $status_path) {
    if (-not $ContinueAfterIncompleteCheck) {
        Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
        exit 4
    }
    # The former rule looked only at the presence of a file with the needed name, so
    # an arbitrary foreign file opened the way to a full repeat of the training.
    # Now the saved copy must be a byte-for-byte copy of EXACTLY this
    # acceptance document and must be parseable as data.
    $preserved = "$result_root/run-01-first-pass/status.json"
    $archive = Test-RunBindingArchivedStatusAdmits -LiveStatusPath $status_path -ArchivedStatusPath $preserved
    if (-not $archive.admits) {
        Write-Host "ОСТАНОВКА: второй проход не разрешён: $($archive.message) [$($archive.code)]"
        exit 11
    }
    $continuation_authorized = $true
    # The price of the first pass does not disappear at the second: it is carried over into the claim.
    $accumulated_cost = @{
        previous_passes = 1
        previous_status = $status_path
        note = 'цена первого прохода сохраняется; второй проход не делает её неисполненной'
    }
    Add-Content -LiteralPath "$runner_root/restarts.log" -Value "второй проход $([DateTime]::UtcNow.ToString('o')): первая попытка завершилась кодом 0, но обязательная проверка чувствительности не закрылась; сырые файлы первого прохода сохранены в run-01-first-pass"
    Write-Host "второй проход разрешён: сырые файлы первого прохода сохранены побайтовой копией приёмного документа"
}

# ── 1. An indivisible claim "the launch is taken" before the build and the training ──
# The former version, on seeing someone else's claim, simply DELETED it and went on, so
# two simultaneous runs both reached the training. Now the place is taken by
# one indivisible operation, and a live or unknown owner gives a refusal.
$admission = Request-RunBindingLaunchAdmission `
    -AttemptRoot $result_root `
    -LaunchPlanDigest $launch_plan_digest `
    -WorkLabel 'P50-PRIMARY-01 подслучай P50.1 профиль D08' `
    -TerminalMarkerPaths @($status_path) `
    -ContinuationAuthorized:$continuation_authorized `
    -Stage $(if ($continuation_authorized) { 'SECOND_PASS_AFTER_PRESERVED_FIRST' } else { 'FIRST_PASS' }) `
    -ParentAttemptIdentity $(if ($continuation_authorized) { Get-RunBindingAttemptIdentity -AttemptRoot $result_root } else { '' }) `
    -AccumulatedCost $accumulated_cost
if (-not $admission.admitted) {
    Write-Host "ОСТАНОВКА: запуск этой попытки не допущен: $($admission.message) [$($admission.code)]"
    exit 13
}
Write-Host "запуск допущен: заявка $($admission.claim_path); номер прогона $($admission.run_id)"
# We explicitly declare a definitely unfinished stage: the place is taken, but there has been neither a build
# nor a training yet. Only this record will permit a restart into the same folder
# if the run dies here. Without it, an owner that silently disappeared would leave
# the stage unknown, and the unknown is not permission for a repeat.
Complete-RunBindingLaunchAdmission -ClaimPath $admission.claim_path -StageIncomplete | Out-Null

# ── 3. The encoding of the experiment owner's own files ───────────────────────
$own_files = @(
    'experiments-v2/RP01-MICRO/P5001/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P5001/Program.cs'
)
foreach ($relative in $own_files) {
    $full = Join-Path $repository $relative
    $bytes_before = [System.IO.File]::ReadAllBytes($full)
    $cr_before = ($bytes_before | Where-Object { $_ -eq 13 }).Count
    $bom_before = ($bytes_before.Length -ge 3 -and $bytes_before[0] -eq 239 -and $bytes_before[1] -eq 187 -and $bytes_before[2] -eq 191)
    if ($cr_before -gt 0 -or $bom_before) {
        $text = [System.IO.File]::ReadAllText($full)
        Write-LfText -Path $full -Text $text
    }
    $bytes_after = [System.IO.File]::ReadAllBytes($full)
    $cr_after = ($bytes_after | Where-Object { $_ -eq 13 }).Count
    $bom_after = ($bytes_after.Length -ge 3 -and $bytes_after[0] -eq 239 -and $bytes_after[1] -eq 187 -and $bytes_after[2] -eq 191)
    if ($cr_after -gt 0 -or $bom_after) {
        Write-Host "ОСТАНОВКА: файл $relative не удалось привести к UTF-8 без метки порядка байтов и только LF"
        exit 10
    }
}
Write-Host "кодировка собственных файлов проверена до сборки: файлов $($own_files.Count)"

# ── 4. Comparing the product sources immediately before the build ─────────────
$all_pins_match = $true
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$runner_root/head.txt" -Text $head
    Write-Host "вершина ветки на прогоне: $head"
    if ($head -ne $first_read_head) {
        Write-Host "замечание: вершина сдвинулась с момента первого чтения ($first_read_head); проверяется содержимое продуктовых файлов, а не вершина"
    }
    foreach ($relative in $first_read_pins.Keys) {
        $full = Join-Path $repository $relative
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        $expected = $first_read_pins[$relative]
        if ($actual -ne $expected) {
            $all_pins_match = $false
            Write-Host "НЕСОВПАДЕНИЕ: $relative ожидался $expected, получен $actual"
        } else {
            Write-Host "совпал: $relative"
        }
    }
} finally {
    Pop-Location
}
if (-not $all_pins_match) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# ── 5. A build of only this experiment owner ──────────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
& dotnet build "$host_root/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $build_log | Out-Host
$build_code = $LASTEXITCODE
if ($build_code -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $build_code; журнал: $build_log"
    exit 6
}
Write-Host "сборка успешна"

# ── 6. One run of the built assembly ──────────────────────────────────────────
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    exit 7
}

$stdout_path = "$runner_root/run-stdout.log"
$stderr_path = "$runner_root/run-stderr.log"
# The mark of the start is put BEFORE the launch: if the run dies halfway,
# the next attempt will see "the process has already started" and will not silently train again.
Complete-RunBindingLaunchAdmission -ClaimPath $admission.claim_path -ProcessStarted | Out-Null
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $result_root, $repository) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode
# The outcome of the taken launch is marked in the claim: the process has worked, the code is known.
Complete-RunBindingLaunchAdmission -ClaimPath $admission.claim_path -ProcessFinished -ExitCode $run_code | Out-Null

Write-LfText -Path "$runner_root/run-exitcode.txt" -Text "$run_code"
Write-Host "--- вывод рабочего процесса ---"
if (Test-Path -LiteralPath $stdout_path) { Get-Content -LiteralPath $stdout_path | Out-Host }
if ((Test-Path -LiteralPath $stderr_path) -and (Get-Item -LiteralPath $stderr_path).Length -gt 0) {
    Write-Host "--- поток ошибок ---"
    Get-Content -LiteralPath $stderr_path | Out-Host
}
Write-Host "--- код выхода рабочего процесса: $run_code ---"

# ── 7. Bringing the logs to LF line feeds ─────────────────────────────────────
# The redirection of the output and Tee-Object write Windows line endings, and the whitespace
# check before a commit (git diff --cached --check) complains about
# every line of the log because of this. Only the line endings are changed here; the text is not touched.
foreach ($log_path in @($build_log, $stdout_path, $stderr_path, "$runner_root/restarts.log")) {
    if (Test-Path -LiteralPath $log_path) {
        $log_text = [System.IO.File]::ReadAllText($log_path)
        if ($log_text.Contains("`r")) {
            Write-LfText -Path $log_path -Text $log_text
            Write-Host "журнал приведён к LF: $log_path"
        }
    }
}

exit $run_code
