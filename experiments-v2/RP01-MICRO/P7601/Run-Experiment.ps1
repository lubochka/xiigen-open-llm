# The launcher of the experiment "the boundary of an unfinished character in the UTF-8 encoding" (the card
# about the tail and damage inside an answer, number 76, subcase 76.1, the passport
# of the experiment in force P76-PRIMARY-01).
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner, before the build and before the first
#      call to the model;
#   2) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   3) the byte facts of the owner's own files: the byte order mark,
#      real trailing spaces, the fingerprints. The bytes are not normalised;
#   4) pinning the actual fingerprints of the product sources and a MACHINE
#      check of the only factor: arm A must be the present
#      product decoder, while the rule of arm B must not have the loop
#      "cut off a byte at a time until it becomes valid";
#   5) a build of only this owner in Release mode;
#   6) one launch of the built assembly, an ordinary blocking wait for the same
#      process and its exit code returned;
#   7) parsing the raw readings as JSON again and a summary of the byte facts, without
#      overwriting the files.
#
# There are no writing commands of the version control system here: only
# reading is used (git rev-parse, git status). The parent does the publication after
# a personal check. The product sources, the product tests and other people's experiments do not
# change. Add-Content is not used: it adds its own line endings.

$ErrorActionPreference = 'Stop'

$hostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601'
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
# The decoder is the place of the only factor (arm A); the text generator and
# the sampler are the path of getting the bytes shared by the two arms; the trainer is the common
# training path. The fingerprints were taken before the launch, with a clean working tree of these
# six product projects at the tip of codex/dpo-implementation.
$strictPins = [ordered]@{
    '01.Tokenizer/BpeTokenizer.cs'   = '1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b'
    '09.Inference/TextGenerator.cs'  = '0438819a11ece57b3fa76cca4480f015cb360312be6756e794337316f2e9b2c7'
    '09.Inference/Sampler.cs'        = '4b4a8e25bbda93124ee57379cc79686d15822c2cf961c5c959afafc4139df99a'
    '04.TrainingLoop/Trainer.cs'     = 'f62ac9a1085a855e8eba237f3a27f7020f298df27e94690ce923d377c251038e'
}

# The other product files of the shared path: the fingerprints are recorded as a fact.
$recordedPins = @(
    '09.Inference/KvCache.cs',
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
    'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/preparation.json'
)

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

# One way of writing text: UTF-8 without a byte order mark.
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

# Take the explanations off the text, leaving only the code. THIS IS MANDATORY: the header
# comments of the rule of arm B deliberately describe the forbidden loop "cut off a byte
# at a time until it becomes valid", so that a reader sees what is absent here.
# A search for the forbidden patterns in the text together with the explanations would give a false
# alarm.
function Get-CodeOnly {
    param([string] $Text)
    $kept = @()
    $inBlockComment = $false
    foreach ($line in ($Text -split "`r`n|`n")) {
        $work = $line
        if ($inBlockComment) {
            $end = $work.IndexOf('*/')
            if ($end -lt 0) { continue }
            $work = $work.Substring($end + 2)
            $inBlockComment = $false
        }
        $start = $work.IndexOf('/*')
        if ($start -ge 0) {
            $tailEnd = $work.IndexOf('*/', $start + 2)
            if ($tailEnd -ge 0) {
                $work = $work.Substring(0, $start) + $work.Substring($tailEnd + 2)
            } else {
                $work = $work.Substring(0, $start)
                $inBlockComment = $true
            }
        }
        $withoutInline = [regex]::Replace($work, '//.*$', '')
        if ($withoutInline.Trim().Length -gt 0) { $kept += $withoutInline }
    }
    return ($kept -join "`n")
}

