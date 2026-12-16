# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry of the ninety-third experiment (passport P93-PRIMARY-01, subcase P93.1
# "Calibrating a score on a check set with an unchanged order of neighbours").
#
# The order is rigid, as the execution contract requires: first the exclusive
# claim, then a check that there is no terminal receipt, then an inventory of the sources
# with fingerprints BEFORE the first build and before the first call to the model, only then
# a build of its own owner in Release mode and one sequential run. After
# the run the inventory is taken again and compared with the first one. The terminal
# exit code of the run is returned.
#
# The limits of the passport: the build no longer than 600 seconds, the run no longer than 1200 seconds,
# all together no longer than 1800 seconds.
#
# -ResumeBuild is permitted only for a repeated build of an already claimed attempt
# that has not had a single launch of the executable file yet. It does not create
# a second claim and does not reissue a paid attempt.
#
# This script writes all files with a line feed without a carriage return. The exception
# is named honestly: the captured output streams of the build and of the run are written by the
# runtime itself, carriage returns in them are unavoidable.

param([switch]$ResumeBuild)
$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$repoRoot = 'C:/Projects/llm_mvp_core'
$resultRoot = Join-Path $taskRoot 'results/attempt-0001'
$clock = [Diagnostics.Stopwatch]::StartNew()
[IO.Directory]::CreateDirectory($resultRoot) | Out-Null

function Write-Lf([string]$path, [string]$text) {
    $normalized = $text -replace "`r`n", "`n" -replace "`r", "`n"
    [IO.File]::WriteAllText($path, $normalized, [Text.UTF8Encoding]::new($false))
}

# The inventory of one set of paths: the fingerprint, the size, the number of carriage returns and
# the state relative to the published tip. It is taken before and after the run.
function Get-SourceRows([string[]]$paths) {
    $rows = @()
    foreach ($rel in $paths) {
        $abs = Join-Path $repoRoot $rel
        if (!(Test-Path -LiteralPath $abs)) {
            $rows += [ordered]@{ path = $rel; state = 'файл отсутствует' }
            continue
        }
        $bytes = [IO.File]::ReadAllBytes($abs)
        $cr = 0
        foreach ($b in $bytes) { if ($b -eq 13) { $cr++ } }
        $gitState = (& git -C $repoRoot status --porcelain=v1 -- $rel)
        if ([string]::IsNullOrWhiteSpace($gitState)) { $state = 'совпадает с опубликованной вершиной' } else { $state = $gitState.Trim() }
        $rows += [ordered]@{
            path = $rel
            sha256 = (Get-FileHash -LiteralPath $abs -Algorithm SHA256).Hash.ToLower()
            bytes = $bytes.Length
            carriage_returns = $cr
            git_state = $state
        }
    }
    return $rows
}

