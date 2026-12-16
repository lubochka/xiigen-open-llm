# The only entry of the consumer of experiment ATTN-CAUSAL-SCORES-01.
#
# The order: the attempt claim before the build -> the build of the assigned project -> the check of the ready
# shared trained start and its immutable input copy in R/common -> arm A -> arm B
# -> comparison of the saved arrays. There is no training of the shared start here: it was paid for by
# a separate one-off producer.

param([string]$Attempt = 'a001')

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$CardId      = 'ATTN-CAUSAL-SCORES-01'
$HostRoot    = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CS01'
$Project     = 'C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/CS01/Runner.csproj'
$SharedRoot  = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-causal-scores/v1'
$CorePin     = '26332500f76ea8345256c73ecfd44c0023b7e883'
$AttemptRoot = "$HostRoot/$Attempt"
$BinRoot     = "$AttemptRoot/bin"
$ObjRoot     = "$AttemptRoot/obj"
$Results     = "$AttemptRoot/results"
$LogRoot     = "$AttemptRoot/logs"
$ClaimPath   = "$AttemptRoot/attempt.claim"
$Dll         = "$BinRoot/ATTN-CAUSAL-SCORES-01.dll"

$BuildCap   = 180    # limit of the build step, seconds
$ArmCap     = 120    # limit of one arm, seconds
$CompareCap = 60     # limit of the comparison, seconds
$TotalCap   = 1800   # total limit of the consumer, seconds

$startedUtc = [System.DateTimeOffset]::UtcNow
$total = [System.Diagnostics.Stopwatch]::StartNew()
$stages = [System.Collections.Generic.List[object]]::new()
$failure = $null

function Fail([string]$status, [string]$detail) {
    throw "$status`: $detail"
}

