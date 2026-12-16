# The one-time producer of the shared trained start h512-postfix-one/v1 under contract 33, section 5.
# The owner of the family reserves the shared root before any build, loading or pass of the model, then
# builds the assigned producer host (only arm A) and calls its internal
# mode --prepare-shared once. A set issued earlier, a partial state or someone else's claim forbid a new launch.
param(
    [Parameter(Mandatory = $true)][string]$ContractPath,
    [string]$FamilyId = 'h512-postfix-one'
)

$ErrorActionPreference = 'Stop'

# 1. First the pinned contract: the paths are taken from the record of the family and not from a search over the disk.
if (-not (Test-Path -LiteralPath $ContractPath)) { throw "CONTRACT_NOT_FOUND: $ContractPath" }
$contract = Get-Content -LiteralPath $ContractPath -Raw | ConvertFrom-Json
$family = $contract.families | Where-Object { $_.family_id -eq $FamilyId }
if ($null -eq $family) { throw "FAMILY_NOT_IN_CONTRACT: $FamilyId" }
if ($family.export_only) { throw "FAMILY_IS_EXPORT_ONLY_NO_PREPARE: $FamilyId" }

$sharedRoot = $family.shared_root
$producerHost = $family.producer_host
$project = Join-Path $producerHost 'Runner.csproj'
$dotnet = 'C:/Program Files/dotnet/dotnet.exe'

if (-not (Test-Path -LiteralPath $project)) { throw "PRODUCER_PROJECT_MISSING: $project" }

# 2. Nothing from a previous attempt is overwritten.
foreach ($guard in @(
        (Join-Path $sharedRoot 'bundle.json'),
        (Join-Path $sharedRoot 'S0.weights.bin'),
        (Join-Path $sharedRoot 'preparation.json'))) {
    if (Test-Path -LiteralPath $guard) { throw "EXISTS_OR_UNKNOWN_PRESERVED: $guard" }
}

# 3. The only owner of the family marks the shared root before any work of the model.
if (-not (Test-Path -LiteralPath $sharedRoot)) { [IO.Directory]::CreateDirectory($sharedRoot) | Out-Null }
$nonce = [Guid]::NewGuid().ToString('N')
$claimPath = Join-Path $sharedRoot 'execution.claim'
if (Test-Path -LiteralPath $claimPath) { throw "EXISTS_OR_UNKNOWN_PRESERVED: $claimPath" }
$claim = [ordered]@{
    family_id     = $FamilyId
    scope         = 'shared-start-producer'
    owner_nonce   = $nonce
    pid           = $PID
    issued_utc    = (Get-Date).ToUniversalTime().ToString('o')
    entry         = 'Prepare.ps1'
    producer_host = $producerHost
    budget        = $family.producer_budget
}
$claimStream = [IO.File]::Open($claimPath, [IO.FileMode]::CreateNew)
try {
    $claimBytes = [Text.Encoding]::UTF8.GetBytes(($claim | ConvertTo-Json -Depth 6))
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
} finally { $claimStream.Dispose() }
Write-Output "OWNER_NONCE=$nonce"

# 4. A build of only arm A: the producer never executes the semantics of arm B.
& $dotnet build $project -c Release --nologo -p:Variant=A *> (Join-Path $sharedRoot 'build-A.log')
if ($LASTEXITCODE -ne 0) { throw "PRODUCER_BUILD_FAILED: preserve build-A.log" }

# 5. One issue of the producer's internal mode. Without arms and without a repeat.
$dll = Join-Path $producerHost 'bin/A/Release/net9.0/AgcRunner.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw "PRODUCER_BINARY_MISSING: $dll" }
& $dotnet $dll --prepare-shared $sharedRoot --owner-nonce $nonce *> (Join-Path $sharedRoot 'prepare.log')
$prepareExit = $LASTEXITCODE
Write-Output "PREPARE_EXIT=$prepareExit"
if ($prepareExit -ne 0) { throw "PREPARE_INCOMPLETE: exit $prepareExit; preserve partial state and prepare.log" }

$bundle = Join-Path $sharedRoot 'bundle.json'
if (Test-Path -LiteralPath $bundle) { Write-Output 'BUNDLE_PUBLISHED=true' } else { Write-Output 'BUNDLE_PUBLISHED=false' }
