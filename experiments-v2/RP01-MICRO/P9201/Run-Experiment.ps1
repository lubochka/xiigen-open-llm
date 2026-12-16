# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry of the ninety-second experiment (passport P92-PRIMARY-01, subcase P92.1,
# the check profile D08 "Sequence of actions").
#
# The order is rigid, as the execution contract requires: first the exclusive claim,
# then a check that there is no terminal receipt, then an inventory of the sources with
# fingerprints BEFORE the first build and before the first call to the model, only then
# a build of its own owner in Release mode and one sequential run. After
# the run the inventory is taken again and compared with the first one. The terminal
# exit code of the run is returned.
#
# -ResumeBuild is permitted only for a repeated build of an already claimed attempt
# that has not had a single launch of the executable file yet. It does not create a second
# claim and does not reissue a paid attempt.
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
        $bytes = [Text.Encoding]::UTF8.GetBytes("P92-PRIMARY-01 P92.1 D08; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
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
$sourcePaths = @(
    '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs',
    '18.CapabilityTraining/LlmIngredientLogicalUnits.cs',
    '18.CapabilityTraining/CapabilityResultTranslator.cs',
    '21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs',
    '21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs',
    '21.AgentInfrastructure/Logical/LogicalFlowFactoryContracts.cs',
    '21.AgentInfrastructure/Logical/LogicalMetadataSnapshot.cs',
    '05.Embeddings/EmbeddingModel.cs',
    '06.VectorSearch/HnswIndex.cs',
    '23.SemanticCompilerAdapter/TrainingVectorBuilder.cs',
    '03.TransformerModel/LlmModel.cs',
    '01.Tokenizer/BpeTokenizer.cs',
    '00.Core/LogicalContracts.cs',
    'docs/plans/replanning-possible-diffs/experimets/cards/P92-dpo-memory-flow-bridge.md',
    'docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md',
    'docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md',
    'docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md',
    'experiments-v2/RP01-MICRO/P9201/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9201/Program.cs',
    'experiments-v2/RP01-MICRO/P9201/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9201/results/attempt-0001/prediction.json'
)
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_build = $true
    before_first_model_call = $true
    copy_origin = 'измеряются байты рабочего дерева, а не опубликованной вершины; состояние каждого файла относительно вершины указано в поле git_state'
    unpublished_source_note = 'три файла измеряемого пути в рабочем дереве отличаются от опубликованной вершины 2004e81030c96aff71762b24585242048ed2ef9d. 18.CapabilityTraining/LlmIngredientLogicalUnits.cs изменён только начиная со строки 780, внутри единицы обучения предпочтений, а измеряемая здесь память живёт в строках 28-410 и байт в байт совпадает с вершиной. 18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs изменён только в строках 257-285 — это пояснительные комментарии наблюдателя сходимости, фабрика потока в строках 7296-7351 не менялась. 06.VectorSearch/HnswIndex.cs получил отказ конструктора при неположительной ширине построения и проверки пути загрузки; наш указатель строится с шириной 32 и ничего не загружает, поэтому поведение совпадает. Отмечено честно, а не умолчано.'
    source = (Get-SourceRows $sourcePaths)
    copied_logic = @(
        [ordered]@{ copy = 'Program.cs: отображение полей урока в публичный учебный пример памяти'; origin = '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs'; lines = '3508-3516'; note = 'дословно по полям: ExampleId, TrainingText, OutputText, PredicateIds, DomainTags. Приватный BuildKnnTrainingCorpus и внутренний проектор корпуса не вызываются, доступность продукта не менялась — так требует карточка' },
        [ordered]@{ copy = 'Program.cs: вызов родного писателя памяти'; origin = '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs'; lines = '977-983'; note = 'дословно: идентификатор, роль generated-capability, тема обучения, модель, токенизатор, список уроков' },
        [ordered]@{ copy = 'Program.cs: регистрация обученного модуля в реестре'; origin = '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs'; lines = '1139-1147'; note = 'дословно по условиям: роль, тема, версия, доверие, признак нейронного обучения false' },
        [ordered]@{ copy = 'Program.cs: создание фабрики потока'; origin = '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs'; lines = '1081-1088'; note = 'дословно по порядку аргументов; продуктовое место передаёт тему обучения седьмым аргументом, плечо «до исправления» его намеренно опускает' }
    )
    measured_product_classes_are_not_copied = 'GeneratedCapabilityFlowFactory, GeneratedCapabilityFlow, TransformerEmbeddingKnnLogicalUnit, InMemoryLogicalUnitRegistry и UniversalNineNodeDevelopmentFlow исполняются как настоящий продуктовый код через ссылку на проект, потому что карточка требует настоящую фабрику и настоящий полученный поток. Копией перенесена только последовательность вызовов.'
    experimental_change = [ordered]@{
        name = 'Program.cs: седьмой аргумент конструктора фабрики потока'
        is_product_code = $false
        rule_source = 'карточка P92-dpo-memory-flow-bridge.md, раздел P92-PRIMARY-01, строка 16'
        rule = 'в обоих вызовах фабрики явно передать тему обучения модуля; по умолчанию фабрика подставляет имя подфазы plan, что не совпадает с темой orchestration обученного модуля и ошибочно уводит обученное плечо в запасной путь'
        single_differing_line = 'плечо «до исправления» создаёт фабрику пятью аргументами, плечо «после исправления» теми же пятью плюс тема обучения orchestration и пустая исходная просьба; всё остальное совпадает'
    }
    ab_difference = 'продуктовый код не копировался в продукт и не правился. Единственное различие плеч B — передана ли фабрике тема обучения. Замороженная модель, токенизатор, обученная память, реестр, двенадцать входов, их порядок и имя запроса потока совпадают.'
    learner_is_native = 'обучаются родной токенизатор (набор слияний на восьми учебных входах) и родная память модуля (восемь уроков за один вызов писателя); нейронные обновления ноль по замыслу паспорта'
}
Write-Lf (Join-Path $resultRoot 'source-manifest.json') (($manifest | ConvertTo-Json -Depth 6) + "`n")

# Step 4. A build of only its own owner, limit 600 seconds by the contract.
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

# Step 5. One sequential run, limit 900 seconds by the contract.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9201Experiment.dll'), $resultRoot) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
$runtimePid = $runtime.Id
$runtimeStart = $runtime.StartTime.ToUniversalTime().ToString('O')
Write-Lf (Join-Path $resultRoot 'runtime-process.json') ((@{pid = $runtimePid; start_utc = $runtimeStart; attempt = 'attempt-0001'; deadline_seconds = 900 } | ConvertTo-Json) + "`n")
if (!$runtime.WaitForExit(900000)) {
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
