# The launcher of the experiment "the order of an outdated lesson and its correction"
# (card P67, the subcase about the order of an outdated lesson and a correction (P67.1),
# the check profile "English -> Russian" (D04), the passport of the experiment
# in force (P67-PRIMARY-01)).
#
# The order is strictly one and sequential:
#   1) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   2) an exclusive claim on the experiment owner before the first call to the model;
#   3) bringing the owner's own files to UTF-8 without a byte order mark and
#      CRLF line endings, without trailing spaces, BEFORE the build;
#   4) a comparison of the fingerprints of the product sources immediately before the build;
#   5) a build of only this owner in Release mode;
#   6) one run of the built assembly with its exit code returned;
#   7) bringing the logs to CRLF, parsing the raw JSON again and checking that
#      there are no trailing spaces in its own text files.
#
# All logs of the run are put next to the results, into
# experiments-v2/RP01-MICRO/P6701/results/attempt-0001.
# Git commands are not executed here: the parent does the publication after
# a personal check. The product sources, the product tests and other people's experiments do not
# change. Add-Content is not used: it adds its own line endings.

$ErrorActionPreference = 'Stop'

$hostRoot    = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6701'
$resultRoot  = "$hostRoot/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$statusPath  = "$resultRoot/status.json"
$claimPath   = "$resultRoot/execution.claim"
$buildLog    = "$resultRoot/build.log"
$stdoutPath  = "$resultRoot/run-stdout.log"
$stderrPath  = "$resultRoot/run-stderr.log"

# The fingerprints of the product files at the moment of the first reading by the executor.
# If a product source has changed, the mechanism that was read is no longer the same, and
# the conditions of the experiment must be pinned anew.
$firstReadPins = [ordered]@{
    '27.TranslationDomain/TranslationTrainedUnits.cs'        = '082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b'
    '27.TranslationDomain/TranslationMachine.cs'             = '4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c'
    '27.TranslationDomain/TranslationUnitContracts.cs'       = '3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5'
    '27.TranslationDomain/TranslationContracts.cs'           = 'f108368196afa4eadd765598558f0c8f413af914d571beccb5a2665523c72ca3'
    '27.TranslationDomain/TranslationRoutingFlow.cs'         = '9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f'
    '27.TranslationDomain/TranslationDirectionAdapters.cs'   = '48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33'
    '27.TranslationDomain/TranslationSemanticTokenizer.cs'   = '2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7'
    '27.TranslationDomain/TranslationCheckpointContracts.cs' = '4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f'
    '27.TranslationDomain/TranslationMemorySourceLaw.cs'     = 'd1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae'
}

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

