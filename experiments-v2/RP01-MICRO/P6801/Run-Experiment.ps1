# The launcher of the experiment "the step of advancing the position in the data loader of pre-training"
# (the card about the token stream of pre-training, number 68, the subcase number 68.1,
# the passport of the experiment in force P68-PRIMARY-01).
#
# The order is strictly one and sequential:
#   1) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   2) an exclusive claim on the experiment owner before the first build and before the first
#      call to the model;
#   3) the byte facts of the owner's own files: the number of pairs "carriage return +
#      line feed", single line feeds, the byte order mark,
#      real trailing spaces. The line ends are NOT normalised in any
#      file: the agreement of the experiment directories is that the bytes of the readings are pinned as they
#      are, while the fingerprints inside the readings are computed from the bytes of the file;
#   4) pinning the actual fingerprints of the product sources and the exact
#      difference of the loader copy against the product file, before the build;
#   5) a build of only this owner in Release mode;
#   6) one launch of the built assembly and an ordinary blocking wait for the same
#      process with its exit code returned;
#   7) parsing the raw readings as JSON again and the final summary of the byte
#      facts, without overwriting the files.
#
# All logs of the run are put next to the results, into
# experiments-v2/RP01-MICRO/P6801/results/attempt-0001.
# Git commands are not executed here: the parent does the publication after
# a personal check. The product sources, the product tests and other people's experiments do not
# change. Add-Content is not used: it adds its own line endings.

$ErrorActionPreference = 'Stop'

$hostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6801'
$resultRoot = "$hostRoot/results/attempt-0001"
$repository = 'C:/Projects/llm_mvp_core'
$statusPath = "$resultRoot/status.json"
$claimPath  = "$resultRoot/execution.claim"
$buildLog   = "$resultRoot/build.log"
$stdoutPath = "$resultRoot/run-stdout.log"
$stderrPath = "$resultRoot/run-stderr.log"
$pinsPath   = "$resultRoot/source-pins.txt"
$diffPath   = "$resultRoot/one-factor.diff"
$factsPath  = "$resultRoot/byte-facts.txt"

# The product files on whose exact content the statements of the experiment depend.
# The loader is the place of the only factor; the set builder and the trainer are the path shared
# by the two arms. A mismatch means that the mechanism that was read is no longer
# the same, and the conditions of the experiment must be pinned anew.
$strictPins = [ordered]@{
    '02.DatasetPipeline/DataLoader.cs'    = 'b8c1891f419b126345f03d598c976dcbd48d8ba40fdf36ef74c9600917401382'
    '02.DatasetPipeline/DatasetBuilder.cs' = '9de198e34cc8f9148aae1349b40547df635998d23c2a7621b3a47c4d53dd5946'
    '04.TrainingLoop/Trainer.cs'           = 'f62ac9a1085a855e8eba237f3a27f7020f298df27e94690ce923d377c251038e'
}

# The other product files of the shared path: their fingerprints are recorded as a fact,
# without a strict comparison, because the executor did not pin them in advance.
$recordedPins = @(
    '02.DatasetPipeline/NpyReader.cs',
    '02.DatasetPipeline/NpyWriter.cs',
    '01.Tokenizer/BpeTokenizer.cs',
    '01.Tokenizer/RegexSplitter.cs',
    '03.TransformerModel/LlmModel.cs',
    '03.TransformerModel/Config/ModelConfig.cs',
    '03.TransformerModel/Randomness/LlmModelRandomState.cs',
    '04.TrainingLoop/TrainingConfig.cs',
    '04.TrainingLoop/Optimizers/AdamW.cs',
    '04.TrainingLoop/Optimizers/AdamWPortableState.cs',
    '04.TrainingLoop/Schedulers/CosineWithWarmup.cs',
    '10.LoRA/LoraApplicator.cs',
    '10.LoRA/LoraConfig.cs',
    '10.LoRA/LoraLinear.cs',
    '00.TensorCore/Core/TensorOps.cs',
    '00.TensorCore/Core/Tensor.cs',
    '00.TensorCore/Layers/Parameter.cs',
    '00.TensorCore/Init/Initializers.cs'
)

# The files of the shared trained start: their identities are checked by the experiment program itself,
# here they are pinned as a fact before the build.
$sharedStartFiles = @(
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/bundle.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.weights.bin',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.optimizer.bin',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.rng.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/tokenizer.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/data.material.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/preparation.json'
)

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

