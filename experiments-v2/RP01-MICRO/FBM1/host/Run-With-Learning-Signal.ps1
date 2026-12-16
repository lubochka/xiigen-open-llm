# The only external command of experiment FROZEN-BROADCAST-MAP-01 (number 38 in the queue of cards).
#
# This owner trains nothing itself. It records the environment, reserves the execution mark
# before any build, creates one study passport from the template, checks the readiness
# of the shared trained start, puts its immutable input copy into results/common and
# hands over the inner chain build A → build B → arm A → arm B to the script Run.ps1
# together with its OwnerNonce. Preparing the shared start is forbidden here: it is performed by
# a separate family producer under contract 33.

$ErrorActionPreference = 'Stop'

# The output of child processes is written in UTF-8, otherwise the Russian lines of the logs are unreadable.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$fbmWorkspace = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1'
$fbmHostDir = "$fbmWorkspace/host"
$fbmResults = "$fbmWorkspace/results"
$fbmShared = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1'

# 1. The assigned environment: PowerShell Core not below 7. Substituting Windows PowerShell is forbidden.
if ($PSVersionTable.PSEdition -ne 'Core' -or $PSVersionTable.PSVersion.Major -lt 7) {
    throw "PREPARATION_ENVIRONMENT_UNAVAILABLE: нужен PowerShell Core >= 7, текущий $($PSVersionTable.PSEdition) $($PSVersionTable.PSVersion)"
}

# An arm that has already begun is never repeated: its traces are above any convenience.
foreach ($fbmArmArtifact in @("$fbmResults/A", "$fbmResults/B", "$fbmResults/A.started.json", "$fbmResults/B.started.json")) {
    if (Test-Path -LiteralPath $fbmArmArtifact) { throw "ATTEMPT_EXISTS; preserve it; no retry: $fbmArmArtifact" }
}