# Step 1. The exclusive claim of this attempt.
$claimPath = Join-Path $resultRoot 'entry.claim'
if ($ResumeBuild) {
    if (!(Test-Path -LiteralPath $claimPath)) { throw 'ResumeBuild требует уже существующей заявки.' }
    if (Test-Path -LiteralPath (Join-Path $resultRoot 'runtime.claim')) {
        throw 'ResumeBuild запрещён: исполняемый файл этой попытки уже запускался.'
    }
    $old = Get-Content -Raw -LiteralPath (Join-Path $resultRoot 'entry-receipt.json') | ConvertFrom-Json
    if ($old.phase -ne 'BUILD_FAILED') { throw 'Нет неудавшейся подготовительной сборки для повтора.' }
} else {
    $claim = [IO.File]::Open($claimPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes("P93-PRIMARY-01 P93.1 orchestration-of-csharp-code; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
        $claim.Write($bytes)
    } finally { $claim.Dispose() }
}

# Step 2. The terminal receipt must be absent: a paid attempt is not reissued.
if (Test-Path -LiteralPath (Join-Path $resultRoot 'exit.json')) {
    throw 'Терминальный чек прогона уже существует; повторный запуск запрещён.'
}

$head = & git -C $repoRoot rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Не удалось прочитать вершину репозитория.' }
Write-Lf (Join-Path $resultRoot 'head.txt') ($head + "`n")

# Step 3. The inventory of the sources is written BEFORE the first build and before the first call to
# the model. This is the only proof of which exact bytes were measured.
# The inventory includes all files of the experiment that were read and all that were copied.
$sourcePaths = @(
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs',
    '21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs',
    '06.VectorSearch/HnswIndex.cs',
    '01.Tokenizer/BpeTokenizer.cs',
    '01.Tokenizer/RegexSplitter.cs',
    '00.Core/LogicalContracts.cs',
    '00.Core/OperationResult.cs',
    'docs/plans/replanning-possible-diffs/experimets/cards/P93-confidence-abstention.md',
    'docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md',
    'experiments-v2/RP01-MICRO/P9301/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9301/Program.cs',
    'experiments-v2/RP01-MICRO/P9301/src/PavIsotonicCalibrator.cs',
    'experiments-v2/RP01-MICRO/P9301/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9301/results/attempt-0001/prediction.json'
)
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_build = $true
    before_first_model_call = $true
    copy_origin = 'измеряются байты рабочего дерева, а не опубликованной вершины; состояние каждого файла относительно вершины указано в поле git_state'
    source = (Get-SourceRows $sourcePaths)
    copied_logic = @(
        [ordered]@{ copy = 'Program.cs: отображение полей урока в публичный учебный пример памяти'; origin = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; lines = '14-20'; note = 'дословно по полям записи LogicalKnnTrainingExample: ExampleId, Input, Output, PredicateIds, DomainTags, EvidenceIds. Три массива признаков переданы пустыми намеренно, чтобы правильный ответ не попал в вектор' },
        [ordered]@{ copy = 'Program.cs: вызов настоящего обучения единицы с явной политикой владения ответом'; origin = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; lines = '160-169'; note = 'дословно по порядку аргументов: имя, роль, тема обучения, уроки, выбор учебного текста, политика владения ответом, ширина вектора 64, число соседей 1, порог уверенности 0.70' },
        [ordered]@{ copy = 'Program.cs: сборка политики владения ответом'; origin = '21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs'; lines = '221'; note = 'KnnAnswerSnapshot.FromCopy; политика по умолчанию отказала бы, потому что типизированный ответ не относится к заведомо неизменяемым типам (там же строки 232-247)' },
        [ordered]@{ copy = 'Program.cs: конверт запроса к единице и флаги исполнения'; origin = '00.Core/LogicalContracts.cs'; lines = '15-67 и 70-77'; note = 'дословно по полям LogicalUnitRequest и значениям по умолчанию LogicalExecutionFlags; признаки предикатов в запрос не передаются' }
    )
    measured_product_classes_are_not_copied = 'KnnLogicalUnit, BpeTokenizer и HnswIndex исполняются как настоящий продуктовый код через ссылку на проект 21.AgentInfrastructure, потому что паспорт требует «Один native KnnLogicalUnit». Копией перенесена только последовательность вызовов.'
    experimental_change = [ordered]@{
        name = 'src/PavIsotonicCalibrator.cs: монотонная калибровка оценки уверенности поверх неизменного порядка соседей'
        is_product_code = $false
        rule_source = 'карточка P93-confidence-abstention.md, раздел P93-PRIMARY-01, строки 8 и 18; подслучай P93.1, строка 200'
        rule = 'плечо A истолковывает родную уверенность как вероятность правильного ответа напрямую; плечо B переводит её монотонной калибровкой, обученной только на восьми строках набора DEV, объединяя одинаковые оценки и прижимая значения вне обученного диапазона к ближайшей границе с отметкой выхода за пределы'
        single_differing_line = 'различается только истолкование одного числа: плечо A берёт уверенность как есть, плечо B берёт значение выученного блока калибровки. Указатель соседей, словарь кусочков слов, выбранный сосед, его ответ, порядок соседей и двенадцать входов совпадают'
    }
    ab_difference = 'двенадцать запросов выполняются РОВНО ОДИН РАЗ, и оба плеча читают один и тот же набор родных ответов. Поэтому точность ответов в плечах совпадает не по обещанию, а по построению; продуктовый код не копировался и не правился'
    learner_is_native = 'обучаются родной словарь кусочков слов (таблица слияний на восьми учебных входах, KnnLogicalUnit.cs строка 252) и родная память соседей (указатель и карта уроков, строки 255-282) — один вызов обучения, восемь уроков. Вторая обучаемая единица — новая калибровка на восьми строках набора DEV. Нейронных обновлений ноль по прямому замыслу паспорта: весов модели, LoRA и AdamW в этой единице нет'
    hidden_labels_not_given_to_ranker = 'правильные маршруты не передаются ни в вектор запроса, ни в признаки предикатов урока; набор TEST не участвует в обучении калибровки'
}
Write-Lf (Join-Path $resultRoot 'source-manifest.json') (($manifest | ConvertTo-Json -Depth 6) + "`n")