# One way of writing text: UTF-8 without a byte order mark, the line endings are exactly those
# assembled in the string itself. There is no normalisation of line ends and no
# removal of spaces here.
function Write-LfText {
    param([string] $Path, [string] $Text)
    [System.IO.File]::WriteAllText($Path, $Text, (New-Object System.Text.UTF8Encoding($false)))
}

# Appending a line to the log of the claim by the same rules.
function Append-ClaimLine {
    param([string] $Path, [string] $Line)
    $existing = ''
    if (Test-Path -LiteralPath $Path) { $existing = [System.IO.File]::ReadAllText($Path) }
    Write-LfText -Path $Path -Text ($existing + $Line + "`n")
}

# The byte facts of one file, without changing the file itself.
function Get-ByteFacts {
    param([string] $Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $crlf = 0
    $bareLf = 0
    $trailing = 0
    for ($i = 0; $i -lt $bytes.Length; $i++) {
        if ($bytes[$i] -eq 10 -and $i -gt 0 -and $bytes[$i - 1] -eq 13) { $crlf++ }
        if ($bytes[$i] -eq 10 -and ($i -eq 0 -or $bytes[$i - 1] -ne 13)) { $bareLf++ }
        if (($bytes[$i] -eq 10 -or $bytes[$i] -eq 13) -and $i -gt 0 -and ($bytes[$i - 1] -eq 32 -or $bytes[$i - 1] -eq 9)) { $trailing++ }
    }
    $bom = ($bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191)
    $sha = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    return [pscustomobject]@{
        Path = $Path; Bytes = $bytes.Length; Crlf = $crlf; BareLf = $bareLf
        Bom = $bom; Trailing = $trailing; Sha256 = $sha
    }
}

# ── 1. Do not reissue an attempt already paid for ────────────────────────────
if (Test-Path -LiteralPath $statusPath) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $statusPath"
    Write-Host "Существующий результат читается, а не переиздаётся."
    exit 4
}

# ── 2. An indivisible claim "the launch is taken" before the build and the training ──
# The claim is created by one indivisible operation: if the file already exists, the place is taken.
# The only permitted continuation is a failure BEFORE the worker process is launched
# (for example, a build error): in this state there has been not a single call to the model and not
# a single training update yet, so a repeat duplicates nothing.
$claimCreated = $false
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $claimText = @(
        "work = P68-PRIMARY-01 подслучай про шаг продвижения позиции в загрузчике (P68.1), домен C# поток токенов предобучения",
        "owner_pid = $PID",
        "started_utc = $([DateTime]::UtcNow.ToString('o'))",
        "stage = CLAIMED_BEFORE_BUILD"
    ) -join "`n"
    $claimBytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($claimText + "`n")
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Dispose()
    $claimCreated = $true
} catch [System.IO.IOException] {
    $claimCreated = $false
}

if (-not $claimCreated) {
    $claimExisting = [System.IO.File]::ReadAllText($claimPath)
    $stages = [regex]::Matches($claimExisting, 'stage\s*=\s*(?<stage>[A-Z_]+)')
    $lastStage = if ($stages.Count -gt 0) { $stages[$stages.Count - 1].Groups['stage'].Value } else { 'UNKNOWN' }
    $ownerMatch = [regex]::Match($claimExisting, 'owner_pid\s*=\s*(?<pid>\d+)')
    $ownerAlive = $false
    if ($ownerMatch.Success) {
        try {
            Get-Process -Id ([int]$ownerMatch.Groups['pid'].Value) -ErrorAction Stop | Out-Null
            $ownerAlive = $true
        } catch { $ownerAlive = $false }
    }

    if ($ownerAlive) {
        Write-Host "ОСТАНОВКА: прежний владелец заявки ещё работает (процесс $($ownerMatch.Groups['pid'].Value)); дублировать прогон нельзя."
        exit 13
    }
    if ($lastStage -ne 'CLAIMED_BEFORE_BUILD') {
        Write-Host "ОСТАНОВКА: прошлая попытка дошла до стадии '$lastStage'; её исход разбирается по сохранённым файлам, а не перезапуском."
        exit 13
    }
    Append-ClaimLine -Path $claimPath -Line "restart_before_any_model_call_utc = $([DateTime]::UtcNow.ToString('o')) owner_pid = $PID"
    Write-Host "продолжение разрешено: прошлая попытка упала до запуска рабочего процесса, обновлений обучения и обращений к модели не было"
}
Write-Host "запуск допущен: заявка $claimPath"

