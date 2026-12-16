# Launching experiment number 77, subcase 77.1, "a rare class and the denominator of a score".
# The domain of the training: trust in a source of C# code.
#
# The order is strictly the one that the passport requires:
#   1. the byte facts of its own files (a byte order mark breaks the build);
#   2. AN EXCLUSIVE CLAIM on the attempt, before the build;
#   3. a check that there is no terminal receipt: we do not repeat a paid attempt;
#   4. the fingerprints of the product sources and the difference of the arms, before the first call
#      to the model;
#   5. the machine check of the only factor (the panel of the report and only it);
#   6. a Release build with its own time limit;
#   7. one run with its own time limit;
#   8. a check that every saved file is not empty and can be parsed;
#   9. a summary of the stage codes and the terminal code returned.
#
# The launch command:
#   pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7701/Run-Experiment.ps1"

[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$hostRoot   = $PSScriptRoot -replace '\\', '/'
$repoRoot   = 'C:/Projects/llm_mvp_core'
$resultRoot = "$hostRoot/results/attempt-0001"
$statusPath = "$resultRoot/status.json"
$claimPath  = "$resultRoot/execution.claim"

$buildDeadlineSec = 600
$runDeadlineSec   = 1200
$totalDeadlineSec = 1800
$totalWatch = [System.Diagnostics.Stopwatch]::StartNew()

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch { }

New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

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

# The byte facts of a file. Line endings are counted BY BYTES: a search by lines
# matches every line and gives a false number.
function Get-ByteFacts {
    param([string] $Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $crlf = 0; $bareLf = 0
    for ($i = 0; $i -lt $bytes.Length; $i++) {
        if ($bytes[$i] -eq 10) {
            if ($i -gt 0 -and $bytes[$i - 1] -eq 13) { $crlf++ } else { $bareLf++ }
        }
    }
    $bom = ($bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191)
    $sha = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    [pscustomobject]@{
        Path = $Path; Bytes = $bytes.Length; Crlf = $crlf; BareLf = $bareLf
        Bom = $bom; Sha256 = $sha
    }
}

# Take off the explanatory comments. It is needed because otherwise the machine check
# of the only factor finds the forbidden words inside the explanations and gives
# a false alarm.
function Get-CodeOnly {
    param([string] $Text)
    $noBlock = [regex]::Replace($Text, '(?s)/\*.*?\*/', ' ')
    $lines = $noBlock -split "`n" | ForEach-Object { ($_ -replace '//.*$', '') }
    return ($lines -join "`n")
}

$ownFiles = @(
    "$hostRoot/Experiment.csproj",
    "$hostRoot/Program.cs",
    "$hostRoot/src/P7701StratifiedSplitSeam.cs",
    "$hostRoot/src/P7701TrustSeam.cs",
    "$hostRoot/src/P7701RareClassPanelReport.cs"
)

Write-Host '=== этап 1: побайтные факты своих файлов ==='
$factLines = @('файл; байт; пар CRLF; одиночных LF; метка порядка байтов; SHA256')
foreach ($own in $ownFiles) {
    if (-not (Test-Path -LiteralPath $own)) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: нет файла $own"
        exit 9
    }
    $facts = Get-ByteFacts -Path $own
    $factLines += "$($facts.Path); $($facts.Bytes); $($facts.Crlf); $($facts.BareLf); $($facts.Bom); $($facts.Sha256)"
    Write-Host "  $(Split-Path $own -Leaf): байт $($facts.Bytes), пар CRLF $($facts.Crlf), одиночных LF $($facts.BareLf), метка $($facts.Bom)"
    if ($facts.Bom) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: в начале файла $own стоит метка порядка байтов, она ломает сборку"
        exit 10
    }
}

Write-Host '=== этап 2: исключительная заявка на попытку (до сборки) ==='
$claimText = @"
опыт = P77.1 — редкий класс и знаменатель оценки
паспорт = P77-PRIMARY-01
домен = доверие источнику кода на языке C#
хозяин = $hostRoot
результаты = $resultRoot
процесс = $PID
начало = $(Get-Date -Format o)
stage = CLAIMED_BEFORE_BUILD
"@
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::Read)
    $claimBytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($claimText + "`n")
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Flush()
    $claimStream.Dispose()
    Write-Host "  заявка создана: $claimPath"
} catch [System.IO.IOException] {
    Write-Host 'ОСТАНОВ: заявка на эту попытку уже существует — попытка уже оплачена или идёт прямо сейчас.'
    Write-Host "  файл заявки: $claimPath"
    if (Test-Path -LiteralPath $claimPath) { Get-Content -LiteralPath $claimPath -Encoding UTF8 | Out-Host }
    exit 13
}

