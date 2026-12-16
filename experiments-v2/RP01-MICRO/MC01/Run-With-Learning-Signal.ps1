# Single consumer entry of card E-SFT-MOMENT-CONTINUITY. The learned start of family h512-dt-joint is
# read from its published bundle: this consumer performs zero common updates and zero extra common
# readouts, and it never calls a producer. Build, input freeze, both arms and the pair summary are
# internal steps of this one wrapper, not a second chain of runs.
$ErrorActionPreference = 'Stop'
$mcHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MC01'
$mcStudy = "$mcHost/results/attempt-0001"
$mcDotnet = 'C:/Program Files/dotnet/dotnet.exe'
$mcBundle = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1/bundle.json'

if (-not (Test-Path -LiteralPath $mcBundle)) { throw 'SHARED_START_UNAVAILABLE: the family bundle is missing; no local preparation is allowed' }

& $mcDotnet build "$mcHost/Runner.csproj" -c Release --nologo -p:Variant=A *> "$mcHost/consumer-build-A.log"
if ($LASTEXITCODE -ne 0) { throw 'A build failed; no run' }
& $mcDotnet build "$mcHost/Runner.csproj" -c Release --nologo -p:Variant=B *> "$mcHost/consumer-build-B.log"
if ($LASTEXITCODE -ne 0) { throw 'B build failed; no run' }

if (-not (Test-Path -LiteralPath $mcStudy)) { [IO.Directory]::CreateDirectory($mcStudy) | Out-Null }

& $mcDotnet "$mcHost/bin/A/Release/net9.0/MC01Runner.dll" --prepare $mcStudy *> "$mcHost/consumer-prepare.log"
if ($LASTEXITCODE -ne 0) { throw 'Preparation failed; preserve evidence' }

& $mcDotnet "$mcHost/bin/A/Release/net9.0/MC01Runner.dll" --arm A "$mcStudy/A" *> "$mcHost/consumer-arm-A.log"
if ($LASTEXITCODE -ne 0) { throw 'A failed; no B or retry' }

& $mcDotnet "$mcHost/bin/B/Release/net9.0/MC01Runner.dll" --arm B "$mcStudy/B" *> "$mcHost/consumer-arm-B.log"
if ($LASTEXITCODE -ne 0) { throw 'B failed; no retry' }

& $mcDotnet "$mcHost/bin/A/Release/net9.0/MC01Runner.dll" --summarize $mcStudy *> "$mcHost/consumer-summarize.log"
if ($LASTEXITCODE -ne 0) { throw 'Summary failed; the arm receipts are preserved' }
Write-Output 'CONSUMER_DONE'