# ── 3. The byte facts of its own files, without normalisation ──────────────
# This script is not in the list for one reason: it is already being executed, and
# touching its file during its own run is not safe. Its facts
# are taken at the end, for reading.
$ownFiles = @(
    "$hostRoot/Experiment.csproj",
    "$hostRoot/Program.cs",
    "$hostRoot/src/DataLoaderWindowStride.cs"
)
$factLines = @('файл; байт; пар возврат-каретки-и-перевод-строки; одиночных переводов строки; метка порядка байтов; хвостовых пробелов; отпечаток')
foreach ($own in $ownFiles) {
    $facts = Get-ByteFacts -Path $own
    $factLines += "$($facts.Path); $($facts.Bytes); $($facts.Crlf); $($facts.BareLf); $($facts.Bom); $($facts.Trailing); $($facts.Sha256)"
    Write-Host "побайтные факты: $(Split-Path $own -Leaf) — байт $($facts.Bytes), пар CRLF $($facts.Crlf), одиночных LF $($facts.BareLf), метка $($facts.Bom), хвостовых пробелов $($facts.Trailing)"
    if ($facts.Bom) {
        Write-Host "ОСТАНОВКА: у файла $own есть метка порядка байтов; хозяин опыта пишет UTF-8 без метки"
        exit 10
    }
    if ($facts.Trailing -gt 0) {
        Write-Host "ОСТАНОВКА: у файла $own есть настоящие хвостовые пробелы: $($facts.Trailing)"
        exit 10
    }
}

# ── 4. Pinning the fingerprints of the sources and the exact difference of the copy ──
$allPinsMatch = $true
$pinLines = @('# строгие закрепления: несовпадение останавливает опыт')
foreach ($relative in $strictPins.Keys) {
    $full = Join-Path $repository $relative
    $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
    $expected = $strictPins[$relative]
    $pinLines += "$relative = $actual"
    if ($actual -ne $expected) {
        $allPinsMatch = $false
        Write-Host "НЕСОВПАДЕНИЕ: $relative ожидался $expected, получен $actual"
    } else {
        Write-Host "совпал: $relative"
    }
}

$pinLines += ''
$pinLines += '# закрепления как факт, без строгого сравнения'
foreach ($relative in $recordedPins) {
    $full = Join-Path $repository $relative
    if (Test-Path -LiteralPath $full) {
        $pinLines += "$relative = $((Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant())"
    } else {
        $pinLines += "$relative = ФАЙЛ_НЕ_НАЙДЕН"
    }
}

$pinLines += ''
$pinLines += '# файлы общего обученного старта'
foreach ($relative in $sharedStartFiles) {
    $full = Join-Path $repository $relative
    if (Test-Path -LiteralPath $full) {
        $pinLines += "$relative = $((Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant())"
    } else {
        $pinLines += "$relative = ФАЙЛ_НЕ_НАЙДЕН"
    }
}

$pinLines += ''
$pinLines += '# собственные файлы хозяина опыта'
foreach ($own in $ownFiles) {
    $pinLines += "$own = $((Get-FileHash -LiteralPath $own -Algorithm SHA256).Hash.ToLowerInvariant())"
}
Write-LfText -Path $pinsPath -Text (($pinLines -join "`n") + "`n")

if (-not $allPinsMatch) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# The exact difference of the loader copy against the product file. The check is a reverse one:
# the explanatory block and the added using line are removed from the copy, the namespace,
# the class and the constructor are renamed back, the factor is returned
# to the product form, and after that the copy must match the product file
# line for line. This is exactly the proof of "one factor plus four
# technical lines".
$productionLoader = Join-Path $repository '02.DatasetPipeline/DataLoader.cs'
$copyLoader = "$hostRoot/src/DataLoaderWindowStride.cs"
$productionLines = [System.IO.File]::ReadAllText($productionLoader) -split "`r`n|`n"
$copyText = [System.IO.File]::ReadAllText($copyLoader)
$copyStart = $copyText.IndexOf('// Copyright (C) 2026')
if ($copyStart -lt 0) {
    Write-Host "ОСТАНОВКА: в копии загрузчика не найдено начало скопированного тела"
    exit 14
}
$copyLines = $copyText.Substring($copyStart) -split "`r`n|`n"