Write-Host '=== этап 3: проверка отсутствия терминального чека ==='
if (Test-Path -LiteralPath $statusPath) {
    Write-Host 'ОСТАНОВ: терминальный чек этой попытки уже существует, повторять оплаченную попытку запрещено.'
    Write-Host "  файл чека: $statusPath"
    Append-ClaimLine -Path $claimPath -Line 'stage = STOPPED_EXISTING_RECEIPT'
    exit 4
}
Write-Host '  терминального чека нет, попытка новая'

Write-Host '=== этап 4: отпечатки продуктовых исходников и разница плеч ==='
$sourceFiles = @(
    "$repoRoot/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs",
    "$repoRoot/35.ExperimentsV2/Infrastructure/StratifiedSplit.cs"
)
$pinLines = @('# Отпечатки закреплены до сборки и до первого обращения к модели.', '')
foreach ($src in $sourceFiles) {
    if (-not (Test-Path -LiteralPath $src)) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: нет продуктового исходника $src"
        Append-ClaimLine -Path $claimPath -Line 'stage = SOURCE_MISSING'
        exit 11
    }
    $f = Get-ByteFacts -Path $src
    $pinLines += "$($f.Path); байт $($f.Bytes); SHA256 $($f.Sha256)"
    Write-Host "  $(Split-Path $src -Leaf): SHA256 $($f.Sha256)"
}
$pinLines += ''
$pinLines += '# Свои файлы опыта'
$pinLines += $factLines

$scorerCode = Get-CodeOnly -Text ([System.IO.File]::ReadAllText($sourceFiles[0]))
$splitCode  = Get-CodeOnly -Text ([System.IO.File]::ReadAllText($sourceFiles[1]))
$seamCode   = Get-CodeOnly -Text ([System.IO.File]::ReadAllText("$hostRoot/src/P7701TrustSeam.cs"))
$splitSeam  = Get-CodeOnly -Text ([System.IO.File]::ReadAllText("$hostRoot/src/P7701StratifiedSplitSeam.cs"))
$panelCode  = Get-CodeOnly -Text ([System.IO.File]::ReadAllText("$hostRoot/src/P7701RareClassPanelReport.cs"))

Write-Host '=== этап 5: машинная проверка единственного фактора ==='
$problems = @()

# 5.1. Arm A must stay the present product: the product vote
#      is still not weighted by distance and takes five neighbours by the number
#      of votes, while the lower cut-off of the split is in place.
if ($scorerCode -notmatch '\.Take\(5\)') {
    $problems += 'в продуктовом оценщике не найдено .Take(5): число соседей изменилось, плечо A больше не является нынешним продуктом'
}
if ($scorerCode -notmatch 'OrderByDescending\(g\s*=>\s*g\.Count\(\)\)') {
    $problems += 'в продуктовом оценщике не найдено голосование по числу голосов OrderByDescending(g => g.Count()): голос мог стать взвешенным'
}
if ($scorerCode -notmatch 'Math\.Max\(0,\s*1f\s*-\s*f\.UpdateDaysAgo\s*/\s*365f\)') {
    $problems += 'в продуктовом оценщике не найдена отсечка признака давности Math.Max(0, 1f - f.UpdateDaysAgo / 365f)'
}
if ($scorerCode -notmatch 'f\.PopularityScore\s*/\s*3f') {
    $problems += 'в продуктовом оценщике не найдено деление популярности на три f.PopularityScore / 3f'
}
if ($splitCode -notmatch 'Math\.Max\(1,\s*\(int\)\(items\.Count\s*\*\s*trainRatio\)\)') {
    $problems += 'в продуктовом разделении не найдена нижняя отсечка Math.Max(1, (int)(items.Count * trainRatio))'
}

# 5.2. The copy of the seam must match the product in the same four places.
if ($seamCode -notmatch '\.Take\(5\)') { $problems += 'в копии шва нет .Take(5)' }
if ($seamCode -notmatch 'OrderByDescending\(g\s*=>\s*g\.Count\(\)\)') { $problems += 'в копии шва нет голосования по числу голосов' }
if ($seamCode -notmatch 'Math\.Max\(0,\s*1f\s*-\s*f\.UpdateDaysAgo\s*/\s*365f\)') { $problems += 'в копии шва изменена нормализация признака давности' }
if ($seamCode -notmatch 'f\.PopularityScore\s*/\s*3f') { $problems += 'в копии шва изменено деление популярности' }
if ($splitSeam -notmatch 'Math\.Max\(1,\s*\(int\)\(items\.Count\s*\*\s*trainRatio\)\)') { $problems += 'в копии разделения изменена нижняя отсечка' }