# ── 1. An indivisible claim "the launch is taken" before the build and the training ──
$claimCreated = $false
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $claimText = @(
        "work = P76-PRIMARY-01 подслучай про обрезку незавершённого хвоста UTF-8 (P76.1), домен C# русская метка знака",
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
    # The calls to the model and the training updates happen ONLY inside
    # the worker process. Therefore a repeat is permitted exactly up to the stage
    # PROCESS_STARTED: a failure of the claim, a failure of the build or exceeding the build limit
    # cost not a single update and not a single call to the model. As
    # soon as the worker process was launched, the attempt counts as paid for and
    # is analysed from the saved files and not by a restart.
    $stagesBeforeAnyModelCall = @(
        'CLAIMED_BEFORE_BUILD', 'BUILD_STARTED', 'BUILD_FAILED', 'BUILD_DEADLINE_EXCEEDED', 'STOPPED_EXISTING_RECEIPT'
    )
    if ($stagesBeforeAnyModelCall -notcontains $lastStage) {
        Write-Host "ОСТАНОВКА: прошлая попытка дошла до стадии '$lastStage'; её исход разбирается по сохранённым файлам, а не перезапуском."
        exit 13
    }
    Append-ClaimLine -Path $claimPath -Line "restart_before_any_model_call_utc = $([DateTime]::UtcNow.ToString('o')) owner_pid = $PID last_stage_was = $lastStage"
    Append-ClaimLine -Path $claimPath -Line "stage = CLAIMED_BEFORE_BUILD"
    Write-Host "продолжение разрешено: прошлая попытка остановилась на стадии '$lastStage' — до запуска рабочего процесса, обновлений обучения и обращений к модели не было"
}
Write-Host "заявка создана: $claimPath"

# ── 2. Do not reissue an attempt already paid for ───────────────────────────
if (Test-Path -LiteralPath $statusPath) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $statusPath"
    Write-Host "Существующий результат читается, а не переиздаётся."
    Append-ClaimLine -Path $claimPath -Line "stage = STOPPED_EXISTING_RECEIPT"
    exit 4
}
Write-Host "терминального чека нет: оплаченной попытки по этому идентификатору и назначенному каталогу не обнаружено"

