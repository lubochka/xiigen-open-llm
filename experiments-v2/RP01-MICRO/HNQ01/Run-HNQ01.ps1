# Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01): the only external entry.
# The shell itself finds the tools, atomically reserves the owner's claim,
# creates the results directory and then calls one after another the preparation,
# two builds, a run of the two arms and the summary. There are no parameters: all the paths are set.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Host01 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HNQ01'
$Repo = 'C:/Projects/llm_mvp_core'
$Work = "$Host01/work"
$Results = "$Host01/results"
$Logs = "$Host01/logs"
$Harness = "$Host01/harness"
$RunId = 'run01'
$SourcePin = 'fb9175cc752d41e1cb525e0609b7c96140940217'
$BuildWaitSliceMs = 60000
$BuildDeadlineMs = 120000
$RunDeadlineMs = 300000

# Progress messages are written straight to the console stream, so as not to get
# into the return value of the function that calls a child process.
function Write-Step([string]$text) {
    [Console]::Out.WriteLine("[HNQ01] " + $text)
}

function Refuse([string]$code, [string]$text) {
    [Console]::Out.WriteLine("[HNQ01] " + $code + ": " + $text)
    exit 2
}

# ── Checks before any copying, build, log and call of the real code ─────────

if (-not (Test-Path -LiteralPath $Harness)) {
    Refuse 'PATH_CONFLICT' "каталог заготовок отсутствует: $Harness"
}

$requiredTemplates = @('prepare.py', 'run.py', 'report.py', 'Program.cs.txt', 'LabProbe.cs.txt', 'Hnq.csproj.txt', 'manifest.json')
foreach ($name in $requiredTemplates) {
    if (-not (Test-Path -LiteralPath "$Harness/$name")) {
        Refuse 'PATH_CONFLICT' "заготовка отсутствует: $Harness/$name"
    }
}

$manifest = Get-Content -LiteralPath "$Harness/manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.sourcePin -ne $SourcePin) {
    Refuse 'PATH_CONFLICT' "закреплённый снимок в заготовке не совпадает с входом"
}

$claimPath = "$Host01/execution.claim"
if (Test-Path -LiteralPath $claimPath) {
    Refuse 'EXISTS_OR_UNKNOWN' "заявка владельца уже существует: $claimPath"
}

if (Test-Path -LiteralPath $Results) {
    $existing = @(Get-ChildItem -LiteralPath $Results -Recurse -Force -ErrorAction SilentlyContinue)
    Refuse 'EXISTS_OR_UNKNOWN' ("каталог результатов уже существует и содержит " + $existing.Count + " записей: $Results")
}

if (Test-Path -LiteralPath $Work) {
    $existingWork = @(Get-ChildItem -LiteralPath $Work -Recurse -Force -ErrorAction SilentlyContinue)
    if ($existingWork.Count -gt 0) {
        Refuse 'EXISTS_OR_UNKNOWN' ("рабочий каталог уже не пуст: $Work")
    }
}

# ── The shell finds the tools, not a human ──────────────────────────────────

# A name may resolve to several entries of the command catalogue, so exactly
# the first one in lookup order is taken, and its actual path is recorded.
$pythonCommand = @(Get-Command -Name 'python' -CommandType Application -ErrorAction SilentlyContinue) |
    Select-Object -First 1
if ($null -eq $pythonCommand) {
    $pythonCommand = @(Get-Command -Name 'python3' -CommandType Application -ErrorAction SilentlyContinue) |
        Select-Object -First 1
}
if ($null -eq $pythonCommand) {
    Refuse 'SETUP_MISSING_DEPENDENCY' 'python не найден в текущем каталоге команд'
}
$pythonPath = $pythonCommand.Source
$pythonVersion = (& $pythonPath --version 2>&1) -join ' '

$dotnetCommand = @(Get-Command -Name 'dotnet' -CommandType Application -ErrorAction SilentlyContinue) |
    Select-Object -First 1
if ($null -eq $dotnetCommand) {
    Refuse 'SETUP_MISSING_DEPENDENCY' 'dotnet не найден в текущем каталоге команд'
}
$dotnetPath = $dotnetCommand.Source
$dotnetVersion = (& $dotnetPath --version 2>&1) -join ' '
$dotnetRuntimes = (& $dotnetPath --list-runtimes 2>&1) | Where-Object { $_ -like 'Microsoft.NETCore.App 9.*' }
if (-not $dotnetRuntimes) {
    Refuse 'SETUP_MISSING_DEPENDENCY' 'рабочая среда Microsoft.NETCore.App 9 не установлена'
}

# ── Atomic owner's claim ────────────────────────────────────────────────────

$nonceBytes = [byte[]]::new(32)
[System.Security.Cryptography.RandomNumberGenerator]::Fill($nonceBytes)
$ownerNonce = ([System.BitConverter]::ToString($nonceBytes) -replace '-', '').ToLowerInvariant()
$ownerProcess = Get-Process -Id $PID
$ownerStartUtc = $ownerProcess.StartTime.ToUniversalTime().ToString('o')

