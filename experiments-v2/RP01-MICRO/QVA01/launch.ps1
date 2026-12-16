#requires -Version 7
# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
# See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

# The only launch of the experiment "an apostrophe in parsing": the build, arm A, arm B.
# There are no repeated attempts. Any error is recorded and ends the attempt.

$ErrorActionPreference = 'Stop'

# All paths are given in advance by absolute values: nothing is searched for or picked.
$QvaHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01'
$QvaOut = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01/results/a01'
$Checkout = 'C:/Projects/llm_mvp_core'
$Utf8NoBom = [System.Text.UTF8Encoding]::new($false)

# Writing any text file of the attempt in UTF-8 without a byte order mark.
function Write-Text([string]$Path, [string]$Text) {
    [System.IO.File]::WriteAllText($Path, $Text, $Utf8NoBom)
}

# Writing an object as JSON with indentation; Cyrillic stays readable.
function Write-Json([string]$Path, $Value) {
    Write-Text $Path (($Value | ConvertTo-Json -Depth 12) + "`n")
}

# A check of the assigned shell: an already installed PowerShell 7 of the Core edition is required.
if ($PSVersionTable.PSEdition -ne 'Core' -or $PSVersionTable.PSVersion.Major -lt 7) {
    Write-Output 'BLOCKED_FIXED_RUNTIME_MISSING'
    exit 10
}

# A check of the assigned working tree: another disk is not searched.
if (-not (Test-Path -LiteralPath $Checkout)) {
    Write-Output 'BLOCKED_FIXED_CHECKOUT_MISSING'
    exit 11
}

# A check that the attempt is the only one: an existing results directory is not overwritten.
if (Test-Path -LiteralPath $QvaOut) {
    Write-Output 'BLOCKED_EXISTING_ATTEMPT'
    exit 12
}

