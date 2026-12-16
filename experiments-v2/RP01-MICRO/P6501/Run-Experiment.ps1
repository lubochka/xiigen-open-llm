# The launcher of the experiment "a history with the Jaccard measure 0.70 throws away a new law"
# (card P65, subcase P65.1, the check profile D05 Russian->English,
# passport P65-PRIMARY-01).
#
# The order is strictly one and sequential:
#   1) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   2) an exclusive claim on the experiment owner before the first call to the model;
#   3) bringing the owner's own files to UTF-8 without a byte order mark and
#      only LF, BEFORE the build;
#   4) a comparison of the fingerprints of the product sources immediately before the build;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned;
#   7) bringing the logs and the raw JSON to LF line feeds, parsing them again
#      and checking that there are zero carriage return characters in the results.
#
# All logs of the run are put next to the results, into
# experiments-v2/RP01-MICRO/P6501/results/attempt-0001.
# Git commands are not executed here: the parent does the publication after
# a personal check. The product sources, the product tests and other people's experiments do not
# change. Add-Content is not used for text files: it adds
# a carriage return, and in a neighbouring experiment this broke the publication.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$status_path = "$result_root/status.json"
$claim_path  = "$result_root/execution.claim"
$build_log   = "$result_root/build.log"
$stdout_path = "$result_root/run-stdout.log"
$stderr_path = "$result_root/run-stderr.log"

# The fingerprints of the product files at the moment of the first reading by the executor.
# If a product source has changed, the mechanism that was read is no longer the same, and
# the pinning of the conditions of the experiment must be reissued.
$first_read_pins = [ordered]@{
    '27.TranslationDomain/TranslationMachine.cs'             = '4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c'
    '27.TranslationDomain/TranslationTrainedUnits.cs'        = '082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b'
    '27.TranslationDomain/TranslationUnitContracts.cs'       = '3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5'
    '27.TranslationDomain/TranslationStructuredBatchBuilder.cs' = '0468e092f87be1759aa76bd6fdf93ed6e965278a11c713ce94579bd84249650e'
    '27.TranslationDomain/TranslationBatch029Runner.cs'      = 'b2a99ba6d6c37a0d18195f6aeccecea1bd10be4ac45a1c5e7316a91ac8ce24ea'
    '27.TranslationDomain/TranslationSemanticTokenizer.cs'   = '2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7'
    '27.TranslationDomain/TranslationRoutingFlow.cs'         = '9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f'
    '27.TranslationDomain/TranslationDirectionAdapters.cs'   = '48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33'
    '27.TranslationDomain/TranslationMemorySourceLaw.cs'     = 'd1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae'
    '27.TranslationDomain/TranslationCheckpointContracts.cs' = '4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f'
}

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only
# LF, without spaces at line ends. Add-Content is not used anywhere.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# Appending a line to the log of the claim without a carriage return.
function Append-LfLine {
    param([string] $Path, [string] $Line)
    $existing = ''
    if (Test-Path -LiteralPath $Path) { $existing = [System.IO.File]::ReadAllText($Path) }
    Write-LfText -Path $Path -Text ($existing + $Line + "`n")
}

# ── 1. Do not reissue an attempt already paid for ────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    Write-Host "Существующий результат читается, а не переиздаётся."
    exit 4
}