$restoredLines = New-Object System.Collections.Generic.List[string]
for ($i = 0; $i -lt $copyLines.Count; $i++) {
    if ($copyLines[$i] -eq 'using DatasetPipeline;') { $i++; continue }
    $line = $copyLines[$i]
    $line = $line.Replace('namespace P6801Experiment.NarrowCopy;', 'namespace DatasetPipeline;')
    $line = $line.Replace('public class DataLoaderWindowStride', 'public class DataLoader')
    $line = $line.Replace('public DataLoaderWindowStride(', 'public DataLoader(')
    $line = $line.Replace('_pos += _seqLen;', '_pos++;')
    $restoredLines.Add($line)
}

$mismatches = @()
$maxLines = [Math]::Max($productionLines.Count, $restoredLines.Count)
for ($i = 0; $i -lt $maxLines; $i++) {
    $left = if ($i -lt $productionLines.Count) { $productionLines[$i] } else { '<нет строки>' }
    $right = if ($i -lt $restoredLines.Count) { $restoredLines[$i] } else { '<нет строки>' }
    if ($left -ne $right) { $mismatches += "строка $($i + 1): продуктовый «$left» против восстановленного «$right»" }
}

$factorInProduction = ([regex]::Matches([System.IO.File]::ReadAllText($productionLoader), '_pos\+\+;')).Count
$factorInCopy = ([regex]::Matches($copyText, '_pos \+= _seqLen;')).Count

$diffLines = @(
    '# Точная разница плеча B против плеча A: одна строка фактора и четыре технических строки.',
    '#',
    "# продуктовый файл: $productionLoader",
    "#   строк $($productionLines.Count); отпечаток $((Get-FileHash -LiteralPath $productionLoader -Algorithm SHA256).Hash.ToLowerInvariant())",
    "# копия плеча B: $copyLoader",
    "#   строк $($copyLines.Count) в скопированном теле; отпечаток файла $((Get-FileHash -LiteralPath $copyLoader -Algorithm SHA256).Hash.ToLowerInvariant())",
    '',
    '--- a/02.DatasetPipeline/DataLoader.cs  (плечо A: продуктовый код, вызывается как есть)',
    '+++ b/experiments-v2/RP01-MICRO/P6801/src/DataLoaderWindowStride.cs  (плечо B: узкая копия)',
    '',
    '@@ СОБСТВЕННО ФАКТОР: шаг продвижения позиции после одного образца @@',
    '-            _pos++;',
    '+            _pos += _seqLen;',
    '',
    '@@ техническая строка 1: пространство имён (иначе два класса с одним именем столкнулись бы) @@',
    '-namespace DatasetPipeline;',
    '+namespace P6801Experiment.NarrowCopy;',
    '',
    '@@ техническая строка 2: подключение продуктового пространства имён для читателя осколков @@',
    '+using DatasetPipeline;',
    '',
    '@@ техническая строка 3: имя класса @@',
    '-public class DataLoader',
    '+public class DataLoaderWindowStride',
    '',
    '@@ техническая строка 4: имя конструктора @@',
    '-    public DataLoader(string dataDir, int batchSize, int seqLen)',
    '+    public DataLoaderWindowStride(string dataDir, int batchSize, int seqLen)',
    '',
    '# Обратная проверка: после снятия поясняющего блока, удаления добавленной',
    '# строки подключения и обратных переименований копия сравнивается с',
    '# продуктовым файлом строка в строку.',
    "# вхождений продуктового шага «_pos++;» в продуктовом файле: $factorInProduction",
    "# вхождений шага «_pos += _seqLen;» в копии: $factorInCopy",
    "# расхождений после обратной подстановки: $($mismatches.Count)"
)
if ($mismatches.Count -gt 0) { $diffLines += $mismatches }
Write-LfText -Path $diffPath -Text (($diffLines -join "`n") + "`n")

if ($mismatches.Count -gt 0) {
    Write-Host "ОСТАНОВКА: копия загрузчика отличается от продуктового файла не только фактором и четырьмя техническими строками; расхождений $($mismatches.Count)"
    Write-Host "подробности: $diffPath"
    exit 14
}
if ($factorInProduction -ne 1 -or $factorInCopy -ne 1) {
    Write-Host "ОСТАНОВКА: шаг позиции встречается не по одному разу (продуктовый $factorInProduction, копия $factorInCopy)"
    exit 14
}
Write-Host "единственный фактор подтверждён: копия отличается ровно одной содержательной строкой и четырьмя техническими"

