# The launcher of experiment P41-PRIMARY-01, subcase P41.1, the check profile D08
# "does the fitted boundary threshold reach the very decision about splitting".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build, and checking the result by reading the bytes;
#   4) a comparison of the executed product files immediately before the run:
#      the fingerprint of every file and the tip of the branch. The same comparison is repeated once
#      more already inside the worker process, before the first call to the mechanism;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4101'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '985e8105e0a8602c24a4407ead1874fa009a038f'

# The fingerprints of the product files at the moment of the FIRST reading, before the experiment owner
# was written. The state right before the build is compared with them.
$first_read_pins = [ordered]@{
    '29.SemanticCompiler/Planning/Decomposer.cs'             = '5000affbae1b046b6f90dab5e7c9f8679e26e9b6e8b437d78dcda8ee176960ba'
    '29.SemanticCompiler/Core/Core.cs'                       = '98722b1a392db4b63c49eb3ce9e41b3f4d158b51eceb09580486f7032249b577'
    '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'       = 'bde0cbf56992597f54c61ec15b10f6166ae4d22e533b8a52bed573eb88a17a89'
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
$claim_writer.WriteLine("experiment=P41-PRIMARY-01 subcase=P41.1 profile=D08")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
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
    'experiments-v2/RP01-MICRO/P4101/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P4101/Program.cs',
    'experiments-v2/RP01-MICRO/P4101/src/P4101ProductionSplitCountCopy.cs',
    'experiments-v2/RP01-MICRO/P4101/src/P4101BoundaryThresholdUnit.cs',
    'experiments-v2/RP01-MICRO/P4101/src/P4101Fixtures.cs',
    'experiments-v2/RP01-MICRO/P4101/Run-Experiment.ps1'
)
$encoding_rows = @()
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
    $encoding_rows += [ordered]@{
        path                     = $relative
        carriage_returns_before  = $cr_before
        byte_order_mark_before   = $bom_before
        carriage_returns_after   = $cr_after
        byte_order_mark_after    = $bom_after
        normalized_before_build  = ($cr_before -gt 0 -or $bom_before)
    }
    if ($cr_after -gt 0 -or $bom_after) {
        Write-Host "ОСТАНОВКА: файл $relative не удалось привести к UTF-8 без метки порядка байтов и только LF"
        Remove-Item -LiteralPath $claim_path -Force
        exit 10
    }
}
Write-Host "кодировка собственных файлов проверена до сборки: файлов $($own_files.Count), все UTF-8 без метки порядка байтов и только LF"

