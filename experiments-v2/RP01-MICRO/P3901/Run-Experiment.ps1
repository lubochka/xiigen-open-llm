# The launcher of experiment P39-PRIMARY-01, subcase P39.1, the check profile D08
# "can a real trained unit answer instead of an answer about the order of actions that an oracle
# substituted, and does its answer depend on what it was taught".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) bringing the owner's own files to UTF-8 without a byte order mark and
#      only LF, BEFORE the build, and checking the result by reading the bytes;
#   4) a comparison of the executed product files immediately before the run:
#      the fingerprint of every file, the tip of the branch and the match with the design snapshot
#      of the passport. The same comparison is repeated once more already inside the worker process,
#      before the first lesson;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned; the ordinary output,
#      the error output and the return code are saved alongside and at once brought to
#      an encoding without carriage return characters.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3901'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$design_pin  = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = '8bcf05756e606a31f1baa460aaa88f4928958d3b'

# The fingerprints of the product files at the moment of the FIRST reading, before the experiment owner
# was written. The state right before the build is compared with them.
$first_read_pins = [ordered]@{
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'              = '4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093'
    '00.Core/LogicalContracts.cs'                                   = '6c8b7ffa76b32fecaa79c6cbff6c78536447b9696d02a9e32b01859ced948eba'
    '01.Tokenizer/BpeTokenizer.cs'                                  = '1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b'
    '06.VectorSearch/HnswIndex.cs'                                  = '9f8120400ff4ff72d4fa03ab03d49752da91be1c4b0d53df5964efdb6a162582'
    '35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs'       = '6fbfacdc0b1f1e08ddd660aa38bfff90ddc388cd5e25f3567619ec004a43091c'
    '35.ExperimentsV2/Experiments/E51BDynamicFlowMiniE2E.cs'        = '0ae7f8322351db0f45917163130963e5d4c7b40de9b28d071489427a67525874'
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
# LF, without trailing spaces, from the first write and not after the event.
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
$claim_writer.WriteLine("experiment=P39-PRIMARY-01 subcase=P39.1 profile=D08")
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
# The writing tool in this environment tends to put Windows line endings, so
# the files are brought to the common rule of the repository BEFORE the build and not after the event.
$own_files = @(
    'experiments-v2/RP01-MICRO/P3901/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P3901/Program.cs',
    'experiments-v2/RP01-MICRO/P3901/src/P3901Fixtures.cs',
    'experiments-v2/RP01-MICRO/P3901/src/P3901OutputSuppliers.cs',
    'experiments-v2/RP01-MICRO/P3901/Run-Experiment.ps1'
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

        $snapshot_blob = (& git rev-parse "${design_pin}:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($snapshot_blob)) {
            $snapshot_blob = 'ОТСУТСТВУЕТ В СНИМКЕ'
        } else {
            $snapshot_blob = $snapshot_blob.Trim()
        }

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
            design_snapshot_git_blob   = $snapshot_blob
            same_as_design_snapshot    = ($snapshot_blob -eq $blob)
        }
    }

    $reconciliation = [ordered]@{
        taken_at                      = 'непосредственно перед сборкой и прогоном, до первого урока'
        why                           = 'результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель'
        head_at_run                   = $head
        head_at_first_read            = $first_read_head
        head_changed_since_first_read = ($head -ne $first_read_head)
        design_snapshot               = $design_pin
        measured_mechanism_version    = 'блок ближайших соседей в ПОЧИНЕННОЙ 29.10.2026 редакции, коммит 719d7ac6ef; снимок дизайна паспорта старше этой починки, поэтому расхождение со снимком у этого файла ожидаемо и является предметом опыта'
        all_files_same_as_first_read  = $all_pins_match
        files                         = $rows
        executed_from_product         = @(
            '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs — проверяемая обучаемая единица, плечо B',
            '00.Core/LogicalContracts.cs — договоры запроса и ответа обычного блока',
            '01.Tokenizer/BpeTokenizer.cs — разборщик текста, обучается внутри подгонки памяти',
            '06.VectorSearch/HnswIndex.cs — указатель ближайших соседей, строится внутри подгонки памяти',
            '35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs — запись хода исторического опыта и исторический приём подстановки оракулом'
        )
        copied_into_experiment        = @(
            'ни одной строки продуктового алгоритма не скопировано: все продуктовые механизмы подключены ссылкой на проект'
        )
        encoding_check                = $encoding_rows
    }
    Write-LfText -Path "$result_root/product-source-reconciliation.json" -Text ($reconciliation | ConvertTo-Json -Depth 8)
    Write-Host "сверка перед прогоном: вершина ветки $head"
    Write-Host "сверка перед прогоном: все продуктовые файлы совпали с первым чтением — $all_pins_match"

    if (-not $all_pins_match) {
        Write-Host 'ОСТАНОВКА: продуктовый исходник изменился за время подготовки'
        $released = [ordered]@{
            released_utc      = [DateTime]::UtcNow.ToString('o')
            reason            = 'сверка перед сборкой показала другое содержимое продуктового файла; ни одного урока и ни одного обращения к механизму не выполнено'
            lessons_presented = 0
            calls             = 0
            pid               = $PID
        }
        Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
        Remove-Item -LiteralPath $claim_path -Force
        exit 8
    }

    # An extract of those lines of the originals on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $pin_specs = @(
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>'; why = 'разрешённый уровень иерархии обучения: единица объявлена как ILogicalUnit<TInput,TOutput>' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'private readonly Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> _examples'; why = 'обучаемая память единицы — закрытый словарь учебных строк' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train('; why = 'писатель памяти: настоящая подгонка памяти и обучение словаря разборщика' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'tokenizer.Train(trainingText, vocabSize: 320)'; why = 'словарь побайтового разборщика 320 на обучающем наборе, как назначено паспортом' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required."'; why = 'ПОЧИНКА 29.10.2026, следствие первое: неполная учебная строка отвергается до подготовки разборщика и указателя соседей' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'PredicateIds = [.. example.PredicateIds],'; why = 'ПОЧИНКА 29.10.2026, следствие второе: память берёт собственные копии списков признаков на приёме' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = '[.. bestExample.PredicateIds],'; why = 'ПОЧИНКА 29.10.2026, следствие третье: ответ отдаёт собственные копии списков признаков наружу' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'bestExample.Output,'; why = 'ОТКРЫТЫЙ ПУНКТ: само значение ответа отдаётся наружу как есть; владение изменяемым значением починкой не закрыто' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("At least one training example is required."'; why = 'почему холодного экземпляра нет: пустую модель этот договор не создаёт' },
        @{ file = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; needle = 'var tokenTierWidth = Math.Max(1, dimensions / 2);'; why = 'представление входа: половина вектора — счётчики кусочков текста; порядок слов в такой сумме не сохраняется' },
        @{ file = '35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs'; needle = 'var produced = best.RequiredPredicates.Distinct().ToArray();'; why = 'ИСТОРИЧЕСКИЙ ПРИЁМ ПЛЕЧА A: ответ не вырабатывается, а копируется из поля требуемого ответа' },
        @{ file = '35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs'; needle = 'public sealed record Trace('; why = 'запись хода исторического опыта, которую заполняет общий экспериментальный переходник' },
        @{ file = '35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs'; needle = 'return required.Length == 0 ? 1.0 : required.Count(p.Contains) / (double)required.Length;'; why = 'историческая формула доли требуемых элементов: она слепа к порядку, поэтому точность порядка считается отдельно' },
        @{ file = '00.Core/LogicalContracts.cs'; needle = 'public sealed record LogicalUnitResult<TOutput>('; why = 'договор ответа: значение, уверенность, признаки, доменные метки и ссылки на доказательства' }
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
        established_by = 'чтение исполняемых исходников непосредственно перед прогоном, до первого урока'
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
        taken_before          = 'сборки и первого урока, после приведения кодировки'
        copied_product_lines  = 0
        copied_product_source = 'узких копий продуктового кода в этом опыте нет: все механизмы подключены ссылкой на проект'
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
    # bringing the encoding in order and the comparison of the sources were performed: not a single lesson and not a single
    # call to the mechanism. Therefore a failed build is NOT
    # a spent attempt of the experiment, and the claim is released.
    $released = [ordered]@{
        released_utc      = [DateTime]::UtcNow.ToString('o')
        reason            = 'сборка не прошла до любого урока и любого обращения к механизму'
        build_exit_code   = $build_code
        lessons_presented = 0
        calls             = 0
        pid               = $PID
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
    -ArgumentList @("$host_root/bin/Release/net9.0/P3901Experiment.dll") `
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