# ── 2. An indivisible claim "the launch is taken" before the build and the training ──
# The claim is created by one indivisible operation: if the file already exists, the place is taken.
# The only permitted continuation is a failure BEFORE the worker process is launched
# (for example, a build error): in this state there has been not a single call to the model and not
# a single lesson yet, so a repeat duplicates nothing.
$claim_created = $false
try {
    $claim_stream = [System.IO.File]::Open(
        $claim_path,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $claim_text = @(
        "work = P65-PRIMARY-01 подслучай P65.1 профиль D05",
        "owner_pid = $PID",
        "started_utc = $([DateTime]::UtcNow.ToString('o'))",
        "stage = CLAIMED_BEFORE_BUILD"
    ) -join "`n"
    $claim_bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($claim_text + "`n")
    $claim_stream.Write($claim_bytes, 0, $claim_bytes.Length)
    $claim_stream.Dispose()
    $claim_created = $true
} catch [System.IO.IOException] {
    $claim_created = $false
}

if (-not $claim_created) {
    $claim_text_existing = [System.IO.File]::ReadAllText($claim_path)
    $stages = [regex]::Matches($claim_text_existing, 'stage\s*=\s*(?<stage>[A-Z_]+)')
    $last_stage = if ($stages.Count -gt 0) { $stages[$stages.Count - 1].Groups['stage'].Value } else { 'UNKNOWN' }
    $owner_match = [regex]::Match($claim_text_existing, 'owner_pid\s*=\s*(?<pid>\d+)')
    $owner_alive = $false
    if ($owner_match.Success) {
        try {
            Get-Process -Id ([int]$owner_match.Groups['pid'].Value) -ErrorAction Stop | Out-Null
            $owner_alive = $true
        } catch { $owner_alive = $false }
    }

    if ($owner_alive) {
        Write-Host "ОСТАНОВКА: прежний владелец заявки ещё работает (процесс $($owner_match.Groups['pid'].Value)); дублировать прогон нельзя."
        exit 13
    }
    if ($last_stage -ne 'CLAIMED_BEFORE_BUILD') {
        Write-Host "ОСТАНОВКА: прошлая попытка дошла до стадии '$last_stage'; её исход разбирается по сохранённым файлам, а не перезапуском."
        exit 13
    }
    Append-LfLine -Path $claim_path -Line "restart_before_any_model_call_utc = $([DateTime]::UtcNow.ToString('o')) owner_pid = $PID"
    Write-Host "продолжение разрешено: прошлая попытка упала до запуска рабочего процесса, уроков и обращений к модели не было"
}
Write-Host "запуск допущен: заявка $claim_path"

# ── 3. The encoding of the experiment owner's own files ──────────────────────
# This script itself is not in the list: it is already being executed, and rewriting its
# file during its own run is not safe.
$own_files = @(
    'experiments-v2/RP01-MICRO/P6501/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P6501/Program.cs'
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

# ── 4. Comparing the product sources immediately before the build ────────────
$all_pins_match = $true
$pin_lines = @()
foreach ($relative in $first_read_pins.Keys) {
    $full = Join-Path $repository $relative
    $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
    $expected = $first_read_pins[$relative]
    $pin_lines += "$relative = $actual"
    if ([string]::IsNullOrWhiteSpace($expected)) {
        Write-Host "записан отпечаток: $relative = $actual"
    } elseif ($actual -ne $expected) {
        $all_pins_match = $false
        Write-Host "НЕСОВПАДЕНИЕ: $relative ожидался $expected, получен $actual"
    } else {
        Write-Host "совпал: $relative"
    }
}
Write-LfText -Path "$result_root/source-pins.txt" -Text ($pin_lines -join "`n")
if (-not $all_pins_match) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# ── 5. A build of only this experiment owner ─────────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
& dotnet build "$host_root/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $build_log | Out-Host
$build_code = $LASTEXITCODE
if ($build_code -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $build_code; журнал: $build_log"
    exit 6
}
Write-Host "сборка успешна"

# ── 6. One run of the built assembly ─────────────────────────────────────────
$assembly = "$host_root/bin/Release/net9.0/P6501Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    exit 7
}

Append-LfLine -Path $claim_path -Line "stage = PROCESS_STARTED"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $result_root, $repository) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode
Append-LfLine -Path $claim_path -Line "stage = PROCESS_FINISHED exit=$run_code"

Write-Host "--- вывод рабочего процесса ---"
if (Test-Path -LiteralPath $stdout_path) { Get-Content -LiteralPath $stdout_path -Encoding UTF8 | Out-Host }
if ((Test-Path -LiteralPath $stderr_path) -and (Get-Item -LiteralPath $stderr_path).Length -gt 0) {
    Write-Host "--- поток ошибок ---"
    Get-Content -LiteralPath $stderr_path -Encoding UTF8 | Out-Host
}
Write-Host "--- код выхода рабочего процесса: $run_code ---"

# ── 7. Bringing the logs and the raw JSON to LF and parsing them again ───────
foreach ($log_path in @($build_log, $stdout_path, $stderr_path)) {
    if (Test-Path -LiteralPath $log_path) {
        $log_text = [System.IO.File]::ReadAllText($log_path)
        if ($log_text.Contains("`r")) {
            Write-LfText -Path $log_path -Text $log_text
            Write-Host "журнал приведён к LF: $log_path"
        }
    }
}

$json_names = @('environment.json', 'fixture-keys.json', 'before.json', 'arms.json', 'after.json', 'metrics.json', 'status.json', 'failure.json')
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

# The final hygiene check: zero carriage returns in all text files of the result.
# This is a direct requirement of the assignment after the publication was broken in experiment 62.
$cr_report = @()
foreach ($file in Get-ChildItem -LiteralPath $result_root -File) {
    if ($file.Extension -in @('.json', '.txt', '.log', '.md', '.claim') -or $file.Name -eq 'execution.claim') {
        $bytes = [System.IO.File]::ReadAllBytes($file.FullName)
        $cr = ($bytes | Where-Object { $_ -eq 13 }).Count
        $cr_report += "$($file.Name) : возвратов каретки $cr"
        if ($cr -gt 0) {
            Write-Host "ОСТАНОВКА: в файле результата остались возвраты каретки: $($file.FullName)"
            exit 11
        }
    }
}
Write-Host "--- гигиена текстовых файлов результата ---"
foreach ($line in $cr_report) { Write-Host "  $line" }

exit $run_code