# Starting one external command with its own limit and log.
function Invoke-Stage([string]$name, [string]$file, [string[]]$arguments, [int]$capSeconds) {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $out = "$LogRoot/$name.stdout"
    $err = "$LogRoot/$name.stderr"
    $proc = Start-Process -FilePath $file -WorkingDirectory $HostRoot -NoNewWindow -PassThru `
        -ArgumentList $arguments -RedirectStandardOutput $out -RedirectStandardError $err
    $finished = $proc.WaitForExit($capSeconds * 1000)
    $watch.Stop()
    if (-not $finished) {
        $proc.Kill($true)
        $script:stages.Add([ordered]@{ stage = $name; exit = $null; seconds = $watch.Elapsed.TotalSeconds; timedOut = $true })
        Fail 'STAGE_TIMEOUT' "шаг $name не уложился в $capSeconds с"
    }
    $script:stages.Add([ordered]@{ stage = $name; exit = $proc.ExitCode; seconds = $watch.Elapsed.TotalSeconds; timedOut = $false })
    Get-Content -LiteralPath $out -ErrorAction SilentlyContinue | Write-Host
    if ($proc.ExitCode -ne 0) {
        Get-Content -LiteralPath $err -ErrorAction SilentlyContinue | Select-Object -Last 40 | Write-Host
        Fail 'STAGE_FAILED' "шаг $name завершился кодом $($proc.ExitCode)"
    }
    return $proc.ExitCode
}

New-Item -ItemType Directory -Force -Path $AttemptRoot, $LogRoot | Out-Null

# ── Attempt claim before the build and before any loading of the model ──────────────
if (Test-Path -LiteralPath $ClaimPath) { Fail 'EXISTING_ATTEMPT' "заявка попытки уже есть: $ClaimPath" }
if ((Test-Path -LiteralPath $Results) -and (Get-ChildItem -LiteralPath $Results -Force)) {
    Fail 'EXISTING_ATTEMPT' "корень результатов не пуст: $Results"
}

$nonce = [System.BitConverter]::ToString(
    [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).Replace('-', '').ToLowerInvariant()
$headCommit = (& git -C 'C:/Projects/llm_mvp_core' rev-parse HEAD).Trim()
$launcher = Get-Process -Id $PID
$claim = [ordered]@{
    experimentId     = $CardId
    registryStableId = $CardId
    attempt          = $Attempt
    corePin          = $CorePin
    repositoryHead   = $headCommit
    hostRoot         = $HostRoot
    sharedRoot       = $SharedRoot
    resultsRoot      = $Results
    ownerNonce       = $nonce
    launcherPid      = $PID
    launcherStartUtc = $launcher.StartTime.ToUniversalTime().ToString('o')
    createdUtc       = $startedUtc.ToString('o')
    noRetry          = $true
}
$claimBytes = [System.Text.UTF8Encoding]::new($false).GetBytes(($claim | ConvertTo-Json -Compress))
$claimStream = [System.IO.File]::Open(
    $ClaimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
try {
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Flush($true)
    Write-Host "ATTEMPT_CLAIM_CREATED $ClaimPath"

    # ── Step 1 of 4: building the assigned project ──────────────────────────────
    Invoke-Stage 'build' 'dotnet' @(
        'build', $Project, '-c', 'Release', '--nologo', '--output', $BinRoot,
        '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false',
        "-p:BaseIntermediateOutputPath=$ObjRoot/", "-p:MSBuildProjectExtensionsPath=$ObjRoot/"
    ) $BuildCap | Out-Null

    # ── Step 2 of 4: the ready shared start and its immutable input copy ────────
    $required = @('bundle.json', 'S0.weights.bin', 'S0.optimizer.bin', 'S0.rng.json', 'preparation.json')
    foreach ($name in $required) {
        if (-not (Test-Path -LiteralPath "$SharedRoot/$name")) {
            Fail 'SHARED_START_UNAVAILABLE' "в общем старте нет файла $name ($SharedRoot)"
        }
    }
    $bundle = Get-Content -LiteralPath "$SharedRoot/bundle.json" -Raw | ConvertFrom-Json
    if ($bundle.status -ne 'COMPLETE') { Fail 'SHARED_START_UNAVAILABLE' "статус общего старта $($bundle.status)" }
    if (-not $bundle.learning_qualified) { Fail 'SHARED_START_UNAVAILABLE' 'обучение общего старта не квалифицировано' }

    New-Item -ItemType Directory -Force -Path "$Results/common" | Out-Null
    $copied = foreach ($name in $required) {
        Copy-Item -LiteralPath "$SharedRoot/$name" -Destination "$Results/common/$name" -Force
        [ordered]@{
            name   = $name
            sha256 = (Get-FileHash -LiteralPath "$Results/common/$name" -Algorithm SHA256).Hash.ToLowerInvariant()
            bytes  = (Get-Item -LiteralPath "$Results/common/$name").Length
            source = "$SharedRoot/$name"
        }
    }
    # The receipt about the origin of the start lies outside R/common, so that the copy stays immutable.
    @{
        sharedRoot           = $SharedRoot
        familyId             = $bundle.family_id
        version              = $bundle.version
        status               = $bundle.status
        learningQualified    = $bundle.learning_qualified
        optimizerStep        = $bundle.optimizerStep
        acquiredIds          = $bundle.acquired_ids
        topologySha256       = $bundle.topologySha256
        loraConfigurationSha = $bundle.loraConfigurationSha256
        copiedFiles          = $copied
        commonUpdatesHere    = 0
        note                 = 'Потребитель не обучает общий старт: 400 обновлений оплачены отдельным однократным продюсером.'
    } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$Results/study.json" -Encoding utf8NoBOM
    Write-Host "SHARED_START_COPIED $Results/common"

    # ── Steps 3 and 4 of 4: the arms and the comparison ────────────────────────
    Invoke-Stage 'arm-A' 'dotnet' @($Dll, 'A', 'code-sign', $Results) $ArmCap | Out-Null
    Invoke-Stage 'arm-B' 'dotnet' @($Dll, 'B', 'code-sign', $Results) $ArmCap | Out-Null
    Invoke-Stage 'compare' 'python' @("$HostRoot/compare.py", $Results) $CompareCap | Out-Null

    # The report links relative to the results root: the source manifest and the single difference.
    Copy-Item -LiteralPath "$HostRoot/source-copy-manifest.json" -Destination "$Results/source-copy-manifest.json" -Force
    Copy-Item -LiteralPath "$HostRoot/one-factor.diff" -Destination "$Results/one-factor.diff" -Force
}
catch {
    $failure = $_.Exception.Message
    Write-Host $failure
}
finally {
    $claimStream.Dispose()
}

$total.Stop()
$completed = ($null -eq $failure)
@{
    experimentId    = $CardId
    attempt         = $Attempt
    launcherPid     = $PID
    ownerNonce      = $nonce
    repositoryHead  = $headCommit
    corePin         = $CorePin
    startedUtc      = $startedUtc.ToString('o')
    endedUtc        = [System.DateTimeOffset]::UtcNow.ToString('o')
    totalSeconds    = $total.Elapsed.TotalSeconds
    totalCapSeconds = $TotalCap
    capExceeded     = ($total.Elapsed.TotalSeconds -gt $TotalCap)
    stages          = $stages
    expectedCounts  = @{
        consumerUpdates      = 8
        consumerTrainForward = 8
        consumerBackward     = 8
        consumerDiagForward  = 16
        consumerTargets      = 168
        commonUpdatesHere    = 0
        denseDotsPerArm      = 7056
        computedDotsArmA     = 7056
        computedDotsArmB     = 3696
    }
    completed       = $completed
    status          = $(if ($completed) { 'COMPLETED' } else { 'INCOMPLETE' })
    failureReason   = $failure
    entryCommand    = "pwsh -NoProfile -ExecutionPolicy Bypass -File $HostRoot/Run.ps1 -Attempt $Attempt"
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$Results/execution.json" -Encoding utf8NoBOM

if (-not $completed) { Write-Host "CS01_RUN_INCOMPLETE $failure"; exit 1 }
Write-Host "CS01_RUN_COMPLETE exit=0 results=$Results"
exit 0
