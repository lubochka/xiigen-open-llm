# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry of the ninety-first experiment (passport P91-PRIMARY-01, subcase P91.1,
# the check profile D02).
#
# The order is rigid, as the passport requires: first the exclusive claim, then
# a check that there is no terminal receipt, then an inventory of the sources with fingerprints
# BEFORE the first build, only then a build of its own owner in Release mode and one
# sequential run. After the run the inventory of the sources is taken again and
# compared with the first one. The terminal exit code is returned.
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
# the state relative to the published tip. It is used before and after the run.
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
        $bytes = [Text.Encoding]::UTF8.GetBytes("P91-PRIMARY-01 P91.1 D02; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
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

# Step 3. The inventory of the sources is written BEFORE the first build and before the first measurement.
# This is the only proof of which exact bytes were copied.
$sourcePaths = @(
    '12.SemanticCompiler/Prediction/MethodKnn.cs',
    '35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs',
    '12.SemanticCompiler/Core/Core.cs',
    '12.SemanticCompiler/SemanticCompiler.csproj',
    'docs/plans/replanning-possible-diffs/experimets/cards/P91-method-pair-split.md',
    'docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md',
    'experiments-v2/RP01-MICRO/P9101/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9101/Program.cs',
    'experiments-v2/RP01-MICRO/P9101/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9101/src/CopiedProductLogic.cs',
    'experiments-v2/RP01-MICRO/P9101/results/attempt-0001/prediction.json'
)
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_build = $true
    before_first_model_call = $true
    copy_origin = 'байты рабочего дерева на момент снятия копии, а не опубликованной вершины; состояние каждого файла относительно вершины указано в поле git_state'
    unpublished_source_note = 'файл 12.SemanticCompiler/Prediction/MethodKnn.cs в рабочем дереве отличается от опубликованной вершины 2004e81030c96aff71762b24585242048ed2ef9d на 38 добавленных и 2 удалённые строки (правка восемьдесят третьего опыта про метод одной строкой через стрелку: признаки теперь читаются и у выражения-тела). На измеряемое здесь поведение это отличие не влияет: у всех методов испытательного набора есть блочное тело, а для блочного тела обе версии вычисляют ровно method.Body.DescendantNodes(). Отмечено честно, а не умолчано.'
    source = (Get-SourceRows $sourcePaths)
    copied_logic = @(
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::PackedMethod, MethodScopeMaterial, MethodExtractor, MethodKnnPredictor'; origin = '12.SemanticCompiler/Prediction/MethodKnn.cs'; lines = '6-351'; note = 'дословно; изменены только объявление пространства имён и добавлена строка using SemanticCompiler' },
        [ordered]@{ copy = 'src/CopiedProductLogic.cs::CopiedE13MethodLevelKnn.Run'; origin = '35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs'; lines = '27-104'; note = 'дословно; простой объект данных вместо продуктового конверта, добавлены параметр плеча, параметр k и наблюдения; расчёт не менялся' }
    )
    experimental_change = [ordered]@{
        name = 'src/CopiedProductLogic.cs::MethodKnnPredictor.TrainFromPairs'
        is_product_code = $false
        rule_source = 'карточка P91-method-pair-split.md, раздел P91-PRIMARY-01, строка 18'
        rule = 'один механический шов над родным хранилищем пар: предсказатель принимает ровно тот список пар, который отобран границей обучения, вместо повторной догадки по урезанному списку методов; алгоритм ответа, расстояние, k, голосование и правило вида метода не меняются'
        single_differing_line = 'src/CopiedProductLogic.cs, ветка плеча в CopiedE13MethodLevelKnn.Run: A исполняет дословную строку 71 оригинала knn.Train(allMethods.Take((int)(allMethods.Count * 0.8)).ToList()), B исполняет knn.TrainFromPairs(trainPairs)'
    }
    ab_difference = 'продуктовый код не копировался в продукт и не правился. Единственное различие плеч — откуда предсказатель берёт учебные пары. Набор, правило соседства, граница 80%, расстояние Жаккара, k=1, панель экзамена, правильные ответы и порядок вопросов совпадают.'
    learner_is_copied = 'обучаемая единица MethodKnnPredictor перенесена копией, потому что экспериментальный шов добавляется именно в неё; из продуктовой сборки взяты только конверт результата и версия разбора Roslyn'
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

# Step 5. One sequential run, limit 1200 seconds by the passport.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9101Experiment.dll'), $resultRoot) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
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
