# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
#
# The launcher of experiment P30-PRIMARY-01, subcase P30.1
# "a trainable mixing coefficient instead of a constant one".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) a file-by-file comparison of the product sources used with the design
#      design named by the passport, plus an extract of those lines of the original on
#      which the analysis relies, BEFORE the first fitting of the corpus;
#   4) a build of only this owner in Release mode;
#   5) one run of the built assembly with its exit code returned.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$design_pin  = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"
# The run log is written by the experiment owner ITSELF with its own file writer in UTF-8 without
# a byte order mark. Only an auxiliary transcript is saved through the console:
# the code page of the Windows console does not have to be UTF-8.
$console_transcript = "$result_root/console-transcript.log"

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
$claim_writer.WriteLine("experiment=P30-PRIMARY-01 subcase=P30.1")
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

# ── 3. Comparing the product sources with the design snapshot before the first fitting ──
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head

    # The first three files ARE EXECUTED directly by the project reference
    # 12.SemanticCompiler. The last two ARE COPIED into the experiment directory: the compared
    # factor lies exactly inside them.
    $executed_sources = @(
        '12.SemanticCompiler/Compression/FamilyCollapser.cs',
        '12.SemanticCompiler/Compression/SemanticNormalizer.cs',
        '12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs'
    )
    $copied_sources = @(
        '35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs',
        '35.ExperimentsV2/Experiments/E34HybridMatcher.cs'
    )
    $used_sources = $executed_sources + $copied_sources

    $rows = @()
    foreach ($relative in $used_sources) {
        $current_hash = (Get-FileHash -LiteralPath (Join-Path $repository $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
        $current_blob = (& git hash-object -- $relative).Trim()
        $snapshot_blob = (& git rev-parse "${design_pin}:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($snapshot_blob)) {
            $snapshot_blob = 'ОТСУТСТВУЕТ В СНИМКЕ'
        } else {
            $snapshot_blob = $snapshot_blob.Trim()
        }
        $rows += [ordered]@{
            path              = $relative
            role              = if ($executed_sources -contains $relative) { 'исполняется из продукта напрямую' } else { 'скопирован в каталог опыта' }
            current_sha256    = $current_hash
            current_git_blob  = $current_blob
            snapshot_git_blob = $snapshot_blob
            same_as_snapshot  = ($snapshot_blob -eq $current_blob)
        }
    }

    # The wrapper @(...) is mandatory: without it a single result of the filter is the line
    # dictionary itself, and its .Count returns the number of FIELDS and not the number of files.
    $same = @($rows | Where-Object { $_.same_as_snapshot }).Count
    $different = @($rows | Where-Object { -not $_.same_as_snapshot }).Count
    $comparison = [ordered]@{
        designed_source_snapshot    = $design_pin
        actual_head                 = $head
        taken_before_first_training = $true
        compared_count              = $rows.Count
        same_count                  = $same
        differing_count             = $different
        comparison_method           = 'идентификатор содержимого Git (git hash-object против git rev-parse <снимок>:<путь>) — он не зависит от переводов строк рабочего каталога'
        executed_in_this_run        = $executed_sources
        copied_into_experiment      = $copied_sources
        differing_files_note        = 'разбор каждого расхождения — в русском отчёте report.md, раздел «Граница вывода»'
        files                       = $rows
    }
    Write-LfText -Path "$result_root/source-snapshot-compare.json" -Text ($comparison | ConvertTo-Json -Depth 6)
    Write-Host "сверка со снимком дизайна: совпало $same из $($rows.Count), разошлось $different"

    # An extract of those lines of the original on which the analysis of the experiment relies.
    # This is reading the source; these files themselves do not change at that.
    $pin_sets = @(
        @{
            file = '35.ExperimentsV2/Experiments/E34HybridMatcher.cs'
            pins = @(
                @{ line = 108; why = 'единственное место, где коэффициент смеси вообще читается: доля словесной оценки' },
                @{ line = 109; why = 'оставшаяся доля достаётся совпадению смысловых меток; при равных составляющих сумма перестаёт зависеть от коэффициента' },
                @{ line = 110; why = 'сортировка по убыванию устойчивая, поэтому равные оценки решает порядок появления кандидата' },
                @{ line = 121; why = 'начальное значение подбираемого коэффициента равно 0,5 — ровно тому, что проверяет контрольная рука' },
                @{ line = 122; why = 'начальный счёт попаданий 0: любое значение с одним попаданием уже побеждает начальное 0,5' },
                @{ line = 123; why = 'ряд значений строится накоплением шага 0,1 в числе с плавающей точкой' },
                @{ line = 131; why = 'СТРОГОЕ сравнение: при равенстве попаданий остаётся первое, то есть меньшее значение ряда' },
                @{ line = 89;  why = 'при пустом словесном поиске максимум подменяется единицей, и деления на ноль не происходит' },
                @{ line = 101; why = 'смысловая составляющая эпизода — наибольшее совпадение среди его обучающих строк' },
                @{ line = 138; why = 'две пустые метки считаются полным совпадением 1,0 — край, который стоит знать' }
            )
        },
        @{
            file = '35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs'
            pins = @(
                @{ line = 26; why = 'длина текста эпизода копится по всем его обучающим строкам: эпизод с четырьмя строками получает штраф за длину' },
                @{ line = 33; why = 'средняя длина текста эпизода — выученная величина, от неё зависит штраф' },
                @{ line = 41; why = 'при пустом указателе поиск возвращает пустой список: это и есть состояние до обучения' },
                @{ line = 47; why = 'редкое слово получает больший вес' }
            )
        },
        @{
            file = '12.SemanticCompiler/Compression/SemanticNormalizer.cs'
            pins = @(
                @{ line = 16; why = 'разбиение по всему, что не буква: цифры из обозначений файлов исчезают, поэтому обозначения в наборе буквенные' },
                @{ line = 22; why = 'слова короче двух букв выбрасываются' }
            )
        },
        @{
            file = '12.SemanticCompiler/Compression/FamilyCollapser.cs'
            pins = @(
                @{ line = 19; why = 'текст режется только по пробелу, без разбора языка' },
                @{ line = 22; why = 'каждое слово сначала теряет окончание, затем сводится к семейству действий' }
            )
        }
    )

    $pin_docs = @()
    foreach ($set in $pin_sets) {
        $file_path = Join-Path $repository $set.file
        $file_lines = Get-Content -LiteralPath $file_path
        $pin_rows = @()
        foreach ($pin in $set.pins) {
            $pin_rows += [ordered]@{
                line = $pin.line
                text = $file_lines[$pin.line - 1].Trim()
                why  = $pin.why
            }
        }
        $pin_docs += [ordered]@{
            file         = $set.file
            total_lines  = $file_lines.Count
            pinned_lines = $pin_rows
        }
    }
    $pin_doc = [ordered]@{
        established_by = 'чтение исходников назначенных файлов до первой подгонки корпуса'
        note           = 'первые два файла скопированы в каталог опыта, последние два исполняются из продукта напрямую'
        files          = $pin_docs
    }
    Write-LfText -Path "$result_root/product-source-pins.json" -Text ($pin_doc | ConvertTo-Json -Depth 8)
    Write-Host "выписаны опорные строки исходного кода: $(($pin_docs | ForEach-Object { $_.pinned_lines.Count } | Measure-Object -Sum).Sum)"

    # The fingerprints of the files of the experiment owner itself.
    $own_files = @(
        'experiments-v2/RP01-MICRO/P3001/Experiment.csproj',
        'experiments-v2/RP01-MICRO/P3001/Program.cs',
        'experiments-v2/RP01-MICRO/P3001/Run-Experiment.ps1',
        'experiments-v2/RP01-MICRO/P3001/src/Bm25EpisodeMatcherCopy.cs',
        'experiments-v2/RP01-MICRO/P3001/src/HybridFusionCopy.cs'
    )
    $own_rows = @()
    foreach ($relative in $own_files) {
        $own_rows += [ordered]@{
            path   = $relative
            sha256 = (Get-FileHash -LiteralPath (Join-Path $repository $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    Write-LfText -Path "$result_root/source-hashes.json" -Text (([ordered]@{
        host_files   = $own_rows
        head         = $head
        taken_before = 'первой подгонки корпуса'
    }) | ConvertTo-Json -Depth 5)
}
finally {
    Pop-Location
}

# ── 4. A build of only this experiment owner ──────────────────────────────────
Write-Host 'сборка хозяина опыта в режиме Release'
$build_started = Get-Date
$build_output = & dotnet build "$host_root/Experiment.csproj" -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $build_log -Text (($build_output | ForEach-Object { "$_" }) -join "`n")
$build_seconds = ((Get-Date) - $build_started).TotalSeconds
Write-Host "сборка завершена за $([math]::Round($build_seconds, 1)) с, код выхода $build_code"
if ($build_code -ne 0) {
    # Up to this line only the claim, the check of the acceptance document and
    # the comparison of the sources were performed: not a single fitting of the corpus and not a single reading.
    # Therefore a failed build is NOT a spent attempt of the experiment, and
    # the claim created by this same call is released.
    $released = [ordered]@{
        released_utc       = [DateTime]::UtcNow.ToString('o')
        reason             = 'сборка не прошла до любой подгонки корпуса и любого считывания'
        build_exit_code    = $build_code
        training_performed = 0
        readouts           = 0
        pid                = $PID
    }
    Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
    Remove-Item -LiteralPath $claim_path -Force
    Write-Host 'ОСТАНОВКА: сборка не прошла; прогон не выполняется, заявка освобождена до любого обучения'
    exit 7
}

# ── 5. One run of the built assembly ──────────────────────────────────────────
Write-Host 'прогон опыта'
$run_started = Get-Date
$run_output = & dotnet "$host_root/bin/Release/net9.0/P3001Experiment.dll" 2>&1
$run_code = $LASTEXITCODE
$run_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $console_transcript -Text (($run_output | ForEach-Object { "$_" }) -join "`n")
$run_seconds = ((Get-Date) - $run_started).TotalSeconds
Write-Host "прогон завершён за $([math]::Round($run_seconds, 1)) с, код выхода $run_code"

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
