# The only external entry of experiment SC01.
#
# Without a phase argument the whole study is performed in order: the preparation,
# the calibration, the comparison. With an explicit phase only that one is performed. The entry owns
# the claim of the host and the passport of the attempt; the content of the phases is set by the card.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Attempt,
    [ValidateSet('Study', 'Prepare', 'Calibrate', 'Compare')][string]$Phase = 'Study'
)

$ErrorActionPreference = 'Stop'

$Host0 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01'
$Root = "$Host0/results/$Attempt"
$claimPath = "$Host0/execution.claim"
$sourceContract = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/sc01-source-contract.json'
$sourcePin = 'dd150aa5216e42b8a8bba14955337398ec5f8397'

function Get-Sha256 {
    param([string]$Path)
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function New-ExclusiveJson {
    param([string]$Path, [object]$Payload)
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $json = ($Payload | ConvertTo-Json -Depth 8) -replace "`r`n", "`n"
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally { $stream.Dispose() }
}

# The claim of the host is put before the build, the loading of the model and any training.
if (Test-Path -LiteralPath $Root) { throw "SC01_RESULT_ROOT_EXISTS: $Root" }
if (Test-Path -LiteralPath $claimPath) { throw "EXISTS_OR_UNKNOWN: $claimPath" }

$owner = [guid]::NewGuid().ToString('N')
New-ExclusiveJson -Path $claimPath -Payload @{
    experiment = 'SC01'; attempt = $Attempt; root = $Root
    sourcePin = $sourcePin
    sourceContractSha256 = Get-Sha256 $sourceContract
    ownerNonce = $owner
    utc = [DateTimeOffset]::UtcNow.ToString('o')
}

New-Item -ItemType Directory -Path $Root -Force | Out-Null

# The passport of the attempt: the identifiers of the inputs, the mapping of the arms and the final budget.
New-ExclusiveJson -Path "$Root/manifest.json" -Payload @{
    experiment = 'SC01'
    attempt = $Attempt
    owner = $owner
    utc = [DateTimeOffset]::UtcNow.ToString('o')
    sourcePin = $sourcePin
    sourceContractSha256 = Get-Sha256 $sourceContract
    generated = @{
        program = Get-Sha256 "$Host0/Program.cs"
        bridge = Get-Sha256 "$Host0/src/Common/ContinuousLearning/Sc01ExperimentBridge.cs"
        trainerA = Get-Sha256 "$Host0/src/A/DPO/DpoTrainer.cs"
        trainerB = Get-Sha256 "$Host0/src/B/DPO/DpoTrainer.cs"
        materialA = Get-Sha256 "$Host0/src/A/DPO/Models/DpoExactPairMaterial.cs"
        materialB = Get-Sha256 "$Host0/src/B/DPO/Models/DpoExactPairMaterial.cs"
        runnerProject = Get-Sha256 "$Host0/Runner.csproj"
        entry = Get-Sha256 "$Host0/Run-SC01.ps1"
        phaseEntry = Get-Sha256 "$Host0/Run-Sc01-Phase.ps1"
    }
    fixtures = @{
        boundary = Get-Sha256 "$Host0/fixture-boundary.jsonl"
        control = Get-Sha256 "$Host0/fixture-control.jsonl"
    }
    donor = @{
        weights = Get-Sha256 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/trained-weights.bin'
        optimizer = Get-Sha256 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/trained-optimizer.bin'
    }
    tokenizer = 'BpeTokenizer.Train(string.Empty, 256): 256 байтовых токенов, ноль слияний'
    experimentalIdentity = @{ A = 'SC01-full-input-v1'; B = 'SC01-shifted-input-v1' }
    budget = @{ optimizerUpdates = 400; forward = 1672; backward = 808; generate = 0; externalTeacherCalls = 0 }
}

$sequence = if ($Phase -eq 'Study') { @('Prepare', 'Calibrate', 'Compare') } else { @($Phase) }
foreach ($step in $sequence) {
    & "$Host0/Run-Sc01-Phase.ps1" -Attempt $Attempt -Phase $step -Owner $owner
    if ($LASTEXITCODE -ne 0 -and $null -ne $LASTEXITCODE) { throw "SC01_PHASE_FAILED: $step" }
}

Write-Output "SC01 entry finished: $($sequence -join ', ')"