# 5.3. The main check of the factor: the file of the report panel HAS NO RIGHT to compute
#      the trainable part. It must call neither the building of the vector, nor
#      the distance, nor the training pass, nor the reading of the memory, nor the split.
foreach ($forbidden in @('ToVector', 'EuclideanDist', 'Fit\(', 'Seam\.Read\(', 'Split\(', 'Take\(')) {
    if ($panelCode -match $forbidden) {
        $problems += "файл панели отчёта обращается к обучаемой части по образцу '$forbidden': фактор перестал быть только панелью"
    }
}

# 5.4. The difference of the arms is exactly the number of panels: arm A has one, arm B has two.
$armA = [regex]::Match($panelCode, '(?s)ArmAView.*?\];')
$armB = [regex]::Match($panelCode, '(?s)ArmBView.*?\];')
$armACount = ([regex]::Matches($armA.Value, 'BuildPanel\(')).Count
$armBCount = ([regex]::Matches($armB.Value, 'BuildPanel\(')).Count
Write-Host "  панелей в плече A: $armACount; в плече B: $armBCount"
if ($armACount -ne 1) { $problems += "у плеча A должна быть ровно одна панель, фактически $armACount" }
if ($armBCount -ne 2) { $problems += "у плеча B должно быть ровно две панели, фактически $armBCount" }

Write-LfText -Path "$resultRoot/source-pins.txt" -Text (($pinLines -join "`n") + "`n")

$diff = @(
    '# Единственный фактор опыта: панель отчёта и только она.',
    '# Файл: src/P7701RareClassPanelReport.cs',
    '',
    '  ПЛЕЧО A — нынешнее чтение (одна панель):',
    '      BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation)',
    '',
    '+ ПЛЕЧО B — предложение (та же панель плюс панель редкого класса):',
    '      BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation)',
    '+     BuildPanel("отдельная панель редкого класса LOW", "rare=3 независимые строки LOW", rarePanel)',
    '',
    '# Что НЕ менялось между плечами: число соседей (5), нормализация признаков,',
    '# разделение набора, метки, порядок строк, набор признаков, обучающий проход,',
    '# обученная таблица и сами девять выдач. Оба плеча читают ОДНИ И ТЕ ЖЕ выдачи.',
    '# Проценты двух панелей имеют РАЗНЫЕ знаменатели и не вычитаются друг из друга.'
) -join "`n"
Write-LfText -Path "$resultRoot/one-factor.diff" -Text ($diff + "`n")

if ($problems.Count -gt 0) {
    Write-Host 'ЭТАП НЕ ЗАВЕРШЁН: проверка единственного фактора нашла расхождения:'
    $problems | ForEach-Object { Write-Host "  - $_" }
    Write-LfText -Path "$resultRoot/one-factor-problems.txt" -Text (($problems -join "`n") + "`n")
    Append-ClaimLine -Path $claimPath -Line 'stage = ONE_FACTOR_CHECK_FAILED'
    exit 14
}
Write-Host '  единственный фактор подтверждён машинно'

Write-Host '=== этап 6: сборка Release ==='
Append-ClaimLine -Path $claimPath -Line 'stage = BUILD_STARTED'
$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
$buildLog = "$resultRoot/build.log"
& dotnet build "$hostRoot/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $buildLog | Out-Host
$buildCode = $LASTEXITCODE
$buildWatch.Stop()
Write-Host "  сборка заняла $([math]::Round($buildWatch.Elapsed.TotalSeconds, 1)) с, код $buildCode"
if ($buildCode -ne 0) {
    Write-Host 'ЭТАП НЕ ЗАВЕРШЁН: сборка не прошла, подробности в build.log'
    Append-ClaimLine -Path $claimPath -Line 'stage = BUILD_FAILED'
    exit 6
}
if ($buildWatch.Elapsed.TotalSeconds -gt $buildDeadlineSec) {
    Write-Host "ЭТАП НЕ ЗАВЕРШЁН: срок сборки $buildDeadlineSec с превышен"
    Append-ClaimLine -Path $claimPath -Line 'stage = BUILD_DEADLINE_EXCEEDED'
    exit 8
}

$assembly = "$hostRoot/bin/Release/net9.0/P7701Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ЭТАП НЕ ЗАВЕРШЁН: собранная сборка не найдена: $assembly"
    Append-ClaimLine -Path $claimPath -Line 'stage = ASSEMBLY_MISSING'
    exit 7
}

