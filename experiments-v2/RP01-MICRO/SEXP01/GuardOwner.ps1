# The only duty: to confirm that the build is requested by the valid
# owner of the issued attempt. No calls to the model and no new claims.
param([Parameter(Mandatory = $true)][AllowEmptyString()][string]$OwnerNonce)

$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$claim_path = Join-Path $host_root 'execution.claim'

if ([string]::IsNullOrWhiteSpace($OwnerNonce)) { Write-Error 'OWNER_REQUIRED: no nonce'; exit 1 }
if (-not (Test-Path -LiteralPath $claim_path)) { Write-Error 'OWNER_REQUIRED: no root claim'; exit 1 }

$claim = Get-Content -LiteralPath $claim_path -Raw | ConvertFrom-Json
if ($claim.ownerNonce -ne $OwnerNonce) { Write-Error 'OWNER_REQUIRED: nonce mismatch'; exit 1 }

$expected_host = ($host_root -replace '\\', '/')
if ($claim.hostRoot -ne $expected_host) { Write-Error 'OWNER_REQUIRED: host root mismatch'; exit 1 }
if ($claim.resultsRoot -ne ($expected_host + '/results/attempt-0001')) { Write-Error 'OWNER_REQUIRED: results root mismatch'; exit 1 }
if ($claim.entry -ne ($expected_host + '/Run.ps1')) { Write-Error 'OWNER_REQUIRED: entry mismatch'; exit 1 }

# The live process and its start time together protect from a reused process number.
$owner = Get-Process -Id $claim.processId -ErrorAction SilentlyContinue
if ($null -eq $owner) { Write-Error 'OWNER_REQUIRED: owner process is gone'; exit 1 }
# Parsing JSON turns a time string into a date, so we compare both sides
# in one form: as an instant on the universal scale.
$claimed_start = ([datetime]$claim.processStartUtc).ToUniversalTime()
if ([Math]::Abs(($owner.StartTime.ToUniversalTime() - $claimed_start).TotalMilliseconds) -gt 1) {
    Write-Error 'OWNER_REQUIRED: owner process start time mismatch'; exit 1
}

Write-Output 'OWNER_OK'