# Step 4. A build of only its own owner, limit 600 seconds by the passport.
$buildNumber = @(Get-ChildItem -LiteralPath $resultRoot -Filter 'build-*.stdout.log' -ErrorAction SilentlyContinue).Count + 1
$buildOut = Join-Path $resultRoot "build-$buildNumber.stdout.log"
$buildErr = Join-Path $resultRoot "build-$buildNumber.stderr.log"
$buildClock = [Diagnostics.Stopwatch]::StartNew()
$build = Start-Process -FilePath 'dotnet' -ArgumentList @('build', (Join-Path $taskRoot 'Experiment.csproj'), '-c', 'Release', '--nologo', '-v', 'minimal') -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr -PassThru
$buildPid = $build.Id
$buildStart = $build.StartTime.ToUniversalTime().ToString('O')
if (!$build.WaitForExit(600000)) {
    $build.Kill($true)
    $build.WaitForExit()
    $buildExit = 124
} else { $buildExit = $build.ExitCode }
$buildClock.Stop()
$buildRecord = @{phase = $(if ($buildExit -eq 0) { 'BUILD_COMPLETE' } else { 'BUILD_FAILED' }); pid = $buildPid; start_utc = $buildStart; exit_code = $buildExit; elapsed_seconds = $buildClock.Elapsed.TotalSeconds; resume_before_any_runtime = [bool]$ResumeBuild }
Write-Lf (Join-Path $resultRoot "build-$buildNumber.receipt.json") (($buildRecord | ConvertTo-Json) + "`n")
Write-Lf (Join-Path $resultRoot 'entry-receipt.json') (($buildRecord | ConvertTo-Json) + "`n")
if ($buildExit -ne 0) { Get-Content -LiteralPath $buildOut -Tail 60; Get-Content -LiteralPath $buildErr -Tail 20; exit $buildExit }

# Step 5. One sequential run, limit 1200 seconds by the passport.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9301Experiment.dll'), $resultRoot) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
$runtimePid = $runtime.Id
$runtimeStart = $runtime.StartTime.ToUniversalTime().ToString('O')
Write-Lf (Join-Path $resultRoot 'runtime-process.json') ((@{pid = $runtimePid; start_utc = $runtimeStart; attempt = 'attempt-0001'; deadline_seconds = 1200 } | ConvertTo-Json) + "`n")
if (!$runtime.WaitForExit(1200000)) {
    $runtime.Kill($true)
    $runtime.WaitForExit()
    $runtimeExit = 124
} else { $runtimeExit = $runtime.ExitCode }
$runClock.Stop()

# Step 6. A repeated inventory of the sources AFTER the run and a comparison with the first one.
$afterRows = Get-SourceRows $sourcePaths
$drift = @()
for ($i = 0; $i -lt $manifest.source.Count; $i++) {
    $a = $manifest.source[$i]
    $b = $afterRows[$i]
    if ($a.sha256 -ne $b.sha256) { $drift += [ordered]@{ path = $a.path; before = $a.sha256; after = $b.sha256 } }
}
$afterManifest = [ordered]@{
    checked_after_runtime = $true
    source = $afterRows
    changed_during_experiment = $drift
    verdict = $(if ($drift.Count -eq 0) { 'ни один источник опыта не изменился между описью до сборки и описью после прогона' } else { 'источник изменился во время опыта, см. changed_during_experiment' })
}
Write-Lf (Join-Path $resultRoot 'source-manifest-after.json') (($afterManifest | ConvertTo-Json -Depth 6) + "`n")

$receipt = @{phase = 'TERMINAL'; pid = $runtimePid; start_utc = $runtimeStart; exit_code = $runtimeExit; runtime_seconds = $runClock.Elapsed.TotalSeconds; entry_total_seconds = $clock.Elapsed.TotalSeconds; attempt = 'attempt-0001'; sources_changed_during_experiment = $drift.Count }
Write-Lf (Join-Path $resultRoot 'exit.json') (($receipt | ConvertTo-Json) + "`n")
Write-Lf (Join-Path $resultRoot 'entry-receipt.json') (($receipt | ConvertTo-Json) + "`n")
Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stdout.log')
if ($runtimeExit -ne 0) { Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stderr.log') -Tail 60 }
exit $runtimeExit
