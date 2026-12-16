# The launcher of experiment P25-LEARNED-RESTORE-02 (queue row Q125), subcase P25.2,
# the check profile D04 (translation from English into Russian).
#
# The question in one sentence: does the result of a real training
# of the translation memory survive writing out the state and loading it in a new process.
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) recording the binding of the means of launching and waiting;
#   4) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build, with the result checked by reading the bytes;
#   5) a comparison of the product sources and the original sets immediately before
#      the build: their fingerprints and the tip of the branch. The same comparison is repeated inside
#      every worker process before the first call to the mechanism;
#   6) a build of only this owner in Release mode;
#   7) the first run, the writer process, until it finishes completely;
#   8) the second run, the reader process, only after the writer has finished;
#   9) putting the return codes together and bringing the logs to LF line feeds.
#
# The protection from an empty experiment lives in the worker process itself: the writer demands
# a success of the training, eight trained rows, an advance of exactly the English-Russian
# executor and a changed memory; otherwise it returns code 11 and the experiment
# ends with the honest outcome "the training did not take place", while the reader is not
# launched.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root    = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2502'
$result_root  = "$host_root/results/attempt-0001"
$repository   = 'C:/Projects/llm_mvp_core'
$fixture_root = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01'
$claim_path   = "$host_root/execution.claim"
$status_path  = "$result_root/status.json"
$build_log    = "$result_root/build.log"

# The time limits of this experiment: build 600 s, run 900 s, total 1800 s.
$build_limit_seconds = 600
$run_limit_seconds   = 900
$total_limit_seconds = 1800
$total_clock = [System.Diagnostics.Stopwatch]::StartNew()

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '8be4afb49202ac7db67e10ee53d1380b1d4800ec'

# The fingerprints of the product sources at the moment of the first reading.
$first_read_pins = [ordered]@{
    '27.TranslationDomain/TranslationMachine.cs'             = '4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c'
    '27.TranslationDomain/TranslationCheckpointContracts.cs' = '4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f'
    '27.TranslationDomain/TranslationTrainedUnits.cs'        = '082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b'
    '27.TranslationDomain/TranslationUnitContracts.cs'       = '3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5'
    '27.TranslationDomain/TranslationRoutingFlow.cs'         = '9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f'
}

# The fingerprints of the original sets at the moment of the first reading.
$fixture_pins = [ordered]@{
    'train.json'                                    = 'f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3'
    'eval-inputs.json'                              = '0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880'
    'panel-gold.json'                               = 'cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614'
    'independent-review/rerun/training-batch-B.json' = '2bf441780a1c97af03c64541eaea46cd8882764f88e2e4a143a2b4ed9b7a4e44'
}

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only LF.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# ── 1. The exclusive claim: a second simultaneous launch is impossible ───────
if (Test-Path -LiteralPath $claim_path) {
    Write-Host "ОСТАНОВКА: заявка на выполнение уже существует: $claim_path"
    Write-Host (Get-Content -LiteralPath $claim_path -Raw)
    exit 3
}
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
$claim_writer = New-Object System.IO.StreamWriter($claim_stream, (New-Object System.Text.UTF8Encoding($false)))
$claim_writer.NewLine = "`n"
$claim_writer.WriteLine("experiment=P25-LEARNED-RESTORE-02 queue=Q125 subcase=P25.2 profile=D04")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
$claim_writer.WriteLine("fixtures=$fixture_root")
$claim_writer.Flush()
$claim_writer.Dispose()
$claim_stream.Dispose()
Write-Host "заявка на выполнение создана: $claim_path"

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    exit 4
}

# ── 3. Binding the means of launching and waiting ─────────────────────────────
# The executor chose the background shell of its environment: the launch is issued once,
# the environment returns the identifier of the background shell and itself reports the exit with
# the return code. Frequent polling and a separate background watcher are not set up.
$binding = [ordered]@{
    provider                = 'Claude Code harness, средство PowerShell с признаком фонового запуска'
    schema_source           = 'описание средства в каталоге инструментов текущей сессии'
    handle_field            = 'идентификатор фоновой оболочки, возвращаемый при запуске'
    ongoing_marker          = 'оболочка числится работающей'
    terminal_marker         = 'уведомление среды о выходе оболочки с кодом возврата'
    timeout_meaning         = 'для фонового запуска предела вызова нет; ожидание заканчивается уведомлением о выходе'
    polling_policy          = 'частый опрос запрещён; отдельный фоновый наблюдатель не создаётся'
    entry                   = "pwsh -NoProfile -File $host_root/Run-Experiment.ps1"
    host                    = $host_root
    results                 = $result_root
    launcher_pid            = $PID
    started_utc             = [DateTime]::UtcNow.ToString('o')
    build_limit_seconds     = $build_limit_seconds
    run_limit_seconds       = $run_limit_seconds
    total_limit_seconds     = $total_limit_seconds
}
Write-LfText -Path "$result_root/tool-wait-binding.json" -Text ($binding | ConvertTo-Json -Depth 6)

