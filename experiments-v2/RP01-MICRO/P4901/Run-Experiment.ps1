# The launcher of experiment P49-PRIMARY-01, subcase P49.1, the check profile D02:
# "does a warm start save new examples if the price of preparing
# this warm start is counted honestly".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build, with the result checked by reading the bytes;
#   4) a comparison of the product sources immediately before the build: their
#      fingerprints and the tip of the branch. The tip is written into head.txt, the same
#      comparison is repeated inside the worker process before the first call
#      to the mechanism;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned;
#   7) bringing the logs to LF line feeds.
#
# The protection from an empty run lives in the worker process itself: it compares the number
# of updates of every stage, the match of the initial states of both arms,
# the change of the fingerprint of the state after the training, the exactness of carrying over the weights and
# the composition of the panel, and returns code 9 on a mismatch.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901'
$result_root = "$host_root/results/attempt-0001"
$shared_root = "$host_root/shared"
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '78b18201777bd6560f86ba861590e6750fbb791d'

# The fingerprints of the product files at the moment of the first reading, before the copy was written.
$first_read_pins = [ordered]@{
    '35.ExperimentsV2/Core/ProbeNeuralNetwork.cs'          = '5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521'
    '35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs' = '7ac204a73c69fd44b7274d20d9f98705a98b5b374819fb4f2261e5331ce8e3c6'
}

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null
New-Item -ItemType Directory -Force -Path $shared_root | Out-Null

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
$claim_writer.WriteLine("experiment=P49-PRIMARY-01 subcase=P49.1 profile=D02")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
$claim_writer.WriteLine("shared=$shared_root")
$claim_writer.Flush()
$claim_writer.Dispose()
$claim_stream.Dispose()
Write-Host "заявка на выполнение создана: $claim_path"

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    exit 4
}

# ── 3. The encoding of the experiment owner's own files ───────────────────────
$own_files = @(
    'experiments-v2/RP01-MICRO/P4901/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P4901/Program.cs',
    'experiments-v2/RP01-MICRO/P4901/src/ProbeNeuralNetworkCopy.cs',
    'experiments-v2/RP01-MICRO/P4901/Run-Experiment.ps1'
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

# ── 4. Comparing the product sources immediately before the build ─────────────
$all_pins_match = $true
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head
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
    Remove-Item -LiteralPath $claim_path -Force
    exit 5
}

# ── 5. A build of only this experiment owner ──────────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
& dotnet build "$host_root/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $build_log | Out-Host
$build_code = $LASTEXITCODE
if ($build_code -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $build_code; журнал: $build_log"
    Remove-Item -LiteralPath $claim_path -Force
    exit 6
}
Write-Host "сборка успешна"

# ── 6. One run of the built assembly ──────────────────────────────────────────
$assembly = "$host_root/bin/Release/net9.0/P4901Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    Remove-Item -LiteralPath $claim_path -Force
    exit 7
}

$stdout_path = "$result_root/run-stdout.log"
$stderr_path = "$result_root/run-stderr.log"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $result_root, $repository, $shared_root) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode

Write-LfText -Path "$result_root/run-exitcode.txt" -Text "$run_code"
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
foreach ($log_path in @($build_log, $stdout_path, $stderr_path)) {
    if (Test-Path -LiteralPath $log_path) {
        $log_text = [System.IO.File]::ReadAllText($log_path)
        if ($log_text.Contains("`r")) {
            Write-LfText -Path $log_path -Text $log_text
            Write-Host "журнал приведён к LF: $log_path"
        }
    }
}

exit $run_code
