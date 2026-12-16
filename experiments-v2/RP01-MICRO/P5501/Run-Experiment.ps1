# The launcher of experiment P55-PRIMARY-01, subcase P55.1, profile D04 (EN -> RU).
#
# The question of the experiment: is the negation of the source phrase kept when a candidate
# from the trained memory of translations is admitted, or does the protective source law not see the forms
# "can't" and "never" and let through a candidate with the opposite meaning.
#
# The order is strictly one and sequential:
#   1) the attempt number: the logs are numbered and are never erased;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt; an unfinished stage (code 8) permits continuing;
#   3) an exclusive claim on the experiment owner;
#   4) bringing the owner's own files to UTF-8 without a byte order
#      mark and only LF, BEFORE the build;
#   5) a comparison of the product sources immediately before the build;
#   6) a build of only this owner in Release mode;
#   7) one run of the built assembly with its exit code returned;
#   8) bringing the logs to LF line feeds;
#   9) bringing the raw JSON to LF line feeds and parsing each file again.
#
# All logs of the run are put into
# experiments-v2/_runners/P55-NEGATION-POLARITY-attempt-0001.
# The TestResults folder is not used here deliberately: it is excluded by a rule of
# .gitignore, and evidence from it would not get into a commit.
#
# The protection from an empty run lives in the worker process itself: it compares
# that the training of three lessons took place, the equality of assigned and performed
# records, that the memory is not empty, the change of the fingerprint of the state, the faithfulness
# of the experimental copy to the product reader on all rows of the panel,
# a triple probe of sensitivity, the ceiling of a constant answer, the edge cases
# and that the former skill is kept on the training rows. The return code of the worker
# process equals zero only with an empty list of problems, otherwise nine.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

param([switch] $ContinueAfterIncompleteCheck)

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501'
$result_root = "$host_root/results/attempt-0001"
$runner_root = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/P55-NEGATION-POLARITY-attempt-0001'
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"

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

# ── 1. The attempt number: the log of a past attempt is never erased ──────────
$attempt_number = 1
while (Test-Path -LiteralPath ("{0}/build-attempt-{1:d2}.log" -f $runner_root, $attempt_number)) {
    $attempt_number++
}
$attempt_tag   = '{0:d2}' -f $attempt_number
$build_log     = "$runner_root/build-attempt-$attempt_tag.log"
$stdout_path   = "$runner_root/run-attempt-$attempt_tag.log"
$stderr_path   = "$runner_root/run-attempt-$attempt_tag.err.log"
$exitcode_path = "$runner_root/run-attempt-$attempt_tag.exitcode.txt"
Write-Host "номер попытки журналов: $attempt_tag"

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    $previous_status = $null
    try { $previous_status = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json -Depth 64 } catch { }
    $previous_code = if ($null -ne $previous_status -and $null -ne $previous_status.exit_code) { [int] $previous_status.exit_code } else { -1 }

    if ($previous_code -eq 8) {
        # Code 8 means "the stage is not finished": the measurement did not take place, continuing
        # is permitted. The former acceptance document is saved under its own number.
        $kept = "$runner_root/status-incomplete-before-attempt-$attempt_tag.json"
        Copy-Item -LiteralPath $status_path -Destination $kept -Force
        Add-Content -LiteralPath "$runner_root/restarts.log" -Value "продолжение $([DateTime]::UtcNow.ToString('o')): прошлый проход завершился кодом 8, его приёмный документ сохранён в $kept"
        Write-Host "замечание: прошлый проход не завершил этап (код 8); его приёмный документ сохранён, продолжаем"
    }
    elseif (-not $ContinueAfterIncompleteCheck) {
        Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
        exit 4
    }
    else {
        $preserved = "$result_root/run-01-first-pass/status.json"
        if (-not (Test-Path -LiteralPath $preserved)) {
            Write-Host "ОСТАНОВКА: второй проход разрешён только когда сырые файлы первого прохода сохранены в $preserved"
            exit 11
        }
        Add-Content -LiteralPath "$runner_root/restarts.log" -Value "второй проход $([DateTime]::UtcNow.ToString('o')): сырые файлы первого прохода сохранены в run-01-first-pass"
        Write-Host "второй проход разрешён: сырые файлы первого прохода сохранены в run-01-first-pass"
    }
}

# ── 3. The exclusive claim ────────────────────────────────────────────────────
# If there is a claim but no acceptance document, then the past run failed.
# The work order directly permits correcting the cause and restarting into the same folder, so
# such a case is written into the log of restarts and the work continues.
if (Test-Path -LiteralPath $claim_path) {
    $previous = Get-Content -LiteralPath $claim_path -Raw
    Add-Content -LiteralPath "$runner_root/restarts.log" -Value "перезапуск $([DateTime]::UtcNow.ToString('o')): прошлая заявка без завершённого измерения`n$previous"
    Write-Host "замечание: найдена незавершённая заявка прошлого прогона; продолжаем в ту же папку результатов"
    Remove-Item -LiteralPath $claim_path -Force
}
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
$claim_writer = New-Object System.IO.StreamWriter($claim_stream, (New-Object System.Text.UTF8Encoding($false)))
$claim_writer.NewLine = "`n"
$claim_writer.WriteLine("experiment=P55-PRIMARY-01 subcase=P55.1 profile=D04")
$claim_writer.WriteLine("attempt=$attempt_tag")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
$claim_writer.WriteLine("runner_logs=$runner_root")
$claim_writer.Flush()
$claim_writer.Dispose()
$claim_stream.Dispose()
Write-Host "заявка на выполнение создана: $claim_path"