# ── 3. The byte facts of its own files, without normalisation ──────────────
$ownFiles = @(
    "$hostRoot/Experiment.csproj",
    "$hostRoot/Program.cs",
    "$hostRoot/src/P7601IncompleteUtf8TailTrim.cs",
    "$hostRoot/src/P7601GenerationCapture.cs"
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

# The tip of the history and the cleanness of the product dependencies are recorded as a fact.
Push-Location $repository
try {
    $headSha = (& git rev-parse HEAD) 2>&1
    $branchName = (& git rev-parse --abbrev-ref HEAD) 2>&1
    $dirtyDeps = (& git status --porcelain -- 01.Tokenizer 09.Inference 04.TrainingLoop 03.TransformerModel 10.LoRA 00.TensorCore) 2>&1
} finally {
    Pop-Location
}
$pinLines += ''
$pinLines += "# вершина истории = $headSha"
$pinLines += "# ветка = $branchName"
if ([string]::IsNullOrWhiteSpace(($dirtyDeps | Out-String).Trim())) {
    $pinLines += '# рабочее дерево шести продуктовых зависимостей чисто: опыт исполняется на опубликованном коде'
} else {
    $pinLines += '# ВНИМАНИЕ: в продуктовых зависимостях есть незакоммиченные правки:'
    foreach ($dirty in $dirtyDeps) { $pinLines += "#   $dirty" }
}
Write-LfText -Path $pinsPath -Text (($pinLines -join "`n") + "`n")

if (-not $allPinsMatch) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# The machine check of the only factor, ONLY against the code, without the explanations.
$decoderPath = Join-Path $repository '01.Tokenizer/BpeTokenizer.cs'
$decoderCode = Get-CodeOnly -Text ([System.IO.File]::ReadAllText($decoderPath))
$trimPath = "$hostRoot/src/P7601IncompleteUtf8TailTrim.cs"
$trimCode = Get-CodeOnly -Text ([System.IO.File]::ReadAllText($trimPath))
$hostCode = Get-CodeOnly -Text ([System.IO.File]::ReadAllText("$hostRoot/Program.cs"))
$captureCode = Get-CodeOnly -Text ([System.IO.File]::ReadAllText("$hostRoot/src/P7601GenerationCapture.cs"))

$problems = @()

# (a) Arm A is the present product: the decoder gives the bytes directly to
#     Encoding.UTF8.GetString, and it has no cutting of the tail.
if ($decoderCode -notmatch 'Encoding\.UTF8\.GetString\(bytes\)') {
    $problems += 'в продуктовом расшифровщике не найден прямой перевод байтов Encoding.UTF8.GetString(bytes): плечо A больше не является нынешним продуктом'
}
if ($decoderCode -match 'IncompleteUtf8|TrimTail|TrimIncomplete') {
    $problems += 'в продуктовом расшифровщике появилась обрезка хвоста: опыт о различии плеч потерял смысл'
}

# (b) The rule of arm B must contain the assigned markup of the leading bytes.
foreach ($required in @('0xC2', '0xDF', '0xE0', '0xEF', '0xF0', '0xF4', '0x80', '0xBF')) {
    if ($trimCode -notmatch [regex]::Escape($required)) {
        $problems += "в правиле плеча B не найдена граница разметки $required"
    }
}
if ($trimCode -notmatch 'InspectedTailWindowBytes\s*=\s*3') {
    $problems += 'в правиле плеча B окно просмотра не равно трём байтам'
}

# (c) THE FORBIDDEN pattern: the loop "cut off a byte at a time from the end until it becomes
#     valid". It is checked against the code, the explanations are already taken off.
if ($trimCode -match 'while\s*\(' -and $trimCode -match 'GetString') {
    $problems += 'в коде правила плеча B есть цикл вместе с переводом байтов: вероятен запрещённый цикл «отрезай, пока не станет валидно»'
}
if ($trimCode -match 'StrictlyValid|throwOnInvalidBytes') {
    $problems += 'правило плеча B не должно опираться на проверку валидности: удаление обязано зависеть только от разметки хвоста'
}

# (d) Arm A and arm B must call ONE AND THE SAME product
#     decoder; the only difference is the preliminary removal of the tail.
if ($hostCode -notmatch 'ReadArmA' -or $hostCode -notmatch 'ReadArmB') {
    $problems += 'в хозяине опыта нет двух плеч чтения'
}
$decodeCalls = ([regex]::Matches($hostCode, 'tokenizer\.Decode\(')).Count
if ($decodeCalls -lt 2) {
    $problems += "в хозяине опыта вызовов продуктового расшифровщика меньше двух: $decodeCalls"
}
if ($hostCode -notmatch 'P7601IncompleteUtf8TailTrim\.Trim\(bytes\)') {
    $problems += 'плечо B не применяет назначенное правило удаления хвоста'
}

# (e) There must be no updates that belong to a separate arm: the trainer
#     is called only in its own stage, and exactly once in the text of the program.
$trainCalls = ([regex]::Matches($hostCode, 'TrainSupervisedNextTokenStep\(')).Count
if ($trainCalls -ne 1) {
    $problems += "вызов обучателя встречается в программе $trainCalls раз вместо одного: доза обучения обязана быть одна"
}
if ($hostCode -notmatch 'ScheduleRepeats\s*=\s*200' -or $hostCode -notmatch 'AssignedTrainingSteps\s*=\s*400') {
    $problems += 'назначенная доза обучения в программе не равна 400 шагам по расписанию (T1, T2) x 200'
}

# (f) The end-of-answer marker must be passed into the generation as absent:
#     in the byte vocabulary the property EosToken equals 255, and the ordinary mode would silently
#     cut off the output at byte 0xFF.
if ($hostCode -notmatch 'int\?\s*verifiedEosToken\s*=\s*null') {
    $problems += 'в хозяине опыта маркер конца ответа не объявлен проверенно отсутствующим'
}
if ($captureCode -notmatch 'int\?\s*eosToken\s*=\s*verifiedEosToken') {
    $problems += 'повтор цикла порождения берёт маркер конца ответа не из проверенного значения'
}

$diffLines = @(
    '# Единственный фактор опыта: политика расшифровки одних и тех же выданных байтов.',
    '#',
    "# вершина истории: $headSha",
    "# ветка: $branchName",
    "# продуктовый расшифровщик (плечо A): $decoderPath",
    "#   отпечаток $((Get-FileHash -LiteralPath $decoderPath -Algorithm SHA256).Hash.ToLowerInvariant())",
    "# правило плеча B: $trimPath",
    "#   отпечаток $((Get-FileHash -LiteralPath $trimPath -Algorithm SHA256).Hash.ToLowerInvariant())",
    '',
    '--- плечо A: нынешний продуктовый расшифровщик, вызывается КАК ЕСТЬ, без правок',
    '+++ плечо B: тот же расшифровщик, но перед ним удаляется ровно один незавершённый хвост',
    '',
    '@@ ПЛЕЧО A (01.Tokenizer/BpeTokenizer.cs, метод Decode) @@',
    '     var bytes = tokens.SelectMany(...).ToArray();',
    '     return Encoding.UTF8.GetString(bytes);        // половинка буквы становится знаком-заменителем',
    '',
    '@@ ПЛЕЧО B (только каталог src этого опыта, перед тем же вызовом Decode) @@',
    '+    var trimmed = P7601IncompleteUtf8TailTrim.Trim(bytes);',
    '+    // удалить ровно финальный незавершённый хвост: ведущий байт многобайтовой',
    '+    // буквы (C2..DF / E0..EF / F0..F4), за которым идут ТОЛЬКО продолжения',
    '+    // (80..BF) и их МЕНЬШЕ требуемого; окно просмотра — последние 3 байта',
    '     return tokenizer.Decode(trimmed.KeptBytes);   // тот же продуктовый расшифровщик',
    '',
    '@@ ЧЕГО В ПЛЕЧЕ B НАМЕРЕННО НЕТ @@',
    '-    while (!StrictlyValid(bytes)) bytes = bytes[..^1];   // ЗАПРЕЩЁННЫЙ цикл:',
    '-        // на контроле FF 61 он отрезал бы 61, затем FF, выдал бы пустоту и',
    '-        // СКРЫЛ бы повреждение внутри ответа — нарушение договора сохранения',
    '',
    '@@ НЕ фактор: общие для двух плеч части @@',
    '     один общий обученный старт, одна доза обучения 400 шагов,',
    '     один замороженный набор выданных байтов, один и тот же выбиральщик,',
    '     одно и то же хранилище ключей-значений, один и тот же разбиватель текста',
    '',
    "# вызовов продуктового расшифровщика в хозяине: $decodeCalls",
    "# вызовов обучателя в хозяине: $trainCalls",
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
Write-Host "единственный фактор подтверждён машинно: плечо A — нынешний продукт, в плече B нет запрещённого цикла обрезки до валидности"

# ── 5. A build of only this experiment owner ───────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
Append-ClaimLine -Path $claimPath -Line "stage = BUILD_STARTED"
$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$hostRoot/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $buildLog | Out-Host
$buildCode = $LASTEXITCODE
$buildWatch.Stop()
if ($buildCode -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $buildCode; журнал: $buildLog"
    Append-ClaimLine -Path $claimPath -Line "stage = BUILD_FAILED exit=$buildCode"
    exit 6
}
Write-Host "сборка успешна за $([Math]::Round($buildWatch.Elapsed.TotalSeconds, 1)) секунд"
if ($buildWatch.Elapsed.TotalSeconds -gt 600) {
    Write-Host "ОСТАНОВКА: сборка превысила предел 600 секунд"
    Append-ClaimLine -Path $claimPath -Line "stage = BUILD_DEADLINE_EXCEEDED"
    exit 8
}

# ── 6. One launch of the built assembly and a blocking wait ────────────────
$assembly = "$hostRoot/bin/Release/net9.0/P7601Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    exit 7
}

Append-ClaimLine -Path $claimPath -Line "stage = PROCESS_STARTED"
$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $resultRoot) `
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
$jsonNames = @('environment.json', 'gold.json', 'before.json', 'training.json',
               'after.json', 'arms.json', 'metrics.json', 'status.json',
               'failure.json', 'tokenizer-adapter.json', 'S1.rng.json')
foreach ($jsonName in $jsonNames) {
    $jsonPath = "$resultRoot/$jsonName"
    if (-not (Test-Path -LiteralPath $jsonPath)) {
        Write-Host "замечание: сырой файл отсутствует: $jsonPath"
        continue
    }
    $raw = [System.IO.File]::ReadAllText($jsonPath)
    if ([string]::IsNullOrWhiteSpace($raw) -or $raw.Trim() -eq '{}' -or $raw.Trim() -eq '[]') {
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
