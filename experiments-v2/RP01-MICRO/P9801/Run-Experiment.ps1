# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# SPDX-License-Identifier: AGPL-3.0-only
#
# The entry point of the ninety-eighth experiment (passport P98-PRIMARY-01, the subcase
# "a diagnosis of the multilingual fertility of tokens", in the card P98.1; the check
# profile "translation from English into Russian" is D04; the subject of the training is translation).
#
# The order is rigid, as the execution contract of experiments requires: first the exclusive
# claim of the attempt, then a check that there is no terminal receipt, then an inventory
# of the fingerprints of all files read and created, BEFORE the first build and before the first
# call to the trained state, only then a build of the owner in release mode
# and one sequential run. After the run the inventory is taken again and
# compared with the first one. The terminal exit code of the run is returned.
#
# The limits of the passport (line 14 of the card): the build no longer than 600 seconds, the run no
# longer than 1200 seconds, all together no longer than 1800 seconds. The deadline is an emergency
# bound and not permission to reduce the assigned data.
#
# This script only READS Git: the tip and the state of the files relative to it.
# There is not a single changing command here.
#
# The key -ResumeBuild is permitted only for a repeated build of an already claimed attempt
# that has not had a single launch of the executable file yet.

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
        if ([string]::IsNullOrWhiteSpace($gitState)) {
            $state = 'совпадает с опубликованной вершиной'
        } else {
            $state = $gitState.Trim()
        }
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
        $bytes = [Text.Encoding]::UTF8.GetBytes("P98-PRIMARY-01 bpe-capacity-and-tokenisation-cost; PID=$PID; UTC=$([DateTime]::UtcNow.ToString('O'))")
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
# the trained state. This is the only proof of which exact bytes
# were measured. The inventory includes all files of the experiment that were read and all that were created.
$sourcePaths = @(
    '01.Tokenizer/BpeTokenizer.cs',
    '01.Tokenizer/RegexSplitter.cs',
    '01.Tokenizer/VocabEntry.cs',
    '01.Tokenizer/Tokenizer.csproj',
    'docs/plans/replanning-possible-diffs/experimets/cards/P98-tokenizer-capacity.md',
    'docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md',
    'docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md',
    'docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md',
    'experiments-v2/RP01-MICRO/P9801/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9801/Program.cs',
    'experiments-v2/RP01-MICRO/P9801/src/BpeEncodeCostFix.cs',
    'experiments-v2/RP01-MICRO/P9801/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9801/results/attempt-0001/prediction.md'
)
$manifest = [ordered]@{
    design_commit_named_by_card = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    head_named_by_owner = 'cf84528f452'
    actual_head = $head
    branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD)
    before_first_build = $true
    before_first_model_call = $true
    git_access = 'только чтение: вершина и состояние файлов относительно неё. Изменяющих команд в этом скрипте нет.'
    copy_origin = 'измеряются байты рабочего дерева, а не опубликованной вершины; состояние каждого файла относительно вершины указано в поле git_state'
    measured_product_classes_are_not_copied = 'BpeTokenizer и RegexSplitter исполняются как настоящий продуктовый код через ссылку на проект 01.Tokenizer. Назначенный фактор опыта — это ЗНАЧЕНИЕ аргумента запрошенного размера словаря (629 против 2048) у одного и того же продуктового метода обучения, поэтому различий в коде плечи не требуют и копии измеряемого механизма в опыте нет.'
    copied_logic = @(
        [ordered]@{
            copy = 'src/BpeEncodeCostFix.cs, класс ProductEncodeReplica: дословная копия последовательности вызовов разбора текста в токены, со счётчиками работы'
            origin = '01.Tokenizer/BpeTokenizer.cs'
            lines = '125-135, 653-659, 618-651'
            note = 'копия нужна только затем, чтобы посчитать цену разбора, не меняя продукт: счётчиков в продукте нет. Честность копии не обещается словами — она доказывается тем, что копия обязана выдать побайтово те же последовательности токенов, что настоящий продуктовый разбор, на всех двадцати строках в обоих плечах. Поле repair.ReplicaIdenticalToProduct в after.json и есть это доказательство; при расхождении счётчики объявляются недействительными.'
        },
        [ordered]@{
            copy = 'src/BpeEncodeCostFix.cs, класс LearnedMergeTable: чтение выученной таблицы слияний'
            origin = '01.Tokenizer/BpeTokenizer.cs'
            lines = '162-173 и 556-576'
            note = 'таблица читается ТОЛЬКО через открытое сохранение состояния, которое пишет каноничный вид с упорядочиванием слияний по их результату (строки 567-569), поэтому порядок обучения восстанавливается точно. Закрытые поля продукта отражением не вскрываются.'
        }
    )
    experimental_change = [ordered]@{
        name = 'src/BpeEncodeCostFix.cs, класс FixedEncode: исправление найденного дефекта цены разбора'
        is_product_code = $false
        rule_source = 'карточка P98-tokenizer-capacity.md, раздел P98-PRIMARY-01, строки 4-27; подслучай P98.1, строки 198-200; профиль проверки D04, строки 249-261'
        rule = 'плечо A обучает словарь с запрошенным размером 629, плечо B — с запрошенным размером 2048, на одном и том же учебном тексте из шестнадцати строк, в одном порядке, с одной и той же родной детерминированной политикой разрешения равных частот. Фактический размер словаря фиксируется как есть и фиктивными токенами до запрошенного не дополняется.'
        single_differing_line = 'между плечами A и B различается ровно одно: значение второго аргумента продуктового метода обучения. Учебный текст, порядок строк, экзамен, контрольные строки, разделитель, реализация обучения и разбора, панель и эталон совпадают.'
        third_arm_authority = 'плечо исправления выполнено сверх бюджета карточки по прямому приказу владельца «сделай исправление найденного и измерь снова»; оно посчитано отдельной названной группой и в бюджет двух плеч паспорта не включено. То же относится к тривиальному правилу без обучения и к проверке измерителя на эталонах: они выполнены по прямому приказу владельца о пороге вырождения и о проверке собственной проверки вторым способом.'
    }
    learner_is_native = 'обучается родная таблица слияний словаря кусочков слов (BpeTokenizer.cs строки 42-80). Два настоящих приёма обучения, по одному на плечо. Нейронных обновлений ноль по устройству единицы: ни весов модели, ни низкоранговых надстроек, ни оптимизатора в ней нет, и паспорт назначил этот ноль прямо (строка 14 карточки).'
    parse_is_not_learning = 'разбор текста в токены обучением НЕ является и посчитан не обучением: в методе разбора (BpeTokenizer.cs строки 125-135) и в применении слияний (строки 653-659) нет ни одного присваивания в словарь или в таблицу слияний. Это доказывается совпадением отпечатка обученного состояния до и после двадцати разборов и двадцати сборок обратно, в каждом плече, ДВУМЯ независимыми способами.'
    state_fingerprint_method = 'способ 1 — открытый расчёт отпечатка состояния продукта (BpeTokenizer.cs строки 176-179). Способ 2 — отпечаток наблюдаемого поведения: последовательности токенов на постоянном наборе трёх проб плюс прямое чтение размера словаря; сериализацию состояния способ 2 не использует вовсе. Два способа нужны потому, что одна и та же неверная идиома, применённая в обоих сравниваемых местах, сделала бы собственную проверку зелёной ложно.'
    instrument_self_check = 'оба способа отпечатка сначала проверяются на эталонах с заранее известным ответом: два словаря, обученных на одном тексте, обязаны дать «одинаково», а словарь на другом тексте обязан дать «различно». Если какой-то способ ошибся на эталоне, он объявляется сломанным и выводы об отпечатках недействительны. Результат — поле проверка_измерителя в before.json.'
    degeneracy_and_trivial_rule_checked = 'рядом с каждым числом правильности в metrics.json стоят ПОЛЯ порог_вырождения и результат_тривиального_правила_без_обучения, а также поле показатель_вырожден. Тривиальное правило — продуктовый метод обучения с запрошенным размером 256: ни одного слияния не выучивается. Отдельно наблюдается настоящий ноль — экземпляр, на котором обучение не вызывалось ни разу.'
    determinism = 'источника случайности в измеряемой цепочке нет: выбор пары при равных частотах детерминирован порядком первого появления кусков (BpeTokenizer.cs строка 74, словарь частот строится заново каждый круг в строках 581-594). Прогон обязан быть воспроизводимым.'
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
if ($buildExit -ne 0) {
    Get-Content -LiteralPath $buildOut -Tail 60
    Get-Content -LiteralPath $buildErr -Tail 20
    exit $buildExit
}

# Step 5. One sequential run, limit 1200 seconds.
$runtimeClaim = Join-Path $resultRoot 'runtime.claim'
$rc = [IO.File]::Open($runtimeClaim, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
try { $rc.Write([Text.Encoding]::UTF8.GetBytes("runtime started UTC=$([DateTime]::UtcNow.ToString('O'))")) } finally { $rc.Dispose() }

$runClock = [Diagnostics.Stopwatch]::StartNew()
$runtime = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $taskRoot 'bin/Release/net9.0/P9801Experiment.dll'), $resultRoot) -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $resultRoot 'runtime.stdout.log') -RedirectStandardError (Join-Path $resultRoot 'runtime.stderr.log') -PassThru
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