# ── 5. A build of only this experiment owner ───────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$hostRoot/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $buildLog | Out-Host
$buildCode = $LASTEXITCODE
$buildWatch.Stop()
if ($buildCode -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $buildCode; журнал: $buildLog"
    exit 6
}
Write-Host "сборка успешна за $([Math]::Round($buildWatch.Elapsed.TotalSeconds, 1)) секунд"
if ($buildWatch.Elapsed.TotalSeconds -gt 600) {
    Write-Host "ОСТАНОВКА: сборка превысила предел 600 секунд"
    exit 8
}

# ── 6. One launch of the built assembly and a blocking wait ────────────────
$assembly = "$hostRoot/bin/Release/net9.0/P6801Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    exit 7
}

Append-ClaimLine -Path $claimPath -Line "stage = PROCESS_STARTED"
$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $resultRoot, $repository, $hostRoot) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdoutPath `
    -RedirectStandardError $stderrPath
$runCode = $process.ExitCode
$runWatch.Stop()
Append-ClaimLine -Path $claimPath -Line "stage = PROCESS_FINISHED exit=$runCode seconds=$([Math]::Round($runWatch.Elapsed.TotalSeconds, 3))"

Write-Host "--- вывод рабочего процесса ---"
if (Test-Path -LiteralPath $stdoutPath) { Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Out-Host }
if ((Test-Path -LiteralPath $stderrPath) -and (Get-Item -LiteralPath $stderrPath).Length -gt 0) {
    Write-Host "--- поток ошибок ---"
    Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Out-Host
}
Write-Host "--- код выхода рабочего процесса: $runCode; секунд $([Math]::Round($runWatch.Elapsed.TotalSeconds, 3)) ---"

# ── 7. Parsing the raw readings again and the summary of the byte facts ────
# The logs and the readings are NOT overwritten: they are only read and measured.
$jsonNames = @('environment.json', 'gold.json', 'before.json', 'after.json',
               'arms.json', 'metrics.json', 'status.json', 'failure.json')
foreach ($jsonName in $jsonNames) {
    $jsonPath = "$resultRoot/$jsonName"
    if (-not (Test-Path -LiteralPath $jsonPath)) {
        Write-Host "замечание: сырой файл отсутствует: $jsonPath"
        continue
    }
    try {
        [System.IO.File]::ReadAllText($jsonPath) | ConvertFrom-Json -Depth 64 | Out-Null
        Write-Host "сырой JSON разбирается: $jsonName"
    } catch {
        Write-Host "ОСТАНОВКА: файл не разбирается как JSON: $jsonPath — $($_.Exception.Message)"
        exit 12
    }
}

$stateFiles = @()
if (Test-Path -LiteralPath "$resultRoot/states") {
    $stateFiles = Get-ChildItem -LiteralPath "$resultRoot/states" -File -Filter *.json
}
foreach ($stateFile in $stateFiles) {
    try {
        [System.IO.File]::ReadAllText($stateFile.FullName) | ConvertFrom-Json -Depth 64 | Out-Null
    } catch {
        Write-Host "ОСТАНОВКА: файл состояния не разбирается как JSON: $($stateFile.FullName)"
        exit 12
    }
}
Write-Host "файлов состояния проверено: $($stateFiles.Count)"

# The final byte facts of all text files of the result: this is evidence
# of the agreement of the directory and not a defect. Nothing is normalised.
$factLines += ''
$factLines += '# текстовые файлы результата'
foreach ($file in Get-ChildItem -LiteralPath $resultRoot -File) {
    if ($file.Extension -in @('.log', '.txt', '.claim', '.md', '.json', '.diff')) {
        $facts = Get-ByteFacts -Path $file.FullName
        $factLines += "$($file.Name); $($facts.Bytes); $($facts.Crlf); $($facts.BareLf); $($facts.Bom); $($facts.Trailing); $($facts.Sha256)"
    }
}
$factLines += ''
$factLines += '# скрипт запуска, снятый на чтение после прогона'
$scriptFacts = Get-ByteFacts -Path "$hostRoot/Run-Experiment.ps1"
$factLines += "$($scriptFacts.Path); $($scriptFacts.Bytes); $($scriptFacts.Crlf); $($scriptFacts.BareLf); $($scriptFacts.Bom); $($scriptFacts.Trailing); $($scriptFacts.Sha256)"
Write-LfText -Path $factsPath -Text (($factLines -join "`n") + "`n")

Write-Host "--- побайтные факты сведены в $factsPath ---"
if ($runWatch.Elapsed.TotalSeconds -gt 1200) {
    Write-Host "замечание: прогон превысил предел 1200 секунд — это честный частичный результат, доза не повышается"
}

exit $runCode
