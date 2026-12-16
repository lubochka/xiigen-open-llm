# Putting together the numbers of both arms already saved. The model is not loaded and not
# called: only the recorded arrays and receipts are compared.
param([Parameter(Mandatory = $true)][string]$OwnerNonce)

$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$results_root = Join-Path $host_root 'results/attempt-0001'
$claim = Get-Content -LiteralPath (Join-Path $host_root 'execution.claim') -Raw | ConvertFrom-Json
if ($claim.ownerNonce -ne $OwnerNonce) { Write-Error 'OWNER_REQUIRED: nonce mismatch'; exit 1 }

$a = Get-Content -LiteralPath (Join-Path $results_root 'A/arm-result.json') -Raw | ConvertFrom-Json
$b = Get-Content -LiteralPath (Join-Path $results_root 'B/arm-result.json') -Raw | ConvertFrom-Json

# Equivalence by closeness and, separately, bitwise: these are two different statements.
function Test-Close { param([double]$x, [double]$y) [Math]::Abs($x - $y) -le (1e-6 + 1e-4 * [Math]::Max([Math]::Abs($x), [Math]::Abs($y))) }

$loss_close = $true
$loss_exact = $true
for ($i = 0; $i -lt $a.onlineLosses.Count; $i++) {
    if (-not (Test-Close $a.onlineLosses[$i] $b.onlineLosses[$i])) { $loss_close = $false }
    if ($a.onlineLossBits[$i] -ne $b.onlineLossBits[$i]) { $loss_exact = $false }
}

$optimizer_exact = $true
for ($i = 0; $i -lt $a.optimizerAfter.entries.Count; $i++) {
    $ea = $a.optimizerAfter.entries[$i]
    $eb = $b.optimizerAfter.entries[$i]
    if ($ea.key -ne $eb.key) { $optimizer_exact = $false; continue }
    if ((Compare-Object $ea.firstMomentBits $eb.firstMomentBits -SyncWindow 0)) { $optimizer_exact = $false }
    if ((Compare-Object $ea.secondMomentBits $eb.secondMomentBits -SyncWindow 0)) { $optimizer_exact = $false }
}

$panel_exact = ($a.panelAfter | ConvertTo-Json -Depth 8 -Compress) -eq ($b.panelAfter | ConvertTo-Json -Depth 8 -Compress)
$panel_before_exact = ($a.panelBefore | ConvertTo-Json -Depth 8 -Compress) -eq ($b.panelBefore | ConvertTo-Json -Depth 8 -Compress)

