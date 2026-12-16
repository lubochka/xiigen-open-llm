# The launcher of the experiment "choosing the sign of a result" (the card about the rest of the protective
# return of the sampler, number 75, subcase 75.1, the passport of the experiment
# in force P75-PRIMARY-01).
#
# The order is strictly one and sequential:
#   1) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   2) an exclusive claim on the experiment owner, before the first build and before the first
#      call to the model;
#   3) the byte facts of the owner's own files: the line ends, the byte order
#      mark, real trailing spaces, the fingerprints. The bytes are not normalised;
#   4) pinning the actual fingerprints of the product sources and a MACHINE
#      check of the only factor: the historical arm A must match verbatim
#      the body of the product method at the state e9e491d009b^, while the common
#      extract of the closed cut-offs must match the present product file;
#   5) a build of only this owner in Release mode;
#   6) one launch of the built assembly, an ordinary blocking wait for the same
#      process and its exit code returned;
#   7) parsing the raw readings as JSON again and a summary of the byte facts, without
#      overwriting the files.
#
# There are no writing commands of the version control system here: only
# reading the history is used (git show, git rev-parse). The parent does the publication
# after a personal check. The product sources, the product tests and other people's experiments
# do not change. Add-Content is not used: it adds its own line endings.

$ErrorActionPreference = 'Stop'

$hostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501'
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

# The historical commit BEFORE which the behaviour of arm A lived in the product.
$historicalFixCommit = 'e9e491d009b'

# The product files on whose exact content the statements of the experiment depend.
# The sampler is the place of the only factor; the text generator is the consumer path shared by the two
# arms; the trainer is the common training path.
$strictPins = [ordered]@{
    '09.Inference/Sampler.cs'       = '4b4a8e25bbda93124ee57379cc79686d15822c2cf961c5c959afafc4139df99a'
    '09.Inference/TextGenerator.cs' = '0438819a11ece57b3fa76cca4480f015cb360312be6756e794337316f2e9b2c7'
    '04.TrainingLoop/Trainer.cs'    = 'f62ac9a1085a855e8eba237f3a27f7020f298df27e94690ce923d377c251038e'
}