# ── 4. Comparing the product sources immediately before the run ───────────────
$all_pins_match = $true
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head

    $rows = @()
    foreach ($relative in $first_read_pins.Keys) {
        $expected = $first_read_pins[$relative]
        $full = Join-Path $repository $relative
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        $blob = (& git hash-object -- $relative).Trim()

        $committed_blob = (& git rev-parse "HEAD:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($committed_blob)) {
            $committed_blob = 'ОТСУТСТВУЕТ В ВЕРШИНЕ ВЕТКИ'
        } else {
            $committed_blob = $committed_blob.Trim()
        }

        $same = ($actual -eq $expected)
        if (-not $same) { $all_pins_match = $false }

        $rows += [ordered]@{
            path                       = $relative
            sha256_now                 = $actual
            sha256_at_first_read       = $expected
            content_same_as_first_read = $same
            git_blob_now               = $blob
            git_blob_at_head           = $committed_blob
            uncommitted_change_present = ($committed_blob -ne $blob)
        }
    }

    $reconciliation = [ordered]@{
        taken_at                      = 'непосредственно перед сборкой и прогоном, до первого обращения к механизму'
        why                           = 'результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель'
        head_at_run                   = $head
        head_at_first_read            = $first_read_head
        head_changed_since_first_read = ($head -ne $first_read_head)
        rule_ru                       = 'сдвиг вершины ветки сам по себе перезакрепления не требует; перезакрепление нужно только при изменении содержимого используемых продуктовых файлов'
        all_files_same_as_first_read  = $all_pins_match
        files                         = $rows
        executed_from_product         = @(
            '29.SemanticCompiler/Planning/Decomposer.cs — продуктовый разбиватель запроса; весь расчёт плеча A',
            '29.SemanticCompiler/Core/Core.cs — конверт результата и договоры хранения и журнала'
        )
        copied_into_experiment        = @(
            '35.ExperimentsV2/Experiments/E21PromptSplitter.cs — узкая копия 17 строк: закрытая обёртка ProductionSplitCount (строки 226-232) и две её закрытые заглушки (строки 234-239 и 241-244). Полный заголовок копирования — в src/P4101ProductionSplitCountCopy.cs. Сам файл не исполняется.'
        )
        encoding_check                = $encoding_rows
    }
    Write-LfText -Path "$result_root/product-source-reconciliation.json" -Text ($reconciliation | ConvertTo-Json -Depth 8)
    Write-Host "сверка перед прогоном: вершина ветки $head"
    Write-Host "сверка перед прогоном: все продуктовые файлы совпали с первым чтением — $all_pins_match"

    if (-not $all_pins_match) {
        Write-Host 'ОСТАНОВКА: продуктовый исходник изменился за время подготовки; требуется перезакрепление отпечатков'
        $released = [ordered]@{
            released_utc = [DateTime]::UtcNow.ToString('o')
            reason       = 'сверка перед сборкой показала другое содержимое продуктового файла; ни одного обращения к механизму не выполнено'
            calls        = 0
            pid          = $PID
        }
        Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
        Remove-Item -LiteralPath $claim_path -Force
        exit 8
    }

    # An extract of those lines of the originals on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $pin_specs = @(
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'private static double TuneThreshold(List<(string Prompt, int Expected)> train)'; why = 'ПЕРВОЕ НАЗВАННОЕ МЕСТО: подбор порога. Объявлен закрытым, извне недоступен' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'for (double t = 0.20; t <= 0.90; t += 0.05)'; why = 'исходная сетка подбора: шаг 0,05 от 0,20 до 0,90' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'int score = train.Count(ex => ProductionSplitCount(ex.Prompt) == ex.Expected);'; why = 'КЛЮЧЕВОЕ ЧТЕНИЕ КОДА: в выражении счёта переменной цикла t нет вовсе, поэтому счёт одинаков при всех значениях сетки' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'if (score > bestScore) { bestScore = score; best = t; }'; why = 'сравнение строгое: при одинаковом счёте остаётся первое значение сетки, то есть 0,20' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'double best = 0.4; int bestScore = -1;'; why = 'документированное начальное значение 0,4 недостижимо: первая же итерация перекрывает счёт -1' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'private static int ProductionSplitCount(string prompt)'; why = 'ВТОРОЕ НАЗВАННОЕ МЕСТО: подсчёт числа этапов в рабочем режиме. Один параметр — текст; порога в сигнатуре нет' },
        @{ file = '35.ExperimentsV2/Experiments/E21PromptSplitter.cs'; needle = 'ScalingSignal     = bestThreshold,'; why = 'подобранный порог уходит наружу только как число отчёта и ни на одно решение не влияет' },
        @{ file = '29.SemanticCompiler/Planning/Decomposer.cs'; needle = 'public OperationResult<string[]> Decompose(string prompt)'; why = 'открытый вход продуктового разбивателя: именно он исполняется в плече A' },
        @{ file = '29.SemanticCompiler/Planning/Decomposer.cs'; needle = '{ "then", "next", "also", "additionally" };'; why = 'слово then делит всегда и безусловно; поэтому запрос «review then implement» разбивается без всякого порога' },
        @{ file = '29.SemanticCompiler/Planning/Decomposer.cs'; needle = 'private static bool IsTaskBoundary(string[] leftWords, string[] rightWords)'; why = 'вся защита продуктового разбивателя направлена против ЛИШНЕГО деления; защиты от пропущенного деления в коде нет' },
        @{ file = '29.SemanticCompiler/Planning/Decomposer.cs'; needle = '"it", "its", "them", "they", "this", "that", "these", "those"'; why = 'зависимые местоимения не дают делить: ещё одна защита именно от лишнего деления' },
        @{ file = '29.SemanticCompiler/Core/Core.cs'; needle = 'public sealed class OperationResult<T>'; why = 'конверт результата, по которому обёртка плеча A решает, брать длину массива или единицу' }
    )

    $pin_rows = @()
    foreach ($spec in $pin_specs) {
        $file_lines = Get-Content -LiteralPath (Join-Path $repository $spec.file)
        $found = $null
        for ($i = 0; $i -lt $file_lines.Count; $i++) {
            if ($file_lines[$i].Contains($spec.needle)) { $found = $i; break }
        }
        if ($null -eq $found) {
            $pin_rows += [ordered]@{ file = $spec.file; line = -1; text = 'НЕ НАЙДЕНО В ТЕКУЩЕМ ИСХОДНИКЕ'; needle = $spec.needle; why = $spec.why }
        } else {
            $pin_rows += [ordered]@{ file = $spec.file; line = $found + 1; text = $file_lines[$found].Trim(); needle = $spec.needle; why = $spec.why }
        }
    }
    Write-LfText -Path "$result_root/product-source-pins.json" -Text (([ordered]@{
        established_by = 'чтение исполняемых исходников непосредственно перед прогоном, до первого обращения к механизму'
        note           = 'номера строк найдены поиском по тексту, а не зашиты: параллельная правка чужого исполнителя их сдвинуть не может'
        pinned_lines   = $pin_rows
    }) | ConvertTo-Json -Depth 8)
    Write-Host "выписаны опорные строки исходного кода: $($pin_rows.Count)"

    # The fingerprints of the files of the experiment owner itself, already after the encoding was brought in order.
    $own_rows = @()
    foreach ($relative in $own_files) {
        $own_rows += [ordered]@{
            path   = $relative
            sha256 = (Get-FileHash -LiteralPath (Join-Path $repository $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    Write-LfText -Path "$result_root/source-hashes.json" -Text (([ordered]@{
        host_files            = $own_rows
        head                  = $head
        taken_before          = 'сборки и первого обращения к механизму, после приведения кодировки'
        copied_product_lines  = 17
        copied_product_source = 'узкая копия закрытой обёртки ProductionSplitCount и двух её закрытых заглушек из 35.ExperimentsV2/Experiments/E21PromptSplitter.cs; весь содержательный расчёт исполняется из продукта по ссылке на проект'
    }) | ConvertTo-Json -Depth 5)
}
finally {
    Pop-Location
}

# ── 5. A build of only this experiment owner ──────────────────────────────────
Write-Host 'сборка хозяина опыта в режиме Release'
$build_started = Get-Date
$build_output = & dotnet build "$host_root/Experiment.csproj" -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $build_log -Text (($build_output | ForEach-Object { "$_" }) -join "`n")
$build_seconds = ((Get-Date) - $build_started).TotalSeconds
Write-Host "сборка завершена за $([math]::Round($build_seconds, 1)) с, код выхода $build_code"
if ($build_code -ne 0) {
    # Up to this line only the claim, the check of the acceptance document,
    # bringing the encoding in order and the comparison of the sources were performed: not a single call to
    # the mechanism. Therefore a failed build is NOT a spent
    # attempt of the experiment, and the claim is released.
    $released = [ordered]@{
        released_utc    = [DateTime]::UtcNow.ToString('o')
        reason          = 'сборка не прошла до любого обращения к механизму'
        build_exit_code = $build_code
        calls           = 0
        pid             = $PID
    }
    Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
    Remove-Item -LiteralPath $claim_path -Force
    Write-Host 'ОСТАНОВКА: сборка не прошла; прогон не выполняется, заявка освобождена до любого обучения'
    exit 7
}

# ── 6. One run of the built assembly ──────────────────────────────────────────
Write-Host 'прогон опыта'
$run_started = Get-Date
$stdout_path = "$result_root/run-stdout.log"
$stderr_path = "$result_root/run-stderr.log"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @("$host_root/bin/Release/net9.0/P4101Experiment.dll") `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode
$run_seconds = ((Get-Date) - $run_started).TotalSeconds
foreach ($stream_path in @($stdout_path, $stderr_path)) {
    if (Test-Path -LiteralPath $stream_path) {
        $stream_text = [System.IO.File]::ReadAllText($stream_path)
        Write-LfText -Path $stream_path -Text $stream_text
    }
}
Write-LfText -Path "$result_root/run-exitcode.txt" -Text "$run_code"
Write-Host "прогон завершён за $([math]::Round($run_seconds, 1)) с, код выхода $run_code"
if (Test-Path -LiteralPath $stdout_path) {
    Get-Content -LiteralPath $stdout_path -Encoding UTF8 | ForEach-Object { Write-Host $_ }
}

$timing = [ordered]@{
    build_seconds      = $build_seconds
    run_seconds        = $run_seconds
    total_seconds      = $build_seconds + $run_seconds
    build_deadline_sec = 600
    run_deadline_sec   = 900
    total_deadline_sec = 1800
    build_exit_code    = $build_code
    run_exit_code      = $run_code
}
Write-LfText -Path "$result_root/timing.json" -Text ($timing | ConvertTo-Json -Depth 4)

exit $run_code