$summary = [pscustomobject]@{
    experiment = 'SFT-EXP-REUSE-01'
    ownerNonce = $OwnerNonce
    startIntegrity = [pscustomobject]@{
        sameAcceptedOrdinal = ($a.start.acceptedOrdinal -eq $b.start.acceptedOrdinal)
        acceptedOrdinal = $a.start.acceptedOrdinal
        optimizerStepAtStart = $a.start.optimizerStep
        sameParentManifest = ($a.start.parentManifestSha256 -eq $b.start.parentManifestSha256)
        sameModelStateAtStart = ($a.stateHashBefore -eq $b.stateHashBefore)
        modelStateAtStart = $a.stateHashBefore
        expectedTrainResponseNllMean = 4.766696420187372
        observedTrainResponseNllMeanA = $a.panelBefore.trainResponseNllMean
        observedTrainResponseNllMeanB = $b.panelBefore.trainResponseNllMean
        trainResponseCorrectTokensBefore = $a.panelBefore.trainResponseCorrectTokens
        trainResponseTargetsBefore = $a.panelBefore.trainResponseTargets
        trainRowsWithExactResponseBefore = $a.panelBefore.trainRowsWithExactResponse
        panelsIdenticalBefore = $panel_before_exact
    }
    factorIntegrity = [pscustomobject]@{
        armAAssembly = $a.factorAssembly
        armBAssembly = $b.factorAssembly
        differentModules = ($a.factorAssembly.moduleVersionId -ne $b.factorAssembly.moduleVersionId)
        lossesWithinTolerance = $loss_close
        lossesBitwiseIdentical = $loss_exact
        optimizerBitwiseIdentical = $optimizer_exact
        panelsIdenticalAfter = $panel_exact
        modelStateIdenticalAfter = ($a.stateHashAfter -eq $b.stateHashAfter)
        optimizerStepAfterA = $a.optimizerStepAfter
        optimizerStepAfterB = $b.optimizerStepAfter
    }
    costObservation = [pscustomobject]@{
        trainElapsedMsA = $a.cost.trainElapsedMs
        trainElapsedMsB = $b.cost.trainElapsedMs
        trainElapsedMsDelta = ($b.cost.trainElapsedMs - $a.cost.trainElapsedMs)
        trainCpuMsA = $a.cost.trainCpuMs
        trainCpuMsB = $b.cost.trainCpuMs
        trainAllocatedBytesA = $a.cost.trainAllocatedBytes
        trainAllocatedBytesB = $b.cost.trainAllocatedBytes
        trainAllocatedBytesDelta = ($b.cost.trainAllocatedBytes - $a.cost.trainAllocatedBytes)
        gcCollectionsA = $a.cost.trainGcCollections
        gcCollectionsB = $b.cost.trainGcCollections
        peakWorkingSetBytesA = $a.cost.peakWorkingSetBytes
        peakWorkingSetBytesB = $b.cost.peakWorkingSetBytes
        loadElapsedMsA = $a.cost.loadElapsedMs
        loadElapsedMsB = $b.cost.loadElapsedMs
        exponentialCallsFormula = 'на N сдвинутых строк и словарь V: было 2NV, стало NV'
        shiftedRowsPerUpdate = 35
        vocabulary = 256
        exponentialCallsArmAPerArm = 71680
        exponentialCallsArmBPerArm = 35840
        crossEntropyCallsPerArm = 35840
    }
    learningSignal = [pscustomobject]@{
        armA = [pscustomobject]@{
            beforeNll = $a.panelBefore.trainResponseNllMean
            afterNll = $a.panelAfter.trainResponseNllMean
            beforeRank = $a.panelBefore.trainResponseGoldMeanRank
            afterRank = $a.panelAfter.trainResponseGoldMeanRank
            beforeCorrectTokens = $a.panelBefore.trainResponseCorrectTokens
            afterCorrectTokens = $a.panelAfter.trainResponseCorrectTokens
            beforeExactRows = $a.panelBefore.trainRowsWithExactResponse
            afterExactRows = $a.panelAfter.trainRowsWithExactResponse
        }
        armB = [pscustomobject]@{
            beforeNll = $b.panelBefore.trainResponseNllMean
            afterNll = $b.panelAfter.trainResponseNllMean
            beforeRank = $b.panelBefore.trainResponseGoldMeanRank
            afterRank = $b.panelAfter.trainResponseGoldMeanRank
            beforeCorrectTokens = $b.panelBefore.trainResponseCorrectTokens
            afterCorrectTokens = $b.panelAfter.trainResponseCorrectTokens
            beforeExactRows = $b.panelBefore.trainRowsWithExactResponse
            afterExactRows = $b.panelAfter.trainRowsWithExactResponse
        }
    }
    actualBudget = [pscustomobject]@{
        updates = 8; trainingForward = 8; backward = 8; scoringForward = 20; totalForward = 28
        generate = 0; dpo = 0; teacher = 0; tokenizerTrain = 0
    }
    utc = (Get-Date).ToUniversalTime().ToString('o')
}

[System.IO.File]::WriteAllText((Join-Path $results_root 'result.json'),
    ($summary | ConvertTo-Json -Depth 8), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "SUMMARY_OK bitwise=$loss_exact optimizer=$optimizer_exact panels=$panel_exact deltaMs=$($summary.costObservation.trainElapsedMsDelta) deltaBytes=$($summary.costObservation.trainAllocatedBytesDelta)"