$claimBody = [ordered]@{
    experimentId    = 'HNSW-QUERY-NORM-REUSE-01'
    shortId         = 'HNQ01'
    runId           = $RunId
    ownerNonce      = $ownerNonce
    ownerProcessId  = $PID
    ownerStartUtc   = $ownerStartUtc
    host            = $Host01
    work            = $Work
    results         = $Results
    sourcePin       = $SourcePin
    reservedUtc     = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Depth 5

$claimStream = $null
try {
    $claimStream = [System.IO.File]::Open(
        $claimPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::ReadWrite,
        [System.IO.FileShare]::Read)
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes($claimBody)
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Flush()
}
catch {
    Refuse 'EXISTS_OR_UNKNOWN' ("заявку владельца создать не удалось: " + $_.Exception.Message)
}

Write-Step "заявка владельца зарезервирована, процесс $PID"

# The logs appear only after the owner has secured the launch for itself.
New-Item -ItemType Directory -Path $Logs -Force | Out-Null

# Only the child processes of this launch receive the needed value.
$env:HNQ_OWNER_NONCE = $ownerNonce

$environmentRecord = [ordered]@{
    python          = @{ path = $pythonPath; version = $pythonVersion }
    dotnet          = @{ path = $dotnetPath; version = $dotnetVersion; runtimes = @($dotnetRuntimes) }
    powershell      = @{ path = (Get-Process -Id $PID).Path; version = $PSVersionTable.PSVersion.ToString() }
    ownerProcessId  = $PID
    ownerStartUtc   = $ownerStartUtc
    startedUtc      = (Get-Date).ToUniversalTime().ToString('o')
}
$environmentRecord | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$Logs/environment.json" -Encoding UTF8

# Only the owner creates the results directory and its claim of the study.
New-Item -ItemType Directory -Path $Results -Force | Out-Null
[ordered]@{
    experimentId   = 'HNSW-QUERY-NORM-REUSE-01'
    runId          = $RunId
    ownerProcessId = $PID
    ownerStartUtc  = $ownerStartUtc
    createdUtc     = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$Results/study.claim" -Encoding UTF8

# ── A common call of a child process with a bounded wait ────────────────────

function Invoke-Child {
    param(
        [string]$Name,
        [string]$FilePath,
        [string[]]$Arguments,
        [int]$DeadlineMs
    )

    $outPath = "$Logs/$Name.out.txt"
    $errPath = "$Logs/$Name.err.txt"

    $process = Start-Process -FilePath $FilePath -ArgumentList $Arguments `
        -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput $outPath -RedirectStandardError $errPath

    $childPid = $process.Id
    $childStart = ''
    try { $childStart = $process.StartTime.ToUniversalTime().ToString('o') } catch { $childStart = 'UNKNOWN' }
    Write-Step "$Name запущен, процесс $childPid"

    $waited = 0
    $exited = $false
    while ($waited -lt $DeadlineMs) {
        $slice = [Math]::Min($BuildWaitSliceMs, $DeadlineMs - $waited)
        # An ordinary wait for the same process may be repeated while it is alive.
        $exited = $process.WaitForExit($slice)
        if ($exited) { break }
        $waited += $slice
        Write-Step "$Name ещё работает, ожидание продолжается"
    }

    $record = [ordered]@{
        name           = $Name
        filePath       = $FilePath
        arguments      = $Arguments
        processId      = $childPid
        processStartUtc = $childStart
        deadlineMs     = $DeadlineMs
        exited         = $exited
        stdout         = $outPath
        stderr         = $errPath
    }

    if (-not $exited) {
        # When the term expires, only our own process tree is terminated.
        try { Stop-Process -Id $childPid -Force -ErrorAction Stop } catch { }
        $record['exitCode'] = $null
        $record['outcome'] = 'INCOMPLETE_BUDGET'
    }
    else {
        $record['exitCode'] = $process.ExitCode
        $record['outcome'] = if ($process.ExitCode -eq 0) { 'COMPLETED' } else { 'FAILED' }
    }

    $record | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$Logs/$Name.json" -Encoding UTF8
    return $record
}

# ── Preparation, two builds, a run, a summary ───────────────────────────────

$prepare = Invoke-Child -Name 'prepare' -FilePath $pythonPath -Arguments @(
    "$Harness/prepare.py", '--repo', $Repo, '--work', $Work, '--source', $SourcePin
) -DeadlineMs $BuildDeadlineMs

if ($prepare.outcome -ne 'COMPLETED') {
    Write-Step ("подготовка не завершилась: " + $prepare.outcome)
    if ($null -ne $claimStream) { $claimStream.Dispose() }
    exit 3
}
Write-Step 'подготовка завершена'

foreach ($arm in @('A', 'B')) {
    $build = Invoke-Child -Name "build-$arm" -FilePath $dotnetPath -Arguments @(
        'build', "$Work/$arm/Hnq.csproj", '-c', 'Release', '--nologo',
        '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false'
    ) -DeadlineMs $BuildDeadlineMs

    if ($build.outcome -ne 'COMPLETED') {
        Write-Step ("сборка руки $arm не завершилась: " + $build.outcome)
        if ($null -ne $claimStream) { $claimStream.Dispose() }
        exit 4
    }
    Write-Step "сборка руки $arm завершена"
}

$run = Invoke-Child -Name 'run' -FilePath $pythonPath -Arguments @(
    "$Harness/run.py", '--work', $Work, '--results', $Results, '--run-id', $RunId
) -DeadlineMs $RunDeadlineMs

Write-Step ("прогон рук: " + $run.outcome)

$report = Invoke-Child -Name 'report' -FilePath $pythonPath -Arguments @(
    "$Harness/report.py", '--work', $Work, '--output', $Results
) -DeadlineMs $BuildDeadlineMs

Write-Step ("сведение: " + $report.outcome)

if ($null -ne $claimStream) { $claimStream.Dispose() }

if ($run.outcome -eq 'COMPLETED' -and $report.outcome -eq 'COMPLETED') {
    Write-Step 'опыт завершён штатно'
    exit 0
}

Write-Step 'опыт завершён не полностью; сохранённые показания остаются как есть'
exit 5