Write-Host '=== этап 7: один прогон опыта ==='
Append-ClaimLine -Path $claimPath -Line 'stage = RUN_STARTED'
$stdoutPath = "$resultRoot/run-stdout.log"
$stderrPath = "$resultRoot/run-stderr.log"
$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$proc = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $resultRoot) `
    -NoNewWindow -PassThru `
    -RedirectStandardOutput $stdoutPath `
    -RedirectStandardError $stderrPath
$exited = $proc.WaitForExit($runDeadlineSec * 1000)
$runWatch.Stop()
if (-not $exited) {
    Write-Host "ЭТАП НЕ ЗАВЕРШЁН: прогон не уложился в срок $runDeadlineSec с; процесс $($proc.Id) ещё жив"
    Append-ClaimLine -Path $claimPath -Line 'stage = RUN_DEADLINE_EXCEEDED'
    exit 15
}
$runCode = $proc.ExitCode
Write-Host "  прогон занял $([math]::Round($runWatch.Elapsed.TotalSeconds, 1)) с, код $runCode"
if (Test-Path -LiteralPath $stdoutPath) { Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Out-Host }
if ((Test-Path -LiteralPath $stderrPath) -and (Get-Item -LiteralPath $stderrPath).Length -gt 0) {
    Write-Host '  поток ошибок прогона:'
    Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Out-Host
}

Write-Host '=== этап 8: проверка непустоты и разбора сохранённых файлов ==='
$required = @('environment.json', 'gold.json', 'source-pins-runtime.json', 'split.json',
              'before.json', 'fit.json', 'predictions.json', 'arms.json',
              'after.json', 'metrics.json', 'feature-findings.json', 'status.json')
foreach ($name in $required) {
    $jsonPath = "$resultRoot/$name"
    if (-not (Test-Path -LiteralPath $jsonPath)) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: не сохранён обязательный файл $name"
        Append-ClaimLine -Path $claimPath -Line 'stage = REQUIRED_JSON_MISSING'
        exit 12
    }
    $len = (Get-Item -LiteralPath $jsonPath).Length
    try {
        $parsed = Get-Content -LiteralPath $jsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $props = ($parsed | Get-Member -MemberType NoteProperty | Measure-Object).Count
    } catch {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: файл $name не разбирается как JSON: $($_.Exception.Message)"
        Append-ClaimLine -Path $claimPath -Line 'stage = REQUIRED_JSON_UNPARSABLE'
        exit 12
    }
    if ($len -lt 16 -or $props -lt 1) {
        Write-Host "ЭТАП НЕ ЗАВЕРШЁН: файл $name пустой — байт $len, полей верхнего уровня $props"
        Append-ClaimLine -Path $claimPath -Line 'stage = REQUIRED_JSON_EMPTY'
        exit 12
    }
    Write-Host "  $name — байт $len, полей верхнего уровня $props"
}

Write-Host '=== этап 9: сводка кодов этапов ==='
Get-ChildItem -LiteralPath $resultRoot -Filter 'step-*.exit' | Sort-Object Name | ForEach-Object {
    $stepText = Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8
    $stepExit = [regex]::Match($stepText, 'exit\s*=\s*(?<code>-?\d+)').Groups['code'].Value
    $stepName = [regex]::Match($stepText, 'название\s*=\s*(?<n>.*)').Groups['n'].Value.Trim()
    Write-Host "  $($_.Name): код $stepExit — $stepName"
}

$resultFacts = @('файл; байт; пар CRLF; одиночных LF; метка порядка байтов; SHA256')
Get-ChildItem -LiteralPath $resultRoot -File | Sort-Object Name | ForEach-Object {
    $f = Get-ByteFacts -Path $_.FullName
    $resultFacts += "$($_.Name); $($f.Bytes); $($f.Crlf); $($f.BareLf); $($f.Bom); $($f.Sha256)"
}
Write-LfText -Path "$resultRoot/byte-facts.txt" -Text (($resultFacts -join "`n") + "`n")

$totalWatch.Stop()
Write-Host "=== итог: сборка $([math]::Round($buildWatch.Elapsed.TotalSeconds,1)) с, прогон $([math]::Round($runWatch.Elapsed.TotalSeconds,1)) с, всего $([math]::Round($totalWatch.Elapsed.TotalSeconds,1)) с (срок $totalDeadlineSec с) ==="
Append-ClaimLine -Path $claimPath -Line "stage = FINISHED exit=$runCode build_sec=$([math]::Round($buildWatch.Elapsed.TotalSeconds,1)) run_sec=$([math]::Round($runWatch.Elapsed.TotalSeconds,1)) total_sec=$([math]::Round($totalWatch.Elapsed.TotalSeconds,1))"
exit $runCode