# The other product files of the shared path: the fingerprints are recorded as a fact.
$recordedPins = @(
    '09.Inference/KvCache.cs',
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

# The files of the shared trained start: the identities are checked by the experiment program itself,
# here they are pinned as a fact before the build.
$sharedStartFiles = @(
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/bundle.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.weights.bin',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.optimizer.bin',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.rng.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/tokenizer.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/data.source.jsonl',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/data.material.json',
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/preparation.json'
)

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

# One way of writing text: UTF-8 without a byte order mark, the line endings are exactly those
# assembled in the string itself.
function Write-LfText {
    param([string] $Path, [string] $Text)
    [System.IO.File]::WriteAllText($Path, $Text, (New-Object System.Text.UTF8Encoding($false)))
}

function Append-ClaimLine {
    param([string] $Path, [string] $Line)
    $existing = ''
    if (Test-Path -LiteralPath $Path) { $existing = [System.IO.File]::ReadAllText($Path) }
    Write-LfText -Path $Path -Text ($existing + $Line + "`n")
}

function Get-ByteFacts {
    param([string] $Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $crlf = 0; $bareLf = 0; $trailing = 0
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

# Cut out the body of one method by its header: from the header line to the line with
# the closing bracket of the same indentation. The normalisation is only trimming spaces at
# the edges of a line, so that the comparison does not fail on indentation.
function Get-MethodBlock {
    param([string[]] $Lines, [string] $HeaderPattern)
    $start = -1
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        if ($Lines[$i] -match $HeaderPattern) { $start = $i; break }
    }
    if ($start -lt 0) { return $null }
    $depth = 0; $seen = $false
    for ($j = $start; $j -lt $Lines.Count; $j++) {
        $open = ([regex]::Matches($Lines[$j], '\{')).Count
        $close = ([regex]::Matches($Lines[$j], '\}')).Count
        if ($open -gt 0) { $seen = $true }
        $depth += $open - $close
        if ($seen -and $depth -le 0) {
            return ($Lines[$start..$j] | ForEach-Object { $_.Trim() }) -join "`n"
        }
    }
    return $null
}

# ── 1. Do not reissue an attempt already paid for ────────────────────────────
if (Test-Path -LiteralPath $statusPath) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $statusPath"
    Write-Host "Существующий результат читается, а не переиздаётся."
    exit 4
}

# ── 2. An indivisible claim "the launch is taken" before the build and the training ──
$claimCreated = $false
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $claimText = @(
        "work = P75-PRIMARY-01 подслучай про остаток защитного возврата выбиральщика (P75.1), домен C# знак результата",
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
$ownFiles = @(
    "$hostRoot/Experiment.csproj",
    "$hostRoot/Program.cs",
    "$hostRoot/src/P7501HistoricalResidualSampler.cs",
    "$hostRoot/src/P7501SamplerBridge.cs",
    "$hostRoot/src/P7501ForcedRandom.cs",
    "$hostRoot/src/Libs/InferenceBridge/InferenceBridge.csproj"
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

# ── 4. Pinning the fingerprints and the machine check of the only factor ───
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

# The tip of the history and the historical snapshot are recorded as a fact.
Push-Location $repository
try {
    $headSha = (& git rev-parse HEAD) 2>&1
    $historicalSha = (& git rev-parse "$historicalFixCommit^") 2>&1
    $historicalSource = (& git show "$historicalFixCommit^:09.Inference/Sampler.cs") 2>&1
} finally {
    Pop-Location
}
$pinLines += ''
$pinLines += "# вершина истории = $headSha"
$pinLines += "# исторический снимок плеча A = $historicalFixCommit^ = $historicalSha"
Write-LfText -Path $pinsPath -Text (($pinLines -join "`n") + "`n")

if (-not $allPinsMatch) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# The machine check of the only factor.
$productLines = [System.IO.File]::ReadAllText((Join-Path $repository '09.Inference/Sampler.cs')) -split "`r`n|`n"
$historyLines = ($historicalSource -join "`n") -split "`r`n|`n"
$copyPath = "$hostRoot/src/P7501HistoricalResidualSampler.cs"
$copyLines = [System.IO.File]::ReadAllText($copyPath) -split "`r`n|`n"

$problems = @()

# (a) The historical sampling body must be present verbatim in the copy of the experiment.
$historyBody = Get-MethodBlock -Lines $historyLines -HeaderPattern 'private static int MultinomialSample\(Tensor probs, Random random\)'
$copyBody = Get-MethodBlock -Lines $copyLines -HeaderPattern 'public static int HistoricalMultinomialSample\(Tensor probs, Random random\)'
if ($null -eq $historyBody) { $problems += 'не удалось вырезать историческое тело MultinomialSample из снимка' }
if ($null -eq $copyBody) { $problems += 'не удалось вырезать тело HistoricalMultinomialSample из копии опыта' }
if ($historyBody -and $copyBody) {
    # Exactly the meaningful sampling lines are taken from the historical body.
    $historyCore = ($historyBody -split "`n" | Where-Object { $_ -match 'random\.NextDouble|double acc|for \(int i|acc \+= probs|if \(r < acc\)|return probs\.Shape\.TotalElements - 1;' }) -join "`n"
    $copyCore = ($copyBody -split "`n" | Where-Object { $_ -match 'random\.NextDouble|double acc|for \(int i|acc \+= probs|if \(r < acc\)|return probs\.Shape\.TotalElements - 1;' }) -join "`n"
    if ($historyCore -ne $copyCore) {
        $problems += "историческое тело выборки не совпало дословно.`nснимок:`n$historyCore`nкопия:`n$copyCore"
    }
}

# (b) The common extract of the closed cut-offs must match the PRESENT product.
foreach ($method in @('private static Tensor TopKFilter\(Tensor logits, int k\)',
                      'private static Tensor TopKMask\(Tensor logits, int k\)',
                      'private static Tensor TopPFilter\(Tensor logits, float p\)')) {
    $fromProduct = Get-MethodBlock -Lines $productLines -HeaderPattern $method
    $fromCopy = Get-MethodBlock -Lines $copyLines -HeaderPattern $method
    if ($null -eq $fromProduct) { $problems += "не найден продуктовый метод по образцу $method"; continue }
    if ($null -eq $fromCopy) { $problems += "не найдена выписка метода по образцу $method"; continue }
    if ($fromProduct -ne $fromCopy) { $problems += "выписка отсечения расходится с продуктом: $method" }
}

# (c) The factor must be in its places and only there.
# The bans are checked against the CODE and not against the explanations: the header comment
# of the historical arm quotes both factor lines on purpose, so that a reader
# sees what exactly was changed. Therefore the explanations are removed from the text.
function Get-CodeOnly {
    param([string] $Text)
    $kept = @()
    foreach ($line in ($Text -split "`r`n|`n")) {
        $withoutInline = [regex]::Replace($line, '//.*$', '')
        if ($withoutInline.Trim().Length -gt 0) { $kept += $withoutInline }
    }
    return ($kept -join "`n")
}

$productText = [System.IO.File]::ReadAllText((Join-Path $repository '09.Inference/Sampler.cs'))
$copyText = [System.IO.File]::ReadAllText($copyPath)
$productCode = Get-CodeOnly -Text $productText
$copyCode = Get-CodeOnly -Text $copyText
if ($productCode -notmatch 'double r = random\.NextDouble\(\) \* mass;') { $problems += 'в нынешнем продукте не найдено растяжение случайной величины на массу' }
if ($productCode -notmatch 'return lastPositiveIndex;') { $problems += 'в нынешнем продукте не найден возврат последнего положительного кандидата' }
if ($productCode -notmatch 'SAMPLER_INVALID_PROBABILITY_MASS') { $problems += 'в нынешнем продукте не найдено отвержение недопустимой общей массы' }
if ($copyCode -match 'NextDouble\(\) \* mass') { $problems += 'в коде исторического плеча A не должно быть растяжения на массу' }
if ($copyCode -match 'lastPositiveIndex') { $problems += 'в коде исторического плеча A не должно быть последнего положительного кандидата' }
if ($copyCode -match 'SAMPLER_INVALID_PROBABILITY_MASS') { $problems += 'в коде исторического плеча A не должно быть отвержения недопустимой общей массы' }
if ($copyCode -notmatch 'return probs\.Shape\.TotalElements - 1;') { $problems += 'в историческом плече A не найден возврат последнего номера словаря' }

# (d) The condition inside the loop must be the same in the two arms.
$productStrict = ([regex]::Matches($productCode, 'if \(r < acc\) return i;')).Count
$copyStrict = ([regex]::Matches($copyCode, 'if \(r < acc\) return i;')).Count
if ($productStrict -lt 1 -or $copyStrict -lt 1) { $problems += "условие «r < acc» найдено не в обоих плечах (продукт $productStrict, копия $copyStrict)" }

$diffLines = @(
    '# Единственный фактор опыта: остаток защитного возврата и неразрывно связанное',
    '# с ним растяжение случайной величины на фактическую общую массу.',
    '#',
    "# вершина истории: $headSha",
    "# исторический снимок плеча A: $historicalFixCommit^ = $historicalSha",
    "# продуктовый файл: $(Join-Path $repository '09.Inference/Sampler.cs')",
    "#   строк $($productLines.Count); отпечаток $((Get-FileHash -LiteralPath (Join-Path $repository '09.Inference/Sampler.cs') -Algorithm SHA256).Hash.ToLowerInvariant())",
    "# копия плеча A: $copyPath",
    "#   строк $($copyLines.Count); отпечаток $((Get-FileHash -LiteralPath $copyPath -Algorithm SHA256).Hash.ToLowerInvariant())",
    '',
    '--- a/09.Inference/Sampler.cs @ e9e491d009b^  (плечо A: историческое поведение, воспроизведено только в копии опыта)',
    '+++ b/09.Inference/Sampler.cs @ HEAD          (плечо B: нынешний продуктовый код, вызывается как есть)',
    '',
    '@@ СОБСТВЕННО ФАКТОР, часть 1: растяжение случайной величины @@',
    '-        double r   = random.NextDouble();',
    '+        double r = random.NextDouble() * mass;',
    '',
    '@@ СОБСТВЕННО ФАКТОР, часть 2: что отдаёт защитный возврат @@',
    '-        return probs.Shape.TotalElements - 1;      // последний НОМЕР СЛОВАРЯ',
    '+        return lastPositiveIndex;                   // последний кандидат с ПОЛОЖИТЕЛЬНОЙ вероятностью',
    '',
    '@@ СОБСТВЕННО ФАКТОР, часть 3: пустая опора @@',
    '-        (исторически не проверялась)',
    '+        if (!double.IsFinite(mass) || mass <= 0d || lastPositiveIndex < 0)',
    '+            throw new InvalidOperationException("SAMPLER_INVALID_PROBABILITY_MASS");',
    '',
    '@@ НЕ фактор: условие внутри цикла одинаково в двух плечах @@',
    '         if (r < acc) return i;',
    "# вхождений «if (r < acc) return i;»: в продукте $productStrict, в копии $copyStrict",
    '',
    '# Общие для двух плеч отсечения (температура, число кандидатов, сумма',
    '# вероятностей) выписаны в копию опыта ДОСЛОВНО из нынешнего продуктового',
    '# файла и фактором не являются: сравнение методов строка в строку выполнено',
    '# ниже. Выписка понадобилась только из-за модификатора private.',
    "# расхождений машинной проверки единственного фактора: $($problems.Count)"
)
if ($problems.Count -gt 0) { $diffLines += ''; $diffLines += $problems }
Write-LfText -Path $diffPath -Text (($diffLines -join "`n") + "`n")

if ($problems.Count -gt 0) {
    Write-Host "ОСТАНОВКА: машинная проверка единственного фактора нашла расхождений: $($problems.Count)"
    Write-Host "подробности: $diffPath"
    foreach ($problem in $problems) { Write-Host "  - $problem" }
    exit 14
}
Write-Host "единственный фактор подтверждён машинно: историческое тело выборки совпало дословно, выписка отсечений совпала с продуктом"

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
$assembly = "$hostRoot/bin/Release/net9.0/P7501Experiment.dll"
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
$jsonNames = @('environment.json', 'gold.json', 'before.json', 'after.json',
               'arms.json', 'metrics.json', 'status.json', 'failure.json',
               'tokenizer-adapter.json', 'S1.rng.json')
foreach ($jsonName in $jsonNames) {
    $jsonPath = "$resultRoot/$jsonName"
    if (-not (Test-Path -LiteralPath $jsonPath)) {
        Write-Host "замечание: сырой файл отсутствует: $jsonPath"
        continue
    }
    $raw = [System.IO.File]::ReadAllText($jsonPath)
    if ([string]::IsNullOrWhiteSpace($raw) -or $raw.Trim() -eq '{}') {
        Write-Host "ОСТАНОВКА: сырой файл пуст или сериализовался пустым объектом: $jsonPath"
        exit 12
    }
    try {
        $raw | ConvertFrom-Json -Depth 64 | Out-Null
        Write-Host "сырой JSON разбирается и непуст: $jsonName ($($raw.Length) знаков)"
    } catch {
        Write-Host "ОСТАНОВКА: файл не разбирается как JSON: $jsonPath — $($_.Exception.Message)"
        exit 12
    }
}

$stepFiles = @()
if (Test-Path -LiteralPath $resultRoot) {
    $stepFiles = Get-ChildItem -LiteralPath $resultRoot -File -Filter 'step-*.exit'
}
Write-Host "файлов кода возврата этапов: $($stepFiles.Count)"
foreach ($stepFile in $stepFiles) {
    $stepText = [System.IO.File]::ReadAllText($stepFile.FullName)
    $stepExit = [regex]::Match($stepText, 'exit\s*=\s*(?<code>-?\d+)').Groups['code'].Value
    $stepHuman = [regex]::Match($stepText, 'human\s*=\s*(?<human>.+)').Groups['human'].Value
    Write-Host "  $($stepFile.Name): код $stepExit — $stepHuman"
}

$factLines += ''
$factLines += '# текстовые файлы результата'
foreach ($file in Get-ChildItem -LiteralPath $resultRoot -File) {
    if ($file.Extension -in @('.log', '.txt', '.claim', '.md', '.json', '.diff', '.exit')) {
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
