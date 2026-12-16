# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry of experiment 90 (passport P90-PRIMARY-01, subcase P90.1, the check profile D07).
# The order is rigid: first the exclusive claim, then a check that there is no
# terminal receipt, only then a build of its own owner in Release mode and
# one sequential run. The terminal exit code is returned.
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
        $bytes = [Text.Encoding]::UTF8.GetBytes("P90-PRIMARY-01 P90.1 D07; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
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

# Step 2.5. The inventory of the sources is written BEFORE the first build and before the first measurement.
# For every file read and copied, the fingerprint, the size,
# the number of carriage returns and the state relative to the published tip are saved.
# This is the only proof of what exactly was copied while
# the working tree is restoring carriage returns in 29 880 files.
$sourcePaths = @(
    '35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs',
    '35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs',
    '12.SemanticCompiler/Compression/SemanticNormalizer.cs',
    '12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs',
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs',
    '21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs',
    '00.Core/LogicalContracts.cs',
    '21.AgentInfrastructure/AgentInfrastructure.csproj',
    'docs/plans/replanning-possible-diffs/experimets/cards/P90-tagged-search.md',
    'docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md',
    'docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md',
    'experiments-v2/RP01-MICRO/P9001/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9001/Program.cs',
    'experiments-v2/RP01-MICRO/P9001/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9001/src/CopiedProductLogic.cs',
    'experiments-v2/RP01-MICRO/P9001/results/attempt-0001/prediction.json'
)
$sourceRows = @()
foreach ($rel in $sourcePaths) {
    $abs = Join-Path $repoRoot $rel
    $bytes = [IO.File]::ReadAllBytes($abs)
    $cr = 0
    foreach ($b in $bytes) { if ($b -eq 13) { $cr++ } }
    $gitState = (& git -C $repoRoot status --porcelain=v1 -- $rel)
    if ([string]::IsNullOrWhiteSpace($gitState)) { $state = 'совпадает с индексом' } else { $state = $gitState.Trim() }
    $sourceRows += [ordered]@{
        path = $rel
        sha256 = (Get-FileHash -LiteralPath $abs -Algorithm SHA256).Hash.ToLower()
        bytes = $bytes.Length
        carriage_returns = $cr
        git_state = $state
    }
}
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_model_call = $true
    copy_origin = 'байты рабочего дерева на момент снятия копии; состояние каждого файла относительно опубликованной вершины указано в поле git_state'
    unpublished_source_note = 'файл 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs в рабочем дереве отличается от опубликованной вершины на 22 добавленные и 6 удалённых строк: разрешитель политики владения ответом теперь возвращает проверяемый конверт. Для ответа типа строка обе версии дают одну и ту же политику неизменяемого владения, поэтому на измеряемое поведение это различие не влияет; отмечено честно, а не умолчано.'
    source = $sourceRows
    copied_logic = @(
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedSemanticTokenizerPipeline'; origin = '12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs'; lines = '116-137' },
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedSemanticNormalizer'; origin = '12.SemanticCompiler/Compression/SemanticNormalizer.cs'; lines = '14-28' },
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedBm25EpisodeMatcher'; origin = '35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs'; lines = '11-61' },
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedExactTagRouter.Route'; origin = '35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs'; lines = '61-70' },
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedBm25OnlyRouter.Route'; origin = '35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs'; lines = '81-83' }
    )
    experimental_change = [ordered]@{
        name = 'src/CopiedProductLogic.cs::ExperimentalHybridRouter'
        is_product_code = $false
        rule_source = 'карточка P90-tagged-search.md, подслучай P90.2, строка 209'
        rule = 'единственный победитель по точным меткам сохраняется; только при отсутствии совпадения или ничьей включается поиск по описаниям; его верхний результат принимается при ненулевой оценке и строгом превосходстве над вторым, иначе отказ'
    }
    ab_difference = 'продуктовый код не копировался в продукт и не правился. Единственное различие плеч — способ выбора записи каталога: A точные метки, B только поиск по описаниям, C их соединение по правилу карточки. Каталог, три обученные единицы, шесть уроков, панель, бюджет и порядок запросов совпадают.'
    native_learner_not_copied = 'обучаемая единица KnnLogicalUnit вызывается из продуктовой сборки по ссылке на проект, а не копией: копия относится только к проверяемому способу выбора'
}
Write-Lf (Join-Path $resultRoot 'source-manifest.json') (($manifest | ConvertTo-Json -Depth 6) + "`n")

# Step 3. A build of only its own owner, limit 600 seconds.
$buildNumber = @(Get-ChildItem -LiteralPath $resultRoot -Filter 'build-*.stdout.log').Count + 1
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

# Step 4. One sequential run, limit 900 seconds.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9001Experiment.dll')) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
$runtimePid = $runtime.Id
$runtimeStart = $runtime.StartTime.ToUniversalTime().ToString('O')
Write-Lf (Join-Path $resultRoot 'runtime-process.json') ((@{pid = $runtimePid; start_utc = $runtimeStart; attempt = 'attempt-0001'; deadline_seconds = 900 } | ConvertTo-Json) + "`n")
if (!$runtime.WaitForExit(900000)) {
    $runtime.Kill($true)
    $runtime.WaitForExit()
    $runtimeExit = 124
} else { $runtimeExit = $runtime.ExitCode }
$runClock.Stop()
$receipt = @{phase = 'TERMINAL'; pid = $runtimePid; start_utc = $runtimeStart; exit_code = $runtimeExit; runtime_seconds = $runClock.Elapsed.TotalSeconds; entry_total_seconds = $clock.Elapsed.TotalSeconds; attempt = 'attempt-0001' }
Write-Lf (Join-Path $resultRoot 'exit.json') (($receipt | ConvertTo-Json) + "`n")
Write-Lf (Join-Path $resultRoot 'entry-receipt.json') (($receipt | ConvertTo-Json) + "`n")
Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stdout.log')
if ($runtimeExit -ne 0) { Get-Content -LiteralPath (Join-Path $resultRoot 'runtime.stderr.log') -Tail 60 }
exit $runtimeExit
