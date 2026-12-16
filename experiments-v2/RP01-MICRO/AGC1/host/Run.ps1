# The inner chain of experiment GRAD-ACCUM-COPY-01. It is started only by the owner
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

$agcHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1'
$agcStudy = "$agcHost/results/attempt-0001"
$dotnet = 'C:/Program Files/dotnet/dotnet.exe'

# 1. The owner's mark must exist and carry the same OwnerNonce. The time in the mark
#    belongs to the first reservation, so whether the owner is alive is checked by its process
#    and not by comparing times: comparing a string with a date from JSON has already once falsely
#    stopped the chain before the build.
$agcClaim = Get-Content -LiteralPath "$agcHost/host/execution.claim" -Raw | ConvertFrom-Json
if ([string]$agcClaim.owner_nonce -ne $OwnerNonce) { throw 'OWNER_NONCE_MISMATCH; inner chain refuses to run' }
if ($env:RP01_OWNER_NONCE -ne $OwnerNonce) { throw 'OWNER_NONCE_ENV_MISMATCH; inner chain refuses to run' }

# 2. The owner's process must be alive: otherwise this chain belongs to nobody.
$agcOwner = Get-Process -Id $OwnerPid -ErrorAction SilentlyContinue
if ($null -eq $agcOwner) { throw 'OWNER_PROCESS_NOT_ALIVE; inner chain refuses to run' }

# A record of the actual owner of this issue next to the results.
(@{ owner_nonce = $OwnerNonce; owner_pid = $OwnerPid; inner_started_utc = $OwnerStartUtc } | ConvertTo-Json -Compress) |
    Add-Content -LiteralPath "$agcStudy/inner-chain.jsonl" -Encoding utf8

Set-Location -LiteralPath $agcHost

# 3. The build tool is recorded before training.
& $dotnet --list-sdks 1> "$agcStudy/sdk.stdout" 2> "$agcStudy/sdk.stderr"
if ($LASTEXITCODE -ne 0) { throw 'BUILD_TOOL_MISSING; training not started; no retry' }

& $dotnet build "$agcHost/Runner.csproj" -c Release --nologo -p:Variant=A 1> "$agcStudy/build.A.stdout" 2> "$agcStudy/build.A.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED A; training not started; no retry' }

& $dotnet build "$agcHost/Runner.csproj" -c Release --nologo -p:Variant=B 1> "$agcStudy/build.B.stdout" 2> "$agcStudy/build.B.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED B; training not started; no retry' }

# 4. Arm A, then arm B. The order does not change, there are no repeats.
'{"phase":"A","state":"arm_issued"}' | Set-Content -LiteralPath "$agcStudy/A-issued.json" -Encoding utf8
& $dotnet "$agcHost/bin/A/Release/net9.0/AgcRunner.dll" run-arm --arm A --output "$agcStudy/A" 1> "$agcStudy/A.stdout" 2> "$agcStudy/A.stderr"
$agcExitA = $LASTEXITCODE
@{ phase = 'A'; state = 'returned'; exitCode = $agcExitA } | ConvertTo-Json | Set-Content -LiteralPath "$agcStudy/A-returned.json" -Encoding utf8
if ($agcExitA -ne 0) { throw "A_FAILED exit $agcExitA; preserve partial; no B or retry" }

'{"phase":"B","state":"arm_issued"}' | Set-Content -LiteralPath "$agcStudy/B-issued.json" -Encoding utf8
& $dotnet "$agcHost/bin/B/Release/net9.0/AgcRunner.dll" run-arm --arm B --output "$agcStudy/B" 1> "$agcStudy/B.stdout" 2> "$agcStudy/B.stderr"
$agcExitB = $LASTEXITCODE
@{ phase = 'B'; state = 'returned'; exitCode = $agcExitB } | ConvertTo-Json | Set-Content -LiteralPath "$agcStudy/B-returned.json" -Encoding utf8
if ($agcExitB -ne 0) { throw "B_FAILED exit $agcExitB; preserve partial; no retry" }

Write-Host 'AGC1_BOTH_ARMS_DONE'
