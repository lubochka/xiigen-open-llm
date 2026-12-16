# The only external command of the host N-HEAD-01.
#
# The inner steps are exactly the chain assigned by the card: check of the environment, build of arm A,
# build of arm B, launch of arm A, launch of arm B. There are no repeats; after the first error
# the next command is not executed, and the saved traces are not erased.
# The output of the builds and of the arms is saved outside the measured training interval.

$ErrorActionPreference = 'Stop'

$nhHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NH01'
$nhResult = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NH01/results/attempt-0001'

if (Test-Path -LiteralPath $nhResult) { throw 'ATTEMPT_EXISTS; preserve it; no retry' }
[System.IO.Directory]::CreateDirectory($nhResult) | Out-Null

# An immutable mark of the attempt's intent: it is created before any build and training.
$nhIntent = [System.IO.File]::Open("$nhResult/intent.json", [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$nhWriter = [System.IO.StreamWriter]::new($nhIntent, [System.Text.UTF8Encoding]::new($false))
try { $nhWriter.Write('{"experimentId":"N-HEAD-01","attempt":1,"noRetry":true,"armOrder":["A","B"]}') } finally { $nhWriter.Dispose() }

dotnet --list-sdks 1> "$nhResult/sdk.stdout" 2> "$nhResult/sdk.stderr"
if ($LASTEXITCODE -ne 0) { throw 'BUILD_TOOL_MISSING; training not started; no retry' }

dotnet build "$nhHost/Runner.csproj" -c Release -p:Variant=A 1> "$nhResult/build.A.stdout" 2> "$nhResult/build.A.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED A; training not started; no retry' }

dotnet build "$nhHost/Runner.csproj" -c Release -p:Variant=B 1> "$nhResult/build.B.stdout" 2> "$nhResult/build.B.stderr"
if ($LASTEXITCODE -ne 0) { throw 'PREPARATION_FAILED B; training not started; no retry' }

'{"phase":"A","state":"arm_issued"}' | Set-Content -LiteralPath "$nhResult/A-issued.json" -Encoding utf8
dotnet "$nhHost/bin/A/Release/net9.0/NHeadRunner.dll" --arm A "$nhResult/A" 1> "$nhResult/A.stdout" 2> "$nhResult/A.stderr"
$nhExitA = $LASTEXITCODE
@{ phase='A'; state='returned'; exitCode=$nhExitA } | ConvertTo-Json | Set-Content -LiteralPath "$nhResult/A-returned.json" -Encoding utf8
if ($nhExitA -ne 0) { throw "A_FAILED exit $nhExitA; preserve partial; no B or retry" }

'{"phase":"B","state":"arm_issued"}' | Set-Content -LiteralPath "$nhResult/B-issued.json" -Encoding utf8
dotnet "$nhHost/bin/B/Release/net9.0/NHeadRunner.dll" --arm B "$nhResult/B" 1> "$nhResult/B.stdout" 2> "$nhResult/B.stderr"
$nhExitB = $LASTEXITCODE
@{ phase='B'; state='returned'; exitCode=$nhExitB } | ConvertTo-Json | Set-Content -LiteralPath "$nhResult/B-returned.json" -Encoding utf8
if ($nhExitB -ne 0) { throw "B_FAILED exit $nhExitB; preserve partial; no retry" }

Write-Host "NH01_DONE"
