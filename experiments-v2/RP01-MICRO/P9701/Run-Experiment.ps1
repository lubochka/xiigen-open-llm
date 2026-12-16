# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry point of the ninety-seventh experiment (passport P97-PRIMARY-01, the subcase
# "updating a relation of higher orders", P97.1 in the card; the check profile
# "the sequence of actions of a unit and a flow", the subject of the training is orchestration).
#
# The order is rigid, as the execution contract of experiments requires: first the exclusive
# claim of the attempt, then a check that there is no terminal receipt, then an inventory
# of the fingerprints of all files read and created, BEFORE the first build and before the first
# call to the trainable memory, only then a build of the owner in release mode and
# one sequential run. After the run the inventory is taken again and
# compared with the first one. The terminal exit code of the run is returned.
#
# The limits of the passport: the build no longer than 600 seconds, the run no longer than 1200 seconds,
# all together no longer than 1800 seconds. The deadline is an emergency bound and not permission
# to reduce the assigned data.
#
# The key -ResumeBuild is permitted only for a repeated build of an already claimed attempt
# that has not had a single launch of the executable file yet. It does not create
# a second claim and does not reissue an attempt that took place.
#
# This script writes all files with a line feed without a carriage return. The exception
# is named honestly: the captured output streams of the build and of the run are written by the runtime itself,
# carriage returns in them are unavoidable.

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
        $bytes = [Text.Encoding]::UTF8.GetBytes("P97-PRIMARY-01 learned-graph-order higher-order-relation-update; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
        $claim.Write($bytes)
    } finally { $claim.Dispose() }
}

# Step 2. The terminal receipt must be absent: an attempt that took place is not reissued.
if (Test-Path -LiteralPath (Join-Path $resultRoot 'exit.json')) {
    throw 'Терминальный чек прогона уже существует; повторный запуск запрещён.'
}

$head = & git -C $repoRoot rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Не удалось прочитать вершину репозитория.' }
Write-Lf (Join-Path $resultRoot 'head.txt') ($head + "`n")

