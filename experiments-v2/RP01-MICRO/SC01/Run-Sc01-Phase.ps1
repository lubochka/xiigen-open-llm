# The internal executor of one phase of experiment SC01.
#
# The script owns the claims of the phase and of the arm, creates the directories once, launches
# the assigned processes one after another and saves the outcome. It decides nothing about
# the content of the experiment: the paths, the arms and the time limits are set by the card and are not taken from
# free arguments.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Attempt,
    [Parameter(Mandatory = $true)][ValidateSet('Prepare', 'Calibrate', 'Compare')][string]$Phase,
    [Parameter(Mandatory = $true)][string]$Owner
)

$ErrorActionPreference = 'Stop'

$Host0 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01'
$Root = "$Host0/results/$Attempt"
$phaseKey = $Phase.ToLowerInvariant()
$phaseRoot = "$Root/$phaseKey"

# The arms and the time limits of the phase are set by the card; there is no free choice here.
$plan = @{
    'prepare'   = @(@{ Arm = 'A'; Seconds = 120 }, @{ Arm = 'B'; Seconds = 120 })
    'calibrate' = @(@{ Arm = 'A'; Seconds = 600 })
    'compare'   = @(@{ Arm = 'A'; Seconds = 120 }, @{ Arm = 'B'; Seconds = 600 })
}
$arms = $plan[$phaseKey]

function New-ClaimFile {
    param([string]$Path, [hashtable]$Payload)
    # The claim is created only as a new one: an existing one means a foreign owner.
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $json = ($Payload | ConvertTo-Json -Depth 6) -replace "`r`n", "`n"
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally { $stream.Dispose() }
}

function Invoke-OwnedProcess {
    param([string]$File, [string[]]$ArgumentList, [string]$LogPrefix, [int]$Seconds)
    $stdout = "$LogPrefix.out.log"
    $stderr = "$LogPrefix.err.log"
    $started = [DateTimeOffset]::UtcNow
    $process = Start-Process -FilePath $File -ArgumentList $ArgumentList `
        -WindowStyle Hidden -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    $ownedPid = $process.Id
    $completed = $process.WaitForExit($Seconds * 1000)
    if (-not $completed) {
        # On a time limit only its own process tree is stopped.
        try { Stop-Process -Id $ownedPid -Force -ErrorAction SilentlyContinue } catch { }
        $process.WaitForExit(15000) | Out-Null
        return @{ pid = $ownedPid; started = $started; exit = $null; timedOut = $true
                  stdout = $stdout; stderr = $stderr }
    }
    return @{ pid = $ownedPid; started = $started; exit = $process.ExitCode; timedOut = $false
              stdout = $stdout; stderr = $stderr }
}

if (-not (Test-Path -LiteralPath $Root)) { throw "SC01_RESULT_ROOT_MISSING: $Root" }
if (Test-Path -LiteralPath $phaseRoot) { throw "SC01_PHASE_ROOT_EXISTS: $phaseRoot" }

# Continuing with Calibrate/Compare requires finished former phases with a known zero.
if ($phaseKey -ne 'prepare') {
    $required = if ($phaseKey -eq 'calibrate') { @('prepare') } else { @('prepare', 'calibrate') }
    foreach ($prior in $required) {
        $record = "$Root/$prior/phase-record.json"
        if (-not (Test-Path -LiteralPath $record)) { throw "SC01_PRIOR_PHASE_RECORD_MISSING: $prior" }
        $prev = Get-Content -LiteralPath $record -Raw | ConvertFrom-Json
        if ($prev.status -ne 'COMPLETED') { throw "SC01_PRIOR_PHASE_NOT_COMPLETED: $prior" }
        if ($prev.owner -ne $Owner) { throw "SC01_PRIOR_PHASE_OTHER_OWNER: $prior" }
    }
}

New-Item -ItemType Directory -Path $phaseRoot -Force | Out-Null
New-ClaimFile -Path "$phaseRoot/execution.claim" -Payload @{
    experiment = 'SC01'; phase = $phaseKey; attempt = $Attempt; root = $Root
    owner = $Owner; utc = [DateTimeOffset]::UtcNow.ToString('o')
}

$builds = @()
if ($phaseKey -eq 'prepare') {
    # The salt is created once and stays common for all phases and arms.
    $saltPath = "$Host0/authority-salt.bin"
    if (-not (Test-Path -LiteralPath $saltPath)) {
        $salt = [byte[]]::new(32)
        $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try { $generator.GetBytes($salt) } finally { $generator.Dispose() }
        $stream = [System.IO.File]::Open($saltPath, [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
        try { $stream.Write($salt, 0, $salt.Length) } finally { $stream.Dispose() }
    }

    foreach ($variant in @('A', 'B')) {
        $result = Invoke-OwnedProcess -File 'dotnet' -ArgumentList @(
            'build', "$Host0/Runner.csproj", '-c', 'Release', "-p:Variant=$variant",
            '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false'
        ) -LogPrefix "$phaseRoot/build-$variant" -Seconds 60
        $builds += @{ variant = $variant; result = $result }
        if ($result.timedOut -or $result.exit -ne 0) {
            throw "SC01_BUILD_FAILED: variant=$variant timedOut=$($result.timedOut) exit=$($result.exit)"
        }
    }
}

$armRecords = @()
foreach ($entry in $arms) {
    $arm = $entry.Arm
    $armRoot = "$phaseRoot/$arm"
    New-Item -ItemType Directory -Path $armRoot -Force | Out-Null
    New-ClaimFile -Path "$armRoot/training.claim" -Payload @{
        experiment = 'SC01'; phase = $phaseKey; arm = $arm; attempt = $Attempt
        owner = $Owner; utc = [DateTimeOffset]::UtcNow.ToString('o')
    }

    $runner = "$Host0/bin/$arm/Release/net9.0/SC01Runner.dll"
    if (-not (Test-Path -LiteralPath $runner)) { throw "SC01_RUNNER_MISSING: $runner" }
    $result = Invoke-OwnedProcess -File 'dotnet' -ArgumentList @(
        $runner, '--phase', $phaseKey, '--arm', $arm, '--root', $Root
    ) -LogPrefix "$armRoot/run" -Seconds $entry.Seconds

    $armRecords += @{
        arm = $arm; deadlineSeconds = $entry.Seconds; processId = $result.pid
        started = $result.started.ToString('o'); exit = $result.exit; timedOut = $result.timedOut
    }
    if ($result.timedOut) { throw "SC01_ARM_TIMEOUT: phase=$phaseKey arm=$arm" }
    if ($result.exit -ne 0) { throw "SC01_ARM_NONZERO_EXIT: phase=$phaseKey arm=$arm exit=$($result.exit)" }
}

$record = @{
    experiment = 'SC01'; phase = $phaseKey; attempt = $Attempt; owner = $Owner
    status = 'COMPLETED'; utc = [DateTimeOffset]::UtcNow.ToString('o')
    builds = $builds; arms = $armRecords
}
$stream = [System.IO.File]::Open("$phaseRoot/phase-record.json", [System.IO.FileMode]::CreateNew,
    [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
try {
    $json = ($record | ConvertTo-Json -Depth 8) -replace "`r`n", "`n"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    $stream.Write($bytes, 0, $bytes.Length)
}
finally { $stream.Dispose() }

Write-Output "SC01 phase $phaseKey completed"
