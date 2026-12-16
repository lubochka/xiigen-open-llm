# The inner chain of experiment FROZEN-BROADCAST-MAP-01. It is started only by the owner
# host/Run-With-Learning-Signal.ps1 and only with its OwnerNonce: a second execution mark
# is not created here. The chain is exactly the one assigned by the card: build of arm A,
# build of arm B, arm A, arm B. There are no repeats; after the first error the next command
# is not executed, and the saved traces are not erased.
param(
    [Parameter(Mandatory = $true)][string]$OwnerNonce,
    [Parameter(Mandatory = $true)][int]$OwnerPid,
    [Parameter(Mandatory = $true)][string]$OwnerStartUtc
)

$ErrorActionPreference = 'Stop'

# The Russian lines of the arm logs must stay readable.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$fbmWorkspace = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1'
$fbmHostDir = "$fbmWorkspace/host"
$fbmResults = "$fbmWorkspace/results"
$dotnet = 'C:/Program Files/dotnet/dotnet.exe'

# 1. The owner's mark must exist and carry the same OwnerNonce. The time in the mark
#    belongs to the first reservation, so whether the owner is alive is checked by its process
#    and not by comparing times.
$fbmClaim = Get-Content -LiteralPath "$fbmHostDir/execution.claim" -Raw | ConvertFrom-Json
if ([string]$fbmClaim.owner_nonce -ne $OwnerNonce) { throw 'OWNER_NONCE_MISMATCH; inner chain refuses to run' }
if ($env:RP01_OWNER_NONCE -ne $OwnerNonce) { throw 'OWNER_NONCE_ENV_MISMATCH; inner chain refuses to run' }

# 2. The owner's process must be alive: otherwise this chain belongs to nobody.
$fbmOwner = Get-Process -Id $OwnerPid -ErrorAction SilentlyContinue
if ($null -eq $fbmOwner) { throw 'OWNER_PROCESS_NOT_ALIVE; inner chain refuses to run' }

# A record of the actual owner of this issue next to the results.
(@{ owner_nonce = $OwnerNonce; owner_pid = $OwnerPid; inner_started_utc = $OwnerStartUtc } | ConvertTo-Json -Compress) |
    Add-Content -LiteralPath "$fbmResults/inner-chain.jsonl" -Encoding utf8

Set-Location -LiteralPath $fbmWorkspace

# 3. The build tool is recorded before training.
& $dotnet --list-sdks 1> "$fbmResults/sdk.stdout" 2> "$fbmResults/sdk.stderr"
if ($LASTEXITCODE -ne 0) { throw 'BUILD_TOOL_MISSING; training not started; no retry' }

& $dotnet build "$fbmHostDir/Runner.csproj" -c Release --nologo -p:Variant=A `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false `
    1> "$fbmResults/build.A.stdout" 2> "$fbmResults/build.A.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED A; training not started; no retry' }

& $dotnet build "$fbmHostDir/Runner.csproj" -c Release --nologo -p:Variant=B `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false `
    1> "$fbmResults/build.B.stdout" 2> "$fbmResults/build.B.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED B; training not started; no retry' }

# 4. Arm A, then arm B. The order does not change, there are no repeats.
'{"phase":"A","state":"arm_issued"}' | Set-Content -LiteralPath "$fbmResults/A-issued.json" -Encoding utf8
& $dotnet "$fbmHostDir/bin/A/Release/net9.0/TensorLearningRunner.dll" run-arm --arm A --output "$fbmResults/A" 1> "$fbmResults/A.stdout" 2> "$fbmResults/A.stderr"
$fbmExitA = $LASTEXITCODE
@{ phase = 'A'; state = 'returned'; exitCode = $fbmExitA } | ConvertTo-Json | Set-Content -LiteralPath "$fbmResults/A-returned.json" -Encoding utf8
if ($fbmExitA -ne 0) { throw "A_FAILED exit $fbmExitA; preserve partial; no B or retry" }

'{"phase":"B","state":"arm_issued"}' | Set-Content -LiteralPath "$fbmResults/B-issued.json" -Encoding utf8
& $dotnet "$fbmHostDir/bin/B/Release/net9.0/TensorLearningRunner.dll" run-arm --arm B --output "$fbmResults/B" 1> "$fbmResults/B.stdout" 2> "$fbmResults/B.stderr"
$fbmExitB = $LASTEXITCODE
@{ phase = 'B'; state = 'returned'; exitCode = $fbmExitB } | ConvertTo-Json | Set-Content -LiteralPath "$fbmResults/B-returned.json" -Encoding utf8
if ($fbmExitB -ne 0) { throw "B_FAILED exit $fbmExitB; preserve partial; no retry" }

Write-Host 'FBM1_BOTH_ARMS_DONE'