# Step 3. The inventory of the sources is written BEFORE the first build and before the first call to
# the trainable memory. This is the only proof of which exact bytes
# were measured. The inventory includes all files of the experiment that were read and all that were created.
$sourcePaths = @(
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs',
    '21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs',
    '21.AgentInfrastructure/Logical/LogicalUnitDynamicGraphNode.cs',
    '00.Core/DynamicGraphContracts.cs',
    '00.Core/DynamicGraphValidation.cs',
    '00.Core/LogicalContracts.cs',
    '00.Core/OperationResult.cs',
    '06.VectorSearch/HnswIndex.cs',
    '01.Tokenizer/BpeTokenizer.cs',
    '01.Tokenizer/RegexSplitter.cs',
    'docs/plans/replanning-possible-diffs/experimets/cards/P97-learned-graph-order.md',
    'docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md',
    'docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md',
    'docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md',
    'experiments-v2/RP01-MICRO/P9701/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9701/Program.cs',
    'experiments-v2/RP01-MICRO/P9701/src/MotifGraphOrderLogic.cs',
    'experiments-v2/RP01-MICRO/P9701/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9701/results/attempt-0001/prediction.md'
)
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_build = $true
    before_first_model_call = $true
    copy_origin = 'измеряются байты рабочего дерева, а не опубликованной вершины; состояние каждого файла относительно вершины указано в поле git_state'
    copied_logic = @(
        [ordered]@{ copy = 'Program.cs: отображение строки набора в публичный учебный пример памяти'; origin = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; lines = '14-20'; note = 'дословно по полям записи LogicalKnnTrainingExample: ExampleId, Input, Output, PredicateIds, DomainTags, EvidenceIds. В плечах паспорта три массива признаков переданы пустыми намеренно, чтобы правильный ответ не попал в вектор урока; в плече с исправлением признаками переданы постоянные подписи мотивов, одинаковые у обоих классов задач' },
        [ordered]@{ copy = 'Program.cs: вызов настоящего обучения памяти через перегрузку с явной политикой владения ответом'; origin = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; lines = '160-169'; note = 'дословно по порядку аргументов: имя, роль, тема обучения, уроки, выбор учебного текста, политика владения ответом, ширина вектора 64, число соседей 1, порог уверенности 0,70. Политика передана явно, потому что ответ — запись с массивом внутри, а разрешитель по умолчанию признаёт заведомо неизменяемыми только строку, перечисление, простые типы и закрытый перечень семи типов значений (IKnnAnswerSnapshot.cs строки 195-204 и 267-296); сам этот отказ отдельно измерен в опыте' },
        [ordered]@{ copy = 'Program.cs: способ обучения словаря кусочков слов для словаря-двойника'; origin = '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs'; lines = '250-252'; note = 'дословно: единый учебный текст из учебных текстов уроков через перевод строки среды, объём словаря 320. Двойник нужен только чтобы доказать, что разбор текста в токены обучением не является; измеряемый словарь внутри памяти остаётся настоящим и закрытым' },
        [ordered]@{ copy = 'src/MotifGraphOrderLogic.cs: конверт запроса к единице и значения флагов исполнения по умолчанию'; origin = '00.Core/LogicalContracts.cs'; lines = '70-77 и 48-66'; note = 'дословно по полям LogicalUnitRequest и LogicalFlowRequest; порог уверенности включён значением по умолчанию UseConfidenceFloor = true (строка 51)' },
        [ordered]@{ copy = 'src/MotifGraphOrderLogic.cs: паспорт узла графа и проекция кандидата'; origin = '00.Core/DynamicGraphContracts.cs'; lines = '31-41 и 44-67'; note = 'дословно по полям DynamicGraphNodeDescriptor и GraphNodeCandidate; роль объявлена диагностической, потому что признак обученности в продукте требует опубликованной контрольной точки (DynamicGraphValidation.cs строки 115-125), а у обычной памяти соседей точки сохранения нет (IKnnAnswerSnapshot.cs строки 50-56)' }
    )
    measured_product_classes_are_not_copied = 'KnnLogicalUnit, LogicalUnitDynamicGraphNode, DynamicGraphValidation, BpeTokenizer и HnswIndex исполняются как настоящий продуктовый код через ссылку на проект 21.AgentInfrastructure, потому что паспорт требует «Native KnnLogicalUnit.Train/ExecuteAsync», «typed LogicalUnitDynamicGraphNode» и «ILogicalFlow». Копией перенесена только последовательность вызовов, у каждой копии указаны файл и строки источника. Закрытый расчёт вектора продукта вызывается через отражение, а не копируется.'
    experimental_change = [ordered]@{
        name = 'src/MotifGraphOrderLogic.cs: экспериментальный поток обучаемой композиции графа высших порядков'
        is_product_code = $false
        rule_source = 'карточка P97-learned-graph-order.md, раздел P97-PRIMARY-01, строки 6-26; подслучай P97.1, строки 198-200; профиль проверки D08, строки 226-238'
        rule = 'плечо A исполняет граф в порядке мотивов из начального обученного состояния (оба класса задач — «сначала сохранить»); плечо B исполняет тот же граф в порядке из состояния после одной обратной связи (класс «нормализовать до сохранения» — «сначала преобразовать»); плечо «B после исправления» хранит то же отношение, что B, но постоянные канонические подписи мотивов перенесены из текста запроса в признаковый уровень вектора'
        single_differing_line = 'между плечами A и B различается ровно содержимое карты уроков обученной памяти: ответ одной строки набора. Уроки, учебный текст, ширина вектора, число соседей, порог уверенности, реализации единиц, топология графа, панель и жёсткая проверка законности совпадают'
        third_arm_authority = 'третье плечо выполнено сверх бюджета карточки по прямому приказу владельца «сделай исправление того, что опыт нашёл, и измерь снова»; оно посчитано отдельной названной группой и в бюджет двух плеч паспорта не включено'
    }
    ab_difference = 'вектор урока строится из учебного текста и признаков урока и ответа вовсе не видит (KnnLogicalUnit.cs строки 454-488), поэтому выбор учебного текста у начального состояния и у состояния после обратной связи одинаков, и единственным различающимся носителем обученного состояния обязана оказаться карта уроков; это доказывается тремя отдельными отпечатками состояния, а не обещанием'
    learner_is_native = 'обучаются родной словарь кусочков слов (таблица слияний на учебном тексте, KnnLogicalUnit.cs строка 252) и родная память соседей (указатель соседей и карта уроков, строки 255-282). Три настоящих приёма обучения по две строки каждый: начальное состояние, состояние после обратной связи и состояние плеча с исправлением. Нейронных обновлений ноль по устройству единицы: весов модели, низкоранговых надстроек и оптимизатора в ней нет'
    parse_is_not_free_reading = 'предупреждение о скрытом обучении внутри разбора исходного кода проверено и к этой цепочке не относится: разбора исходного кода и установки грамматического фильтра в пути нет. Обучение словаря кусочков слов происходит ВНУТРИ вызова обучения памяти (строка 252) и посчитано обучением, а не подготовкой входов. Разбор текста в токены (BpeTokenizer.cs строки 125-136, вызывается из KnnLogicalUnit.cs строка 463) только читает таблицу слияний, и это доказывается совпадением отпечатка состояния словаря-двойника до и после десяти разборов'
    state_fingerprint_method = 'отпечаток обученного состояния снимается только чтением: открытый расчёт отпечатка словаря кусочков слов, открытое сохранение указателя соседей в файл с отпечатком его байтов и упорядоченный отпечаток карты уроков. У продуктовой памяти нет открытого доступа к этим трём носителям, поэтому три закрытых поля читаются через отражение внутри хозяина опыта; обращений к поиску соседа при этом не происходит, и опись отпечатков в бюджет обращений не входит'
    degeneracy_and_trivial_rule_checked = 'рядом с каждым числом правильности считается порог вырождения двух видов — лучший постоянный порядок мотивов и лучший постоянный конечный ответ на той же панели — и отдельно записывается полем в сырые данные результат тривиального детерминированного правила, вообще без обучения'
    known_nondeterminism = 'построение указателя соседей опирается на общий для всего процесса источник случайности (HnswIndex.cs строка 41), поэтому отпечаток графа между прогонами воспроизводиться не обязан; внутри одного прогона это сравнению до/после не мешает'
    deadlines = [ordered]@{ build_seconds = 600; runtime_seconds = 1200; total_seconds = 1800 }
    source = (Get-SourceRows $sourcePaths)
}
Write-Lf (Join-Path $resultRoot 'source-manifest.json') (($manifest | ConvertTo-Json -Depth 6) + "`n")

# Step 4. A build of only its own owner, limit 600 seconds.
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

# Step 5. One sequential run, limit 1200 seconds.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9701Experiment.dll'), $resultRoot) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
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
