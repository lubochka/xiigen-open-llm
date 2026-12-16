# The only external command of experiment GRAD-ACCUM-COPY-01 (number 37 in the queue of cards).
#
# This owner trains nothing itself. It records the environment, reserves the execution mark
# before any build, creates one study result, checks the readiness of the shared
# trained start, puts its immutable input copy into results/common and hands over
# the inner chain build A → build B → arm A → arm B to the script Run.ps1 together with its
# OwnerNonce. Preparing the shared start is forbidden here: it is performed by a separate
# family producer under contract 33.

$ErrorActionPreference = 'Stop'

# The output of child processes is written in UTF-8, otherwise the Russian lines of the logs are unreadable.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$agcHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1'
$agcResults = "$agcHost/results"
$agcStudy = "$agcResults/attempt-0001"
$agcShared = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1'

# 1. The assigned environment: PowerShell Core not below 7. Substituting Windows PowerShell is forbidden.
if ($PSVersionTable.PSEdition -ne 'Core' -or $PSVersionTable.PSVersion.Major -lt 7) {
    throw "PREPARATION_ENVIRONMENT_UNAVAILABLE: нужен PowerShell Core >= 7, текущий $($PSVersionTable.PSEdition) $($PSVersionTable.PSVersion)"
}

# An arm that has already begun is never repeated: its traces are above any convenience.
foreach ($agcArmArtifact in @("$agcStudy/A", "$agcStudy/B", "$agcStudy/A.started.json", "$agcStudy/B.started.json")) {
    if (Test-Path -LiteralPath $agcArmArtifact) { throw "ATTEMPT_EXISTS; preserve it; no retry: $agcArmArtifact" }
}