# One way of writing text: UTF-8 without a byte order mark, CRLF line endings,
# trailing spaces removed.
function Write-CrlfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_ -replace '\s+$', '' }
    $body = ($lines -join "`r`n").TrimEnd("`r", "`n")
    if ($body.Length -gt 0) { $body = $body + "`r`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# Appending a line to the log of the claim by the same rules.
function Append-ClaimLine {
    param([string] $Path, [string] $Line)
    $existing = ''
    if (Test-Path -LiteralPath $Path) { $existing = [System.IO.File]::ReadAllText($Path) }
    Write-CrlfText -Path $Path -Text ($existing + $Line + "`n")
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
# a single lesson yet, so a repeat duplicates nothing.
$claimCreated = $false
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $claimText = @(
        "work = P67-PRIMARY-01 подслучай про порядок устаревшего урока и исправления (P67.1), профиль английский -> русский (D04)",
        "owner_pid = $PID",
        "started_utc = $([DateTime]::UtcNow.ToString('o'))",
        "stage = CLAIMED_BEFORE_BUILD"
    ) -join "`r`n"
    $claimBytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($claimText + "`r`n")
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
    Write-Host "продолжение разрешено: прошлая попытка упала до запуска рабочего процесса, уроков и обращений к модели не было"
}
Write-Host "запуск допущен: заявка $claimPath"

# ── 3. The encoding and the line endings of the experiment owner's own files ──
# This script itself is not in the list: it is already being executed, and rewriting its
# file during its own run is not safe.
$ownFiles = @(
    'experiments-v2/RP01-MICRO/P6701/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P6701/Program.cs'
)
foreach ($relative in $ownFiles) {
    $full = Join-Path $repository $relative
    $text = [System.IO.File]::ReadAllText($full)
    Write-CrlfText -Path $full -Text $text
    $bytes = [System.IO.File]::ReadAllBytes($full)
    $bomPresent = ($bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191)
    $bareLf = 0
    for ($i = 0; $i -lt $bytes.Length; $i++) {
        if ($bytes[$i] -eq 10 -and ($i -eq 0 -or $bytes[$i - 1] -ne 13)) { $bareLf++ }
    }
    $trailing = ([regex]::Matches([System.IO.File]::ReadAllText($full), '[^\S\r\n][\r\n]')).Count
    if ($bomPresent -or $bareLf -gt 0 -or $trailing -gt 0) {
        Write-Host "ОСТАНОВКА: файл $relative не приведён к UTF-8 без метки порядка байтов, CRLF и без хвостовых пробелов (метка=$bomPresent, одиночных LF=$bareLf, хвостовых пробелов=$trailing)"
        exit 10
    }
    Write-Host "проверен до сборки: $relative (CRLF, без метки порядка байтов, без хвостовых пробелов)"
}

# ── 4. Comparing the product sources immediately before the build ───────────
$allPinsMatch = $true
$pinLines = @()
foreach ($relative in $firstReadPins.Keys) {
    $full = Join-Path $repository $relative
    $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
    $expected = $firstReadPins[$relative]
    $pinLines += "$relative = $actual"
    if ($actual -ne $expected) {
        $allPinsMatch = $false
        Write-Host "НЕСОВПАДЕНИЕ: $relative ожидался $expected, получен $actual"
    } else {
        Write-Host "совпал: $relative"
    }
}
Write-CrlfText -Path "$resultRoot/source-pins.txt" -Text ($pinLines -join "`n")
if (-not $allPinsMatch) {
    Write-Host "ОСТАНОВКА: продуктовый исходник изменился после первого чтения; закрепление требуется переиздать"
    exit 5
}

# ── 5. A build of only this experiment owner ───────────────────────────────
Write-Host "сборка хозяина опыта в режиме Release..."
& dotnet build "$hostRoot/Experiment.csproj" -c Release -v minimal 2>&1 |
    Tee-Object -FilePath $buildLog | Out-Host
$buildCode = $LASTEXITCODE
if ($buildCode -ne 0) {
    Write-Host "ОСТАНОВКА: сборка завершилась кодом $buildCode; журнал: $buildLog"
    exit 6
}
Write-Host "сборка успешна"

# ── 6. One run of the built assembly ───────────────────────────────────────
$assembly = "$hostRoot/bin/Release/net9.0/P6701Experiment.dll"
if (-not (Test-Path -LiteralPath $assembly)) {
    Write-Host "ОСТАНОВКА: собранная сборка не найдена: $assembly"
    exit 7
}

Append-ClaimLine -Path $claimPath -Line "stage = PROCESS_STARTED"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @($assembly, $resultRoot, $repository) `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdoutPath `
    -RedirectStandardError $stderrPath
$runCode = $process.ExitCode
Append-ClaimLine -Path $claimPath -Line "stage = PROCESS_FINISHED exit=$runCode"

Write-Host "--- вывод рабочего процесса ---"
if (Test-Path -LiteralPath $stdoutPath) { Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Out-Host }
if ((Test-Path -LiteralPath $stderrPath) -and (Get-Item -LiteralPath $stderrPath).Length -gt 0) {
    Write-Host "--- поток ошибок ---"
    Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Out-Host
}
Write-Host "--- код выхода рабочего процесса: $runCode ---"

# ── 7. The logs to CRLF, parsing the raw JSON again, trailing spaces ──────
foreach ($logPath in @($buildLog, $stdoutPath, $stderrPath)) {
    if (Test-Path -LiteralPath $logPath) {
        Write-CrlfText -Path $logPath -Text ([System.IO.File]::ReadAllText($logPath))
        Write-Host "журнал приведён к CRLF: $logPath"
    }
}

$jsonNames = @('environment.json', 'gold.json', 'fixture-keys.json', 'before.json', 'after.json',
               'raw-flow-answers.json', 'arms.json', 'metrics.json', 'status.json', 'failure.json')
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

# The final hygiene check of its own text files: zero trailing spaces.
# The pattern covers any whitespace character before a line feed.
$hygiene = @()
foreach ($file in Get-ChildItem -LiteralPath $resultRoot -File) {
    if ($file.Extension -in @('.log', '.txt', '.claim', '.md')) {
        $content = [System.IO.File]::ReadAllText($file.FullName)
        $trailing = ([regex]::Matches($content, '[^\S\r\n][\r\n]')).Count
        $hygiene += "$($file.Name) : хвостовых пробелов $trailing"
        if ($trailing -gt 0) {
            Write-Host "ОСТАНОВКА: в файле результата остались хвостовые пробелы: $($file.FullName)"
            exit 11
        }
    }
}
Write-Host "--- гигиена текстовых файлов результата ---"
foreach ($line in $hygiene) { Write-Host "  $line" }

exit $runCode
