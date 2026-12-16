# The launcher of experiment P44-PRIMARY-01, subcase P44.1, the check profile D07
# "will the choice of a formatting template become more accurate if the comparison takes into account
# only those features of the answer that occur in the template library".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build, with the result checked by reading the bytes;
#   4) a comparison of the executed product files immediately before the run:
#      their fingerprints and the tip of the branch. The same comparison is repeated once more already
#      inside the worker process, before the first call to the mechanism;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned.
#
# The protection from an empty run lives in the worker process itself: it compares the number
# of actual calls to the mechanism and to the template library with the expected one and
# returns code 9 on any mismatch or zero. The common helper
# experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1 is
# not applicable here: it guards runs where the test platform selects the checks, while here
# there is no selection of checks at all: one console owner of the experiment is launched.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4401'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '5b4fdad0907a35ea519994628a3ab23ea5cb688f'

# The fingerprints of the product files at the moment of the FIRST reading, before the experiment owner
# was written. The state right before the build is compared with them.
$first_read_pins = [ordered]@{
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'              = '4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093'
    '06.VectorSearch/HnswIndex.cs'                                  = 'ba13cfd8ac6cba051bd24ecac560d144eb6d1842084bc69a6f9fb0d59272a790'
    '01.Tokenizer/BpeTokenizer.cs'                                  = '1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b'
    '00.Core/LogicalContracts.cs'                                   = '6c8b7ffa76b32fecaa79c6cbff6c78536447b9696d02a9e32b01859ced948eba'
    '35.ExperimentsV2/Experiments/E23Beautifier.cs'                 = 'da18be779b5c2a31f7e97da56a8290b5e0b842b6fe560b58ad4e6b7f5912679f'
    '35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs'  = 'ebee32d935362bf07f946122443294af8422d4b060e959f3ce71c1040a05d533'
    '12.SemanticCompiler/Compression/LogicExtractor.cs'             = '3b52f52a38c017afd5af69f5d04e1ab35b272471886731aeab7c9e6c95f41bff'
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
$claim_writer.WriteLine("experiment=P44-PRIMARY-01 subcase=P44.1 profile=D07")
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
    'experiments-v2/RP01-MICRO/P4401/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P4401/Program.cs',
    'experiments-v2/RP01-MICRO/P4401/Run-Experiment.ps1'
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
        rule_ru                       = 'сдвиг вершины ветки сам по себе перезакрепления не требует; перезакрепление нужно только при изменении содержимого используемого продуктового файла'
        all_files_same_as_first_read  = $all_pins_match
        files                         = $rows
        executed_from_product         = @(
            '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs — обучение Train, обычный ответ ILogicalUnit.ExecuteAsync, паспорт Manifest',
            '01.Tokenizer/BpeTokenizer.cs — настоящий словарь побайтового разборщика внутри обучаемой единицы',
            '06.VectorSearch/HnswIndex.cs — настоящий указатель близких векторов внутри обучаемой единицы',
            '35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs — настоящая продуктовая библиотека шаблонов, прочитана ради доказательства родства фактора'
        )
        copied_into_experiment        = @(
            '35.ExperimentsV2/Experiments/E23Beautifier.cs — мера сходства JaccardDist, отбор по словарю библиотеки и выбор ближайшего шаблона: закрытые private static члены, вызвать извне нельзя, поэтому узкая копия в Program.cs',
            '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs — построение вектора Vectorize и хэш StableHash: закрыты, повторены в Program.cs ТОЛЬКО ради объяснения ответов и сверены с фактическим ответом продукта'
        )
        parallel_executor_untouched   = @(
            '06.VectorSearch/HnswIndex.cs, Tests/, experiments-v2/_runners/R29-AUDIT-R11-attempt-0001/ — область второго исполнителя; этим опытом не изменялись, файл указателя векторов только читался и собирался как зависимость'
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

    # An extract of those lines of the original on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $pin_specs = @(
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train('; why = 'ПИСАТЕЛЬ: единственный способ положить уроки в обучаемую память' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");'; why = 'ХОЛОДНАЯ ПАНЕЛЬ: пустую модель создать нечем, это и есть наблюдение NO_TRAINED_UNIT' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required.", "TRAINING_EXAMPLE_METADATA_REQUIRED");'; why = 'вчерашняя правка: неполные учебные строки отвергаются, поэтому набор подаёт все три списка непустыми' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'tokenizer.Train(trainingText, vocabSize: 320);'; why = 'словарь побайтового разборщика обучается на тех же восьми строках' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'PredicateIds = [.. example.PredicateIds],'; why = 'память берёт собственные копии меток: правка списка после обучения не меняет ответ' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'var hits = _index.Search(query, _k);'; why = 'ЧИТАТЕЛЬ: обычный ответ ищет ближайших соседей в обученном указателе' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'var best = hits[0];'; why = 'при числе соседей 1 ответ даёт ровно одна запомненная строка, голосования нет' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = '.Concat(bestExample.EvidenceIds)'; why = 'первым в ссылках на доказательства стоит опознаватель выбранного соседа: по нему сверяется объяснение' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'var slot = Math.Abs(token) % tokenTierWidth;'; why = 'ПОСТРОЕНИЕ ВЕКТОРА: счётчики токенов; порядок слов здесь теряется — это повторено в хозяине опыта для объяснения' },
        @{ file = '06.VectorSearch/HnswIndex.cs'; needle = 'return denom < 1e-9f ? 0f : dot / denom;'; why = 'МЕРА БЛИЗОСТИ: косинус; та же формула повторена в хозяине опыта для объяснения' },
        @{ file = '06.VectorSearch/HnswIndex.cs'; needle = 'return c != 0 ? c : a.id.CompareTo(b.id);'; why = 'ничья по близости разрешается внутренним номером, то есть порядком записи урока' },
        @{ file = '35.ExperimentsV2/Experiments/E23Beautifier.cs'; needle = 'private static readonly HashSet<int> TemplateVocab = new('; why = 'ФАКТОР ОПЫТА: словарь библиотеки, по которому продукт отбрасывает посторонние признаки' },
        @{ file = '35.ExperimentsV2/Experiments/E23Beautifier.cs'; needle = '.Where(p => TemplateVocab.Contains(p))'; why = 'ПЛЕЧО B: ровно эта строка продукта скопирована узко; плечо A — то же без неё' },
        @{ file = '35.ExperimentsV2/Experiments/E23Beautifier.cs'; needle = '.OrderBy(t => JaccardDist(tc.Predicates, t.Predicates))'; why = 'ВЫБОР ШАБЛОНА: устойчивая сортировка, при равных расстояниях первым остаётся шаблон, записанный в библиотеке раньше' },
        @{ file = '35.ExperimentsV2/Experiments/E23Beautifier.cs'; needle = 'return union == 0 ? 0 : 1.0 - (double)inter / union;'; why = 'МЕРА СХОДСТВА: Жаккар по МНОЖЕСТВАМ — именно здесь теряется порядок элементов шаблона' }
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
        copied_product_source = 'узкая копия закрытых членов: мера сходства и выбор шаблона из E23Beautifier.cs; построение вектора и хэш из KnnLogicalUnit.cs повторены только ради объяснения и сверены с фактическим ответом продукта'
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
    -ArgumentList @("$host_root/bin/Release/net9.0/P4401Experiment.dll") `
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
