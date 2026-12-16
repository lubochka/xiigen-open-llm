# One-time producer of the shared learned start h512-dt-joint/v1, per contract 33 section 5.
# The owner reserves the shared root claim before any build, constructor, load or forward, then builds
# the assigned producer host (variant A only) and calls its internal --prepare-shared mode once.
# Any previously issued host, study, partial or claim forbids a new Prepare.
param(
    [Parameter(Mandatory = $true)][string]$ContractPath,
    [string]$FamilyId = 'h512-dt-joint'
)

$ErrorActionPreference = 'Stop'

# 1. Fixed contract first; literal paths come from the family record, never from a runtime search.
if (-not (Test-Path -LiteralPath $ContractPath)) { throw "CONTRACT_NOT_FOUND: $ContractPath" }
$contract = Get-Content -LiteralPath $ContractPath -Raw | ConvertFrom-Json
$family = $contract.families | Where-Object { $_.family_id -eq $FamilyId }
if ($null -eq $family) { throw "FAMILY_NOT_IN_CONTRACT: $FamilyId" }
if ($family.export_only) { throw "FAMILY_IS_EXPORT_ONLY_NO_PREPARE: $FamilyId" }

$sharedRoot = $family.shared_root
$producerHost = $family.producer_host
$producerCommon = $family.producer_original_common_root
$project = Join-Path $producerHost 'Runner.csproj'
$dotnet = 'C:/Program Files/dotnet/dotnet.exe'

if (-not (Test-Path -LiteralPath $project)) { throw "PRODUCER_PROJECT_MISSING: $project" }

# 2. Nothing of a previous attempt may be overwritten.
foreach ($guard in @(
        (Join-Path $sharedRoot 'bundle.json'),
        (Join-Path $sharedRoot 'S0.weights.bin'),
        (Join-Path $sharedRoot 'preparation.json'),
        (Join-Path $sharedRoot 'execution.claim'),
        (Join-Path $producerCommon 'study.claim'))) {
    if (Test-Path -LiteralPath $guard) { throw "EXISTS_OR_UNKNOWN_PRESERVED: $guard" }
}

# 3. The single global family owner reserves the shared root claim before any model work.
if (-not (Test-Path -LiteralPath $sharedRoot)) { [IO.Directory]::CreateDirectory($sharedRoot) | Out-Null }
$nonce = [Guid]::NewGuid().ToString('N')
$claim = [ordered]@{
    family_id    = $FamilyId
    scope        = 'shared-start-producer'
    owner_nonce  = $nonce
    pid          = $PID
    issued_utc   = (Get-Date).ToUniversalTime().ToString('o')
    entry        = 'Prepare.ps1'
    producer_host = $producerHost
    budget       = $family.producer_budget
}
$claimStream = [IO.File]::Open((Join-Path $sharedRoot 'execution.claim'), [IO.FileMode]::CreateNew)
try {
    $claimBytes = [Text.Encoding]::UTF8.GetBytes(($claim | ConvertTo-Json -Depth 6))
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
} finally { $claimStream.Dispose() }
Write-Output "OWNER_NONCE=$nonce"

# 4. Build the producer variant A only; the producer never runs the B semantics.
& $dotnet build $project -c Release --nologo -p:Variant=A *> (Join-Path $sharedRoot 'build-A.log')
if ($LASTEXITCODE -ne 0) { throw "PRODUCER_BUILD_FAILED: preserve build-A.log" }

# 5. One issuance of the internal producer mode. No arms, no retry.
$dll = Join-Path $producerHost 'bin/A/Release/net9.0/MS01Runner.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw "PRODUCER_BINARY_MISSING: $dll" }
& $dotnet $dll --prepare-shared $sharedRoot --owner-nonce $nonce *> (Join-Path $sharedRoot 'prepare.log')
$prepareExit = $LASTEXITCODE
Write-Output "PREPARE_EXIT=$prepareExit"
if ($prepareExit -ne 0) { throw "PREPARE_INCOMPLETE: exit $prepareExit; preserve partial state and prepare.log" }

$bundle = Join-Path $sharedRoot 'bundle.json'
if (Test-Path -LiteralPath $bundle) { Write-Output 'BUNDLE_PUBLISHED=true' } else { Write-Output 'BUNDLE_PUBLISHED=false' }
