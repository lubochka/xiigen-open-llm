# The launcher of experiment P43-PRIMARY-01, subcase P43.9, the check profile D06
# "which recognises the structure of a sentence better by the sequence of parts of speech:
# an unchangeable rule or a trainable memory of eight examples, when an unfamiliar
# part of speech is inserted into the exam row".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build, with the result checked by reading the bytes;
#   4) a comparison of the executed product file immediately before the run:
#      its fingerprint and the tip of the branch. The same comparison is repeated once more already
#      inside the worker process, before the first call to the mechanism;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned.
#
# The protection from an empty run lives in the worker process itself: it compares the number
# of actual calls to the mechanism with the expected one and returns code 9 on any
# mismatch or zero. The common helper
# experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1 is
# not applicable here: it guards runs where the test platform selects the checks, while here
# there is no selection of checks at all: one console owner of the experiment is launched.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = 'e0aece0f35c6bfd1ce59a76482875059ee2c5742'

# The fingerprint of the product file of the mechanism at the moment of the FIRST reading, before
# the experiment owner was written. The state right before the build is compared with it.
$first_read_pins = [ordered]@{
    '12.SemanticCompiler/Translation/PatternClassifier.cs' = '7ea17669199561586a58bd946df9e16b0e8e55f52ce6ddba321439f5765461f0'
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
$claim_writer.WriteLine("experiment=P43-PRIMARY-01 subcase=P43.9 profile=D06")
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
    'experiments-v2/RP01-MICRO/P4301/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P4301/Program.cs',
    'experiments-v2/RP01-MICRO/P4301/Run-Experiment.ps1'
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
        path                    = $relative
        carriage_returns_before = $cr_before
        byte_order_mark_before  = $bom_before
        carriage_returns_after  = $cr_after
        byte_order_mark_after   = $bom_after
        normalized_before_build = ($cr_before -gt 0 -or $bom_before)
    }
    if ($cr_after -gt 0 -or $bom_after) {
        Write-Host "ОСТАНОВКА: файл $relative не удалось привести к UTF-8 без метки порядка байтов и только LF"
        Remove-Item -LiteralPath $claim_path -Force
        exit 10
    }
}
Write-Host "кодировка собственных файлов проверена до сборки: файлов $($own_files.Count), все UTF-8 без метки порядка байтов и только LF"

# ── 4. Comparing the product source immediately before the run ────────────────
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
        rule_ru                       = 'сдвиг вершины ветки сам по себе перезакрепления не требует; перезакрепление нужно только при изменении содержимого используемого продуктового файла'
        all_files_same_as_first_read  = $all_pins_match
        files                         = $rows
        executed_from_product         = @(
            '12.SemanticCompiler/Translation/PatternClassifier.cs — обучение Train, обычный ответ Predict, неизменяемое правило PredictByRules, имена строёв PatternNames'
        )
        copied_into_experiment        = @(
            'ничего: скопированных строк продуктового кода 0, все нужные члены объявлены открытыми'
        )
        parallel_executor_untouched   = @(
            '06.VectorSearch/HnswIndex.cs, Tests/, experiments-v2/_runners/R29-AUDIT-R11-attempt-0001/ — область второго исполнителя; этим опытом не читались на запись и не менялись'
        )
        encoding_check                = $encoding_rows
    }
    Write-LfText -Path "$result_root/product-source-reconciliation.json" -Text ($reconciliation | ConvertTo-Json -Depth 8)
    Write-Host "сверка перед прогоном: вершина ветки $head"
    Write-Host "сверка перед прогоном: продуктовый файл совпал с первым чтением — $all_pins_match"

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

    # An extract of those lines of the original on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $pin_specs = @(
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'public void Train(IReadOnlyList<(int[] PosSeq, int Pattern)> examples)'; why = 'ПИСАТЕЛЬ: единственный способ положить урок в обучаемую память' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = '_train.AddRange(examples);'; why = 'обучение кладёт ровно переданные строки: ни отбора, ни весов, ни градиента' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'if (_train.Count == 0) return PredictByRules(posSequence);'; why = 'ХОЛОДНОЕ ОБРАЩЕНИЕ: при пустой памяти обычный ответ сам передаётся правилу — поэтому холодный Predict и есть плечо A' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = '.OrderBy(t => SequenceDistance(queryBigrams, t.PosSeq))'; why = 'устойчивая сортировка: при равных расстояниях первыми остаются записанные раньше' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = '.GroupBy(t => t.Pattern)'; why = 'ГОЛОСОВАНИЕ: три ближайших соседа собираются по строю' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = '.OrderByDescending(g => g.Count())'; why = 'ничья в голосовании решается порядком первого появления, а не близостью' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'public static int PredictByRules(int[] posSeq)'; why = 'ПЛЕЧО A: неизменяемое правило о положении первого глагола' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'if (startsWithVerb && !hasSubjectBefore) return IMPERATIVE_V;'; why = 'правило объявляет повелительное наклонение, когда глагол впереди и подлежащего перед ним нет' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'if (startsWithVerb && hasSubjectBefore)  return VSO;'; why = 'сказуемое впереди требует подлежащего ПЕРЕД глаголом; это и есть место, где правило путает две глагольные категории' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'return union == 0 ? 0 : 1.0 - (double)inter / union;'; why = 'РАССТОЯНИЕ: Жаккар по парам соседних частей речи; именно эта формула повторена в хозяине опыта для объяснения голосов' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'private const int NOUN_ID = 7;'; why = 'номера частей речи родные, никакого перевода из чужого перечня не делалось' }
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
        established_by = 'чтение исполняемого исходника непосредственно перед прогоном, до первого обращения к механизму'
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
        copied_product_lines  = 0
        copied_product_source = 'узкая копия не понадобилась: все нужные продуктовые члены объявлены открытыми, весь расчёт исполняется из продукта по ссылке на проект'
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
    # bringing the encoding in order and the comparison of the source were performed: not a single call to the mechanism.
    # Therefore a failed build is NOT a spent attempt of the experiment,
    # and the claim is released.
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
    -ArgumentList @("$host_root/bin/Release/net9.0/P4301Experiment.dll") `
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