# 2. The execution mark is created before any build and any model pass. A mark already created
#    is kept as it is: it must not be deleted or rewritten. The owner is recognised
#    by its nonce and not by comparing times, and a continuation is appended as a separate
#    line to the log next to it.
$fbmClaimPath = "$fbmHostDir/execution.claim"
$fbmStartUtc = (Get-Date).ToUniversalTime().ToString('o')
if (Test-Path -LiteralPath $fbmClaimPath) {
    $fbmExistingClaim = Get-Content -LiteralPath $fbmClaimPath -Raw | ConvertFrom-Json
    $fbmNonce = [string]$fbmExistingClaim.owner_nonce
    if ([string]::IsNullOrWhiteSpace($fbmNonce)) { throw "EXISTS_OR_UNKNOWN_PRESERVED: $fbmClaimPath" }
    (@{
        experimentId = 'FROZEN-BROADCAST-MAP-01'
        scope        = 'consumer-root-owner-resumed-before-any-arm'
        owner_nonce  = $fbmNonce
        owner_pid    = $PID
        resumed_utc  = $fbmStartUtc
        arms_started = 0
    } | ConvertTo-Json -Depth 4 -Compress) | Add-Content -LiteralPath "$fbmHostDir/execution.claim.resumptions.jsonl" -Encoding utf8
}
else {
    $fbmNonce = [Guid]::NewGuid().ToString('N')
    $fbmClaimStream = [System.IO.File]::Open($fbmClaimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $fbmClaimWriter = [System.IO.StreamWriter]::new($fbmClaimStream, [System.Text.UTF8Encoding]::new($false))
    try {
        $fbmClaimWriter.Write((@{
            experimentId = 'FROZEN-BROADCAST-MAP-01'
            scope        = 'consumer-root-owner'
            owner_nonce  = $fbmNonce
            owner_pid    = $PID
            started_utc  = $fbmStartUtc
            entry        = 'host/Run-With-Learning-Signal.ps1'
            executable   = (Get-Process -Id $PID).Path
            ps_version   = $PSVersionTable.PSVersion.ToString()
            ps_edition   = $PSVersionTable.PSEdition
        } | ConvertTo-Json -Depth 4))
    } finally { $fbmClaimWriter.Dispose() }
}

[System.IO.Directory]::CreateDirectory($fbmResults) | Out-Null
$env:RP01_OWNER_NONCE = $fbmNonce

# 3. An immutable mark of the attempt's intent: the order of the arms and the ban on repetition.
if (-not (Test-Path -LiteralPath "$fbmResults/intent.json")) {
    $fbmIntent = [System.IO.File]::Open("$fbmResults/intent.json", [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $fbmIntentWriter = [System.IO.StreamWriter]::new($fbmIntent, [System.Text.UTF8Encoding]::new($false))
    try {
        $fbmIntentWriter.Write((@{
            experimentId      = 'FROZEN-BROADCAST-MAP-01'
            attempt           = 1
            noRetry           = $true
            armOrder          = @('A', 'B')
            sharedStartFamily = 'h512-postfix-one'
            commonUpdatesHere = 0
            factor            = 'массив обратного отображения индексов в умножении с трансляцией при полностью замороженном проходе'
            ownerNonce        = $fbmNonce
        } | ConvertTo-Json -Depth 4))
    } finally { $fbmIntentWriter.Dispose() }
}

# 4. The readiness of the shared trained start is checked before the build; preparation is forbidden here.
$fbmBundlePath = "$fbmShared/bundle.json"
if (-not (Test-Path -LiteralPath $fbmBundlePath)) {
    throw "SHARED_START_UNAVAILABLE: нет $fbmBundlePath; подготовка выполняется отдельным производителем семейства"
}
$fbmBundle = Get-Content -LiteralPath $fbmBundlePath -Raw | ConvertFrom-Json
if ($fbmBundle.status -ne 'COMPLETE' -or -not $fbmBundle.learning_qualified) {
    throw 'SHARED_START_UNAVAILABLE: набор не COMPLETE или обучение не квалифицировано'
}

# 5. An immutable input copy of the snapshot: only reading the family files, without model calls.
$fbmCommon = "$fbmResults/common"
[System.IO.Directory]::CreateDirectory($fbmCommon) | Out-Null
foreach ($fbmFile in $fbmBundle.files) {
    $fbmTarget = Join-Path $fbmCommon $fbmFile.name
    if (-not (Test-Path -LiteralPath $fbmTarget)) {
        Copy-Item -LiteralPath (Join-Path $fbmShared $fbmFile.name) -Destination $fbmTarget
    }
    $fbmCopied = (Get-FileHash -LiteralPath $fbmTarget -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($fbmCopied -ne $fbmFile.sha256) { throw "SHARED_SNAPSHOT_COPY_MISMATCH: $($fbmFile.name)" }
}
Copy-Item -LiteralPath $fbmBundlePath -Destination (Join-Path $fbmCommon 'bundle.json') -Force

# 6. The study passport is created from the host's template and is supplemented with the facts of this issue.
if (-not (Test-Path -LiteralPath "$fbmResults/study.json")) {
    $fbmStudy = Get-Content -LiteralPath "$fbmHostDir/study-blueprint.json" -Raw | ConvertFrom-Json -AsHashtable
    $fbmStudy.attempt = '0001'
    $fbmStudy.ownerNonce = $fbmNonce
    $fbmStudy.issuedUtc = $fbmStartUtc
    $fbmStudy.sharedStart = @{
        family             = 'h512-postfix-one'
        version            = 'v1'
        bundle             = $fbmBundlePath
        learningQualified  = $fbmBundle.learning_qualified
        acquiredIds        = $fbmBundle.acquired_ids
        optimizerStep      = $fbmBundle.optimizerStep
        commonUpdatesHere  = 0
        commonReadoutsHere = 0
        inputCopy          = $fbmCommon
    }
    $fbmStudyStream = [System.IO.File]::Open("$fbmResults/study.json", [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $fbmStudyWriter = [System.IO.StreamWriter]::new($fbmStudyStream, [System.Text.UTF8Encoding]::new($false))
    try { $fbmStudyWriter.Write(($fbmStudy | ConvertTo-Json -Depth 8)) } finally { $fbmStudyWriter.Dispose() }
}

# A record of the actual issue of the chain: who its owner is and when it began.
(@{ owner_nonce = $fbmNonce; owner_pid = $PID; issued_utc = $fbmStartUtc } | ConvertTo-Json -Compress) |
    Add-Content -LiteralPath "$fbmResults/owner-sessions.jsonl" -Encoding utf8

# 7. The inner chain is executed once and receives the OwnerNonce of this owner.
& "$fbmHostDir/Run.ps1" -OwnerNonce $fbmNonce -OwnerPid $PID -OwnerStartUtc $fbmStartUtc
if ($null -ne $LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "INNER_CHAIN_FAILED exit $LASTEXITCODE" }

Write-Host 'FBM1_DONE'