# ── 4. The encoding of the experiment owner's own files ───────────────────────
$own_files = @(
    'experiments-v2/RP01-MICRO/P5501/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P5501/Program.cs'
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
Write-Host "кодировка собственных файлов проверена до сборки: файлов $($own_files.Count)"

# ── 5. Comparing the product sources immediately before the build ─────────────
# The fingerprints are taken at the moment of the first reading by the executor and are recorded next
# to the evidence. The experiment does not edit them: this is the provenance of the copied logic.
$product_pins = @(
    '27.TranslationDomain/TranslationMemorySourceLaw.cs',
    '27.TranslationDomain/TranslationUnitContracts.cs',
    '27.TranslationDomain/TranslationTrainedUnits.cs',
    '27.TranslationDomain/TranslationMachine.cs',
    '27.TranslationDomain/TranslationCheckpointContracts.cs'
)
$pin_lines = @()
$pin_lines += "ветка: $(& git -C $repository rev-parse --abbrev-ref HEAD)"
$pin_lines += "вершина ветки: $(& git -C $repository rev-parse HEAD)"
foreach ($relative in $product_pins) {
    $full = Join-Path $repository $relative
    $hash = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
    $pin_lines += "$relative sha256=$hash"
}
Write-LfText -Path "$runner_root/product-source-pins-attempt-$attempt_tag.txt" -Text ($pin_lines -join "`n")
Write-Host "отпечатки продуктовых исходников записаны: файлов $($product_pins.Count)"

# ── 6. A build of only this experiment owner ──────────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
& dotnet build "$host_root/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $build_log | Out-Host
$build_code = $LASTEXITCODE
if ($build_code -ne 0) {
    # The log of a failed build is brought to LF too: otherwise it will stay with Windows
    # line endings, and the whitespace check before a commit will complain about every line.
    if (Test-Path -LiteralPath $build_log) {
        $failed_bytes = [System.IO.File]::ReadAllBytes($build_log)
        if ($failed_bytes -contains 13) {
            $failed_text = [System.IO.File]::ReadAllText($build_log)
            $failed_lf = ($failed_text -replace "`r`n", "`n") -replace "`r", "`n"
            [System.IO.File]::WriteAllText($build_log, $failed_lf, (New-Object System.Text.UTF8Encoding($false)))
        }
    }
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $build_code; журнал: $build_log"
    Remove-Item -LiteralPath $claim_path -Force
    exit 6
}
Write-Host "сборка успешна"

# ── 7. One run of the built assembly ──────────────────────────────────────────
$assembly = "$host_root/bin/Release/net9.0/P5501Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    Remove-Item -LiteralPath $claim_path -Force
    exit 7
}

$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $result_root, $repository) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode

Write-LfText -Path $exitcode_path -Text "$run_code"
Write-Host "--- вывод рабочего процесса ---"
if (Test-Path -LiteralPath $stdout_path) { Get-Content -LiteralPath $stdout_path | Out-Host }
if ((Test-Path -LiteralPath $stderr_path) -and (Get-Item -LiteralPath $stderr_path).Length -gt 0) {
    Write-Host "--- поток ошибок ---"
    Get-Content -LiteralPath $stderr_path | Out-Host
}
Write-Host "--- код выхода рабочего процесса: $run_code ---"

# ── 8. Bringing the logs to LF line feeds ─────────────────────────────────────
# The redirection of the output and Tee-Object write Windows line endings, and the whitespace
# check before a commit (git diff --cached --check) complains about
# every line of the log because of this. Only the line endings are changed here; the text is not touched.
foreach ($log_path in @($build_log, $stdout_path, $stderr_path)) {
    if (-not (Test-Path -LiteralPath $log_path)) { continue }
    $log_bytes = [System.IO.File]::ReadAllBytes($log_path)
    if ($log_bytes -contains 13) {
        $log_text = [System.IO.File]::ReadAllText($log_path)
        $log_lf = ($log_text -replace "`r`n", "`n") -replace "`r", "`n"
        [System.IO.File]::WriteAllText($log_path, $log_lf, (New-Object System.Text.UTF8Encoding($false)))
    }
}

# ── 9. Bringing the raw JSON to LF line feeds and parsing it again ────────────
# The worker process already writes LF itself; this step is insurance for the case of any
# other way of writing. Only the line endings change. After that every
# file is parsed anew: if it has stopped being valid JSON, this is a stop.
$json_names = @('before.json', 'arms.json', 'after.json', 'metrics.json', 'status.json')
foreach ($json_name in $json_names) {
    $json_path = "$result_root/$json_name"
    if (-not (Test-Path -LiteralPath $json_path)) {
        Write-Host "замечание: сырой файл отсутствует: $json_path"
        continue
    }
    $json_bytes = [System.IO.File]::ReadAllBytes($json_path)
    if ($json_bytes -contains 13) {
        $json_text = [System.IO.File]::ReadAllText($json_path)
        $json_lf = ($json_text -replace "`r`n", "`n") -replace "`r", "`n"
        [System.IO.File]::WriteAllText($json_path, $json_lf, (New-Object System.Text.UTF8Encoding($false)))
        Write-Host "сырой JSON приведён к LF: $json_path"
    }
    try {
        [System.IO.File]::ReadAllText($json_path) | ConvertFrom-Json -Depth 64 | Out-Null
        Write-Host "сырой JSON разбирается после приведения: $json_name"
    } catch {
        Write-Host "ОСТАНОВКА: после приведения к LF файл перестал разбираться как JSON: $json_path — $($_.Exception.Message)"
        exit 12
    }
}

exit $run_code