# ── 4. The encoding of the experiment owner's own files ───────────────────────
$own_files = @(
    'experiments-v2/RP01-MICRO/P2502/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P2502/Program.cs',
    'experiments-v2/RP01-MICRO/P2502/Run-Experiment.ps1'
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
        Remove-Item -LiteralPath $claim_path -Force
        exit 10
    }
}
Write-Host "кодировка собственных файлов проверена до сборки: файлов $($own_files.Count), все UTF-8 без метки порядка байтов и только LF"

# ── 5. Comparing the product sources and the sets before the build ────────────
$all_pins_match = $true
$source_pins = [ordered]@{}
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head
    Write-Host "вершина ветки на прогоне: $head"
    if ($head -ne $first_read_head) {
        Write-Host "замечание: вершина сдвинулась с момента первого чтения ($first_read_head); проверяется содержимое файлов, а не вершина"
    }
    foreach ($relative in $first_read_pins.Keys) {
        $full = Join-Path $repository $relative
        if (-not (Test-Path -LiteralPath $full)) {
            $all_pins_match = $false
            Write-Host "ОТСУТСТВУЕТ продуктовый исходник: $relative"
            continue
        }
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        $source_pins[$relative] = $actual
        $expected = $first_read_pins[$relative]
        if ($expected -ne '' -and $actual -ne $expected) {
            $all_pins_match = $false
            Write-Host "НЕСОВПАДЕНИЕ: $relative ожидался $expected, получен $actual"
        } else {
            Write-Host "закреплён: $relative = $actual"
        }
    }
    foreach ($relative in $fixture_pins.Keys) {
        $full = Join-Path $fixture_root $relative
        if (-not (Test-Path -LiteralPath $full)) {
            $all_pins_match = $false
            Write-Host "ОТСУТСТВУЕТ исходный набор: $relative"
            continue
        }
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        $expected = $fixture_pins[$relative]
        if ($actual -ne $expected) {
            $all_pins_match = $false
            Write-Host "НЕСОВПАДЕНИЕ набора: $relative ожидался $expected, получен $actual"
        } else {
            Write-Host "совпал набор: $relative"
        }
    }
} finally {
    Pop-Location
}
Write-LfText -Path "$result_root/source-pins.json" -Text ($source_pins | ConvertTo-Json -Depth 4)
if (-not $all_pins_match) {
    Write-Host "ОСТАНОВКА: продуктовый исходник или исходный набор не совпал с закреплением"
    Remove-Item -LiteralPath $claim_path -Force
    exit 5
}

# ── 6. A build of only this experiment owner ──────────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
$build_clock = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$host_root/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $build_log | Out-Host
$build_code = $LASTEXITCODE
$build_clock.Stop()
Write-Host "сборка заняла $([math]::Round($build_clock.Elapsed.TotalSeconds,1)) с при пределе $build_limit_seconds с"
if ($build_code -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $build_code; журнал: $build_log"
    Remove-Item -LiteralPath $claim_path -Force
    exit 6
}
Write-Host "сборка успешна"

$assembly = "$host_root/bin/Release/net9.0/P2502Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    Remove-Item -LiteralPath $claim_path -Force
    exit 7
}

