# Single producer entry of the shared learned start family h512-order-mixed.
# It is the only place where the common 1000 supervised updates of this family are paid:
# 250 cycles of D-T1, D-T2, S1, S2. Consumers read the published COMPLETE bundle instead.

param([Parameter(Mandatory = $true)][string]$ContractPath)

$ErrorActionPreference = 'Stop'
$family = 'h512-order-mixed'
$sharedRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-order-mixed/v1'
$hostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OR01'
$log = Join-Path $sharedRoot 'prepare.log'

function Say($text) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $text
    Write-Host $line
    Add-Content -LiteralPath $log -Value $line -Encoding utf8
}

if (-not (Test-Path -LiteralPath $ContractPath)) { throw "CONTRACT_MISSING: $ContractPath" }
$contract = Get-Content -LiteralPath $ContractPath -Raw -Encoding utf8 | ConvertFrom-Json
$entry = $contract.families | Where-Object { $_.family_id -eq $family }
if ($null -eq $entry) { throw "FAMILY_NOT_IN_CONTRACT: $family" }
if ($entry.shared_root -ne $sharedRoot) { throw "SHARED_ROOT_MISMATCH: $($entry.shared_root)" }
if ($entry.producer_host -ne $hostRoot) { throw "PRODUCER_HOST_MISMATCH: $($entry.producer_host)" }
if (Test-Path -LiteralPath (Join-Path $sharedRoot 'bundle.json')) { throw 'BUNDLE_EXISTS_REUSE_IT' }
if (Test-Path -LiteralPath (Join-Path $sharedRoot 'execution.claim')) { throw 'CLAIM_EXISTS_NO_SECOND_PREPARE' }

Say "producer start: family $family, host $hostRoot"

$build = Join-Path $sharedRoot 'build-A.log'
dotnet build (Join-Path $hostRoot 'Runner.csproj') -c Release -p:Variant=A *>&1 | Tee-Object -FilePath $build | Out-Null
if ($LASTEXITCODE -ne 0) { Say "build A failed, see $build"; exit 1 }
Say 'build A ok'

$nonce = [guid]::NewGuid().ToString('N')
$runner = Join-Path $hostRoot 'bin/A/Release/net9.0/OR01Runner.dll'
dotnet $runner --prepare-shared $sharedRoot --owner-nonce $nonce
$code = $LASTEXITCODE
Say "producer finished with exit code $code"
exit $code
