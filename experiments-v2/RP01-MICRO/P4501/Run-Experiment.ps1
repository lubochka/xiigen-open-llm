# The launcher of experiment P45-PRIMARY-01, subcase P45.1, the check profile D04
# "does the rearrangement of the parts of an answer read the trained translation memory".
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
# of actual calls to the flow, of lessons and of probes of the rearrangement place with the
# expected one and returns code 9 on any mismatch or zero. The common
# helper experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1
# is not applicable here: it guards runs where the test platform selects the checks,
# while here there is no selection of checks at all: one console owner of the experiment is launched.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4501'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = 'c5f2a7614b6dc77e1a138e73f600f73bb991c447'

# The fingerprints of the product files at the moment of the FIRST reading, before the experiment owner
# was written. The state right before the build is compared with them.
$first_read_pins = [ordered]@{
    '27.TranslationDomain/TranslationTrainedUnits.cs'       = '082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b'
    '27.TranslationDomain/TranslationMachine.cs'            = '4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c'
    '27.TranslationDomain/TranslationUnitContracts.cs'      = '3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5'
    '27.TranslationDomain/TranslationSemanticTokenizer.cs'  = '2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7'
    '27.TranslationDomain/TranslationRoutingFlow.cs'        = '9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f'
    '27.TranslationDomain/TranslationDirectionAdapters.cs'  = '48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33'
    '27.TranslationDomain/TranslationCheckpointContracts.cs' = '4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f'
    '27.TranslationDomain/TranslationMemorySourceLaw.cs'    = 'd1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae'
    '35.ExperimentsV2/Experiments/E27PatternReorderer.cs'   = 'f9dad1698dc7bd948f1bedb40e7b73e1b35c0aeefb9654e4071237f5ed2f558a'
    '35.ExperimentsV2/Infrastructure/PatternReorderer.cs'   = '6848f50954564621d9b942f5734ef31f54414236a4a354f2aa7032d4f639cb4f'
    '12.SemanticCompiler/Translation/PatternClassifier.cs'  = '7ea17669199561586a58bd946df9e16b0e8e55f52ce6ddba321439f5765461f0'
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
$claim_writer.WriteLine("experiment=P45-PRIMARY-01 subcase=P45.1 profile=D04")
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
    'experiments-v2/RP01-MICRO/P4501/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P4501/Program.cs',
    'experiments-v2/RP01-MICRO/P4501/Run-Experiment.ps1'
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
            '27.TranslationDomain/TranslationMachine.cs — обучение TrainStructuredBatchAsync, снимок SaveCheckpointAsync, загрузка LoadCheckpointAsync, обычный потребитель GetOrchestratorAsync',
            '27.TranslationDomain/TranslationTrainedUnits.cs — обучаемая исполнительная единица ExecutorUnit и её четыре словаря; память соседей TranslationKnnStore',
            '27.TranslationDomain/TranslationSemanticTokenizer.cs — родной разборщик: только он даёт образец строя предложения для плеча B',
            '27.TranslationDomain/TranslationRoutingFlow.cs и TranslationDirectionAdapters.cs — поток маршрутизации и штатный запасной переходник',
            '35.ExperimentsV2/Infrastructure/PatternReorderer.cs — правила исторического переставителя: это и есть плечо B',
            '12.SemanticCompiler/Translation/PatternClassifier.cs — числовые обозначения строя предложения'
        )
        copied_into_experiment        = @(
            '27.TranslationDomain/TranslationTrainedUnits.cs — место сборки ответа ExecutorUnit.Execute и сама перестановка ApplyE27Reorder: закрытые члены, вызвать извне и подменить в них один шаг нельзя, поэтому узкая копия в Program.cs с полным заголовком',
            '27.TranslationDomain/TranslationDirectionAdapters.cs — внутренний переходник обученного направления TrainedTranslationAdapter: объявлен internal и жёстко сшит с закрытым ExecutorUnit'
        )
        copy_fidelity_control         = 'верность копии доказывается сверхбюджетным контролем: тот же копированный путь с ПРОДУКТОВОЙ перестановкой обязан дать ровно те же восемь ответов, что и неизменённый продукт'
        parallel_executor_untouched   = @(
            '06.VectorSearch/HnswIndex.cs, Tests/, experiments-v2/_runners/R29-FOLLOWUP-HNSW-OWNERSHIP-attempt-0001/ — область второго исполнителя; этим опытом не читались и не изменялись'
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
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'private static void ApplyE27Reorder(List<string> parts, IReadOnlyList<SemanticToken> tokens)'; why = 'ПЛЕЧО A: сама запасная перестановка. Метод СТАТИЧЕСКИЙ — у него нет доступа ни к одному обученному словарю единицы' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'if (a == SemanticConcept.VALIDATE_CHECK && b == SemanticConcept.NULL_LITERAL)'; why = 'единственное условие перестановки: оно читает ПОНЯТИЯ ИСТОЧНИКА, а не обученную память' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'ApplyE27Reorder(parts, tokens.Tokens);'; why = 'МЕСТО СБОРКИ ОТВЕТА: сюда ставится плечо B' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain)'; why = 'метод сборки ответа целиком; его порядок шагов решает, дойдёт ли дело до перестановки' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'if (_exactSourceMap.TryGetValue(normalizedSource, out var exactTranslation))'; why = 'ЧИТАТЕЛЬ ОБУЧЕННОЙ ПАМЯТИ №1: словарь точных соответствий источника отвечает ПЕРВЫМ, до перестановки' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = 'TrySelectKnnCandidate(tokens, EnRuOrdinaryKnnMinimumSourceSimilarity, out var ordinaryKnnCandidate)'; why = 'ЧИТАТЕЛЬ ОБУЧЕННОЙ ПАМЯТИ №2: память соседей тоже отвечает ДО перестановки' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = '_knnStore.AddPair(example.SemanticSignature, input.SourceText, chosen.Text);'; why = 'ПИСАТЕЛЬ: урок кладёт пару в память соседей' },
        @{ file = '27.TranslationDomain/TranslationTrainedUnits.cs'; needle = '_exactSourceMap[exactSourceKey] = chosen.Text;'; why = 'ПИСАТЕЛЬ: урок кладёт точное соответствие источника' },
        @{ file = '27.TranslationDomain/TranslationSemanticTokenizer.cs'; needle = 'private static SentencePattern ClassifyPattern(TranslationPos[] seq)'; why = 'РОДНОЙ РАЗБОРЩИК: только отсюда плечо B берёт образец строя предложения' },
        @{ file = '27.TranslationDomain/TranslationSemanticTokenizer.cs'; needle = 'return (TranslationPos.NOUN, clean);'; why = 'для английского источника разборщик помечает ВСЕ слова существительными: глагол он не находит' },
        @{ file = '27.TranslationDomain/TranslationMachine.cs'; needle = 'trainer.TrainOnExample(example);'; why = 'ПИСАТЕЛЬ ВЕРХНЕГО УРОВНЯ: партия уроков разводится по обучаемым единицам' },
        @{ file = '27.TranslationDomain/TranslationMachine.cs'; needle = 'public async Task<OperationResult<LearningMachineExport>> SaveCheckpointAsync('; why = 'настоящее сохранение обученного состояния: им создаются равные плечи' },
        @{ file = '27.TranslationDomain/TranslationMachine.cs'; needle = 'public static async Task<OperationResult<TranslationMachineLoadResult>> LoadCheckpointAsync('; why = 'настоящая загрузка обученного состояния: вторая половина пары' },
        @{ file = '27.TranslationDomain/TranslationMachine.cs'; needle = 'CheckpointRef: $"{MachineId}/{_currentVersion}/checkpoint",'; why = 'ВЫВОЗ: ссылка на снимок — собранная строка, файла по ней нет. Сорок второй опыт измерил, что пара вывоза и ввоза переносит 0 записей памяти; повторно это не измеряется' },
        @{ file = '27.TranslationDomain/TranslationDirectionAdapters.cs'; needle = 'if (candidate.Confidence >= 0.5 && (verification.Pass || (phraseMapCandidate && candidate.Confidence >= 0.85)))'; why = 'ПОРОГ: ответ исполнительной единицы с уверенностью 0,49 отбрасывается и заменяется штатным запасным' },
        @{ file = '35.ExperimentsV2/Infrastructure/PatternReorderer.cs'; needle = 'public static List<TaggedWord> Reorder(List<TaggedWord> words, int sourcePattern)'; why = 'ПЛЕЧО B: вход правил исторического переставителя' },
        @{ file = '35.ExperimentsV2/Infrastructure/PatternReorderer.cs'; needle = '[SentencePatternClassifier.SVO] = words => words,'; why = 'правило для строя «подлежащее-сказуемое-дополнение» — тождественное: порядок не меняется' },
        @{ file = '35.ExperimentsV2/Experiments/E27PatternReorderer.cs'; needle = 'var reordered = PatternReorderer.Reorder(tc.InputWords.ToList(), tc.SourcePattern);'; why = 'исторический опыт E27 вызывает ровно эти правила — родство фактора с источником карточки' },
        @{ file = '12.SemanticCompiler/Translation/PatternClassifier.cs'; needle = 'public const int SVO          = 0;'; why = 'числовые обозначения строя, которыми пользуется исторический переставитель' }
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
        copied_product_source = 'узкая копия закрытых членов: место сборки ответа ExecutorUnit.Execute вместе с перестановкой ApplyE27Reorder и внутренний переходник обученного направления TrainedTranslationAdapter. Полный заголовок копии с перечнем перенесённого и неперенесённого — в Program.cs'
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
    -ArgumentList @("$host_root/bin/Release/net9.0/P4501Experiment.dll") `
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