# The claim of the budget owner is created in the experiment directory before the build and only once.
$claimPath = Join-Path $QvaHost 'execution.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
} catch {
    Write-Output 'BLOCKED_EXISTING_EXECUTION_CLAIM'
    exit 13
}
$claimText = @{
    experiment = 'VT-APOSTROPHE-01'
    owner      = 'launch.ps1'
    pid        = $PID
    claimedUtc = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Depth 5
$claimBytes = $Utf8NoBom.GetBytes($claimText + "`n")
$claimStream.Write($claimBytes, 0, $claimBytes.Length)
$claimStream.Dispose()

# The results directory and the mark of issuing are created before the build and before any training.
New-Item -ItemType Directory -Path $QvaOut -Force | Out-Null
$issuedPath = Join-Path $QvaOut 'issued.json'
$issuedStream = [System.IO.File]::Open($issuedPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$issuedText = @{
    experiment = 'VT-APOSTROPHE-01'
    attempt    = 'a01'
    host       = $QvaHost
    result     = $QvaOut
    issuedUtc  = (Get-Date).ToUniversalTime().ToString('o')
    pid        = $PID
} | ConvertTo-Json -Depth 5
$issuedBytes = $Utf8NoBom.GetBytes($issuedText + "`n")
$issuedStream.Write($issuedBytes, 0, $issuedBytes.Length)
$issuedStream.Dispose()

# The passport of the sources is put next to the result as an immutable copy.
Copy-Item -LiteralPath (Join-Path $QvaHost 'src/source-manifest.json') -Destination (Join-Path $QvaOut 'source-manifest.json') -Force

# The executable file of the runtime is resolved once; the commands below do not change.
$DotNet = (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source

# Launching one step with a hard time limit: the streams are redirected, the time limit and the exit code are saved.
# There is no automatic repeat at any step.
function Invoke-Bounded {
    param([string]$Tag, [string]$Exe, [string[]]$ArgList, [int]$TimeoutSeconds)

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $Exe
    foreach ($argument in $ArgList) { $psi.ArgumentList.Add($argument) }
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.WorkingDirectory = $QvaHost
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8

    $startedUtc = (Get-Date).ToUniversalTime()
    $process = [System.Diagnostics.Process]::Start($psi)
    $outTask = $process.StandardOutput.ReadToEndAsync()
    $errTask = $process.StandardError.ReadToEndAsync()
    $exited = $process.WaitForExit($TimeoutSeconds * 1000)
    $timedOut = $false
    if (-not $exited) {
        # The time limit has expired: the whole process tree is stopped, the attempt is not repeated.
        $timedOut = $true
        try { $process.Kill($true) } catch { }
        $process.WaitForExit(10000) | Out-Null
    }
    $stdout = $outTask.GetAwaiter().GetResult()
    $stderr = $errTask.GetAwaiter().GetResult()
    $finishedUtc = (Get-Date).ToUniversalTime()
    $exitCode = if ($timedOut) { $null } else { $process.ExitCode }

    Write-Text (Join-Path $QvaOut "$Tag.stdout.log") $stdout
    Write-Text (Join-Path $QvaOut "$Tag.stderr.log") $stderr

    return [ordered]@{
        tag           = $Tag
        executable    = $Exe
        arguments     = $ArgList
        startedUtc    = $startedUtc.ToString('o')
        finishedUtc   = $finishedUtc.ToString('o')
        durationMs    = [math]::Round(($finishedUtc - $startedUtc).TotalMilliseconds, 1)
        timeoutSeconds = $TimeoutSeconds
        timedOut      = $timedOut
        exitCode      = $exitCode
        stdoutFile    = "$Tag.stdout.log"
        stderrFile    = "$Tag.stderr.log"
    }
}

# The training counters are taken only from the already saved record of the arm; there are no invented numbers.
function Read-ArmCounters([string]$Arm) {
    $costPath = Join-Path $QvaOut "$Arm/train-cost.json"
    if (Test-Path -LiteralPath $costPath) {
        $cost = Get-Content -LiteralPath $costPath -Raw -Encoding utf8 | ConvertFrom-Json
        return [ordered]@{
            source         = 'train-cost.json'
            trainEntered   = $cost.trainEntered
            trainCompleted = $cost.trainCompleted
            trainFailed    = $cost.trainFailed
        }
    }
    $guardPath = Join-Path $QvaOut "$Arm/guard-failure.json"
    if (Test-Path -LiteralPath $guardPath) {
        return [ordered]@{
            source         = 'guard-failure.json'
            trainEntered   = 0
            trainCompleted = 0
            trainFailed    = 0
        }
    }
    return [ordered]@{
        source         = 'NOT_MEASURED'
        trainEntered   = $null
        trainCompleted = $null
        trainFailed    = $null
    }
}

$steps = @()
$status = 'UNKNOWN'

# Step 1: the build of the experiment with a hard time limit of 120 seconds.
$build = Invoke-Bounded -Tag 'build' -Exe $DotNet -ArgList @(
    'build', "$QvaHost/Runner.csproj", '-c', 'Release', '--nologo',
    '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false') -TimeoutSeconds 120
$steps += $build

if ($build.timedOut -or $build.exitCode -ne 0) {
    # A build error is recorded without training; a correction and a new launch are a separate decision.
    $status = if ($build.timedOut) { 'TIMED_OUT_BUILD' } else { 'BUILD_FAILED_NO_TRAIN' }
} else {
    # Step 2: arm A with a hard time limit of 30 seconds.
    $armA = Invoke-Bounded -Tag 'A' -Exe $DotNet -ArgList @(
        "$QvaHost/bin/Release/net9.0/Qva01.dll", '--arm', 'A', '--output', "$QvaOut/A") -TimeoutSeconds 30
    $steps += $armA

    if ($armA.timedOut -or $armA.exitCode -ne 0) {
        # Arm B is not launched if arm A did not finish successfully.
        $status = if ($armA.timedOut) { 'TIMED_OUT_ARM_A' } else { 'ARM_A_FAILED' }
    } else {
        # Step 3: arm B with a hard time limit of 30 seconds.
        $armB = Invoke-Bounded -Tag 'B' -Exe $DotNet -ArgList @(
            "$QvaHost/bin/Release/net9.0/Qva01.dll", '--arm', 'B', '--output', "$QvaOut/B") -TimeoutSeconds 30
        $steps += $armB
        $status = if ($armB.timedOut) { 'TIMED_OUT_ARM_B' } elseif ($armB.exitCode -ne 0) { 'ARM_B_FAILED' } else { 'COMPLETED' }
    }
}

# The exact commands of the attempt are saved entirely, together with the time and the exit codes.
Write-Json (Join-Path $QvaOut 'commands.json') ([ordered]@{
    experiment = 'VT-APOSTROPHE-01'
    attempt    = 'a01'
    launcher   = 'launch.ps1'
    shell      = "$($PSVersionTable.PSEdition) $($PSVersionTable.PSVersion)"
    dotnet     = $DotNet
    retry      = 'disabled'
    steps      = $steps
})

# The state of the attempt: the common outcome, the time limits and the training counters from the saved records of the arms.
Write-Json (Join-Path $QvaOut 'status.json') ([ordered]@{
    experiment   = 'VT-APOSTROPHE-01'
    attempt      = 'a01'
    status       = $status
    finishedUtc  = (Get-Date).ToUniversalTime().ToString('o')
    deadlines    = [ordered]@{ buildSeconds = 120; armASeconds = 30; armBSeconds = 30 }
    armA         = Read-ArmCounters 'A'
    armB         = Read-ArmCounters 'B'
})

Write-Output "QVA01_STATUS $status"
if ($status -eq 'COMPLETED') { exit 0 } else { exit 1 }