# One run of one role: the launch, waiting for the end, the return code.
function Invoke-Role {
    param([string] $Role)
    $stdout_path = "$result_root/$Role-stdout.log"
    $stderr_path = "$result_root/$Role-stderr.log"
    $proc = Start-Process -FilePath 'dotnet' `
        -ArgumentList @($assembly, $Role, $result_root, $repository, $fixture_root) `
        -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $stdout_path `
        -RedirectStandardError $stderr_path
    Write-Host "--- вывод процесса '$Role' ---"
    if (Test-Path -LiteralPath $stdout_path) { Get-Content -LiteralPath $stdout_path | Out-Host }
    if ((Test-Path -LiteralPath $stderr_path) -and (Get-Item -LiteralPath $stderr_path).Length -gt 0) {
        Write-Host "--- поток ошибок процесса '$Role' ---"
        Get-Content -LiteralPath $stderr_path | Out-Host
    }
    Write-Host "--- код выхода процесса '$Role': $($proc.ExitCode) ---"
    return $proc.ExitCode
}

# ── 7. The writer process until it finishes completely ────────────────────────
$run_clock = [System.Diagnostics.Stopwatch]::StartNew()
Write-Host "запуск процесса-писателя: пустая память, панель, одно обучение, панель, выгрузка..."
$writer_code = Invoke-Role -Role 'writer'
Write-LfText -Path "$result_root/writer-exitcode.txt" -Text "$writer_code"

$reader_code = $null
if ($writer_code -eq 11) {
    Write-Host "писатель сообщил: обучение не состоялось. Читатель не запускается, холодное восстановление не проверяется."
} elseif ($writer_code -ne 0) {
    Write-Host "писатель завершился кодом $writer_code; читатель не запускается."
} else {
    # ── 8. The reader process only after the writer has finished ──────────────
    Write-Host "запуск процесса-читателя: проверка суммы, загрузка, панель, сравнение, контроли..."
    $reader_code = Invoke-Role -Role 'reader'
    Write-LfText -Path "$result_root/reader-exitcode.txt" -Text "$reader_code"
}
$run_clock.Stop()
Write-Host "прогон занял $([math]::Round($run_clock.Elapsed.TotalSeconds,1)) с при пределе $run_limit_seconds с"

# ── 9. Putting the outcome together ───────────────────────────────────────────
$total_clock.Stop()
$overall = if ($writer_code -eq 11) { 'LEARNING_NOT_ESTABLISHED' }
           elseif ($writer_code -ne 0) { 'WRITER_FAILED' }
           elseif ($reader_code -eq 0) { 'COMPLETED' }
           else { 'READER_DID_NOT_CONFIRM' }

$processes_started = 1
if ($null -ne $reader_code) { $processes_started = 2 }
$within_limits = ($build_clock.Elapsed.TotalSeconds -le $build_limit_seconds) -and
                 ($run_clock.Elapsed.TotalSeconds -le $run_limit_seconds) -and
                 ($total_clock.Elapsed.TotalSeconds -le $total_limit_seconds)

$status = [ordered]@{
    experiment            = 'P25-LEARNED-RESTORE-02'
    queue                 = 'Q125'
    subcase               = 'P25.2'
    profile               = 'D04'
    overall               = $overall
    writer_exit_code      = $writer_code
    reader_exit_code      = $reader_code
    build_seconds         = [math]::Round($build_clock.Elapsed.TotalSeconds, 3)
    run_seconds           = [math]::Round($run_clock.Elapsed.TotalSeconds, 3)
    total_seconds         = [math]::Round($total_clock.Elapsed.TotalSeconds, 3)
    build_limit_seconds   = $build_limit_seconds
    run_limit_seconds     = $run_limit_seconds
    total_limit_seconds   = $total_limit_seconds
    within_time_limits    = $within_limits
    processes_started     = $processes_started
    entry                 = "pwsh -NoProfile -File $host_root/Run-Experiment.ps1"
    finished_utc          = [DateTime]::UtcNow.ToString('o')
}
Write-LfText -Path $status_path -Text ($status | ConvertTo-Json -Depth 6)
Write-Host "исход опыта: $overall"

# Bringing the logs to LF line feeds: the redirection of the output and Tee-Object
# write Windows line endings, and because of this the whitespace check before a commit
# complains about every line of the log. Only the line endings are changed here.
$log_paths = @($build_log,
               "$result_root/writer-stdout.log", "$result_root/writer-stderr.log",
               "$result_root/reader-stdout.log", "$result_root/reader-stderr.log")
foreach ($log_path in $log_paths) {
    if (Test-Path -LiteralPath $log_path) {
        $log_text = [System.IO.File]::ReadAllText($log_path)
        if ($log_text.Contains("`r")) {
            Write-LfText -Path $log_path -Text $log_text
            Write-Host "журнал приведён к LF: $log_path"
        }
    }
}

if ($writer_code -ne 0) { exit $writer_code }
exit $reader_code