# 2. The execution mark is created before any build and any model pass. A mark already created
#    is kept as it is: it must not be deleted or rewritten. If the previous issue
#    stopped before the first arm, this owner continues under the same OwnerNonce and
#    appends a record of the continuation to a separate log next to it.
$agcClaimPath = "$agcHost/host/execution.claim"
$agcStartUtc = (Get-Date).ToUniversalTime().ToString('o')
if (Test-Path -LiteralPath $agcClaimPath) {
    $agcExistingClaim = Get-Content -LiteralPath $agcClaimPath -Raw | ConvertFrom-Json
    $agcNonce = [string]$agcExistingClaim.owner_nonce
    if ([string]::IsNullOrWhiteSpace($agcNonce)) { throw "EXISTS_OR_UNKNOWN_PRESERVED: $agcClaimPath" }
    (@{
        experimentId     = 'GRAD-ACCUM-COPY-01'
        scope            = 'consumer-root-owner-resumed-before-any-arm'
        owner_nonce      = $agcNonce
        owner_pid        = $PID
        resumed_utc      = $agcStartUtc
        reason           = 'предыдущая выдача остановилась на проверке владельца до сборки и до любого вызова модели'
        arms_started     = 0
    } | ConvertTo-Json -Depth 4 -Compress) | Add-Content -LiteralPath "$agcHost/host/execution.claim.resumptions.jsonl" -Encoding utf8
}
else {
    $agcNonce = [Guid]::NewGuid().ToString('N')
    $agcClaimStream = [System.IO.File]::Open($agcClaimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $agcClaimWriter = [System.IO.StreamWriter]::new($agcClaimStream, [System.Text.UTF8Encoding]::new($false))
    try {
        $agcClaimWriter.Write((@{
            experimentId = 'GRAD-ACCUM-COPY-01'
            scope        = 'consumer-root-owner'
            owner_nonce  = $agcNonce
            owner_pid    = $PID
            started_utc  = $agcStartUtc
            entry        = 'host/Run-With-Learning-Signal.ps1'
            executable   = (Get-Process -Id $PID).Path
            ps_version   = $PSVersionTable.PSVersion.ToString()
            ps_edition   = $PSVersionTable.PSEdition
        } | ConvertTo-Json -Depth 4))
    } finally { $agcClaimWriter.Dispose() }
}

[System.IO.Directory]::CreateDirectory($agcStudy) | Out-Null
$env:RP01_OWNER_NONCE = $agcNonce

# 3. An immutable mark of the attempt's intent: the order of the arms and the ban on repetition.
if (-not (Test-Path -LiteralPath "$agcStudy/intent.json")) {
    $agcIntent = [System.IO.File]::Open("$agcStudy/intent.json", [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $agcIntentWriter = [System.IO.StreamWriter]::new($agcIntent, [System.Text.UTF8Encoding]::new($false))
    try {
        $agcIntentWriter.Write((@{
            experimentId      = 'GRAD-ACCUM-COPY-01'
            attempt           = 1
            noRetry           = $true
            armOrder          = @('A', 'B')
            sharedStartFamily = 'h512-postfix-one'
            commonUpdatesHere = 0
            factor            = 'внешняя копия первого вклада градиента в накоплении градиента тензорного ядра'
            ownerNonce        = $agcNonce
        } | ConvertTo-Json -Depth 4))
    } finally { $agcIntentWriter.Dispose() }
}

# 4. The readiness of the shared trained start is checked before the build; preparation is forbidden here.
$agcBundlePath = "$agcShared/bundle.json"
if (-not (Test-Path -LiteralPath $agcBundlePath)) {
    throw "SHARED_START_UNAVAILABLE: нет $agcBundlePath; подготовка выполняется отдельным производителем семейства"
}
$agcBundle = Get-Content -LiteralPath $agcBundlePath -Raw | ConvertFrom-Json
if ($agcBundle.status -ne 'COMPLETE' -or -not $agcBundle.learning_qualified) {
    throw 'SHARED_START_UNAVAILABLE: набор не COMPLETE или обучение не квалифицировано'
}

# 5. An immutable input copy of the snapshot: only reading the family files, without model calls.
$agcCommon = "$agcResults/common"
[System.IO.Directory]::CreateDirectory($agcCommon) | Out-Null
foreach ($agcFile in $agcBundle.files) {
    $agcTarget = Join-Path $agcCommon $agcFile.name
    if (-not (Test-Path -LiteralPath $agcTarget)) {
        Copy-Item -LiteralPath (Join-Path $agcShared $agcFile.name) -Destination $agcTarget
    }
    $agcCopied = (Get-FileHash -LiteralPath $agcTarget -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($agcCopied -ne $agcFile.sha256) { throw "SHARED_SNAPSHOT_COPY_MISMATCH: $($agcFile.name)" }
}
Copy-Item -LiteralPath $agcBundlePath -Destination (Join-Path $agcCommon 'bundle.json') -Force

# 6. The passport of the study: the assignment, the input, the start and the budget, before the first build.
@{
    experimentId = 'GRAD-ACCUM-COPY-01'
    attempt      = '0001'
    pin          = '883496bca18113bf37e0afe683c75b05a0075048'
    factor       = @{
        A         = 'первый вклад градиента копируется через ToArray, затем конструктор тензора копирует массив ещё раз'
        B         = 'внешняя копия снята; защитная копия конструктора тензора сохраняется'
        unchanged = @('модель и внимание', 'обучатель предпочтений', 'эталонная модель', 'адаптеры q_proj/v_proj',
                      'маски и носитель данных', 'оптимизатор', 'генератор случайных чисел', 'публикация и аренда обучения')
    }
    input        = @{
        trainJsonl = 'experiments-v2/RP01-MICRO/AGC1/in/train.jsonl'
        sha256     = '5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6'
        rows       = 1
        id         = 'simulation-csharp-doc-f06-008'
    }
    config       = @{
        profile = 'rp01-csharp-small/v1'
        path    = 'config/code-documentation/generation-v1.json'
        sha256  = 'e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40'
    }
    b0           = @{
        weightsSha256  = 'a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
        manifestSha256 = 'c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
        step           = 1
        dpoApplication = 'InitialBaselineNoUpdate'
    }
    sharedStart  = @{
        family            = 'h512-postfix-one'
        version           = 'v1'
        bundle            = $agcBundlePath
        learningQualified = $agcBundle.learning_qualified
        acquiredIds       = $agcBundle.acquired_ids
        optimizerStep     = $agcBundle.optimizerStep
        commonUpdatesHere = 0
        commonReadoutsHere = 0
        inputCopy         = $agcCommon
    }
    armOrder     = @('A', 'B')
    budgetPerArm = @{ stepVectorUpdates = 1; trainingForwards = 4; backwards = 2; diagTrainForwards = 2; generate = 0; teacherCalls = 0 }
    budgetTotal  = @{ stepVectorUpdates = 2; trainingForwards = 8; backwards = 4; diagTrainForwards = 4; generate = 0; teacherCalls = 0 }
    noRetry      = $true
    resultRoot   = $agcStudy
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$agcStudy/study.json" -Encoding utf8

# A record of the actual issue of the chain: who its owner is and when it began.
(@{ owner_nonce = $agcNonce; owner_pid = $PID; issued_utc = $agcStartUtc } | ConvertTo-Json -Compress) |
    Add-Content -LiteralPath "$agcStudy/owner-sessions.jsonl" -Encoding utf8

# 7. The inner chain is executed once and receives the OwnerNonce of this owner.
& "$agcHost/host/Run.ps1" -OwnerNonce $agcNonce -OwnerPid $PID -OwnerStartUtc $agcStartUtc
if ($null -ne $LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "INNER_CHAIN_FAILED exit $LASTEXITCODE" }

Write-Host 'AGC1_DONE'
